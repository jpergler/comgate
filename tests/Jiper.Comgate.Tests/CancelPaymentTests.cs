using System.Net;

namespace Jiper.Comgate.Tests;

public sealed class CancelPaymentTests
{
    [Fact]
    public async Task SendsDeleteToTransIdPath()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.CancelPaymentAsync(CannedResponses.TransId, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/payment/transId/AB12-CD34-EF56.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task EscapesTransIdInPath()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.CancelPaymentAsync("AB/12?x", TestContext.Current.CancellationToken);

        Assert.Equal("/v2.0/payment/transId/AB%2F12%3Fx.json", host.Handler.SingleRequest.Uri!.AbsolutePath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingTransIdThrowsWithoutSending(string? transId)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => host.Client.CancelPaymentAsync(transId!, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task PaymentThatIsNotPendingThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK, """{"code":1400,"message":"Payment is not in PENDING state"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CancelPaymentAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Payment is not in PENDING state", exception.ComgateMessage);
    }
}
