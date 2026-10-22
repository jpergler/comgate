using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class ApplePayDomainAssociationTests
{
    [Fact]
    public async Task SendsGetWithCurrencyParameter()
    {
        using ComgateTestHost host = new(CannedResponses.ApplePayDomainAssociation);

        await host.Client.GetApplePayDomainAssociationAsync(Currency.EUR, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/appleDomainAssociation.json?currency=EUR"), request.Uri);
        Assert.NotNull(request.Authorization);
        Assert.Equal("application/json", request.Accept);
    }

    [Fact]
    public async Task SendsNoQueryWithoutCurrency()
    {
        using ComgateTestHost host = new(CannedResponses.ApplePayDomainAssociation);

        await host.Client.GetApplePayDomainAssociationAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/appleDomainAssociation.json"), host.Handler.SingleRequest.Uri);
    }

    [Fact]
    public async Task ReturnsFileContentWithoutRequiringCodeEnvelope()
    {
        using ComgateTestHost host = new(CannedResponses.ApplePayDomainAssociation);

        string content = await host.Client.GetApplePayDomainAssociationAsync(Currency.CZK, TestContext.Current.CancellationToken);

        Assert.Equal(CannedResponses.AppleDomainAssociation, content);
    }

    [Fact]
    public async Task NonZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"no card method"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetApplePayDomainAssociationAsync(Currency.CZK, TestContext.Current.CancellationToken));

        Assert.Equal(1400, exception.RawCode);
    }

    [Fact]
    public async Task MissingFileContentThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, "{}"));

        await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetApplePayDomainAssociationAsync(Currency.CZK, TestContext.Current.CancellationToken));
    }
}
