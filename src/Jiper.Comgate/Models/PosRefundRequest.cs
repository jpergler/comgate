namespace Jiper.Comgate.Models;

/// <summary>
/// A request to refund a paid terminal (POS) Payment in full or in part (POST <c>/v2.0/refundPos.json</c>).
/// </summary>
/// <remarks>
/// ComGate only accepts it from IP addresses allowed for the terminal in the Client Portal.
/// </remarks>
public sealed record PosRefundRequest
{
    /// <summary>The variable symbol of the terminal Payment (<c>vs</c>).</summary>
    public required string VariableSymbol { get; init; }

    /// <summary>
    /// The Amount to refund in major units, e.g. <c>10.50m</c> (sent as <c>amount</c> in minor units).
    /// It can be the full Amount of the Payment or less.
    /// </summary>
    /// <remarks>
    /// An Amount with more than two decimal places, or one whose minor units don't fit an <see cref="int"/>,
    /// throws <see cref="ArgumentException"/> before any request is sent.
    /// </remarks>
    public required decimal Amount { get; init; }

    /// <summary>The date the terminal Payment was made (sent as <c>date</c> in <c>yyyy-MM-dd</c>).</summary>
    public required DateOnly Date { get; init; }
}
