namespace Jiper.Comgate.Models;

/// <summary>
/// A Payment method code, or an expression selecting which methods the payer may choose from
/// (the API's <c>method</c>), e.g. <c>ALL</c> or <c>ALL-BANK_CZ_CS_P</c>.
/// </summary>
/// <remarks>
/// Any value ComGate accepts can be used, including methods added after this library was released.
/// See https://apidoc.comgate.cz/en/metody-platebni-brany for the syntax.
/// </remarks>
public readonly record struct PaymentMethod
{
    /// <summary>The payer chooses from all methods enabled for the e-shop (<c>ALL</c>).</summary>
    public static PaymentMethod All { get; } = new("ALL");

    /// <summary>
    /// Creates a Payment method from a method code or a selection expression.
    /// </summary>
    /// <param name="value">The value as ComGate expects it.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is null, empty or white space.</exception>
    public PaymentMethod(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    /// <summary>
    /// The value as ComGate expects it.
    /// </summary>
    public string Value { get; }

    /// <inheritdoc/>
    public override string ToString()
    {
        return Value ?? "";
    }
}