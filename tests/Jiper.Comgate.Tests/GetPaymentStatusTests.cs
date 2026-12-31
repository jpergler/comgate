using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class GetPaymentStatusTests
{
    [Fact]
    public async Task SendsGetToTransIdPath()
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus());

        await host.Client.GetPaymentStatusAsync(CannedResponses.TransId, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/payment/transId/AB12-CD34-EF56.json"), request.Uri);
        Assert.StartsWith("Basic ", request.Authorization, StringComparison.Ordinal);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task EscapesTransIdInPath()
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus());

        await host.Client.GetPaymentStatusAsync("AB/12?x", TestContext.Current.CancellationToken);

        Assert.Equal("/v2.0/payment/transId/AB%2F12%3Fx.json", host.Handler.SingleRequest.Uri!.AbsolutePath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingTransIdThrowsWithoutSending(string? transId)
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus());

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => host.Client.GetPaymentStatusAsync(transId!, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task MapsEveryField()
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus());

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Equal(
            new PaymentStatusResult
            {
                TransId = CannedResponses.TransId,
                Status = PaymentStatus.Paid,
                RawStatus = "PAID",
                IsTest = false,
                Amount = 100.50m,
                Currency = Currency.CZK,
                Label = "Beatles - Help",
                RefId = "2010102600",
                PayerId = "payer-7",
                Method = new PaymentMethod("CARD_CZ_CSOB_2"),
                Account = "acc-1",
                Email = "platce@email.com",
                Phone = "+420777112233",
                ProductName = "SKU-1",
                PayerName = "Jan Novák",
                PayerAccount = "123456789/0800",
                Fee = 2.50m,
                VariableSymbol = "2010102600",
                CardExpiration = "12/2030",
                CardNumber = "516844******1234",
                AppliedFee = 1.20m,
                AppliedFeeType = AppliedFeeType.NonEuConsumer,
                RawAppliedFeeType = "NON_EU_CONSUMER",
                ErrorReason = PaymentErrorReason.ThreeDSecureAuthenticationFailed,
                RawErrorReason = "3DS_AUTH_FAIL",
            },
            result);
    }

    [Fact]
    public async Task MapsMinimalResponseWithOptionalFieldsAsNull()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            """
            {"code":0,"message":"OK","test":"true","price":"10000","curr":"EUR","label":"L","refId":"R",
             "email":"","method":"","transId":"AB12-CD34-EF56","status":"PENDING","fee":"unknown","paymentErrorReason":""}
            """));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.True(result.IsTest);
        Assert.Equal(100m, result.Amount);
        Assert.Equal(Currency.EUR, result.Currency);
        Assert.Equal(PaymentStatus.Pending, result.Status);
        Assert.Null(result.Fee);
        Assert.Null(result.Email);
        Assert.Null(result.Method);
        Assert.Null(result.AppliedFee);
        Assert.Null(result.AppliedFeeType);
        Assert.Null(result.RawAppliedFeeType);
        Assert.Null(result.ErrorReason);
        Assert.Null(result.RawErrorReason);
    }

    [Theory]
    [InlineData("\"unknown\"", null)]
    [InlineData("\"0\"", 0.0)]
    [InlineData("\"1999\"", 19.99)]
    [InlineData("1999", 19.99)]
    public async Task MapsFee(string fee, double? expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(fee: fee));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Equal(expected is { } value ? (decimal)value : null, result.Fee);
    }

    [Theory]
    [InlineData("PENDING", PaymentStatus.Pending)]
    [InlineData("PAID", PaymentStatus.Paid)]
    [InlineData("CANCELLED", PaymentStatus.Cancelled)]
    [InlineData("AUTHORIZED", PaymentStatus.Authorized)]
    public async Task MapsEveryStatus(string wire, PaymentStatus expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(status: wire));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Status);
        Assert.Equal(wire, result.RawStatus);
    }

    [Fact]
    public async Task UnknownStatusKeepsRawValue()
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(status: "REFUNDED"));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Null(result.Status);
        Assert.Equal("REFUNDED", result.RawStatus);
    }

    [Fact]
    public async Task MissingStatusThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(status: ""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentStatusAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.Contains("status", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CUSTOMER_CLICK", PaymentErrorReason.CustomerClick)]
    [InlineData("FRAUD_SUSPECTED", PaymentErrorReason.FraudSuspected)]
    [InlineData("ESHOP_CANCELLED", PaymentErrorReason.EshopCancelled)]
    [InlineData("PROVIDER_REPORT", PaymentErrorReason.ProviderReport)]
    [InlineData("PROVIDER_TIMEOUT", PaymentErrorReason.ProviderTimeout)]
    [InlineData("CUSTOMER_TIMEOUT", PaymentErrorReason.CustomerTimeout)]
    [InlineData("ACS_TIMEOUT", PaymentErrorReason.AcsTimeout)]
    [InlineData("INVALID_CARDNO_EXPIRY", PaymentErrorReason.InvalidCardNumberOrExpiry)]
    [InlineData("INVALID_CVC", PaymentErrorReason.InvalidCvc)]
    [InlineData("LIMIT_EXCEEDED", PaymentErrorReason.LimitExceeded)]
    [InlineData("NO_FUNDS", PaymentErrorReason.NoFunds)]
    [InlineData("REJECTED_BY_BANK", PaymentErrorReason.RejectedByBank)]
    [InlineData("3DS_AUTH_FAIL", PaymentErrorReason.ThreeDSecureAuthenticationFailed)]
    [InlineData("BANK_TIMEOUT", PaymentErrorReason.BankTimeout)]
    [InlineData("BANK_FORBIDDEN", PaymentErrorReason.BankForbidden)]
    [InlineData("TRANSACTION_CANCELLED", PaymentErrorReason.TransactionCancelled)]
    [InlineData("3RDPART_APP_LIMIT_EXCEEDED", PaymentErrorReason.ThirdPartyAppLimitExceeded)]
    [InlineData("UNAVAILABLE", PaymentErrorReason.Unavailable)]
    [InlineData("BAD_ACCOUNT_TYPE", PaymentErrorReason.BadAccountType)]
    [InlineData("NOT_SPECIFIED", PaymentErrorReason.NotSpecified)]
    [InlineData("EXPIRED", PaymentErrorReason.Unknown)]
    public async Task MapsErrorReasonAndKeepsRawValue(string wire, PaymentErrorReason expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(status: "CANCELLED", errorReason: wire));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.ErrorReason);
        Assert.Equal(wire, result.RawErrorReason);
    }

    [Theory]
    [InlineData("EU_CONSUMER", AppliedFeeType.EuConsumer)]
    [InlineData("EU_UNREGULATED", AppliedFeeType.EuUnregulated)]
    [InlineData("NON_EU_BUSINESS", AppliedFeeType.NonEuBusiness)]
    [InlineData("NON_EU_CONSUMER", AppliedFeeType.NonEuConsumer)]
    [InlineData("NON_EU_PREMIUM", AppliedFeeType.Unknown)]
    public async Task MapsAppliedFeeTypeAndKeepsRawValue(string wire, AppliedFeeType expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.PaymentStatus(appliedFeeType: wire));

        PaymentStatusResult result = await host.Client.GetPaymentStatusAsync(
            CannedResponses.TransId, TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.AppliedFeeType);
        Assert.Equal(wire, result.RawAppliedFeeType);
    }

    [Fact]
    public async Task UnknownPaymentThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"Payment not found"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentStatusAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Payment not found", exception.ComgateMessage);
    }

    [Fact]
    public async Task MissingRequiredFieldThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            """{"code":0,"message":"OK","test":"false","curr":"CZK","label":"L","refId":"R","transId":"AB12-CD34-EF56","status":"PAID"}"""));

        await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentStatusAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("\"yes\"")]
    [InlineData("1")]
    public async Task UnreadableTestFlagThrows(string test)
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            $$"""{"code":0,"message":"OK","test":{{test}},"price":"100","curr":"CZK","label":"L","refId":"R","transId":"AB12-CD34-EF56","status":"PAID"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetPaymentStatusAsync(CannedResponses.TransId, TestContext.Current.CancellationToken));

        Assert.NotNull(exception.InnerException);
    }
}
