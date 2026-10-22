namespace Jiper.Comgate.Models;

/// <summary>
/// The language of the payment gateway's instructions for the payer (ISO 639-1, the API's <c>lang</c>).
/// </summary>
/// <remarks>
/// The constants cover the languages ComGate allows by default. Other languages can be enabled by
/// ComGate support and used with the constructor.
/// </remarks>
public readonly record struct Language
{
    /// <summary>Bulgarian (<c>bg</c>).</summary>
    public static Language Bulgarian { get; } = new("bg");

    /// <summary>Czech (<c>cs</c>), the gateway's default.</summary>
    public static Language Czech { get; } = new("cs");

    /// <summary>Danish (<c>da</c>).</summary>
    public static Language Danish { get; } = new("da");

    /// <summary>German (<c>de</c>).</summary>
    public static Language German { get; } = new("de");

    /// <summary>Greek (<c>el</c>).</summary>
    public static Language Greek { get; } = new("el");

    /// <summary>English (<c>en</c>).</summary>
    public static Language English { get; } = new("en");

    /// <summary>Spanish (<c>es</c>).</summary>
    public static Language Spanish { get; } = new("es");

    /// <summary>Estonian (<c>et</c>).</summary>
    public static Language Estonian { get; } = new("et");

    /// <summary>Finnish (<c>fi</c>).</summary>
    public static Language Finnish { get; } = new("fi");

    /// <summary>French (<c>fr</c>).</summary>
    public static Language French { get; } = new("fr");

    /// <summary>Croatian (<c>hr</c>).</summary>
    public static Language Croatian { get; } = new("hr");

    /// <summary>Hungarian (<c>hu</c>).</summary>
    public static Language Hungarian { get; } = new("hu");

    /// <summary>Italian (<c>it</c>).</summary>
    public static Language Italian { get; } = new("it");

    /// <summary>Lithuanian (<c>lt</c>).</summary>
    public static Language Lithuanian { get; } = new("lt");

    /// <summary>Latvian (<c>lv</c>).</summary>
    public static Language Latvian { get; } = new("lv");

    /// <summary>Dutch (<c>nl</c>).</summary>
    public static Language Dutch { get; } = new("nl");

    /// <summary>Norwegian (<c>no</c>).</summary>
    public static Language Norwegian { get; } = new("no");

    /// <summary>Polish (<c>pl</c>).</summary>
    public static Language Polish { get; } = new("pl");

    /// <summary>Portuguese (<c>pt</c>).</summary>
    public static Language Portuguese { get; } = new("pt");

    /// <summary>Romanian (<c>ro</c>).</summary>
    public static Language Romanian { get; } = new("ro");

    /// <summary>Russian (<c>ru</c>).</summary>
    public static Language Russian { get; } = new("ru");

    /// <summary>Slovenian (<c>sl</c>).</summary>
    public static Language Slovenian { get; } = new("sl");

    /// <summary>Slovak (<c>sk</c>).</summary>
    public static Language Slovak { get; } = new("sk");

    /// <summary>Swedish (<c>sv</c>).</summary>
    public static Language Swedish { get; } = new("sv");

    /// <summary>Ukrainian (<c>uk</c>).</summary>
    public static Language Ukrainian { get; } = new("uk");

    /// <summary>Vietnamese (<c>vi</c>).</summary>
    public static Language Vietnamese { get; } = new("vi");

    /// <summary>
    /// Creates a language from its ISO 639-1 code.
    /// </summary>
    /// <param name="value">The code as ComGate expects it, e.g. <c>cs</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is null, empty or white space.</exception>
    public Language(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    /// <summary>
    /// The code as ComGate expects it.
    /// </summary>
    public string Value { get; }

    /// <inheritdoc/>
    public override string ToString()
    {
        return Value ?? "";
    }
}