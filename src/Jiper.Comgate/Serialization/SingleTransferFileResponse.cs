using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// The JSON variant of <c>csvSingleTransfer</c> and <c>aboSingleTransfer</c>: a file name and base64 content.
/// </summary>
internal sealed class SingleTransferFileResponse : ComgateResponse
{
    [JsonPropertyName("nazev")] public string? FileName { get; set; }
    [JsonPropertyName("csv")] public string? Csv { get; set; }
    [JsonPropertyName("abo")] public string? Abo { get; set; }
}