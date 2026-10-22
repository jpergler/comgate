using System.Net;
using System.Text;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class UpdateConfigurationTests
{
    private static GatewayConfiguration FullConfiguration() => new()
    {
        Logo = new GatewayImage("image/png", new byte[] { 1, 2, 3 }),
        Background = new GatewayImage("image/jpeg", new byte[] { 4, 5, 6 }),
        PageColor = "#C2E7FF",
        HeaderColor = "#f2c7af",
        Signature = "Example s.r.o.",
        PaidUrl = new Uri("https://www.example.com/paid?id=${id}"),
        CancelledUrl = new Uri("https://www.example.com/cancelled"),
        PendingUrl = new Uri("https://www.example.com/pending"),
        NotificationUrl = new Uri("https://www.example.com/comgate/notification"),
        AllowedIpAddresses = ["1.1.1.1/32", "2.2.2.0/24"],
        IsActive = true,
    };

    [Fact]
    public async Task SendsPostWithBasicAuthAndWireValues()
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        await host.Client.UpdateConfigurationAsync(FullConfiguration(), TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/config.json"), request.Uri);
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ComgateTestHost.Merchant}:{ComgateTestHost.Secret}")),
            request.Authorization);

        using JsonDocument body = JsonDocument.Parse(request.Body!);
        JsonElement json = body.RootElement;
        Assert.Equal("data:image/png;base64,AQID", json.GetProperty("gateway_logo").GetString());
        Assert.Equal("data:image/jpeg;base64,BAUG", json.GetProperty("gateway_background").GetString());
        Assert.Equal("#C2E7FF", json.GetProperty("gateway_color_page").GetString());
        Assert.Equal("#f2c7af", json.GetProperty("gateway_color_header").GetString());
        Assert.Equal("Example s.r.o.", json.GetProperty("gateway_signature").GetString());
        Assert.Equal("https://www.example.com/paid?id=${id}", json.GetProperty("url_paid").GetString());
        Assert.Equal("https://www.example.com/cancelled", json.GetProperty("url_cancelled").GetString());
        Assert.Equal("https://www.example.com/pending", json.GetProperty("url_pending").GetString());
        Assert.Equal("https://www.example.com/comgate/notification", json.GetProperty("url_push").GetString());
        Assert.Equal("{1.1.1.1/32,2.2.2.0/24}", json.GetProperty("ip_addresses").GetString());
        Assert.True(json.GetProperty("active").GetBoolean());
        Assert.Equal(11, json.EnumerateObject().Count());
    }

    [Fact]
    public async Task SendsOnlyTheValuesThatAreSet()
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration { NotificationUrl = new Uri("https://www.example.com/hook"), IsActive = false },
            TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(
            ["url_push", "active"],
            body.RootElement.EnumerateObject().Select(property => property.Name));
        Assert.False(body.RootElement.GetProperty("active").GetBoolean());
    }

    [Theory]
    [InlineData(new string[0], "{}")]
    [InlineData(new[] { "10.0.0.1/32" }, "{10.0.0.1/32}")]
    [InlineData(new[] { "1.1.1.1/32", "2001:db8::/32" }, "{1.1.1.1/32,2001:db8::/32}")]
    public async Task SendsAllowedIpAddressesInBraces(string[] addresses, string expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration { AllowedIpAddresses = addresses },
            TestContext.Current.CancellationToken);

        using JsonDocument body = JsonDocument.Parse(host.Handler.SingleRequest.Body!);
        Assert.Equal(expected, body.RootElement.GetProperty("ip_addresses").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1.1.1.1/32,2.2.2.0/24")]
    [InlineData("{1.1.1.1/32}")]
    public async Task InvalidAllowedIpAddressThrowsWithoutSending(string address)
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        await Assert.ThrowsAsync<ArgumentException>(
            () => host.Client.UpdateConfigurationAsync(
                new GatewayConfiguration { AllowedIpAddresses = [address] },
                TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task NullConfigurationThrowsWithoutSending()
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => host.Client.UpdateConfigurationAsync(null!, TestContext.Current.CancellationToken));

        Assert.Empty(host.Handler.Requests);
    }

    [Fact]
    public async Task MapsEveryField()
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration());

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.Equal("123123", result.Merchant);
        Assert.Equal("secret", result.Secret);
        Assert.Equal(FullConfiguration(), result.Configuration);
    }

    [Theory]
    [InlineData("123123")]
    [InlineData("\"123123\"")]
    public async Task ReadsMerchantAsNumberOrString(string merchant)
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration(merchant: merchant));

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.Equal("123123", result.Merchant);
    }

    [Theory]
    [InlineData("null", null)]
    [InlineData("\"\"", null)]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("\"true\"", true)]
    [InlineData("\"false\"", false)]
    public async Task ReadsActive(string active, bool? expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration(active: active));

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.Equal(expected, result.Configuration.IsActive);
    }

    [Fact]
    public async Task MapsEmptyValuesAsNull()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            """
            {"code":0,"message":"OK","merchant":123123,"secret":"secret","gateway_logo":"","gateway_background":null,
             "gateway_color_page":"","gateway_color_header":"","gateway_signature":"","url_paid":"","url_cancelled":"",
             "url_pending":"","url_push":"","ip_addresses":"","active":""}
            """));

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.Equal(new GatewayConfiguration(), result.Configuration);
    }

    [Fact]
    public async Task ReadsEmptyIpAddressListAsEmpty()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK, """{"code":0,"message":"OK","merchant":"123123","ip_addresses":"{}"}"""));

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.NotNull(result.Configuration.AllowedIpAddresses);
        Assert.Empty(result.Configuration.AllowedIpAddresses);
    }

    [Fact]
    public async Task ImageThatIsNotADataUriThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK, """{"code":0,"message":"OK","gateway_logo":"https://www.example.com/logo.png"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.UpdateConfigurationAsync(new GatewayConfiguration(), TestContext.Current.CancellationToken));

        Assert.Equal(0, exception.RawCode);
    }

    [Fact]
    public async Task ToStringDoesNotExposeTheSecret()
    {
        using ComgateTestHost host = new(() => CannedResponses.Configuration(secret: $"\"{ComgateTestHost.Secret}\""));

        GatewayConfigurationResult result = await host.Client.UpdateConfigurationAsync(
            new GatewayConfiguration(), TestContext.Current.CancellationToken);

        Assert.Equal(ComgateTestHost.Secret, result.Secret);
        string text = result.ToString();
        Assert.DoesNotContain(ComgateTestHost.Secret, text, StringComparison.Ordinal);
        Assert.Contains("Merchant = 123123", text, StringComparison.Ordinal);
        Assert.Contains("Secret = ***", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NonZeroCodeThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Error(1400, "Invalid query"));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.UpdateConfigurationAsync(FullConfiguration(), TestContext.Current.CancellationToken));

        Assert.Equal(1400, exception.RawCode);
        Assert.Equal("Invalid query", exception.ComgateMessage);
    }

    [Fact]
    public void ImageRoundTripsThroughDataUri()
    {
        GatewayImage image = GatewayImage.FromDataUri("data:image/svg+xml;base64,PHN2Zy8+");

        Assert.Equal("image/svg+xml", image.MediaType);
        Assert.Equal("<svg/>"u8.ToArray(), image.Content.ToArray());
        Assert.Equal("data:image/svg+xml;base64,PHN2Zy8+", image.ToDataUri());
        Assert.Equal(new GatewayImage("image/svg+xml", "<svg/>"u8.ToArray()), image);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://www.example.com/logo.png")]
    [InlineData("data:;base64,AQID")]
    [InlineData("data:image/png,AQID")]
    [InlineData("data:image/png;base64,not base64!")]
    public void InvalidDataUriThrows(string dataUri)
    {
        Assert.Throws<FormatException>(() => GatewayImage.FromDataUri(dataUri));
    }
}
