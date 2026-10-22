using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

internal sealed class PaymentMethodsResponseItem
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("group")] public string? Group { get; set; }
    [JsonPropertyName("groupLabel")] public string? GroupLabel { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("name_short")] public string? ShortName { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("logo")] public string? Logo { get; set; }
    [JsonPropertyName("logo_120c")] public string? Logo120Centered { get; set; }
    [JsonPropertyName("logo_240")] public string? Logo240 { get; set; }
    [JsonPropertyName("logo_240c")] public string? Logo240Centered { get; set; }
    [JsonPropertyName("logo_150s")] public string? Logo150Square { get; set; }
    [JsonPropertyName("logo_100s")] public string? Logo100Square { get; set; }
}
