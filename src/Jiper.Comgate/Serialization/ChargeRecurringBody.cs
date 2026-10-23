using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class ChargeRecurringBody
{
    [JsonPropertyName("test")] public bool Test { get; init; }
    [JsonPropertyName("initRecurringId")] public required string InitRecurringId { get; init; }
    [JsonPropertyName("price")] public int Price { get; init; }
    [JsonPropertyName("curr")] public Currency Currency { get; init; }
    [JsonPropertyName("label")] public required string Label { get; init; }
    [JsonPropertyName("refId")] public required string RefId { get; init; }
    [JsonPropertyName("account")] public string? Account { get; init; }
    [JsonPropertyName("name")] public string? Name { get; init; }

    public static ChargeRecurringBody From(ChargeRecurringRequest request, bool test, string paramName)
    {
        return new ChargeRecurringBody
        {
            Test = test,
            InitRecurringId = request.InitRecurringId,
            Price = WireFormat.ToMinorUnits(request.Amount, paramName),
            Currency = request.Currency,
            Label = request.Label,
            RefId = request.RefId,
            Account = request.Account,
            Name = request.ProductName,
        };
    }
}