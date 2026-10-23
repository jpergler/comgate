namespace Jiper.Comgate.Models;

/// <summary>
/// The character encoding of an ABO (GPC) statement (the API's <c>encoding</c>).
/// </summary>
public enum AboEncoding
{
    /// <summary>UTF-8 (<c>utf8</c>), ComGate's default.</summary>
    [ComgateValue("utf8")] Utf8 = 1,

    /// <summary>Windows-1250 (<c>win1250</c>).</summary>
    [ComgateValue("win1250")] Windows1250,
}