using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests.Integration;

/// <summary>
/// Seam D: the client registered with <c>AddComgate</c> and resolved from DI, talking to the real ComGate API in Test mode.
/// </summary>
/// <remarks>
/// Credentials come from user secrets on this project or from the <c>Comgate__Merchant</c> and <c>Comgate__Secret</c>
/// environment variables (which win). Test mode is always forced on, whatever the configuration says.
/// </remarks>
internal sealed class IntegrationTestHost : IDisposable
{
    public const string Category = "Integration";

    public const string SkipReason =
        "ComGate credentials not set (Comgate__Merchant and Comgate__Secret, or user secrets Comgate:Merchant and Comgate:Secret).";

    private static readonly IConfigurationSection Section = new ConfigurationBuilder()
        .AddUserSecrets(typeof(IntegrationTestHost).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetSection("Comgate");

    private readonly ServiceProvider _provider;

    private IntegrationTestHost()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Comgate:Merchant"] = Section["Merchant"],
                ["Comgate:Secret"] = Section["Secret"],
                ["Comgate:TestMode"] = "true",
            })
            .Build();

        ServiceCollection services = new();
        services.AddComgate(configuration.GetSection("Comgate"));
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>Whether both the merchant and the secret are configured.</summary>
    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Section["Merchant"]) && !string.IsNullOrWhiteSpace(Section["Secret"]);

    public IComgateClient Client => _provider.GetRequiredService<IComgateClient>();

    /// <summary>Creates the host, or reports the calling test as skipped when credentials are missing.</summary>
    public static IntegrationTestHost CreateOrSkip()
    {
        Assert.SkipUnless(IsConfigured, SkipReason);
        return new IntegrationTestHost();
    }

    public void Dispose()
    {
        _provider.Dispose();
    }
}
