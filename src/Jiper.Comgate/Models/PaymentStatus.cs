using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// Where a Payment is in its lifecycle (the API's <c>status</c>). <see cref="Paid"/> and <see cref="Cancelled"/> are final.
/// </summary>
[JsonConverter(typeof(ComgateEnumConverter<PaymentStatus>))]
public enum PaymentStatus
{
    /// <summary>The Payment is created and its outcome is not known yet (<c>PENDING</c>).</summary>
    [ComgateValue("PENDING")] Pending = 1,

    /// <summary>The Payment was paid (<c>PAID</c>).</summary>
    [ComgateValue("PAID")] Paid,

    /// <summary>The Payment was not completed and is cancelled (<c>CANCELLED</c>).</summary>
    [ComgateValue("CANCELLED")] Cancelled,

    /// <summary>The requested Preauthorization succeeded and the money is reserved (<c>AUTHORIZED</c>).</summary>
    [ComgateValue("AUTHORIZED")] Authorized,
}
