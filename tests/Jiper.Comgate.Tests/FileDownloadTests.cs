using System.Net;
using System.Text;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class FileDownloadTests
{
    private static readonly DateOnly Day = new(2026, 10, 21);

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public async Task SingleTransferCsvCallsJsonVariantWithTestMode(string testMode)
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("csv", "vypis.csv", "a;b"), testMode);

        await host.Client.GetSingleTransferCsvAsync(1234567, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(
            new Uri($"https://payments.comgate.cz/v2.0/csvSingleTransfer/transferId/1234567.json?test={testMode}"),
            request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task SingleTransferCsvDecodesBase64Content()
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("csv", "vypis-2026-10-21.csv", "Merchant;Částka\n123456;10,50"));

        ComgateFile? file = await host.Client.GetSingleTransferCsvAsync(1234567, TestContext.Current.CancellationToken);

        Assert.NotNull(file);
        Assert.Equal("vypis-2026-10-21.csv", file.FileName);
        Assert.Equal("Merchant;Částka\n123456;10,50", Encoding.UTF8.GetString(file.Content));
    }

    [Fact]
    public async Task SingleTransferAboOmitsTypeAndEncodingWhenUnset()
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("abo", "vypis.gpc", "074"));

        ComgateFile? file = await host.Client.GetSingleTransferAboAsync(
            1234567, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(
            new Uri("https://payments.comgate.cz/v2.0/aboSingleTransfer/transferId/1234567.json?test=true"),
            host.Handler.SingleRequest.Uri);
        Assert.NotNull(file);
        Assert.Equal("vypis.gpc", file.FileName);
        Assert.Equal("074", Encoding.UTF8.GetString(file.Content));
    }

    [Theory]
    [InlineData(AboVersion.V1, AboEncoding.Utf8, "type=v1&encoding=utf8&test=true")]
    [InlineData(AboVersion.V2, AboEncoding.Windows1250, "type=v2&encoding=win1250&test=true")]
    [InlineData(AboVersion.V2, null, "type=v2&test=true")]
    [InlineData(null, AboEncoding.Windows1250, "encoding=win1250&test=true")]
    public async Task SingleTransferAboSendsVersionAndEncoding(AboVersion? version, AboEncoding? encoding, string query)
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("abo", "vypis.gpc", "074"));

        await host.Client.GetSingleTransferAboAsync(1234567, version, encoding, TestContext.Current.CancellationToken);

        Assert.Equal("?" + query, host.Handler.SingleRequest.Uri!.Query);
    }

    [Fact]
    public async Task UndefinedAboVersionThrowsWithoutSending()
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("abo", "vypis.gpc", "074"));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => host.Client.GetSingleTransferAboAsync(1234567, (AboVersion)99, null, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task SingleTransferFileNameLosesDirectoryParts()
    {
        using ComgateTestHost host = new(() => CannedResponses.SingleTransferFile("csv", "..\\\\..\\/etc\\/vypis.csv", "a"));

        ComgateFile? file = await host.Client.GetSingleTransferCsvAsync(1, TestContext.Current.CancellationToken);

        Assert.Equal("vypis.csv", file?.FileName);
    }

    [Theory]
    [InlineData("""{"code":0,"message":"OK","csv":"YQ=="}""")]
    [InlineData("""{"code":0,"message":"OK","nazev":"vypis.csv"}""")]
    [InlineData("""{"code":0,"message":"OK","nazev":"vypis.csv","abo":"YQ=="}""")]
    [InlineData("""{"code":0,"message":"OK","nazev":"vypis.csv","csv":"not base64!"}""")]
    public async Task UnreadableSingleTransferFileThrows(string json)
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, json));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetSingleTransferCsvAsync(1, TestContext.Current.CancellationToken));

        Assert.Equal(0, exception.RawCode);
    }

    [Fact]
    public async Task SingleTransferErrorThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"Transfer not found"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetSingleTransferAboAsync(1, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Transfer not found", exception.ComgateMessage);
    }

    [Fact]
    public async Task SingleTransferNoContentReturnsNull()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.NoContent));

        Assert.Null(await host.Client.GetSingleTransferCsvAsync(1, TestContext.Current.CancellationToken));
        Assert.Null(await host.Client.GetSingleTransferAboAsync(1, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public async Task DailyCsvCallsDatePathWithoutJsonSuffix(string testMode)
    {
        using ComgateTestHost host = new(() => CannedResponses.Zip(), testMode);

        await host.Client.DownloadDailyCsvAsync(Day, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri($"https://payments.comgate.cz/v2.0/csvDownload/date/2026-10-21?test={testMode}"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task DailyCsvReturnsZipAsIsWithFallbackName()
    {
        using ComgateTestHost host = new(() => CannedResponses.Zip());

        ComgateFile? file = await host.Client.DownloadDailyCsvAsync(Day, TestContext.Current.CancellationToken);

        Assert.NotNull(file);
        Assert.Equal("csv-2026-10-21.zip", file.FileName);
        Assert.Equal(CannedResponses.ZipBytes, file.Content);
    }

    [Fact]
    public async Task DailyAboTakesNameFromContentDisposition()
    {
        using ComgateTestHost host = new(() => CannedResponses.Zip("\"abo_2026-10-21.zip\""));

        ComgateFile? file = await host.Client.DownloadDailyAboAsync(Day, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(file);
        Assert.Equal("abo_2026-10-21.zip", file.FileName);
        Assert.Equal(CannedResponses.ZipBytes, file.Content);
        Assert.Equal(
            new Uri("https://payments.comgate.cz/v2.0/aboDownload/date/2026-10-21?test=true"),
            host.Handler.SingleRequest.Uri);
    }

    [Fact]
    public async Task DailyAboWithoutContentDispositionHasFallbackName()
    {
        using ComgateTestHost host = new(() => CannedResponses.Zip());

        ComgateFile? file = await host.Client.DownloadDailyAboAsync(Day, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("abo-2026-10-21.zip", file?.FileName);
    }

    [Theory]
    [InlineData(AboVersion.V1, AboEncoding.Utf8, "type=v1&encoding=utf8&test=true")]
    [InlineData(AboVersion.V2, AboEncoding.Windows1250, "type=v2&encoding=win1250&test=true")]
    [InlineData(null, null, "test=true")]
    public async Task DailyAboSendsVersionAndEncoding(AboVersion? version, AboEncoding? encoding, string query)
    {
        using ComgateTestHost host = new(() => CannedResponses.Zip());

        await host.Client.DownloadDailyAboAsync(Day, version, encoding, TestContext.Current.CancellationToken);

        Assert.Equal("/v2.0/aboDownload/date/2026-10-21", host.Handler.SingleRequest.Uri!.AbsolutePath);
        Assert.Equal("?" + query, host.Handler.SingleRequest.Uri!.Query);
    }

    [Fact]
    public async Task DailyNoContentReturnsNull()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.NoContent));

        Assert.Null(await host.Client.DownloadDailyCsvAsync(Day, TestContext.Current.CancellationToken));
        Assert.Null(await host.Client.DownloadDailyAboAsync(Day, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("text/html")]
    public async Task DailyJsonErrorThrowsWithCode(string mediaType)
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"code":1400,"message":"Invalid date"}""", Encoding.UTF8, mediaType),
        });

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.DownloadDailyCsvAsync(Day, TestContext.Current.CancellationToken));

        Assert.Equal(1400, exception.RawCode);
        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Invalid date", exception.ComgateMessage);
        Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
    }

    [Fact]
    public async Task DailyJsonWithZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":0,"message":"OK"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.DownloadDailyCsvAsync(Day, TestContext.Current.CancellationToken));

        Assert.Equal(0, exception.RawCode);
    }

    [Fact]
    public async Task DailyHttpErrorThrowsWithStatusAndCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.BadRequest, $$"""{"code":1400,"message":"bad secret {{ComgateTestHost.Secret}}"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.DownloadDailyAboAsync(Day, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Equal(1400, exception.RawCode);
        Assert.DoesNotContain(ComgateTestHost.Secret, exception.ToString(), StringComparison.Ordinal);
    }
}