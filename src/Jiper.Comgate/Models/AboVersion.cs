namespace Jiper.Comgate.Models;

/// <summary>
/// The layout of an ABO (GPC) statement (the API's <c>type</c>).
/// </summary>
public enum AboVersion
{
    /// <summary>The fee is listed separately for each Payment (<c>v1</c>), ComGate's default.</summary>
    [ComgateValue("v1")] V1 = 1,

    /// <summary>The total fee is listed on one line (<c>v2</c>).</summary>
    [ComgateValue("v2")] V2,
}