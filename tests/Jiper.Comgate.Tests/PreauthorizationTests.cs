using System.Net;

namespace Jiper.Comgate.Tests;

public sealed class PreauthorizationTests
{
    [Fact]
    public async Task CaptureSendsPutToTransIdPathWithoutAmount()
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());

        await host.Client.CapturePreauthorizationAsync(CannedResponses.TransId, cancellationToken: TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/preauth/transId/AB12-CD34-EF56.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Equal("{}", request.Body);
    }

    [Theory]
    [InlineData(100.50, """{"amount":10050}""")]
    [InlineData(0.01, """{"amount":1}""")]
    [InlineData(99, """{"amount":9900}""")]
    public async Task CaptureSendsAmountInMinorUnits(double amount, string expectedBody)
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());

        await host.Client.CapturePreauthorizationAsync(
            CannedResponses.TransId, (decimal)amount, TestContext.Current.CancellationToken);

        Assert.Equal(expectedBody, host.Handler.SingleRequest.Body);
    }

    [Theory]
    [InlineData("10.505")]
    [InlineData("100000000")]
    public async Task CaptureWithUnsendableAmountThrowsWithoutSending(string amount)
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.CapturePreauthorizationAsync(
                CannedResponses.TransId, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), TestContext.Current.CancellationToken));

        Assert.Equal("amount", exception.ParamName);
        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task ReleaseSendsDeleteToTransIdPath()
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());

        await host.Client.ReleasePreauthorizationAsync(CannedResponses.TransId, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/preauth/transId/AB12-CD34-EF56.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task EscapesTransIdInPath()
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await host.Client.CapturePreauthorizationAsync("AB/12?x", cancellationToken: cancellationToken);
        await host.Client.ReleasePreauthorizationAsync("AB/12?x", cancellationToken);

        Assert.All(
            host.Handler.Requests,
            request => Assert.Equal("/v2.0/preauth/transId/AB%2F12%3Fx.json", request.Uri!.AbsolutePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingTransIdThrowsWithoutSending(string? transId)
    {
        using ComgateTestHost host = new(() => CannedResponses.Ok());
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => host.Client.CapturePreauthorizationAsync(transId!, cancellationToken: cancellationToken));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => host.Client.ReleasePreauthorizationAsync(transId!, cancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task NoContentIsSuccess()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.NoContent));
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await host.Client.CapturePreauthorizationAsync(CannedResponses.TransId, 10m, cancellationToken);
        await host.Client.ReleasePreauthorizationAsync(CannedResponses.TransId, cancellationToken);

        Assert.Equal(2, host.Handler.Requests.Count);
    }

    [Fact]
    public async Task CaptureNonZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1104,"message":"unable to load payment"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CapturePreauthorizationAsync(CannedResponses.TransId, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(1104, exception.RawCode);
        Assert.Equal("unable to load payment", exception.ComgateMessage);
    }

    [Fact]
    public async Task ReleaseNonZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"wrong query"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.ReleasePreauthorizationAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("wrong query", exception.ComgateMessage);
    }

    [Fact]
    public async Task ErrorStatusThrows()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.MethodNotAllowed));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.ReleasePreauthorizationAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, exception.StatusCode);
    }
}
