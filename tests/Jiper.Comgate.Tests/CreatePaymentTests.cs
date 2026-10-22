using System.Text;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class CreatePaymentTests
{
    private static CreatePaymentRequest MinimalRequest(decimal amount = 10m, Currency currency = Currency.CZK) => new()
    {
        Amount = amount,
        Currency = currency,
        Label = "Product 123",
        RefId = "order445566",
        Method = PaymentMethod.All,
        Email = "platce@email.com",
    };

    [Fact]
    public async Task SendsPostWithBasicAuthTestModeAndWireValues()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await host.Client.CreatePaymentAsync(
            new CreatePaymentRequest
            {
                Amount = 10.50m,
                Currency = Currency.EUR,
                Label = "Product 123",
                RefId = "order445566",
                Method = new PaymentMethod("ALL-BANK_CZ_CS_P"),
                Email = "platce@email.com",
                Phone = "+420777112233",
                FullName = "Jan Novák",
                Country = Country.SK,
                Language = Language.Slovak,
                Account = "acc-1",
                ProductName = "SKU-1",
                BillingAddress = new PayerAddress { City = "Hradec Králové", Street = "Jiráskova 115", PostalCode = "50304", Country = "CZ" },
                DeliveryMethod = DeliveryMethod.HomeDelivery,
                HomeDeliveryAddress = new PayerAddress { City = "Brno", Street = "Štefanikova 421", PostalCode = "60200", Country = "CZ" },
                BasketCategory = BasketCategory.PhysicalGoodsOnly,
                Preauthorization = true,
                InitRecurring = true,
                Verification = false,
                Expiration = TimeSpan.FromHours(2),
                DynamicExpiration = true,
                PaidUrl = new Uri("https://www.example.com/result.php?id=${id}&refId=${refId}"),
                CancelledUrl = new Uri("https://www.example.com/cancelled"),
                PendingUrl = new Uri("https://www.example.com/pending"),
                ChargeUnregulatedCardFees = false,
                EnableApplePayGooglePay = true,
            },
            TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/payment.json"), request.Uri);
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ComgateTestHost.Merchant}:{ComgateTestHost.Secret}")),
            request.Authorization);

        using JsonDocument body = JsonDocument.Parse(request.Body!);
        JsonElement json = body.RootElement;
        Assert.True(json.GetProperty("test").GetBoolean());
        Assert.Equal(1050, json.GetProperty("price").GetInt32());
        Assert.Equal("EUR", json.GetProperty("curr").GetString());
        Assert.Equal("Product 123", json.GetProperty("label").GetString());
        Assert.Equal("order445566", json.GetProperty("refId").GetString());
        Assert.Equal("ALL-BANK_CZ_CS_P", json.GetProperty("method").GetString());
        Assert.Equal("platce@email.com", json.GetProperty("email").GetString());
        Assert.Equal("+420777112233", json.GetProperty("phone").GetString());
        Assert.Equal("Jan Novák", json.GetProperty("fullName").GetString());
        Assert.Equal("SK", json.GetProperty("country").GetString());
        Assert.Equal("sk", json.GetProperty("lang").GetString());
        Assert.Equal("acc-1", json.GetProperty("account").GetString());
        Assert.Equal("SKU-1", json.GetProperty("name").GetString());
        Assert.Equal("Hradec Králové", json.GetProperty("billingAddrCity").GetString());
        Assert.Equal("Jiráskova 115", json.GetProperty("billingAddrStreet").GetString());
        Assert.Equal("50304", json.GetProperty("billingAddrPostalCode").GetString());
        Assert.Equal("CZ", json.GetProperty("billingAddrCountry").GetString());
        Assert.Equal("HOME_DELIVERY", json.GetProperty("delivery").GetString());
        Assert.Equal("Brno", json.GetProperty("homeDeliveryCity").GetString());
        Assert.Equal("Štefanikova 421", json.GetProperty("homeDeliveryStreet").GetString());
        Assert.Equal("60200", json.GetProperty("homeDeliveryPostalCode").GetString());
        Assert.Equal("CZ", json.GetProperty("homeDeliveryCountry").GetString());
        Assert.Equal("PHYSICAL_GOODS_ONLY", json.GetProperty("category").GetString());
        Assert.True(json.GetProperty("preauth").GetBoolean());
        Assert.True(json.GetProperty("initRecurring").GetBoolean());
        Assert.False(json.GetProperty("verification").GetBoolean());
        Assert.Equal("2h", json.GetProperty("expirationTime").GetString());
        Assert.True(json.GetProperty("dynamicExpiration").GetBoolean());
        Assert.Equal("https://www.example.com/result.php?id=${id}&refId=${refId}", json.GetProperty("url_paid").GetString());
        Assert.Equal("https://www.example.com/cancelled", json.GetProperty("url_cancelled").GetString());
        Assert.Equal("https://www.example.com/pending", json.GetProperty("url_pending").GetString());
        Assert.False(json.GetProperty("chargeUnregulatedCardFees").GetBoolean());
        Assert.True(json.GetProperty("enableApplePayGooglePay").GetBoolean());
    }

    [Fact]
    public async Task OmitsOptionalFieldsThatAreNotSet()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await host.Client.CreatePaymentAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        string[] sent = [.. body.RootElement.EnumerateObject().Select(static property => property.Name).Order(StringComparer.Ordinal)];
        Assert.Equal(["curr", "email", "label", "method", "price", "refId", "test"], sent);
    }

    [Fact]
    public async Task SendsTestFalseWhenTestModeIsOff()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated, testMode: "false");

        await host.Client.CreatePaymentAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.False(body.RootElement.GetProperty("test").GetBoolean());
    }

    [Fact]
    public async Task ReturnsTransIdAndRedirectUri()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        CreatePaymentResult result = await host.Client.CreatePaymentAsync(MinimalRequest(), TestContext.Current.CancellationToken);

        Assert.Equal(CannedResponses.TransId, result.TransId);
        Assert.Equal(new Uri(CannedResponses.Redirect), result.Redirect);
    }

    public static TheoryData<decimal, Currency, int> ValidAmounts => new()
    {
        { 10.50m, Currency.CZK, 1050 },
        { 10.5m, Currency.CZK, 1050 },
        { 0.01m, Currency.EUR, 1 },
        { 10.500m, Currency.CZK, 1050 },
        { 21474836.47m, Currency.CZK, int.MaxValue },
        { 100m, Currency.HUF, 10000 },
        { 150.50m, Currency.HUF, 15050 },
    };

    [Theory]
    [MemberData(nameof(ValidAmounts))]
    public async Task SendsAmountInMinorUnits(decimal amount, Currency currency, int expectedPrice)
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await host.Client.CreatePaymentAsync(MinimalRequest(amount, currency), TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(expectedPrice, body.RootElement.GetProperty("price").GetInt32());
    }

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        10.555m,
        0.001m,
        21474836.48m,
        -21474836.49m,
        decimal.MaxValue,
    };

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task RejectsAmountThatCannotBeSentWithoutSendingAnything(decimal amount)
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.CreatePaymentAsync(MinimalRequest(amount), TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    public static TheoryData<TimeSpan, string> ValidExpirations => new()
    {
        { TimeSpan.FromMinutes(30), "30m" },
        { TimeSpan.FromHours(2), "2h" },
        { TimeSpan.FromDays(7), "7d" },
        { TimeSpan.FromMinutes(90), "90m" },
        { TimeSpan.FromHours(36), "36h" },
    };

    [Theory]
    [MemberData(nameof(ValidExpirations))]
    public async Task SendsExpirationInComgateFormat(TimeSpan expiration, string expected)
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await host.Client.CreatePaymentAsync(
            MinimalRequest() with { Expiration = expiration }, TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(expected, body.RootElement.GetProperty("expirationTime").GetString());
    }

    public static TheoryData<TimeSpan> InvalidExpirations => new()
    {
        TimeSpan.FromSeconds(90),
        TimeSpan.FromMinutes(30).Add(TimeSpan.FromMilliseconds(1)),
        TimeSpan.Zero,
        TimeSpan.FromMinutes(-30),
    };

    [Theory]
    [MemberData(nameof(InvalidExpirations))]
    public async Task RejectsExpirationThatCannotBeExpressedWithoutSendingAnything(TimeSpan expiration)
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.CreatePaymentAsync(
                MinimalRequest() with { Expiration = expiration }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task RejectsUninitializedPaymentMethodWithoutSendingAnything()
    {
        using ComgateTestHost host = new(CannedResponses.CreatePaymentCreated);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.CreatePaymentAsync(
                MinimalRequest() with { Method = default }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }
}