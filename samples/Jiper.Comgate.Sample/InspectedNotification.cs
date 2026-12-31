using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Sample;

/// <summary>
/// What a Notification's body contains, without the secret and personal data.
/// </summary>
/// <param name="Format"><c>JSON</c>, <c>form</c>, or <see langword="null"/> when the body is neither.</param>
/// <param name="ContentType">The request's <c>Content-Type</c>.</param>
/// <param name="Fields">The fields in the order ComGate sent them.</param>
/// <param name="ParseError">Why the library can't read the body, or <see langword="null"/>.</param>
/// <param name="AnonymizedBody">The body with the same fields and formats but made-up values, safe for a test fixture.</param>
public sealed record InspectedNotification(
    string? Format,
    string? ContentType,
    IReadOnlyList<NotificationField> Fields,
    string? ParseError,
    string? AnonymizedBody)
{
    // Values that are neither secret nor about the payer. Every other field, an unknown one too, is masked.
    private static readonly HashSet<string> ShownFields = new(StringComparer.Ordinal)
    {
        "transId", "merchant", "test", "price", "curr", "label", "refId", "method", "status", "fee",
        "paymentErrorReason", "appliedFee", "appliedFeeType", "delivery", "category", "threeDSPreference", "threeDSApplied",
    };

    // ComGate's own sample values, for the fields that identify the merchant.
    private static readonly Dictionary<string, string> SampleValues = new(StringComparer.Ordinal)
    {
        ["transId"] = "AB12-CD34-EF56",
        ["merchant"] = "123456",
        ["secret"] = "gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y",
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Reads a raw body.</summary>
    public static InspectedNotification Read(string body, string? contentType)
    {
        ComgateNotification? parsed = null;
        string? parseError = null;
        try
        {
            parsed = ComgateNotification.Parse(body, contentType);
        }
        catch (FormatException exception)
        {
            // The library's message has the field's name and the transId, never another value.
            parseError = exception.Message;
        }

        if (body.TrimStart().StartsWith('{'))
        {
            try
            {
                return ReadJson(body, contentType, parsed, parseError);
            }
            catch (Exception exception) when (exception is JsonException or ArgumentException)
            {
                return new InspectedNotification(null, contentType, [], parseError, null);
            }
        }

        return body.Contains('=', StringComparison.Ordinal)
            ? ReadForm(body, contentType, parsed, parseError)
            : new InspectedNotification(null, contentType, [], parseError, null);
    }

    private static InspectedNotification ReadJson(string body, string? contentType, ComgateNotification? parsed, string? parseError)
    {
        JsonObject source = JsonNode.Parse(body)!.AsObject();
        JsonObject anonymized = [];
        List<NotificationField> fields = [];
        foreach ((string name, JsonNode? node) in source)
        {
            JsonValueKind kind = node?.GetValueKind() ?? JsonValueKind.Null;
            string value = kind == JsonValueKind.String ? node!.GetValue<string>() : node?.ToJsonString() ?? "null";

            JsonObject without = source.DeepClone().AsObject();
            without.Remove(name);
            fields.Add(new NotificationField(
                name,
                kind is JsonValueKind.True or JsonValueKind.False ? "boolean" : kind.ToString().ToLowerInvariant(),
                kind == JsonValueKind.Null ? value : Display(name, value),
                IsRead(without.ToJsonString(), contentType, parsed)));

            anonymized[name] = kind switch
            {
                JsonValueKind.String => Anonymize(name, value),
                JsonValueKind.Number when SampleValues.TryGetValue(name, out string? sample) => JsonNode.Parse(sample),
                JsonValueKind.Number when !ShownFields.Contains(name) => 0,
                JsonValueKind.Object => new JsonObject(),
                JsonValueKind.Array => new JsonArray(),
                _ => node?.DeepClone(),
            };
        }

        return new InspectedNotification("JSON", contentType, fields, parseError, anonymized.ToJsonString(JsonOptions));
    }

    private static InspectedNotification ReadForm(string body, string? contentType, ComgateNotification? parsed, string? parseError)
    {
        string[] pairs = body.Split('&', StringSplitOptions.RemoveEmptyEntries);
        List<NotificationField> fields = [];
        List<string> anonymized = [];
        for (int i = 0; i < pairs.Length; i++)
        {
            string[] parts = pairs[i].Split('=', 2);
            string name = Decode(parts[0]);
            string value = parts.Length == 2 ? Decode(parts[1]) : "";
            string without = string.Join('&', pairs.Where((_, index) => index != i));
            fields.Add(new NotificationField(name, "string", Display(name, value), IsRead(without, contentType, parsed)));
            anonymized.Add($"{parts[0]}={Uri.EscapeDataString(Anonymize(name, value))}");
        }

        return new InspectedNotification("form", contentType, fields, parseError, string.Join('&', anonymized));
    }

    /// <summary>
    /// Whether the library reads a field: without it, the Notification doesn't parse or differs. Asking the library
    /// itself keeps this true when its fields change.
    /// </summary>
    private static bool? IsRead(string bodyWithoutField, string? contentType, ComgateNotification? parsed)
    {
        if (parsed is null)
        {
            return null;
        }

        try
        {
            return ComgateNotification.Parse(bodyWithoutField, contentType) != parsed;
        }
        catch (FormatException)
        {
            return true;
        }
    }

    private static string Display(string name, string value)
    {
        return value.Length == 0 ? "(empty)"
            : name.Equals("secret", StringComparison.OrdinalIgnoreCase) ? "(hidden)"
            : ShownFields.Contains(name) ? value
            : Mask(value);
    }

    private static string Anonymize(string name, string value)
    {
        return value.Length == 0 ? value
            : SampleValues.TryGetValue(name, out string? sample) ? sample
            : ShownFields.Contains(name) ? value
            : Mask(value);
    }

    /// <summary>Keeps only the format: <c>Jan Novák, +420 777</c> becomes <c>Xxx Xxxxx, +000 000</c>.</summary>
    private static string Mask(string value)
    {
        return string.Concat(value.Select(static c =>
            char.IsDigit(c) ? '0' : char.IsUpper(c) ? 'X' : char.IsLetter(c) ? 'x' : c));
    }

    private static string Decode(string value)
    {
        return Uri.UnescapeDataString(value.Replace('+', ' '));
    }
}
