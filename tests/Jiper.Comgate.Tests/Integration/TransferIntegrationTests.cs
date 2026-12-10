using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests.Integration;

[Trait("Category", IntegrationTestHost.Category)]
public sealed class TransferIntegrationTests
{
    [Fact]
    public async Task TransferListForRecentDateDeserializes()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();
        DateOnly yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        // Read-only; an empty list is fine.
        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(yesterday, TestContext.Current.CancellationToken);

        Assert.All(transfers, transfer => Assert.True(transfer.TransferId > 0));
    }

    [Fact]
    public async Task TransferDetailOfListedTransferDeserializes()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();
        DateOnly yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        // Test mode answers with predefined sample transfers, so the list should not be empty.
        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(yesterday, TestContext.Current.CancellationToken);
        Assert.SkipWhen(transfers.Count == 0, $"ComGate listed no Transfer for {yesterday:yyyy-MM-dd}.");

        IReadOnlyList<TransferPayment> payments = await host.Client.GetTransferDetailAsync(
            transfers[0].TransferId, TestContext.Current.CancellationToken);

        Assert.NotEmpty(payments);
        // Payment and refund rows have a Payment; fee rows don't.
        Assert.All(payments.Where(payment => payment.Type is 1 or 2), payment =>
            Assert.False(string.IsNullOrWhiteSpace(payment.TransId)));
    }
}
