using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class GatewayConfigurationBody
{
    [JsonPropertyName("gateway_logo")] public string? GatewayLogo { get; init; }
    [JsonPropertyName("gateway_background")] public string? GatewayBackground { get; init; }
    [JsonPropertyName("gateway_color_page")] public string? GatewayColorPage { get; init; }
    [JsonPropertyName("gateway_color_header")] public string? GatewayColorHeader { get; init; }
    [JsonPropertyName("gateway_signature")] public string? GatewaySignature { get; init; }
    [JsonPropertyName("url_paid")] public string? UrlPaid { get; init; }
    [JsonPropertyName("url_cancelled")] public string? UrlCancelled { get; init; }
    [JsonPropertyName("url_pending")] public string? UrlPending { get; init; }
    [JsonPropertyName("url_push")] public string? UrlPush { get; init; }
    [JsonPropertyName("ip_addresses")] public string? IpAddresses { get; init; }
    [JsonPropertyName("active")] public bool? Active { get; init; }

    public static GatewayConfigurationBody From(GatewayConfiguration configuration, string paramName)
    {
        return new GatewayConfigurationBody
        {
            GatewayLogo = configuration.Logo?.ToDataUri(),
            GatewayBackground = configuration.Background?.ToDataUri(),
            GatewayColorPage = configuration.PageColor,
            GatewayColorHeader = configuration.HeaderColor,
            GatewaySignature = configuration.Signature,
            UrlPaid = configuration.PaidUrl?.OriginalString,
            UrlCancelled = configuration.CancelledUrl?.OriginalString,
            UrlPending = configuration.PendingUrl?.OriginalString,
            UrlPush = configuration.NotificationUrl?.OriginalString,
            IpAddresses = configuration.AllowedIpAddresses is { } addresses
                ? WireFormat.ToIpAddressList(addresses, paramName)
                : null,
            Active = configuration.IsActive,
        };
    }
}
