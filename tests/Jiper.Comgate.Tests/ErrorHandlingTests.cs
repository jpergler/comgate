using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class ErrorHandlingTests
{
    private static readonly CreatePaymentRequest Request = new()
    {
        Amount = 10m,
        Currency = Currency.CZK,
        Label = "Product 123",
        RefId = "order445566",
        Method = PaymentMethod.All,
        Email = "platce@email.com",
    };

    [Fact]
    public async Task NonZeroCodeThrowsWithCodeAndMessage()
    {
        using ComgateTestHost host = new(() => CannedResponses.Error(1309, "wrong amount"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(1309, exception.RawCode);
        Assert.Equal(ComgateErrorCode.WrongAmount, exception.Code);
        Assert.Equal("wrong amount", exception.ComgateMessage);
        Assert.Equal(HttpStatusCode.Created, exception.StatusCode);
        Assert.Contains("1309", exception.Message, StringComparison.Ordinal);
        Assert.Contains("wrong amount", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(ComgateTestHost.Secret, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UndocumentedCodeIsUnknownButKeepsRawCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Error(1999, "something new"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(1999, exception.RawCode);
        Assert.Equal(ComgateErrorCode.Unknown, exception.Code);
    }

    [Fact]
    public async Task ServerErrorThrowsWithHttpStatus()
    {
        using ComgateTestHost host = new(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
        Assert.Null(exception.RawCode);
        Assert.Null(exception.Code);
        Assert.Contains("500", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(ComgateTestHost.Secret, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ErrorStatusWithEnvelopeCarriesCodeAndStatus()
    {
        using ComgateTestHost host = new(
            () => CannedResponses.Json(HttpStatusCode.BadRequest, """{"code":1400,"message":"bad request"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("bad request", exception.ComgateMessage);
    }

    [Fact]
    public async Task SecretEchoedByComgateIsRedacted()
    {
        using ComgateTestHost host = new(() => CannedResponses.Error(1100, $"bad credentials {ComgateTestHost.Secret}"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.DoesNotContain(ComgateTestHost.Secret, exception.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(ComgateTestHost.Secret, exception.ComgateMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnreadableResponseThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, "<html>maintenance</html>"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.CreatePaymentAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
    }
}