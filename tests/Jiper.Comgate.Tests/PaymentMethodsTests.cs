using System.Net;
using System.Text;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class PaymentMethodsTests
{
    [Fact]
    public async Task SendsGetWithEveryFilterAsQueryParameters()
    {
        using ComgateTestHost host = new(CannedResponses.PaymentMethods);

        await host.Client.GetPaymentMethodsAsync(
            new GetPaymentMethodsRequest
            {
                Currency = Currency.EUR,
                Language = Language.Slovak,
                Country = Country.SK,
                Amount = 10.50m,
                InitRecurring = true,
                Verification = false,
                Preauthorization = true,
                Expiration = TimeSpan.FromHours(2),
                Embedded = true,
                UserAgent = "Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X)",
                ChargeUnregulatedCardFees = false,
                EnableApplePayGooglePay = true,
            },
            TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://payments.comgate.cz/v2.0/method.json", request.Uri!.GetLeftPart(UriPartial.Path));
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ComgateTestHost.Merchant}:{ComgateTestHost.Secret}")),
            request.Authorization);
        Assert.Equal("application/json", request.Accept);
        Assert.Null(request.Body);
        Assert.Equal(
            [
                "lang=sk",
                "curr=EUR",
                "country=SK",
                "price=1050",
                "initRecurring=true",
                "verification=false",
                "preauth=true",
                "expirationTime=2h",
                "embedded=true",
                "userAgent=Mozilla%2F5.0%20%28iPhone%3B%20CPU%20iPhone%20OS%2017_0%20like%20Mac%20OS%20X%29",
                "chargeUnregulatedCardFees=false",
                "enableApplePayGooglePay=true",
            ],
            request.Uri.Query.TrimStart('?').Split('&'));
    }

    [Fact]
    public async Task SendsNoQueryWhenNoFilterIsSet()
    {
        using ComgateTestHost host = new(CannedResponses.PaymentMethods);

        await host.Client.GetPaymentMethodsAsync(new GetPaymentMethodsRequest(), TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/method.json"), request.Uri);
        Assert.Equal("application/json", request.Accept);
    }

    [Fact]
    public async Task ReturnsMethodsWithoutRequiringCodeEnvelope()
    {
        using ComgateTestHost host = new(CannedResponses.PaymentMethods);

        IReadOnlyList<PaymentMethodDetails> methods = await host.Client.GetPaymentMethodsAsync(
            new GetPaymentMethodsRequest(), TestContext.Current.CancellationToken);

        Assert.Equal(2, methods.Count);
        PaymentMethodDetails bank = methods[0];
        Assert.Equal(new PaymentMethod("BANK_CZ_CS_P"), bank.Id);
        Assert.Equal("BANK", bank.Group);
        Assert.Equal("Bankovní převod", bank.GroupLabel);
        Assert.Equal("Česká spořitelna", bank.Name);
        Assert.Equal("ČS", bank.ShortName);
        Assert.Equal("On-line platba přes Českou spořitelnu", bank.Description);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/BANK_CZ_CS_P.png"), bank.Logo);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/120c/BANK_CZ_CS_P.png"), bank.Logo120Centered);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/240/BANK_CZ_CS_P.png"), bank.Logo240);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/240c/BANK_CZ_CS_P.png"), bank.Logo240Centered);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/150s/BANK_CZ_CS_P.png"), bank.Logo150Square);
        Assert.Equal(new Uri("https://payments.comgate.cz/assets/images/logos/100s/BANK_CZ_CS_P.png"), bank.Logo100Square);

        PaymentMethodDetails card = methods[1];
        Assert.Equal(new PaymentMethod("CARD_CZ_COMGATE"), card.Id);
        Assert.Null(card.GroupLabel);
        Assert.Null(card.Logo);
        Assert.Null(card.Logo100Square);
    }

    [Fact]
    public async Task NonZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"wrong query"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentMethodsAsync(new GetPaymentMethodsRequest(), TestContext.Current.CancellationToken));

        Assert.Equal(1400, exception.RawCode);
        Assert.Equal("wrong query", exception.ComgateMessage);
    }

    [Fact]
    public async Task MissingMethodListThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, "{}"));

        await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentMethodsAsync(new GetPaymentMethodsRequest(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RejectsAmountThatCannotBeSentWithoutSendingAnything()
    {
        using ComgateTestHost host = new(CannedResponses.PaymentMethods);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.GetPaymentMethodsAsync(
                new GetPaymentMethodsRequest { Amount = 10.555m }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task RejectsExpirationThatCannotBeExpressedWithoutSendingAnything()
    {
        using ComgateTestHost host = new(CannedResponses.PaymentMethods);

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.GetPaymentMethodsAsync(
                new GetPaymentMethodsRequest { Expiration = TimeSpan.FromSeconds(90) }, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }
}
