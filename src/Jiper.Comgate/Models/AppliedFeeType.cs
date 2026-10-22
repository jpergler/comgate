using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// The kind of card a surcharge was decided by (the API's <c>appliedFeeType</c>).
/// </summary>
/// <remarks>
/// A type ComGate adds later becomes <see cref="Unknown"/>; <see cref="PaymentStatusResult.RawAppliedFeeType"/>
/// always carries the original value.
/// </remarks>
[JsonConverter(typeof(ComgateEnumConverter<AppliedFeeType>))]
public enum AppliedFeeType
{
    /// <summary>A type this library doesn't know. See <see cref="PaymentStatusResult.RawAppliedFeeType"/>.</summary>
    Unknown = 0,

    /// <summary>A regulated EU consumer card, which carries no surcharge (<c>EU_CONSUMER</c>).</summary>
    [ComgateValue("EU_CONSUMER")] EuConsumer,

    /// <summary>An unregulated EU card (<c>EU_UNREGULATED</c>).</summary>
    [ComgateValue("EU_UNREGULATED")] EuUnregulated,

    /// <summary>A business card issued outside the EU (<c>NON_EU_BUSINESS</c>).</summary>
    [ComgateValue("NON_EU_BUSINESS")] NonEuBusiness,

    /// <summary>A consumer card issued outside the EU (<c>NON_EU_CONSUMER</c>).</summary>
    [ComgateValue("NON_EU_CONSUMER")] NonEuConsumer,
}
