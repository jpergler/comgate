using System.Text;
using System.Text.Json;

using Jiper.Comgate.Models;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jiper.Comgate.Tests;

public sealed class KeyedRegistrationTests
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
    public async Task DefaultAndKeyedRegistrationsResolveSeparateAccounts()
    {
        FakeHttpMessageHandler defaultHandler = new(CannedResponses.CreatePaymentCreated);
        FakeHttpMessageHandler czHandler = new(CannedResponses.CreatePaymentCreated);
        FakeHttpMessageHandler skHandler = new(CannedResponses.CreatePaymentCreated);
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Comgate:Merchant"] = "100000",
                ["Comgate:Secret"] = "default-secret",
                ["Comgate:TestMode"] = "true",
                ["ComgateCz:Merchant"] = "200000",
                ["ComgateCz:Secret"] = "cz-secret",
                ["ComgateCz:TestMode"] = "false",
            })
            .Build();

        ServiceCollection services = new();
        services.AddComgate(configuration.GetSection("Comgate"))
            .ConfigurePrimaryHttpMessageHandler(() => defaultHandler);
        services.AddComgate("cz", configuration.GetSection("ComgateCz"))
            .ConfigurePrimaryHttpMessageHandler(() => czHandler);
        services.AddComgate("sk", static options =>
            {
                options.Merchant = "300000";
                options.Secret = "sk-secret";
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => skHandler);
        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        await provider.GetRequiredService<IComgateClient>().CreatePaymentAsync(Request, TestContext.Current.CancellationToken);
        await provider.GetRequiredKeyedService<IComgateClient>("cz").CreatePaymentAsync(Request, TestContext.Current.CancellationToken);
        await provider.GetRequiredKeyedService<IComgateClient>("sk").CreatePaymentAsync(Request, TestContext.Current.CancellationToken);

        AssertSentAs(defaultHandler.SingleRequest, "100000", "default-secret", testMode: true);
        AssertSentAs(czHandler.SingleRequest, "200000", "cz-secret", testMode: false);
        AssertSentAs(skHandler.SingleRequest, "300000", "sk-secret", testMode: true);
    }

    [Fact]
    public void ValidationAppliesToEachKeyedAccountSeparately()
    {
        ServiceCollection services = new();
        services.AddComgate("valid", static options =>
        {
            options.Merchant = ComgateTestHost.Merchant;
            options.Secret = ComgateTestHost.Secret;
            options.TestMode = false;
        });
        services.AddComgate("missing-test-mode", static options =>
        {
            options.Merchant = ComgateTestHost.Merchant;
            options.Secret = ComgateTestHost.Secret;
        });
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredKeyedService<IComgateClient>("valid"));
        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredKeyedService<IComgateClient>("missing-test-mode"));
        Assert.Equal("missing-test-mode", exception.OptionsName);
        Assert.Contains(nameof(ComgateOptions.TestMode), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PublicConstructorBehavesLikeKeyedDi()
    {
        FakeHttpMessageHandler keyedHandler = new(CannedResponses.CreatePaymentCreated);
        ServiceCollection services = new();
        services.AddComgate("eshop", static options =>
            {
                options.Merchant = ComgateTestHost.Merchant;
                options.Secret = ComgateTestHost.Secret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => keyedHandler);
        using ServiceProvider provider = services.BuildServiceProvider();
        FakeHttpMessageHandler handler = new(CannedResponses.CreatePaymentCreated);
        using HttpClient httpClient = new(handler);
        ComgateClient client = new(
            httpClient,
            new ComgateOptions { Merchant = ComgateTestHost.Merchant, Secret = ComgateTestHost.Secret, TestMode = true });

        await client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken);
        await provider.GetRequiredKeyedService<IComgateClient>("eshop").CreatePaymentAsync(Request, TestContext.Current.CancellationToken);

        Assert.Equal(keyedHandler.SingleRequest, handler.SingleRequest);
    }

    [Fact]
    public void EmptyKeyIsRejected()
    {
        ServiceCollection services = new();

        Assert.Throws<ArgumentException>(() => services.AddComgate("", static _ => { }));
    }

    private static void AssertSentAs(RecordedRequest request, string merchant, string secret, bool testMode)
    {
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/payment.json"), request.Uri);
        Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{merchant}:{secret}")), request.Authorization);
        using JsonDocument body = JsonDocument.Parse(request.Body!);
        Assert.Equal(testMode, body.RootElement.GetProperty("test").GetBoolean());
    }
}