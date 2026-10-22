using System.Net;
using System.Text;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class ChargeRecurringTests
{
    private static ChargeRecurringRequest MinimalRequest(decimal amount = 10m) => new()
    {
        InitRecurringId = CannedResponses.TransId,
        Amount = amount,
        Currency = Currency.CZK,
        Label = "Subscription",
        RefId = "order445567",
    };

    [Fact]
    public async Task SendsPostWithBasicAuthTestModeAndWireValues()
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged);

        await host.Client.ChargeRecurringAsync(
            MinimalRequest(10.50m) with { Currency = Currency.EUR, Account = "acc-1", ProductName = "SKU-1" },
            TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/recurring.json"), request.Uri);
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ComgateTestHost.Merchant}:{ComgateTestHost.Secret}")),
            request.Authorization);

        using JsonDocument body = JsonDocument.Parse(request.Body!);
        JsonElement json = body.RootElement;
        Assert.True(json.GetProperty("test").GetBoolean());
        Assert.Equal(CannedResponses.TransId, json.GetProperty("initRecurringId").GetString());
        Assert.Equal(1050, json.GetProperty("price").GetInt32());
        Assert.Equal("EUR", json.GetProperty("curr").GetString());
        Assert.Equal("Subscription", json.GetProperty("label").GetString());
        Assert.Equal("order445567", json.GetProperty("refId").GetString());
        Assert.Equal("acc-1", json.GetProperty("account").GetString());
        Assert.Equal("SKU-1", json.GetProperty("name").GetString());
    }

    [Fact]
    public async Task OmitsOptionalFieldsThatAreNotSet()
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged);

        await host.Client.ChargeRecurringAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        string[] sent = [.. body.RootElement.EnumerateObject().Select(static property => property.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(["curr", "initRecurringId", "label", "price", "refId", "test"], sent);
    }

    [Fact]
    public async Task SendsTestFalseWhenTestModeIsOff()
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged, testMode: "false");

        await host.Client.ChargeRecurringAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.False(body.RootElement.GetProperty("test").GetBoolean());
    }

    [Fact]
    public async Task ReturnsNewTransId()
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged);

        ChargeRecurringResult result = await host.Client.ChargeRecurringAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        Assert.Equal(CannedResponses.RecurringTransId, result.TransId);
    }

    [Theory]
    [InlineData(10.5, 1050)]
    [InlineData(0.01, 1)]
    [InlineData(100, 10000)]
    public async Task SendsAmountInMinorUnits(decimal amount, int expectedPrice)
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged);

        await host.Client.ChargeRecurringAsync(MinimalRequest(amount), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(expectedPrice, body.RootElement.GetProperty("price").GetInt32());
    }

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        10.555m,
        21474836.48m,
        decimal.MaxValue,
    };

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task RejectsAmountThatCannotBeSentWithoutSendingAnything(decimal amount)
    {
        using ComgateTestHost host = new(CannedResponses.RecurringCharged);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.ChargeRecurringAsync(MinimalRequest(amount), TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Theory]
    [InlineData(1320, ComgateErrorCode.InvalidEmailForRecurring)]
    [InlineData(1318, ComgateErrorCode.InitialPaymentNotFound)]
    public async Task SurfacesRecurringErrorCodes(int code, ComgateErrorCode expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.Error(code, "Recurring payment failed"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.ChargeRecurringAsync(MinimalRequest(), TestContext.Current.CancellationToken));

        Assert.Equal(code, exception.RawCode);
        Assert.Equal(expected, exception.Code);
        Assert.Equal("Recurring payment failed", exception.ComgateMessage);
    }

    [Fact]
    public async Task ThrowsWhenSuccessfulResponseHasNoTransId()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":0,"message":"OK"}"""));

        await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.ChargeRecurringAsync(MinimalRequest(), TestContext.Current.CancellationToken));
    }
}