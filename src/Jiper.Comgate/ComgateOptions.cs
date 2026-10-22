namespace Jiper.Comgate;

/// <summary>
/// Settings of one ComGate merchant account.
/// </summary>
public sealed class ComgateOptions
{
    /// <summary>
    /// The e-shop identifier in ComGate (Client Portal: e-shop settings, e-shop connection).
    /// </summary>
    public string Merchant { get; set; } = "";

    /// <summary>
    /// The API password of the e-shop connection. It is sent only in the <c>Authorization</c> header.
    /// </summary>
    public string Secret { get; set; } = "";

    /// <summary>
    /// Whether Payments are created in Test mode, which moves no money (the API's <c>test</c> field).
    /// </summary>
    /// <remarks>
    /// There is no default. Options validation fails unless this is set to <see langword="true"/> or
    /// <see langword="false"/>, because the API treats a missing <c>test</c> as production.
    /// </remarks>
    public bool? TestMode { get; set; }
}