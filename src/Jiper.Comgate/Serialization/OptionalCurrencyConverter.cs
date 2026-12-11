using System.Text.Json;
using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads a currency that may be missing: <see langword="null"/> and an empty string read as <see langword="null"/>.
/// </summary>
internal sealed class OptionalCurrencyConverter : JsonConverter<Currency?>
{
    public override bool HandleNull => true;

    public override Currency? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                string value = reader.GetString()!;
                return string.IsNullOrWhiteSpace(value) ? null : ComgateEnumConverter<Currency>.FromWireValue(value.Trim());
            default:
                throw new JsonException($"Expected a string for {nameof(Currency)}, got {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, Currency? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Optional currencies are only read.");
    }
}
