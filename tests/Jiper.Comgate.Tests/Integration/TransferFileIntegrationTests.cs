using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests.Integration;

[Trait("Category", IntegrationTestHost.Category)]
public sealed class TransferFileIntegrationTests
{
    [Fact]
    public async Task DailyCsvReturnsFileOrMappedError()
    {
        using IntegrationTestHost host = IntegrationTestHost.CreateOrSkip();
        DateOnly yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        ComgateFile? file;
        try
        {
            file = await host.Client.DownloadDailyCsvAsync(yesterday, TestContext.Current.CancellationToken);
        }
        catch (ComgateException exception)
        {
            // ComGate answered, and the answer was mapped: a result code or a failing HTTP status.
            Assert.True(
                exception.RawCode is not (0 or null) || exception.StatusCode is not (null or HttpStatusCode.OK),
                $"Unmapped ComGate error: {exception}");
            return;
        }

        if (file is not null)
        {
            Assert.False(string.IsNullOrWhiteSpace(file.FileName));
            Assert.NotEmpty(file.Content);
        }
    }
}