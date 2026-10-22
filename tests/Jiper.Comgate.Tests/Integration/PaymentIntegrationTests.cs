using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests.Integration;

[Trait("Category", IntegrationTestHost.Category)]
public sealed class PaymentIntegrationTests
{
    [Fact]
    public async Task CreatedPaymentIsPendingWithMatchingValues()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string refId = $"it-{Guid.NewGuid():N}";

        CreatePaymentResult created = await host.Client.CreatePaymentAsync(
            new CreatePaymentRequest
            {
                Amount = 10.50m,
                Currency = Currency.CZK,
                Label = "Integration test",
                RefId = refId,
                Method = PaymentMethod.All,
                Email = "integration-test@example.com",
            },
            cancellationToken);

        Assert.False(string.IsNullOrWhiteSpace(created.TransId));

        PaymentStatusResult status = await host.Client.GetPaymentStatusAsync(created.TransId, cancellationToken);

        Assert.Equal(created.TransId, status.TransId);
        Assert.Equal(PaymentStatus.Pending, status.Status);
        Assert.True(status.IsTest);
        Assert.Equal(10.50m, status.Amount);
        Assert.Equal(Currency.CZK, status.Currency);
        Assert.Equal(refId, status.RefId);
    }

    [Fact]
    public async Task CancelledPaymentIsCancelled()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        CreatePaymentResult created = await host.Client.CreatePaymentAsync(
            new CreatePaymentRequest
            {
                Amount = 10.50m,
                Currency = Currency.CZK,
                Label = "Integration test",
                RefId = $"it-{Guid.NewGuid():N}",
                Method = PaymentMethod.All,
                Email = "integration-test@example.com",
            },
            cancellationToken);

        await host.Client.CancelPaymentAsync(created.TransId, cancellationToken);

        PaymentStatusResult status = await host.Client.GetPaymentStatusAsync(created.TransId, cancellationToken);

        Assert.Equal(PaymentStatus.Cancelled, status.Status);
    }
}
