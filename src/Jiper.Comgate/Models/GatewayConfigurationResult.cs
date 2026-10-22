using System.Text;

namespace Jiper.Comgate.Models;

/// <summary>
/// The e-shop's gateway configuration after an update (POST <c>/v2.0/config.json</c>).
/// </summary>
/// <remarks>
/// <see cref="ToString"/> never includes <see cref="Secret"/>.
/// </remarks>
public sealed record GatewayConfigurationResult
{
    /// <summary>The e-shop's identifier in ComGate (<c>merchant</c>).</summary>
    public string? Merchant { get; init; }

    /// <summary>The e-shop's password for background communication, as ComGate echoes it (<c>secret</c>).</summary>
    public string? Secret { get; init; }

    /// <summary>The configuration ComGate now holds. Values ComGate sends empty are <see langword="null"/>.</summary>
    public required GatewayConfiguration Configuration { get; init; }

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Merchant = ").Append(Merchant)
            .Append(", Secret = ").Append(Secret is null ? "" : "***")
            .Append(", Configuration = ").Append(Configuration);
        return true;
    }
}
