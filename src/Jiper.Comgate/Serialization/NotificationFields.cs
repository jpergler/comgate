using System.Globalization;
using System.Text.Json;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Reads the string fields of a Notification body and converts them to a <see cref="ComgateNotification"/>.
/// </summary>
/// <remarks>
/// The body contains the merchant's secret, so no exception thrown here carries a field value other than the
/// <c>transId</c>, or an inner exception whose message could quote the body.
/// </remarks>
internal static class NotificationFields
{
    public static Dictionary<string, string> FromJson(string body)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new FormatException("The Notification body is not valid JSON.");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("The Notification body is not a JSON object.");
            }

            Dictionary<string, string> fields = new(StringComparer.Ordinal);
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                // ComGate sends strings; numbers and booleans are accepted in case that ever changes.
                string? value = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null,
                };
                if (value is not null)
                {
                    fields.TryAdd(property.Name, value);
                }
            }

            return fields;
        }
    }

    public static Dictionary<string, string> FromForm(string body)
    {
        Dictionary<string, string> fields = new(StringComparer.Ordinal);
        foreach (string pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = pair.IndexOf('=', StringComparison.Ordinal);
            string name = separator < 0 ? pair : pair[..separator];
            string value = separator < 0 ? "" : pair[(separator + 1)..];
            fields.TryAdd(Decode(name), Decode(value));
        }

        return fields;
    }

    public static ComgateNotification ToNotification(Dictionary<string, string> fields)
    {
        try
        {
            return Map(fields);
        }
        catch (FormatException exception) when (Optional(fields, "transId") is { } transId && IsTransId(transId))
        {
            throw new FormatException($"{exception.Message} (transId {transId})");
        }
    }

    private static ComgateNotification Map(Dictionary<string, string> fields)
    {
        string rawStatus = Required(fields, "status");
        string? errorReason = Optional(fields, "paymentErrorReason");
        return new ComgateNotification
        {
            TransId = Required(fields, "transId"),
            Merchant = Required(fields, "merchant"),
            Status = ComgateEnumConverter<PaymentStatus>.TryFromWireValue(rawStatus, out PaymentStatus status) ? status : null,
            RawStatus = rawStatus,
            IsTest = Required(fields, "test") switch
            {
                "true" => true,
                "false" => false,
                _ => throw Invalid("test", "a boolean"),
            },
            Amount = long.TryParse(Required(fields, "price"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long price)
                ? price / 100m
                : throw Invalid("price", "an amount in minor units"),
            Currency = ComgateEnumConverter<Currency>.TryFromWireValue(Required(fields, "curr"), out Currency currency)
                ? currency
                : throw Invalid("curr", "a known Currency"),
            Label = Required(fields, "label"),
            RefId = Required(fields, "refId"),
            Method = Optional(fields, "method") is { } method ? new PaymentMethod(method) : null,
            PayerId = Optional(fields, "payerId"),
            Email = Optional(fields, "email"),
            Phone = Optional(fields, "phone"),
            PayerFullName = Optional(fields, "full_name"),
            ProductName = Optional(fields, "name"),
            Account = Optional(fields, "account"),
            VariableSymbol = Optional(fields, "vs"),
            ErrorReason = errorReason is null ? null : ComgateEnumConverter<PaymentErrorReason>.FromWireValue(errorReason),
            RawErrorReason = errorReason,
            Secret = Optional(fields, "secret"),
        };
    }

    /// <summary>
    /// Whether a value looks like ComGate's identifier (<c>AB12-CD34-EF56</c>). The sender isn't verified yet, so
    /// anything else, such as a line break or a long text, stays out of the message and the logs.
    /// </summary>
    private static bool IsTransId(string value)
    {
        return value.Length <= 50 && value.All(static c => char.IsAsciiLetterOrDigit(c) || c == '-');
    }

    private static string Decode(string value)
    {
        return Uri.UnescapeDataString(value.Replace('+', ' '));
    }

    private static string Required(Dictionary<string, string> fields, string name)
    {
        return Optional(fields, name) ?? throw new FormatException($"The Notification has no '{name}'.");
    }

    private static string? Optional(Dictionary<string, string> fields, string name)
    {
        return fields.TryGetValue(name, out string? value) ? WireFormat.NullIfEmpty(value) : null;
    }

    private static FormatException Invalid(string name, string expected)
    {
        return new FormatException($"The Notification's '{name}' is not {expected}.");
    }
}
