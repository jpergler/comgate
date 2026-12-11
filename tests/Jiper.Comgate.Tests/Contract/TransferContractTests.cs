using System.Globalization;
using System.Text;

using Jiper.Comgate.Models;
using Jiper.Comgate.Tests.Integration;

namespace Jiper.Comgate.Tests.Contract;

/// <summary>
/// Read-only contract tests against production ComGate: every real Transfer must read. They catch mismatches between
/// ComGate's documentation and what it really sends (SP-41, SP-77, SP-78), which Test mode's sample data doesn't show.
/// </summary>
/// <remarks>
/// They use the same credentials as the integration tests, in production mode, and are skipped without them. Run them
/// before every release and whenever ComGate changes its API. They call only GET endpoints, so they can't create or
/// change anything.
/// </remarks>
[Trait("Category", Category)]
public sealed class TransferContractTests
{
    public const string Category = "Contract";

    private const int Days = 92;

    [Fact]
    public async Task EveryRecentTransferReads()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateProductionOrSkip();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

        StringBuilder failures = new();
        Dictionary<int, int> rowsByType = [];
        int transferCount = 0;
        for (DateOnly day = today.AddDays(-Days); day <= today; day = day.AddDays(1))
        {
            IReadOnlyList<Transfer> transfers;
            try
            {
                transfers = await host.Client.GetTransferListAsync(day, cancellationToken);
            }
            catch (ComgateException exception)
            {
                failures.AppendLine(CultureInfo.InvariantCulture, $"Transfer list of {day:yyyy-MM-dd}: {exception.Message}");
                continue;
            }

            foreach (Transfer transfer in transfers)
            {
                transferCount++;
                try
                {
                    foreach (TransferPayment row in await host.Client.GetTransferDetailAsync(transfer.TransferId, cancellationToken))
                    {
                        rowsByType[row.Type] = rowsByType.GetValueOrDefault(row.Type) + 1;
                    }
                }
                catch (ComgateException exception)
                {
                    failures.AppendLine(
                        CultureInfo.InvariantCulture,
                        $"Transfer {transfer.TransferId} of {day:yyyy-MM-dd}: {exception.Message} {exception.InnerException?.Message}");
                }
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"Read {transferCount} Transfers of the last {Days} days; rows by typ: "
            + string.Join(", ", rowsByType.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}: {pair.Value}")));
        Assert.True(failures.Length == 0, "Some Transfers could not be read:\n" + failures);
    }
}
