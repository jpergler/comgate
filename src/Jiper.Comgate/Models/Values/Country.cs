using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// The country that limits which Payment methods the gateway offers (the API's <c>country</c>).
/// Pair it with a matching <see cref="Currency"/>, e.g. <see cref="CZ"/> with <see cref="Currency.CZK"/>.
/// </summary>
[JsonConverter(typeof(ComgateEnumConverter<Country>))]
public enum Country
{
    /// <summary>No country restriction (<c>ALL</c>).</summary>
    [ComgateValue("ALL")] All = 1,

    /// <summary>Austria.</summary>
    [ComgateValue("AT")] AT,

    /// <summary>Belgium.</summary>
    [ComgateValue("BE")] BE,

    /// <summary>Cyprus.</summary>
    [ComgateValue("CY")] CY,

    /// <summary>Czechia.</summary>
    [ComgateValue("CZ")] CZ,

    /// <summary>Germany.</summary>
    [ComgateValue("DE")] DE,

    /// <summary>Estonia.</summary>
    [ComgateValue("EE")] EE,

    /// <summary>Greece (ComGate uses <c>EL</c>).</summary>
    [ComgateValue("EL")] EL,

    /// <summary>Spain.</summary>
    [ComgateValue("ES")] ES,

    /// <summary>Finland.</summary>
    [ComgateValue("FI")] FI,

    /// <summary>France.</summary>
    [ComgateValue("FR")] FR,

    /// <summary>United Kingdom.</summary>
    [ComgateValue("GB")] GB,

    /// <summary>Croatia.</summary>
    [ComgateValue("HR")] HR,

    /// <summary>Hungary.</summary>
    [ComgateValue("HU")] HU,

    /// <summary>Ireland.</summary>
    [ComgateValue("IE")] IE,

    /// <summary>Italy.</summary>
    [ComgateValue("IT")] IT,

    /// <summary>Lithuania.</summary>
    [ComgateValue("LT")] LT,

    /// <summary>Luxembourg.</summary>
    [ComgateValue("LU")] LU,

    /// <summary>Latvia.</summary>
    [ComgateValue("LV")] LV,

    /// <summary>Malta.</summary>
    [ComgateValue("MT")] MT,

    /// <summary>Netherlands.</summary>
    [ComgateValue("NL")] NL,

    /// <summary>Norway.</summary>
    [ComgateValue("NO")] NO,

    /// <summary>Poland.</summary>
    [ComgateValue("PL")] PL,

    /// <summary>Portugal.</summary>
    [ComgateValue("PT")] PT,

    /// <summary>Romania.</summary>
    [ComgateValue("RO")] RO,

    /// <summary>Slovenia.</summary>
    [ComgateValue("SI")] SI,

    /// <summary>Slovakia.</summary>
    [ComgateValue("SK")] SK,

    /// <summary>Sweden.</summary>
    [ComgateValue("SE")] SE,

    /// <summary>United States.</summary>
    [ComgateValue("US")] US,
}