using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads a <c>yyyy-MM-dd HH:mm:ss</c> timestamp in Europe/Prague local time as a <see cref="DateTimeOffset"/>
/// with the offset in force at that moment (+01:00 in winter, +02:00 in summer).
/// The hour may also come without a leading zero (<c>yyyy-MM-dd H:mm:ss</c>, e.g. <c>2018-12-03 0:11:00</c>).
/// An empty string reads as <see langword="null"/>.
/// </summary>
/// <remarks>
/// In the hour repeated when summer time ends, the timestamp is ambiguous; it reads as winter time.
/// </remarks>
internal sealed class PragueDateTimeConverter : JsonConverter<DateTimeOffset?>
{
    private const string ExpectedFormatDescription = "yyyy-MM-dd H(H):mm:ss";

    private static readonly string[] Formats = ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd H:mm:ss"];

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

                if (DateTime.TryParseExact(value, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime local))
                {
                    return new DateTimeOffset(local, Prague.GetUtcOffset(local));
                }

                throw new JsonException($"'{value}' is not a {ExpectedFormatDescription} timestamp.");
            default:
                throw new JsonException($"Expected a {ExpectedFormatDescription} timestamp, got {reader.TokenType}.");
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