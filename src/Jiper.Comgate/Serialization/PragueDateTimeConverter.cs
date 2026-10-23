using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads a <c>yyyy-MM-dd HH:mm:ss</c> timestamp in Europe/Prague local time as a <see cref="DateTimeOffset"/>
/// with the offset in force at that moment (+01:00 in winter, +02:00 in summer).
/// An empty string reads as <see langword="null"/>.
/// </summary>
/// <remarks>
/// In the hour repeated when summer time ends, the timestamp is ambiguous; it reads as winter time.
/// </remarks>
internal sealed class PragueDateTimeConverter : JsonConverter<DateTimeOffset?>
{
    private const string Format = "yyyy-MM-dd HH:mm:ss";

    public static TimeZoneInfo Prague { get; } = FindPrague();

    public override bool HandleNull => true;

    public override DateTimeOffset? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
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

                if (DateTime.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime local))
                {
                    return new DateTimeOffset(local, Prague.GetUtcOffset(local));
                }

                throw new JsonException($"'{value}' is not a {Format} timestamp.");
            default:
                throw new JsonException($"Expected a {Format} timestamp, got {reader.TokenType}.");
        }
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset? value, JsonSerializerOptions options)
    {
        throw new NotSupportedException("Prague timestamps are only read.");
    }

    private static TimeZoneInfo FindPrague()
    {
        // Windows without ICU knows the zone only by its Windows ID.
        return TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Prague", out TimeZoneInfo? zone)
            ? zone
            : TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time");
    }
}