using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads a <c>yyyy-MM-dd</c> date that may be missing: <see langword="null"/> and an empty string read as
/// <see langword="null"/>.
/// </summary>
internal sealed class OptionalDateConverter : JsonConverter<DateOnly?>
{
    public override bool HandleNull => true;

    public override DateOnly? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                string value = reader.GetString()!;
                if (string.IsNullOrWhiteSpace(value))
                {
                    return null;
                }

                if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
                {
                    return date;
                }

                throw new JsonException($"'{value}' is not a yyyy-MM-dd date.");
            default:
                throw new JsonException($"Expected a yyyy-MM-dd date, got {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, DateOnly? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Optional dates are only read.");
    }
}
