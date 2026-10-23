namespace Jiper.Comgate.Models;

/// <summary>
/// A Transfer made on a given day (GET <c>/v2.0/transferList/date/{date}.json</c>).
/// </summary>
/// <remarks>
/// Optional values ComGate sends empty are <see langword="null"/>.
/// </remarks>
public sealed record Transfer
{
    /// <summary>ComGate's identifier of the Transfer, used to get its detail (<c>transferId</c>).</summary>
    public required long TransferId { get; init; }

    /// <summary>The day of the Transfer in Europe/Prague time (<c>transferDate</c>).</summary>
    public required DateOnly TransferDate { get; init; }

    /// <summary>The counterparty's account number (<c>accountCounterparty</c>).</summary>
    public string? AccountCounterparty { get; init; }

    /// <summary>The outgoing account number (<c>accountOutgoing</c>).</summary>
    public string? AccountOutgoing { get; init; }

    /// <summary>The variable symbol of the Transfer (<c>variableSymbol</c>).</summary>
    public string? VariableSymbol { get; init; }
}