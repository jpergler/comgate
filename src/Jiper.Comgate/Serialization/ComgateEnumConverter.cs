using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Maps enum members to the wire values declared with <see cref="ComgateValueAttribute"/>.
/// A received value with no matching member becomes the member named <c>Unknown</c> if the enum has one.
/// </summary>
internal sealed class ComgateEnumConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] TEnum>
    : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> ToWire = [];
    private static readonly Dictionary<string, TEnum> FromWire = new(StringComparer.Ordinal);
    private static readonly TEnum? UnknownMember;

#pragma warning disable CA1810 // The maps are built from reflection, which a field initializer can't express clearly.
    static ComgateEnumConverter()
#pragma warning restore CA1810
    {
        foreach (FieldInfo field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            TEnum member = (TEnum)field.GetValue(null)!;
            if (field.GetCustomAttribute<ComgateValueAttribute>() is { } attribute)
            {
                ToWire[member] = attribute.Value;
                FromWire[attribute.Value] = member;
            }
            else if (field.Name == "Unknown")
            {
                UnknownMember = member;
            }
        }
    }

    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a string for {typeof(TEnum).Name}, got {reader.TokenType}.");
        }

        return FromWireValue(reader.GetString()!);
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(ToWireValue(value));
    }

    /// <summary>
    /// Returns the member for a wire value, or the <c>Unknown</c> member for a value with no matching member.
    /// </summary>
    /// <exception cref="JsonException">The value has no matching member and the enum has no <c>Unknown</c> member.</exception>
    public static TEnum FromWireValue(string value)
    {
        if (FromWire.TryGetValue(value, out TEnum member))
        {
            return member;
        }

        return UnknownMember ?? throw new JsonException($"'{value}' is not a known {typeof(TEnum).Name} value.");
    }

    /// <summary>
    /// Returns the member for a wire value, without falling back to the <c>Unknown</c> member.
    /// </summary>
    public static bool TryFromWireValue(string value, out TEnum member)
    {
        return FromWire.TryGetValue(value, out member);
    }

    public static string ToWireValue(TEnum value)
    {
        return ToWire.TryGetValue(value, out string? wire)
            ? wire
            : throw new ArgumentOutOfRangeException(nameof(value), value, $"{typeof(TEnum).Name} has no ComGate value for '{value}'.");
    }
}