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
}