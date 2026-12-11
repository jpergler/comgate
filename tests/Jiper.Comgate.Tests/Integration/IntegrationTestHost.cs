using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests.Integration;

/// <summary>
/// Seam D: the client registered with <c>AddComgate</c> and resolved from DI, talking to the real ComGate API in Test
/// mode, or in production mode for the read-only contract tests.
/// </summary>
/// <remarks>
/// Credentials come from user secrets on this project or from the <c>Comgate__Merchant</c> and <c>Comgate__Secret</c>
/// environment variables (which win). Test mode is forced on, whatever the configuration says, except for the
/// read-only contract tests, which use the same credentials in production mode.
/// </remarks>
internal sealed class IntegrationTestHost : IDisposable
{
    public const string Category = "Integration";

    public const string SkipReason =
        "ComGate credentials not set (Comgate__Merchant and Comgate__Secret, or user secrets Comgate:Merchant and Comgate:Secret).";

    private static readonly IConfigurationSection Configuration = new ConfigurationBuilder()
        .AddUserSecrets(typeof(IntegrationTestHost).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build()
        .GetSection("Comgate");

    private readonly ServiceProvider _provider;

    private IntegrationTestHost(bool testMode)
    {
        ServiceCollection services = new();
        services.AddComgate(options =>
        {
            options.Merchant = Configuration["Merchant"]!;
            options.Secret = Configuration["Secret"]!;
            options.TestMode = testMode;
        });
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    /// <summary>Whether both the merchant and the secret are configured.</summary>
    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Configuration["Merchant"]) && !string.IsNullOrWhiteSpace(Configuration["Secret"]);

    public IComgateClient Client => _provider.GetRequiredService<IComgateClient>();

    /// <summary>Creates the host, or reports the calling test as skipped when credentials are missing.</summary>
    public static IntegrationTestHost CreateOrSkip()
    {
        Assert.SkipUnless(IsConfigured, SkipReason);
        return new IntegrationTestHost(testMode: true);
    }

    /// <summary>
    /// Creates a host in production mode, or reports the calling test as skipped when credentials are missing.
    /// Use it only for GET operations.
    /// </summary>
    public static IntegrationTestHost CreateProductionOrSkip()
    {
        Assert.SkipUnless(IsConfigured, SkipReason);
        return new IntegrationTestHost(testMode: false);
    }

    public void Dispose()
    {
        _provider.Dispose();
    }
}
