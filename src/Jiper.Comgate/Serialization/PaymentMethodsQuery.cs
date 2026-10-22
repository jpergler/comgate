using System.Globalization;
using System.Text;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Builds the query string of GET <c>/v2.0/method.json</c>, leaving out filters that are not set.
/// </summary>
internal static class PaymentMethodsQuery
{
    public static string From(GetPaymentMethodsRequest request, string paramName)
    {
        StringBuilder query = new();
        Add(query, "lang", request.Language is { } language
            ? WireFormat.RequireValue(language.Value, nameof(GetPaymentMethodsRequest.Language), paramName)
            : null);
        Add(query, "curr", request.Currency is { } currency ? ComgateEnumConverter<Currency>.ToWireValue(currency) : null);
        Add(query, "country", request.Country is { } country ? ComgateEnumConverter<Country>.ToWireValue(country) : null);
        Add(query, "price", request.Amount is { } amount
            ? WireFormat.ToMinorUnits(amount, paramName).ToString(CultureInfo.InvariantCulture)
            : null);
        Add(query, "initRecurring", request.InitRecurring);
        Add(query, "verification", request.Verification);
        Add(query, "preauth", request.Preauthorization);
        Add(query, "expirationTime", request.Expiration is { } expiration ? WireFormat.ToExpiration(expiration, paramName) : null);
        Add(query, "embedded", request.Embedded);
        Add(query, "userAgent", request.UserAgent);
        Add(query, "chargeUnregulatedCardFees", request.ChargeUnregulatedCardFees);
        Add(query, "enableApplePayGooglePay", request.EnableApplePayGooglePay);
        return query.ToString();
    }

    private static void Add(StringBuilder query, string name, bool? value)
    {
        Add(query, name, value is { } flag ? WireFormat.ToBoolean(flag) : null);
    }

    private static void Add(StringBuilder query, string name, string? value)
    {
        if (value is null)
        {
            return;
        }

        query.Append(query.Length == 0 ? '?' : '&')
            .Append(name)
            .Append('=')
            .Append(Uri.EscapeDataString(value));
    }
}
