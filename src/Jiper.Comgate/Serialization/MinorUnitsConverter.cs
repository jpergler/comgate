using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads an amount in minor units, sent as a string or a number, as an Amount in major units.
/// An empty string or <c>unknown</c> (which ComGate sends for an unknown fee) reads as <see langword="null"/>.
/// </summary>
internal sealed class MinorUnitsConverter : JsonConverter<decimal?>
{
    public override bool HandleNull => true;

    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number when reader.TryGetInt64(out long number):
                return number / 100m;
            case JsonTokenType.String:
                string value = reader.GetString()!;
                if (value.Length == 0 || value == "unknown")
                {
                    return null;
                }

                if (long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long parsed))
                {
                    return parsed / 100m;
                }

                throw new JsonException($"'{value}' is not an amount in minor units.");
            default:
                throw new JsonException($"Expected an amount in minor units, got {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Amounts in minor units are only read.");
    }
}
