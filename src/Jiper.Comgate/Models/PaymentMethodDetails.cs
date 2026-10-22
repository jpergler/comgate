namespace Jiper.Comgate.Models;

/// <summary>
/// A Payment method available to the e-shop, as listed by GET <c>/v2.0/method.json</c>.
/// </summary>
/// <remarks>
/// Labels and descriptions are in the language of the request. A logo that ComGate doesn't send,
/// or sends as something other than an absolute URL, is <see langword="null"/>.
/// </remarks>
public sealed record PaymentMethodDetails
{
    /// <summary>The method code to create a Payment with, e.g. <c>BANK_CZ_CS_P</c> (<c>id</c>).</summary>
    public required PaymentMethod Id { get; init; }

    /// <summary>The group the method belongs to, e.g. <c>BANK</c> (<c>group</c>).</summary>
    public string? Group { get; init; }

    /// <summary>The label of the group (<c>groupLabel</c>).</summary>
    public string? GroupLabel { get; init; }

    /// <summary>The name of the method (<c>name</c>).</summary>
    public string? Name { get; init; }

    /// <summary>The short name of the method (<c>name_short</c>).</summary>
    public string? ShortName { get; init; }

    /// <summary>The description of the method (<c>description</c>).</summary>
    public string? Description { get; init; }

    /// <summary>The logo (<c>logo</c>).</summary>
    public Uri? Logo { get; init; }

    /// <summary>The centered logo (<c>logo_120c</c>).</summary>
    public Uri? Logo120Centered { get; init; }

    /// <summary>The 240 px logo (<c>logo_240</c>).</summary>
    public Uri? Logo240 { get; init; }

    /// <summary>The centered 240 px logo (<c>logo_240c</c>).</summary>
    public Uri? Logo240Centered { get; init; }

    /// <summary>The square 150 px logo (<c>logo_150s</c>).</summary>
    public Uri? Logo150Square { get; init; }

    /// <summary>The square 100 px logo (<c>logo_100s</c>).</summary>
    public Uri? Logo100Square { get; init; }
}
