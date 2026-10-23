using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// The body of PUT <c>/v2.0/preauth/transId/{transId}.json</c>. The YAML marks a nonexistent <c>empty</c>
/// property as required; it is ignored. Without an amount the body is <c>{}</c>.
/// </summary>
internal sealed class CapturePreauthorizationBody
{
    [JsonPropertyName("amount")] public int? Amount { get; init; }
}
