namespace Jiper.Comgate.Models;

/// <summary>
/// A postal address of the payer.
/// </summary>
public sealed record PayerAddress
{
    /// <summary>The city, e.g. Hradec Králové.</summary>
    public string? City { get; init; }

    /// <summary>The street and house number, e.g. Jiráskova 115.</summary>
    public string? Street { get; init; }

    /// <summary>The postal code, e.g. 50304.</summary>
    public string? PostalCode { get; init; }

    /// <summary>The country as an ISO 3166 alpha-2 code, e.g. CZ.</summary>
    public string? Country { get; init; }
}