namespace Jiper.Comgate.Models;

/// <summary>
/// The e-shop's gateway configuration (POST <c>/v2.0/config.json</c>): branding, return URLs, the Notification URL,
/// allowed IP addresses and whether the e-shop connection is active.
/// </summary>
/// <remarks>
/// When updating, only the values that are set are sent; ComGate keeps the others. Formats such as colours,
/// URLs and IP ranges are checked by ComGate, not by this library. Two configurations are equal when all
/// their values are equal, comparing <see cref="AllowedIpAddresses"/> item by item.
/// </remarks>
public sealed record GatewayConfiguration
{
    /// <summary>The logo in the gateway header (<c>gateway_logo</c>, sent as a base64 data URI).</summary>
    public GatewayImage? Logo { get; init; }

    /// <summary>The gateway's background image (<c>gateway_background</c>, sent as a base64 data URI).</summary>
    public GatewayImage? Background { get; init; }

    /// <summary>The background colour of the gateway page as a hex code, e.g. <c>#C2E7FF</c> (<c>gateway_color_page</c>).</summary>
    public string? PageColor { get; init; }

    /// <summary>The colour of the gateway header as a hex code, e.g. <c>#F2C7AF</c> (<c>gateway_color_header</c>).</summary>
    public string? HeaderColor { get; init; }

    /// <summary>The text in the gateway footer (<c>gateway_signature</c>).</summary>
    public string? Signature { get; init; }

    /// <summary>
    /// Where the payer returns after paying (<c>url_paid</c>). It may contain <c>${id}</c> and <c>${refId}</c> placeholders.
    /// </summary>
    public Uri? PaidUrl { get; init; }

    /// <summary>Where the payer returns after cancelling (<c>url_cancelled</c>).</summary>
    public Uri? CancelledUrl { get; init; }

    /// <summary>Where the payer returns when the outcome is not known yet (<c>url_pending</c>).</summary>
    public Uri? PendingUrl { get; init; }

    /// <summary>The Webhook that receives Notifications about Payment status changes (<c>url_push</c>).</summary>
    public Uri? NotificationUrl { get; init; }

    /// <summary>
    /// The IP addresses allowed to call the API, as CIDR ranges, e.g. <c>1.1.1.1/32</c> (<c>ip_addresses</c>,
    /// sent as <c>{1.1.1.1/32,2.2.2.0/24}</c>).
    /// </summary>
    /// <remarks>
    /// A range that is null, empty or contains <c>,</c>, <c>{</c> or <c>}</c> throws <see cref="ArgumentException"/>
    /// before any request is sent.
    /// </remarks>
    public IReadOnlyList<string>? AllowedIpAddresses { get; init; }

    /// <summary>Whether the e-shop connection is active; <see langword="false"/> deactivates it (<c>active</c>).</summary>
    public bool? IsActive { get; init; }

    /// <inheritdoc/>
    public bool Equals(GatewayConfiguration? other)
    {
        return other is not null
            && Equals(Logo, other.Logo)
            && Equals(Background, other.Background)
            && PageColor == other.PageColor
            && HeaderColor == other.HeaderColor
            && Signature == other.Signature
            && PaidUrl == other.PaidUrl
            && CancelledUrl == other.CancelledUrl
            && PendingUrl == other.PendingUrl
            && NotificationUrl == other.NotificationUrl
            && (AllowedIpAddresses is null
                ? other.AllowedIpAddresses is null
                : other.AllowedIpAddresses is not null && AllowedIpAddresses.SequenceEqual(other.AllowedIpAddresses))
            && IsActive == other.IsActive;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = new();
        hash.Add(Logo);
        hash.Add(Background);
        hash.Add(PageColor);
        hash.Add(HeaderColor);
        hash.Add(Signature);
        hash.Add(PaidUrl);
        hash.Add(CancelledUrl);
        hash.Add(PendingUrl);
        hash.Add(NotificationUrl);
        foreach (string address in AllowedIpAddresses ?? [])
        {
            hash.Add(address);
        }

        hash.Add(IsActive);
        return hash.ToHashCode();
    }
}
