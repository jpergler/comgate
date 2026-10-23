using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// The response of GET <c>/v2.0/method.json</c>. It has no <c>code</c> / <c>message</c> envelope unless ComGate reports an error.
/// </summary>
internal sealed class PaymentMethodsResponse : ComgateResponse
{
    [JsonPropertyName("methods")] public List<PaymentMethodsResponseItem>? Methods { get; set; }
}
