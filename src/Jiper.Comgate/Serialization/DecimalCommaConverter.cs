using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads an Amount in major units sent as a string with a decimal comma, such as <c>"10,00"</c> or <c>"-0,15"</c>.
/// A decimal point and a JSON number are read as well. An empty string reads as <see langword="null"/>.
/// </summary>
internal sealed class DecimalCommaConverter : JsonConverter<decimal?>
{
    public override bool HandleNull => true;

    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                return reader.GetDecimal();
            case JsonTokenType.String:
                string value = reader.GetString()!;
                if (string.IsNullOrWhiteSpace(value))
                {
                    return null;
                }

                if (decimal.TryParse(
                        value.Replace(',', '.'),
                        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint
                            | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                        CultureInfo.InvariantCulture,
                        out decimal parsed))
                {
                    return parsed;
                }

                throw new JsonException($"'{value}' is not an amount with a decimal comma.");
            default:
                throw new JsonException($"Expected an amount with a decimal comma, got {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Amounts with a decimal comma are only read.");
    }
}