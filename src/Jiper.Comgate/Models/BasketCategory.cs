using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// What the basket contains (the API's <c>category</c>).
/// </summary>
[JsonConverter(typeof(ComgateEnumConverter<BasketCategory>))]
public enum BasketCategory
{
    /// <summary>Physical goods only (<c>PHYSICAL_GOODS_ONLY</c>).</summary>
    [ComgateValue("PHYSICAL_GOODS_ONLY")] PhysicalGoodsOnly = 1,

    /// <summary>Anything else, such as gift cards, vouchers or services (<c>OTHER</c>).</summary>
    [ComgateValue("OTHER")] Other,
}