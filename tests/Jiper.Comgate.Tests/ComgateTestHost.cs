using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Seam A: the client registered with <c>AddComgate</c> and resolved from DI, with a fake primary handler.
/// </summary>
internal sealed class ComgateTestHost : IDisposable
{
    public const string Merchant = "123456";
    public const string Secret = "s3cr3t-Pa55w0rd";

    private readonly ServiceProvider _provider;

    public ComgateTestHost(Func<HttpResponseMessage> respond, string? testMode = "true", string? secret = Secret)
    {
        Handler = new FakeHttpMessageHandler(respond);

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Comgate:Merchant"] = Merchant,
                ["Comgate:Secret"] = secret,
                ["Comgate:TestMode"] = testMode,
            })
            .Build();

        ServiceCollection services = new();
        services.AddComgate(configuration.GetSection("Comgate"))
            .ConfigurePrimaryHttpMessageHandler(() => Handler);
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    public FakeHttpMessageHandler Handler { get; }

    public IComgateClient Client => _provider.GetRequiredService<IComgateClient>();

    public void Dispose()
    {
        _provider.Dispose();
    }
}