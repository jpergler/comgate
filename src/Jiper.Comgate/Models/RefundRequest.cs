namespace Jiper.Comgate.Models;

/// <summary>
/// A request to refund a paid Payment in full or in part (POST <c>/v2.0/refund.json</c>).
/// </summary>
/// <remarks>
/// Test mode comes from <see cref="ComgateOptions.TestMode"/>. A test Payment can only be refunded in Test mode.
/// </remarks>
public sealed record RefundRequest
{
    /// <summary>ComGate's identifier of the paid Payment, e.g. <c>AB12-CD34-EF56</c> (<c>transId</c>).</summary>
    public required string TransId { get; init; }

    /// <summary>
    /// The Amount to refund in major units, in the Payment's currency, e.g. <c>10.50m</c> (sent as <c>amount</c> in minor units).
    /// It can be the full Amount of the Payment or less.
    /// </summary>
    /// <remarks>
    /// An Amount with more than two decimal places, or one whose minor units don't fit an <see cref="int"/>,
    /// throws <see cref="ArgumentException"/> before any request is sent.
    /// </remarks>
    public required decimal Amount { get; init; }

    /// <summary>
    /// The merchant's reference of the Refund; need not be unique (<c>refId</c>).
    /// ComGate shows the Payment's <c>refId</c> when it isn't set.
    /// </summary>
    public string? RefId { get; init; }
}
