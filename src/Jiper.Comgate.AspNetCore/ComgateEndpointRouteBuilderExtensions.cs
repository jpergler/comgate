using Jiper.Comgate;
using Jiper.Comgate.AspNetCore;
using Jiper.Comgate.Models;

using Microsoft.AspNetCore.Routing;

// Endpoint mapping extensions live in Microsoft's namespace, as recommended for library authors (ADR-0005).
#pragma warning disable IDE0130
// ReSharper disable once CheckNamespace
namespace Microsoft.AspNetCore.Builder;
#pragma warning restore IDE0130

/// <summary>
/// Maps a Webhook that receives ComGate Notifications.
/// </summary>
/// <remarks>
/// <para>
/// The Webhook answers a <c>POST</c> to the pattern. It reads the raw body, JSON or form-urlencoded, and parses the
/// Notification; a malformed body gets <c>400</c>. It then verifies the echoed secret and the merchant
/// against the account's <see cref="ComgateOptions"/>; a mismatch gets <c>401</c>. Only then it runs the handler, and answers <c>200</c>
/// when the handler completes. An exception from the handler propagates, so ComGate gets a failure and retries:
/// handle each <see cref="ComgateNotification.TransId"/> idempotently.
/// </para>
/// <para>
/// A Notification is only a hint, never proof of payment. Have the handler take <see cref="IComgateClient"/> and
/// re-check the Payment status with <see cref="IComgateClient.GetPaymentStatusAsync"/>.
/// </para>
/// <para>
/// Handler parameters after the Notification are resolved from the request's services. The overloads with a
/// <c>key</c> verify against that keyed account's secret and resolve <see cref="IComgateClient"/> as that account's
/// client. Nothing is bound by reflection, so the Webhook is trimming- and native AOT-safe.
/// </para>
/// </remarks>
public static class ComgateEndpointRouteBuilderExtensions
{
    /// <summary>Maps a Webhook for the default ComGate account.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/notification</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        Func<ComgateNotification, CancellationToken, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return Map(endpoints, pattern, key: null, (notification, _, cancellationToken) => handler(notification, cancellationToken));
    }

    /// <summary>Maps a Webhook for the default ComGate account, passing the handler the default client.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/notification</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        Func<ComgateNotification, IComgateClient, CancellationToken, Task> handler)
    {
        return endpoints.MapComgateWebhook<IComgateClient>(pattern, handler);
    }

    /// <summary>Maps a Webhook for the default ComGate account, passing the handler a service.</summary>
    /// <typeparam name="TService">The service the handler takes, resolved from the request's services.</typeparam>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/notification</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook<TService>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        Func<ComgateNotification, TService, CancellationToken, Task> handler)
        where TService : notnull
    {
        return MapComgateWebhookCore(endpoints, pattern, key: null, handler);
    }

    /// <summary>Maps a Webhook for the default ComGate account, passing the handler two services.</summary>
    /// <typeparam name="TService1">The first service the handler takes, resolved from the request's services.</typeparam>
    /// <typeparam name="TService2">The second service the handler takes, resolved from the request's services.</typeparam>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/notification</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook<TService1, TService2>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        Func<ComgateNotification, TService1, TService2, CancellationToken, Task> handler)
        where TService1 : notnull
        where TService2 : notnull
    {
        return MapComgateWebhookCore(endpoints, pattern, key: null, handler);
    }

    /// <summary>Maps a Webhook for a keyed ComGate account, verifying against its secret.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/sk/notification</c>.</param>
    /// <param name="key">The key the account was registered under with <c>AddComgate(key, …)</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        string key,
        Func<ComgateNotification, CancellationToken, Task> handler)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(handler);

        return Map(endpoints, pattern, key, (notification, _, cancellationToken) => handler(notification, cancellationToken));
    }

    /// <summary>Maps a Webhook for a keyed ComGate account, passing the handler that account's client.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/sk/notification</c>.</param>
    /// <param name="key">The key the account was registered under with <c>AddComgate(key, …)</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        string key,
        Func<ComgateNotification, IComgateClient, CancellationToken, Task> handler)
    {
        return endpoints.MapComgateWebhook<IComgateClient>(pattern, key, handler);
    }

    /// <summary>Maps a Webhook for a keyed ComGate account, passing the handler a service.</summary>
    /// <typeparam name="TService">
    /// The service the handler takes, resolved from the request's services; <see cref="IComgateClient"/> is the keyed account's client.
    /// </typeparam>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/sk/notification</c>.</param>
    /// <param name="key">The key the account was registered under with <c>AddComgate(key, …)</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook<TService>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        string key,
        Func<ComgateNotification, TService, CancellationToken, Task> handler)
        where TService : notnull
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        return MapComgateWebhookCore(endpoints, pattern, key, handler);
    }

    /// <summary>Maps a Webhook for a keyed ComGate account, passing the handler two services.</summary>
    /// <typeparam name="TService1">
    /// The first service the handler takes, resolved from the request's services; <see cref="IComgateClient"/> is the keyed account's client.
    /// </typeparam>
    /// <typeparam name="TService2">
    /// The second service the handler takes, resolved from the request's services; <see cref="IComgateClient"/> is the keyed account's client.
    /// </typeparam>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">The route pattern, e.g. <c>/comgate/sk/notification</c>.</param>
    /// <param name="key">The key the account was registered under with <c>AddComgate(key, …)</c>.</param>
    /// <param name="handler">Runs for each Notification whose secret and merchant match.</param>
    /// <returns>The endpoint convention builder, for further configuration.</returns>
    public static IEndpointConventionBuilder MapComgateWebhook<TService1, TService2>(
        this IEndpointRouteBuilder endpoints,
        string pattern,
        string key,
        Func<ComgateNotification, TService1, TService2, CancellationToken, Task> handler)
        where TService1 : notnull
        where TService2 : notnull
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        return MapComgateWebhookCore(endpoints, pattern, key, handler);
    }

    private static IEndpointConventionBuilder MapComgateWebhookCore<TService>(
        IEndpointRouteBuilder endpoints,
        string pattern,
        string? key,
        Func<ComgateNotification, TService, CancellationToken, Task> handler)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(handler);

        return Map(endpoints, pattern, key, (notification, services, cancellationToken) => handler(
            notification,
            ComgateWebhook.Resolve<TService>(services, key),
            cancellationToken));
    }

    private static IEndpointConventionBuilder MapComgateWebhookCore<TService1, TService2>(
        IEndpointRouteBuilder endpoints,
        string pattern,
        string? key,
        Func<ComgateNotification, TService1, TService2, CancellationToken, Task> handler)
        where TService1 : notnull
        where TService2 : notnull
    {
        ArgumentNullException.ThrowIfNull(handler);

        return Map(endpoints, pattern, key, (notification, services, cancellationToken) => handler(
            notification,
            ComgateWebhook.Resolve<TService1>(services, key),
            ComgateWebhook.Resolve<TService2>(services, key),
            cancellationToken));
    }

    private static IEndpointConventionBuilder Map(
        IEndpointRouteBuilder endpoints,
        string pattern,
        string? key,
        Func<ComgateNotification, IServiceProvider, CancellationToken, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(pattern);

        // A plain RequestDelegate, not a minimal API Delegate: no reflection-based parameter binding.
        return endpoints.MapPost(pattern, ComgateWebhook.CreateRequestDelegate(key, handler));
    }
}
