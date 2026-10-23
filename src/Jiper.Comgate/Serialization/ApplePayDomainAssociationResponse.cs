using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// The response of GET <c>/v2.0/appleDomainAssociation.json</c>. It has no <c>code</c> / <c>message</c> envelope unless ComGate reports an error.
/// </summary>
internal sealed class ApplePayDomainAssociationResponse : ComgateResponse
{
    [JsonPropertyName("fileContent")] public string? FileContent { get; set; }
}
