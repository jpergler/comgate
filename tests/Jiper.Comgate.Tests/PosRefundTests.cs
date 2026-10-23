using System.Net;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class PosRefundTests
{
    private static PosRefundRequest MinimalRequest(decimal amount = 10m) => new()
    {
        VariableSymbol = "7654321",
        Amount = amount,
        Date = new DateOnly(2000, 2, 22),
    };

    [Fact]
    public async Task SendsPostWithVariableSymbolAmountAndDate()
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await host.Client.RefundPosAsync(
            new PosRefundRequest { VariableSymbol = "7654321", Amount = 100.50m, Date = new DateOnly(2026, 1, 5) },
            TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/refundPos.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);

        using JsonDocument body = JsonDocument.Parse(request.Body!);
        JsonElement json = body.RootElement;
        string[] sent = [.. json.EnumerateObject().Select(static property => property.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(["amount", "date", "vs"], sent);
        Assert.Equal("7654321", json.GetProperty("vs").GetString());
        Assert.Equal(10050, json.GetProperty("amount").GetInt32());
        Assert.Equal("2026-01-05", json.GetProperty("date").GetString());
    }

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        10.555m,
        0.001m,
        21474836.48m,
    };

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task RejectsAmountThatCannotBeSentWithoutSendingAnything(decimal amount)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.RefundPosAsync(MinimalRequest(amount), TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingVariableSymbolThrowsWithoutSending(string? variableSymbol)
    {
        using ComgateTestHost host = new(CannedResponses.Ok);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.RefundPosAsync(
                MinimalRequest() with { VariableSymbol = variableSymbol! }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task RejectedRefundThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1402,"message":"Too much"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.RefundPosAsync(MinimalRequest(), TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.RefundAmountTooHigh, exception.Code);
    }
}
