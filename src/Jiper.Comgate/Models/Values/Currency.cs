using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// A currency ComGate accepts (ISO 4217, the API's <c>curr</c>).
/// </summary>
[JsonConverter(typeof(ComgateEnumConverter<Currency>))]
public enum Currency
{
    /// <summary>Czech koruna.</summary>
    [ComgateValue("CZK")] CZK = 1,

    /// <summary>Euro.</summary>
    [ComgateValue("EUR")] EUR,

    /// <summary>Polish złoty.</summary>
    [ComgateValue("PLN")] PLN,

    /// <summary>Hungarian forint. ComGate accepts only whole forints.</summary>
    [ComgateValue("HUF")] HUF,

    /// <summary>US dollar.</summary>
    [ComgateValue("USD")] USD,

    /// <summary>Pound sterling.</summary>
    [ComgateValue("GBP")] GBP,

    /// <summary>Romanian leu.</summary>
    [ComgateValue("RON")] RON,

    /// <summary>Croatian kuna.</summary>
    [ComgateValue("HRK")] HRK,

    /// <summary>Norwegian krone.</summary>
    [ComgateValue("NOK")] NOK,

    /// <summary>Swedish krona.</summary>
    [ComgateValue("SEK")] SEK,
}