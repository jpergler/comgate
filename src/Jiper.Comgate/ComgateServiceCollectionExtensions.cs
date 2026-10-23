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
    private const string KeyedHttpClientPrefix = "Jiper.Comgate:";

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

    /// <summary>
    /// Registers a keyed <see cref="IComgateClient"/> for one more merchant account, binding its
    /// <see cref="ComgateOptions"/> from that account's own configuration section.
    /// </summary>
    /// <remarks>
    /// Inject the client with <c>[FromKeyedServices(key)] IComgateClient</c>. Each key gets its own named
    /// options and its own named <see cref="HttpClient"/>, so it can sit next to the default registration
    /// and other keyed ones.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="key">The service key of the merchant account, also used as the options name.</param>
    /// <param name="configuration">The section with <c>Merchant</c>, <c>Secret</c> and <c>TestMode</c>.</param>
    /// <returns>The HTTP client builder, for adding handlers. Don't add retries for Payment creation.</returns>
    public static IHttpClientBuilder AddComgate(this IServiceCollection services, string key, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ComgateOptions>(key).Bind(configuration);
        return AddKeyedComgateCore(services, key);
    }

    /// <summary>
    /// Registers a keyed <see cref="IComgateClient"/> for one more merchant account, configuring its
    /// <see cref="ComgateOptions"/> in code.
    /// </summary>
    /// <remarks>
    /// Inject the client with <c>[FromKeyedServices(key)] IComgateClient</c>. Each key gets its own named
    /// options and its own named <see cref="HttpClient"/>, so it can sit next to the default registration
    /// and other keyed ones.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="key">The service key of the merchant account, also used as the options name.</param>
    /// <param name="configure">Sets the merchant, the secret and Test mode.</param>
    /// <returns>The HTTP client builder, for adding handlers. Don't add retries for Payment creation.</returns>
    public static IHttpClientBuilder AddComgate(this IServiceCollection services, string key, Action<ComgateOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<ComgateOptions>(key).Configure(configure);
        return AddKeyedComgateCore(services, key);
    }

    private static IHttpClientBuilder AddComgateCore(IServiceCollection services)
    {
        AddValidation(services, Options.Options.DefaultName);

        return services.AddHttpClient<IComgateClient, ComgateClient>(CreateClient);
    }

    private static IHttpClientBuilder AddKeyedComgateCore(IServiceCollection services, string key)
    {
        AddValidation(services, key);

        // A named HttpClient per key keeps handlers apart; the prefix avoids clashing with the application's own names.
        string httpClientName = KeyedHttpClientPrefix + key;
        services.AddKeyedTransient<IComgateClient>(key, (serviceProvider, _) => new ComgateClient(
            serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient(httpClientName),
            serviceProvider.GetRequiredService<IOptionsMonitor<ComgateOptions>>().Get(key)));

        return services.AddHttpClient(httpClientName);
    }

    private static void AddValidation(IServiceCollection services, string name)
    {
        services.AddOptions<ComgateOptions>(name).ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<ComgateOptions>, ComgateOptionsValidator>());
    }

    private static ComgateClient CreateClient(HttpClient httpClient, IServiceProvider serviceProvider)
    {
        return new ComgateClient(httpClient, serviceProvider.GetRequiredService<IOptions<ComgateOptions>>().Value);
    }
}