namespace Jiper.Comgate;

/// <summary>
/// Declares the original ComGate wire value of an enum member.
/// </summary>
/// <param name="value">The value as ComGate sends or expects it, e.g. <c>HOME_DELIVERY</c>.</param>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class ComgateValueAttribute(string value) : Attribute
{
    /// <summary>
    /// The original ComGate wire value.
    /// </summary>
    public string Value { get; } = value;
}