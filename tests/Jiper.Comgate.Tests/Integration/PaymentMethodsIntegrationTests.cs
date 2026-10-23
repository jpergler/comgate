using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests.Integration;

[Trait("Category", IntegrationTestHost.Category)]
public sealed class PaymentMethodsIntegrationTests
{
    [Fact]
    public async Task PaymentMethodsForCzkAreNotEmpty()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();

        IReadOnlyList<PaymentMethodDetails> methods = await host.Client.GetPaymentMethodsAsync(
            new GetPaymentMethodsRequest { Currency = Currency.CZK }, TestContext.Current.CancellationToken);

        Assert.NotEmpty(methods);
    }
}
