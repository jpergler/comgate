using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// How the order is delivered (the API's <c>delivery</c>).
/// </summary>
[JsonConverter(typeof(ComgateEnumConverter<DeliveryMethod>))]
public enum DeliveryMethod
{
    /// <summary>Delivered to the payer's address (<c>HOME_DELIVERY</c>).</summary>
    [ComgateValue("HOME_DELIVERY")] HomeDelivery = 1,

    /// <summary>Picked up at a pickup point or box (<c>PICKUP</c>).</summary>
    [ComgateValue("PICKUP")] Pickup,

    /// <summary>Delivered electronically (<c>ELECTRONIC_DELIVERY</c>).</summary>
    [ComgateValue("ELECTRONIC_DELIVERY")] ElectronicDelivery,
}