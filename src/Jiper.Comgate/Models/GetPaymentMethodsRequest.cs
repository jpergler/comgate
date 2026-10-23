namespace Jiper.Comgate.Models;

/// <summary>
/// Filters for listing the Payment methods available to the e-shop (GET <c>/v2.0/method.json</c>).
/// Every filter is optional; an empty request lists all enabled methods with Czech descriptions.
/// </summary>
/// <remarks>
/// Business rules such as minimum Amounts are enforced by ComGate, not by this library.
/// </remarks>
public sealed record GetPaymentMethodsRequest
{
    /// <summary>Lists only methods that support this currency (<c>curr</c>).</summary>
    public Currency? Currency { get; init; }

    /// <summary>The language of the method names and descriptions; ComGate defaults to Czech (<c>lang</c>).</summary>
    public Language? Language { get; init; }

    /// <summary>Lists only methods offered in this country (<c>country</c>).</summary>
    public Country? Country { get; init; }

    /// <summary>
    /// The Amount in major units, e.g. <c>10.50m</c>, to list only methods that allow it (sent as <c>price</c> in minor units).
    /// </summary>
    /// <remarks>
    /// An Amount with more than two decimal places, or one whose minor units don't fit an <see cref="int"/>,
    /// throws <see cref="ArgumentException"/> before any request is sent.
    /// </remarks>
    public decimal? Amount { get; init; }

    /// <summary>Lists only methods that can initiate Recurring payments (<c>initRecurring</c>).</summary>
    public bool? InitRecurring { get; init; }

    /// <summary>Lists only methods that can make a verification Payment (<c>verification</c>).</summary>
    public bool? Verification { get; init; }

    /// <summary>Lists only methods that support a card Preauthorization (<c>preauth</c>).</summary>
    public bool? Preauthorization { get; init; }

    /// <summary>
    /// How long the Payment would stay payable, to list only methods that allow it (<c>expirationTime</c>).
    /// </summary>
    /// <remarks>
    /// The value must be a positive whole number of minutes; it is sent as days, hours or minutes
    /// (e.g. <c>7d</c>, <c>2h</c>, <c>90m</c>). Any other value throws <see cref="ArgumentException"/>.
    /// </remarks>
    public TimeSpan? Expiration { get; init; }

    /// <summary>Lists only methods that can be shown with the gateway in an iframe (<c>embedded</c>).</summary>
    public bool? Embedded { get; init; }

    /// <summary>The payer's browser user agent, to leave out methods the device can't use (<c>userAgent</c>).</summary>
    public string? UserAgent { get; init; }

    /// <summary>
    /// Whether fees for unregulated cards would be passed on to the payer (<c>chargeUnregulatedCardFees</c>).
    /// Requires activation by ComGate.
    /// </summary>
    public bool? ChargeUnregulatedCardFees { get; init; }

    /// <summary>Whether Apple Pay and Google Pay are listed (<c>enableApplePayGooglePay</c>).</summary>
    public bool? EnableApplePayGooglePay { get; init; }
}
