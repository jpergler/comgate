using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class TransferListTests
{
    [Theory]
    [InlineData("true", "?test=true")]
    [InlineData("false", "?test=false")]
    public async Task SendsGetToDatePathWithTestMode(string testMode, string expectedQuery)
    {
        using ComgateTestHost host = new(CannedResponses.TransferList, testMode);

        await host.Client.GetTransferListAsync(new DateOnly(2023, 1, 5), TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/transferList/date/2023-01-05.json" + expectedQuery), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task MapsBareArray()
    {
        using ComgateTestHost host = new(CannedResponses.TransferList);

        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(
            new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                new Transfer
                {
                    TransferId = 1234567,
                    TransferDate = new DateOnly(2023, 1, 25),
                    AccountCounterparty = "0/0000",
                    AccountOutgoing = "123456789/0000",
                    VariableSymbol = "12345678",
                },
                new Transfer
                {
                    TransferId = 1234568,
                    TransferDate = new DateOnly(2023, 1, 25),
                    AccountOutgoing = "123456789/0000",
                },
            ],
            transfers);
    }

    [Fact]
    public async Task EmptyArrayIsEmptyList()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, "[]"));

        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(
            new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken);

        Assert.Empty(transfers);
    }

    [Fact]
    public async Task NoContentIsEmptyList()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.NoContent));

        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(
            new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken);

        Assert.Empty(transfers);
    }

    [Fact]
    public async Task EnvelopeInsteadOfArrayThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"Invalid date"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferListAsync(new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Invalid date", exception.ComgateMessage);
    }

    [Fact]
    public async Task HttpErrorThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.Forbidden, ""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferListAsync(new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.Forbidden, exception.StatusCode);
    }

    [Fact]
    public async Task MissingTransferIdThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """[{"transferDate":"2023-01-25"}]"""));

        await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferListAsync(new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken));
    }
}