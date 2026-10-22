using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

internal sealed class ChargeRecurringResponse : ComgateResponse
{
    [JsonPropertyName("transId")] public string? TransId { get; set; }
}