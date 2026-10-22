using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads a boolean sent as a JSON boolean or as the string <c>true</c> or <c>false</c>.
/// </summary>
internal sealed class WireBooleanConverter : JsonConverter<bool?>
{
    public override bool HandleNull => true;

    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.String => reader.GetString()! switch
            {
                "true" => true,
                "false" => false,
                "" => null,
                string value => throw new JsonException($"'{value}' is not a boolean."),
            },
            _ => throw new JsonException($"Expected a boolean, got {reader.TokenType}."),
        };
    }

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("String booleans are only read.");
    }
}
