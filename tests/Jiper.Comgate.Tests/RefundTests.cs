using System.Net;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class RefundTests
{
    private static RefundRequest MinimalRequest(decimal amount = 10m) => new()
    {
        TransId = CannedResponses.TransId,
        Amount = amount,
    };

    [Fact]
    public async Task SendsPostWithTransIdAmountRefIdAndTestMode()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.RefundAsync(
            new RefundRequest { TransId = CannedResponses.TransId, Amount = 10.50m, RefId = "refund-1" },
            TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/refund.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);

        using JsonDocument body = JsonDocument.Parse(request.Body!);
        JsonElement json = body.RootElement;
        Assert.Equal(CannedResponses.TransId, json.GetProperty("transId").GetString());
        Assert.Equal(1050, json.GetProperty("amount").GetInt32());
        Assert.Equal("refund-1", json.GetProperty("refId").GetString());
        Assert.True(json.GetProperty("test").GetBoolean());
    }

    [Fact]
    public async Task OmitsRefIdWhenNotSet()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.RefundAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        string[] sent = [.. body.RootElement.EnumerateObject().Select(static property => property.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(["amount", "test", "transId"], sent);
    }

    [Fact]
    public async Task SendsTestFalseWhenTestModeIsOff()
    {
        using ComgateTestHost host = new(CannedResponses.Ok, testMode: "false");

        await host.Client.RefundAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.False(body.RootElement.GetProperty("test").GetBoolean());
    }

    public static TheoryData<decimal, int> ValidAmounts => new()
    {
        { 10.50m, 1050 },
        { 0.01m, 1 },
        { 10.500m, 1050 },
        { 21474836.47m, int.MaxValue },
    };

    [Theory]
    [MemberData(nameof(ValidAmounts))]
    public async Task SendsAmountInMinorUnits(decimal amount, int expected)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.RefundAsync(MinimalRequest(amount), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(expected, body.RootElement.GetProperty("amount").GetInt32());
    }

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        10.555m,
        0.001m,
        21474836.48m,
        decimal.MaxValue,
    };

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task RejectsAmountThatCannotBeSentWithoutSendingAnything(decimal amount)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.RefundAsync(MinimalRequest(amount), TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingTransIdThrowsWithoutSending(string? transId)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.RefundAsync(MinimalRequest() with { TransId = transId! }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task NullRequestThrowsWithoutSending()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => host.Client.RefundAsync(null!, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Theory]
    [InlineData(1401, ComgateErrorCode.RefundedPaymentCancelled)]
    [InlineData(1402, ComgateErrorCode.RefundAmountTooHigh)]
    public async Task RejectedRefundThrowsWithCode(int code, ComgateErrorCode expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, $$"""{"code":{{code}},"message":"Rejected"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.RefundAsync(MinimalRequest(), TestContext.Current.CancellationToken));

        Assert.Equal(expected, exception.Code);
        Assert.Equal(code, exception.RawCode);
    }
}
