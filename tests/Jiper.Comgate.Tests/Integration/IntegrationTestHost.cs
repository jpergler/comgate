using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests.Integration;

/// <summary>
/// Seam D: the client registered with <c>AddComgate</c> and resolved from DI, talking to the real ComGate API in Test
/// mode, or in production mode for the read-only contract tests.
/// </summary>
/// <remarks>
/// Credentials come from user secrets on this project or from the <c>Comgate__Merchant</c> and <c>Comgate__Secret</c>
/// environment variables (which win). Test mode is always forced on, whatever the configuration says. Production mode
/// uses separate credentials, <c>ComgateProduction__Merchant</c> and <c>ComgateProduction__Secret</c>, so that a
/// Test-mode setup (such as CI) never reaches production.
/// </remarks>
internal sealed class IntegrationTestHost : IDisposable
{
    public const string Category = "Integration";

    public const string SkipReason =
        "ComGate credentials not set (Comgate__Merchant and Comgate__Secret, or user secrets Comgate:Merchant and Comgate:Secret).";

    public const string ProductionSkipReason =
        "ComGate production credentials not set (ComgateProduction__Merchant and ComgateProduction__Secret, "
        + "or user secrets ComgateProduction:Merchant and ComgateProduction:Secret).";

    private static readonly IConfigurationRoot Root = new ConfigurationBuilder()
        .AddUserSecrets(typeof(IntegrationTestHost).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build();

    private static readonly IConfigurationSection Configuration = Root.GetSection("Comgate");

    private static readonly IConfigurationSection ProductionConfiguration = Root.GetSection("ComgateProduction");

    private readonly ServiceProvider _provider;

    private IntegrationTestHost(IConfigurationSection configuration, bool testMode)
    {
        ServiceCollection services = new();
        services.AddComgate(options =>
        {
            options.Merchant = configuration["Merchant"]!;
            options.Secret = configuration["Secret"]!;
            options.TestMode = testMode;
        });
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>Whether both the merchant and the secret are configured.</summary>
    public static bool IsConfigured => IsSet(Configuration);

    public IComgateClient Client => _provider.GetRequiredService<IComgateClient>();

    /// <summary>Creates the host, or reports the calling test as skipped when credentials are missing.</summary>
    public static IntegrationTestHost CreateOrSkip()
    {
        Assert.SkipUnless(IsConfigured, SkipReason);
        return new IntegrationTestHost(Configuration, testMode: true);
    }

    /// <summary>
    /// Creates a host in production mode, or reports the calling test as skipped when production credentials are
    /// missing. Use it only for GET operations.
    /// </summary>
    public static IntegrationTestHost CreateProductionOrSkip()
    {
        Assert.SkipUnless(IsSet(ProductionConfiguration), ProductionSkipReason);
        return new IntegrationTestHost(ProductionConfiguration, testMode: false);
    }

    /// <summary>A setting of the production section, e.g. <c>Days</c>.</summary>
    public static string? ProductionSetting(string key)
    {
        return ProductionConfiguration[key];
    }

    private static bool IsSet(IConfigurationSection configuration)
    {
        return !string.IsNullOrWhiteSpace(configuration["Merchant"]) && !string.IsNullOrWhiteSpace(configuration["Secret"]);
    }

    public void Dispose()
    {
        _provider.Dispose();
    }
}
