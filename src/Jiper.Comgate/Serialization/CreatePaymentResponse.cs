using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

internal sealed class CreatePaymentResponse : ComgateResponse
{
    [JsonPropertyName("transId")] public string? TransId { get; set; }
    [JsonPropertyName("redirect")] public string? Redirect { get; set; }
}