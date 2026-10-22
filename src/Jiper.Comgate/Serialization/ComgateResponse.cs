using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// The <c>code</c> / <c>message</c> envelope every ComGate JSON response carries.
/// </summary>
internal class ComgateResponse
{
    [JsonPropertyName("code")]
    public int? Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
}