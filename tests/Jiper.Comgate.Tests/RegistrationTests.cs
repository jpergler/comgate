using Jiper.Comgate.Models;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jiper.Comgate.Tests;

public sealed class RegistrationTests
{
    private static readonly CreatePaymentRequest Request = new()
    {
        Amount = 10m,
        Currency = Currency.CZK,
        Label = "Product 123",
        RefId = "order445566",
        Method = PaymentMethod.All,
        Email = "platce@email.com",
    };

    [Fact]
    public void ResolvingWithoutTestModeFailsOptionsValidation()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated, testMode: null);

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => host.Client);

        Assert.Contains(nameof(ComgateOptions.TestMode), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolvingWithoutSecretFailsOptionsValidation()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated, secret: null);

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => host.Client);

        Assert.Contains(nameof(ComgateOptions.Secret), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfigureDelegateRegistersClient()
    {
        FakeHttpMessageHandler handler = new(CannedResponses.CreatePaymentCreated);
        ServiceCollection services = new();
        services.AddComgate(static options =>
            {
                options.Merchant = ComgateTestHost.Merchant;
                options.Secret = ComgateTestHost.Secret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        using ServiceProvider provider = services.BuildServiceProvider();

        CreatePaymentResult result = await provider.GetRequiredService<IComgateClient>()
            .CreatePaymentAsync(Request, TestContext.Current.CancellationToken);

        Assert.Equal(CannedResponses.TransId, result.TransId);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task PublicConstructorBehavesLikeDi()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);
        FakeHttpMessageHandler handler = new(CannedResponses.CreatePaymentCreated);
        using HttpClient httpClient = new(handler);
        ComgateClient client = new(
            httpClient,
            new ComgateOptions { Merchant = ComgateTestHost.Merchant, Secret = ComgateTestHost.Secret, TestMode = true });

        CreatePaymentResult result = await client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken);
        await host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken);

        Assert.Equal(CannedResponses.TransId, result.TransId);
        Assert.Equal(host.Handler.SingleRequest, handler.SingleRequest);
    }

    [Fact]
    public void PublicConstructorRejectsMissingTestMode()
    {
        using HttpClient httpClient = new();

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new ComgateClient(httpClient, new ComgateOptions { Merchant = ComgateTestHost.Merchant, Secret = ComgateTestHost.Secret }));

        Assert.Contains(nameof(ComgateOptions.TestMode), exception.Message, StringComparison.Ordinal);
    }
}