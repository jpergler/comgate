using System.Globalization;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// Conversions between .NET values and ComGate's wire formats.
/// </summary>
internal static class WireFormat
{
    /// <summary>
    /// Converts an Amount in major units to the integer minor units ComGate expects in requests.
    /// </summary>
    public static int ToMinorUnits(decimal amount, string paramName)
    {
        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(
                $"The Amount {amount.ToString(CultureInfo.InvariantCulture)} has more than two decimal places.", paramName);
        }

        // Compared before multiplying, so that a huge Amount can't overflow decimal itself.
        if (amount is > int.MaxValue / 100m or < int.MinValue / 100m)
        {
            throw new ArgumentException(
                $"The Amount {amount.ToString(CultureInfo.InvariantCulture)} is too large for ComGate.", paramName);
        }

        return (int)(amount * 100m);
    }

    /// <summary>
    /// Converts an expiration to ComGate's <c>&lt;n&gt;m|h|d</c> format, using the largest whole unit.
    /// </summary>
    public static string ToExpiration(TimeSpan expiration, string paramName)
    {
        if (expiration <= TimeSpan.Zero || expiration.Ticks % TimeSpan.TicksPerMinute != 0)
        {
            throw new ArgumentException(
                $"The expiration {expiration.ToString("c", CultureInfo.InvariantCulture)} is not a positive whole number of minutes.",
                paramName);
        }

        return expiration.Ticks % TimeSpan.TicksPerDay == 0
            ? FormattableString.Invariant($"{expiration.Ticks / TimeSpan.TicksPerDay}d")
            : expiration.Ticks % TimeSpan.TicksPerHour == 0
                ? FormattableString.Invariant($"{expiration.Ticks / TimeSpan.TicksPerHour}h")
                : FormattableString.Invariant($"{expiration.Ticks / TimeSpan.TicksPerMinute}m");
    }

    /// <summary>
    /// Converts a boolean to the lower-case <c>true</c> / <c>false</c> ComGate expects in query strings.
    /// </summary>
    public static string ToBoolean(bool value)
    {
        return value ? "true" : "false";
    }

    /// <summary>
    /// Converts a URL ComGate sent to a <see cref="Uri"/>, or <see langword="null"/> when it is missing or not an absolute URL.
    /// </summary>
    public static Uri? ToUri(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) ? uri : null;
    }

    /// <summary>
    /// Returns the value of an extensible struct, throwing if it is the uninitialized default.
    /// </summary>
    public static string RequireValue(string? value, string what, string paramName)
    {
        return value ?? throw new ArgumentException($"{what} is not set.", paramName);
    }

    /// <summary>
    /// Returns <see langword="null"/> for an optional value ComGate sent empty or as white space.
    /// </summary>
    public static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}