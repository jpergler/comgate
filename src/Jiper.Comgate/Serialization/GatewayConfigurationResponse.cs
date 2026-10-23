using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class GatewayConfigurationResponse : ComgateResponse
{
    [JsonPropertyName("merchant"), JsonConverter(typeof(WireStringConverter))] public string? Merchant { get; set; }
    [JsonPropertyName("secret")] public string? Secret { get; set; }
    [JsonPropertyName("gateway_logo")] public string? GatewayLogo { get; set; }
    [JsonPropertyName("gateway_background")] public string? GatewayBackground { get; set; }
    [JsonPropertyName("gateway_color_page")] public string? GatewayColorPage { get; set; }
    [JsonPropertyName("gateway_color_header")] public string? GatewayColorHeader { get; set; }
    [JsonPropertyName("gateway_signature")] public string? GatewaySignature { get; set; }
    [JsonPropertyName("url_paid")] public string? UrlPaid { get; set; }
    [JsonPropertyName("url_cancelled")] public string? UrlCancelled { get; set; }
    [JsonPropertyName("url_pending")] public string? UrlPending { get; set; }
    [JsonPropertyName("url_push")] public string? UrlPush { get; set; }
    [JsonPropertyName("ip_addresses")] public string? IpAddresses { get; set; }
    [JsonPropertyName("active"), JsonConverter(typeof(WireBooleanConverter))] public bool? Active { get; set; }

    /// <summary>
    /// Maps the response to a result, or returns <see langword="null"/> when an image isn't a base64 data URI.
    /// </summary>
    public GatewayConfigurationResult? ToResult()
    {
        if (!TryReadImage(GatewayLogo, out GatewayImage? logo) || !TryReadImage(GatewayBackground, out GatewayImage? background))
        {
            return null;
        }

        return new GatewayConfigurationResult
        {
            Merchant = WireFormat.NullIfEmpty(Merchant),
            Secret = WireFormat.NullIfEmpty(Secret),
            Configuration = new GatewayConfiguration
            {
                Logo = logo,
                Background = background,
                PageColor = WireFormat.NullIfEmpty(GatewayColorPage),
                HeaderColor = WireFormat.NullIfEmpty(GatewayColorHeader),
                Signature = WireFormat.NullIfEmpty(GatewaySignature),
                PaidUrl = WireFormat.ToUri(UrlPaid),
                CancelledUrl = WireFormat.ToUri(UrlCancelled),
                PendingUrl = WireFormat.ToUri(UrlPending),
                NotificationUrl = WireFormat.ToUri(UrlPush),
                AllowedIpAddresses = WireFormat.FromIpAddressList(IpAddresses),
                IsActive = Active,
            },
        };
    }

    private static bool TryReadImage(string? value, out GatewayImage? image)
    {
        image = null;
        return WireFormat.NullIfEmpty(value) is not { } dataUri || GatewayImage.TryFromDataUri(dataUri, out image);
    }
}
