using Jiper.Comgate;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

// DI extensions live in Microsoft's namespace, as recommended for library authors (ADR-0005).
#pragma warning disable IDE0130
// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;
#pragma warning restore IDE0130

/// <summary>
/// Registers the ComGate client in a service collection.
/// </summary>
public static class ComgateServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IComgateClient"/> through <c>IHttpClientFactory</c>, binding
    /// <see cref="ComgateOptions"/> from a configuration section such as <c>Comgate</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The section with <c>Merchant</c>, <c>Secret</c> and <c>TestMode</c>.</param>
    /// <returns>The HTTP client builder, for adding handlers. Don't add retries for Payment creation.</returns>
    public static IHttpClientBuilder AddComgate(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ComgateOptions>().Bind(configuration);
        return AddComgateCore(services);
    }

    /// <summary>
    /// Registers <see cref="IComgateClient"/> through <c>IHttpClientFactory</c>, configuring
    /// <see cref="ComgateOptions"/> in code.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Sets the merchant, the secret and Test mode.</param>
    /// <returns>The HTTP client builder, for adding handlers. Don't add retries for Payment creation.</returns>
    public static IHttpClientBuilder AddComgate(this IServiceCollection services, Action<ComgateOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<ComgateOptions>().Configure(configure);
        return AddComgateCore(services);
    }

    private static IHttpClientBuilder AddComgateCore(IServiceCollection services)
    {
        services.AddOptions<ComgateOptions>().ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<ComgateOptions>, ComgateOptionsValidator>());

        return services.AddHttpClient<IComgateClient, ComgateClient>(CreateClient);
    }

    private static ComgateClient CreateClient(HttpClient httpClient, IServiceProvider serviceProvider)
    {
        return new ComgateClient(httpClient, serviceProvider.GetRequiredService<IOptions<ComgateOptions>>().Value);
    }
}