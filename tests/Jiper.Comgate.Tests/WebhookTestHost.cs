using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Seam C: a Webhook mapped with <c>MapComgateWebhook</c> on an in-memory ASP.NET Core test server, with a default
/// and a keyed (<c>sk</c>) account whose clients answer from fake primary handlers.
/// </summary>
internal sealed class WebhookTestHost : IAsyncDisposable
{
    public const string DefaultMerchant = "123456";
    public const string DefaultSecret = "default-secret";
    public const string SkKey = "sk";
    public const string SkMerchant = "300000";
    public const string SkSecret = "sk-secret";

    private readonly WebApplication _app;

    private WebhookTestHost(WebApplication app)
    {
        _app = app;
    }

    public HttpClient Client { get; private set; } = null!;

    public IServiceProvider Services => _app.Services;

    public FakeHttpMessageHandler DefaultHandler { get; } = new(() => CannedResponses.PaymentStatus());

    public FakeHttpMessageHandler SkHandler { get; } = new(() => CannedResponses.PaymentStatus());

    public static async Task<WebhookTestHost> StartAsync(Action<WebApplication> mapEndpoints)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();

        WebhookTestHost? host = null;
        builder.Services.AddComgate(static options =>
            {
                options.Merchant = DefaultMerchant;
                options.Secret = DefaultSecret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => host!.DefaultHandler);
        builder.Services.AddComgate(SkKey, static options =>
            {
                options.Merchant = SkMerchant;
                options.Secret = SkSecret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => host!.SkHandler);
        builder.Services.AddSingleton<Recorder>();

        WebApplication app = builder.Build();
        mapEndpoints(app);
        host = new WebhookTestHost(app);
        await app.StartAsync(TestContext.Current.CancellationToken);
        host.Client = app.GetTestClient();
        return host;
    }

    public Task<HttpResponseMessage> PostJsonAsync(string path, string secret = DefaultSecret, string merchant = DefaultMerchant)
    {
        return PostAsync(path, NotificationJson(secret, merchant), "application/json");
    }

    public Task<HttpResponseMessage> PostAsync(string path, string body, string? contentType)
    {
        StringContent content = new(body);
        content.Headers.ContentType = contentType is null ? null : System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
        return Client.PostAsync(path, content, TestContext.Current.CancellationToken);
    }

    public static string NotificationJson(string secret, string merchant = DefaultMerchant)
    {
        return $$"""
            {"transId":"{{CannedResponses.TransId}}","merchant":"{{merchant}}","test":"false","price":"10000","curr":"CZK",
             "label":"Beatles - Help","refId":"2010102600","method":"CARD","email":"info@customer.com",
             "secret":"{{secret}}","status":"PAID"}
            """;
    }

    public static string NotificationForm(string secret)
    {
        return $"transId={CannedResponses.TransId}&merchant={DefaultMerchant}&test=false&price=10000&curr=CZK&label=Beatles+-+Help"
            + $"&refId=2010102600&method=CARD&email=info%40customer.com&secret={Uri.EscapeDataString(secret)}&status=PAID";
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}

/// <summary>A singleton the handlers under test write to, so tests can see what they received.</summary>
internal sealed class Recorder
{
    public List<object> Calls { get; } = [];
}
