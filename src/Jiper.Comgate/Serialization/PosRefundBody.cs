using System.Globalization;
using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class PosRefundBody
{
    [JsonPropertyName("vs")] public required string VariableSymbol { get; init; }
    [JsonPropertyName("amount")] public int Amount { get; init; }
    [JsonPropertyName("date")] public required string Date { get; init; }

    public static PosRefundBody From(PosRefundRequest request, string paramName)
    {
        if (string.IsNullOrWhiteSpace(request.VariableSymbol))
        {
            throw new ArgumentException($"{nameof(PosRefundRequest.VariableSymbol)} is not set.", paramName);
        }

        return new PosRefundBody
        {
            VariableSymbol = request.VariableSymbol,
            Amount = WireFormat.ToMinorUnits(request.Amount, paramName),
            Date = request.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
    }
}
