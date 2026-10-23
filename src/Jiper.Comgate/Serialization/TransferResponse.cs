using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// An item of the bare array GET <c>/v2.0/transferList/date/{date}.json</c> returns.
/// </summary>
internal sealed class TransferResponse
{
    [JsonPropertyName("transferId"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public long? TransferId { get; set; }
    [JsonPropertyName("transferDate")] public DateOnly? TransferDate { get; set; }
    [JsonPropertyName("accountCounterparty")] public string? AccountCounterparty { get; set; }
    [JsonPropertyName("accountOutgoing")] public string? AccountOutgoing { get; set; }
    [JsonPropertyName("variableSymbol")] public string? VariableSymbol { get; set; }

    /// <summary>
    /// Maps the item to a Transfer, or returns <see langword="null"/> when a required field is missing.
    /// </summary>
    public Transfer? ToTransfer()
    {
        if (TransferId is not { } transferId || TransferDate is not { } transferDate)
        {
            return null;
        }

        return new Transfer
        {
            TransferId = transferId,
            TransferDate = transferDate,
            AccountCounterparty = WireFormat.NullIfEmpty(AccountCounterparty),
            AccountOutgoing = WireFormat.NullIfEmpty(AccountOutgoing),
            VariableSymbol = WireFormat.NullIfEmpty(VariableSymbol),
        };
    }
}