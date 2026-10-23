using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class RefundBody
{
    [JsonPropertyName("transId")] public required string TransId { get; init; }
    [JsonPropertyName("amount")] public int Amount { get; init; }
    [JsonPropertyName("test")] public bool Test { get; init; }
    [JsonPropertyName("refId")] public string? RefId { get; init; }

    public static RefundBody From(RefundRequest request, bool test, string paramName)
    {
        if (string.IsNullOrWhiteSpace(request.TransId))
        {
            throw new ArgumentException($"{nameof(RefundRequest.TransId)} is not set.", paramName);
        }

        return new RefundBody
        {
            TransId = request.TransId,
            Amount = WireFormat.ToMinorUnits(request.Amount, paramName),
            Test = test,
            RefId = request.RefId,
        };
    }
}
