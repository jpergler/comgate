using System.ComponentModel.DataAnnotations;

using Jiper.Comgate.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Jiper.Comgate.Sample.Pages;

internal sealed class IndexModel(
    IComgateClient comgate,
    IOptions<ComgateOptions> options,
    SampleStore store,
    CloudflareTunnel tunnel) : PageModel
{
    [BindProperty]
    [Range(1, 10000)]
    public decimal Amount { get; set; } = 100;

    [BindProperty]
    [Required]
    [EmailAddress]
    public string Email { get; set; } = "jan.novak@example.com";

    [BindProperty]
    public string? FullName { get; set; } = "Jan Novák";

    [TempData]
    public string? Message { get; set; }

    public string Merchant => options.Value.Merchant;

    public CloudflareTunnel Tunnel => tunnel;

    public IReadOnlyList<(SamplePayment Payment, CheckedStatus? Status)> Payments => store.GetPayments();

    public IReadOnlyList<ReceivedNotification> Notifications => store.GetNotifications();

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string refId = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        Uri? returnUrl = tunnel.PublicUrl is { } publicUrl ? new Uri(publicUrl + SamplePaths.Return) : null;
        try
        {
            CreatePaymentResult payment = await comgate.CreatePaymentAsync(
                new CreatePaymentRequest
                {
                    Amount = Amount,
                    Currency = Currency.CZK,
                    Label = "Sample payment",
                    RefId = refId,
                    Method = PaymentMethod.All,
                    Email = Email,
                    FullName = FullName,
                    PaidUrl = returnUrl,
                    CancelledUrl = returnUrl,
                    PendingUrl = returnUrl,
                },
                cancellationToken);
            store.Add(new SamplePayment(payment.TransId, refId, payment.Redirect, DateTimeOffset.Now));
        }
        catch (Exception exception) when (exception is ComgateException or HttpRequestException)
        {
            Message = exception.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCheckAsync(string transId, CancellationToken cancellationToken)
    {
        try
        {
            store.SetStatus(await comgate.GetPaymentStatusAsync(transId, cancellationToken));
        }
        catch (Exception exception) when (exception is ComgateException or HttpRequestException)
        {
            Message = exception.Message;
        }

        return RedirectToPage();
    }

    public IActionResult OnPostStartTunnel()
    {
        tunnel.Start();
        return RedirectToPage();
    }

    public IActionResult OnPostStopTunnel()
    {
        tunnel.Stop();
        return RedirectToPage();
    }
}
