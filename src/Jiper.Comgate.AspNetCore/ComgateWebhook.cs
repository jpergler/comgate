using System.Text;

using Jiper.Comgate.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Jiper.Comgate.AspNetCore;

/// <summary>
/// The request pipeline of a Webhook: read the raw body, parse the Notification, verify its secret and
/// merchant, run the handler.
/// </summary>
internal static partial class ComgateWebhook
{
    private const string LoggerCategory = "Jiper.Comgate.AspNetCore.ComgateWebhook";

    public static RequestDelegate CreateRequestDelegate(
        string? key,
        Func<ComgateNotification, IServiceProvider, CancellationToken, Task> handler)
    {
        return async context =>
        {
            IServiceProvider services = context.RequestServices;
            ILogger logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(LoggerCategory);

            string body = await ReadBodyAsync(context.Request, context.RequestAborted).ConfigureAwait(false);

            ComgateNotification notification;
            try
            {
                notification = ComgateNotification.Parse(body, context.Request.ContentType);
            }
            catch (FormatException exception)
            {
                // The message has the field's name and the transId, never another value, so it is safe to log.
                LogMalformed(logger, exception.Message);
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            ComgateOptions account = services.GetRequiredService<IOptionsMonitor<ComgateOptions>>().Get(key ?? Options.DefaultName);
            if (!notification.VerifySecret(account))
            {
                LogSecretMismatch(logger, notification.TransId);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            // Not a security check, the secret already is one: it catches a Webhook configured for another account.
            if (!string.Equals(notification.Merchant, account.Merchant, StringComparison.Ordinal))
            {
                LogMerchantMismatch(logger, notification.TransId, notification.Merchant, account.Merchant);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await handler(notification, services, context.RequestAborted).ConfigureAwait(false);
            context.Response.StatusCode = StatusCodes.Status200OK;
        };
    }

    /// <summary>
    /// Resolves a handler parameter; on a keyed Webhook, <see cref="IComgateClient"/> is that account's client.
    /// </summary>
    public static T Resolve<T>(IServiceProvider services, string? key)
        where T : notnull
    {
        return key is not null && typeof(T) == typeof(IComgateClient)
            ? (T)services.GetRequiredKeyedService<IComgateClient>(key)
            : services.GetRequiredService<T>();
    }

    private static async Task<string> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        Encoding encoding = MediaTypeHeaderValue.TryParse(request.ContentType, out MediaTypeHeaderValue? mediaType)
            ? mediaType.Encoding ?? Encoding.UTF8
            : Encoding.UTF8;

        using StreamReader reader = new(request.Body, encoding, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected a malformed ComGate Notification with 400: {Reason}")]
    private static partial void LogMalformed(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected the ComGate Notification for {TransId} with 401: the secret doesn't match the account")]
    private static partial void LogSecretMismatch(ILogger logger, string transId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejected the ComGate Notification for {TransId} with 401: it is for merchant {Merchant}, the account is {ExpectedMerchant}")]
    private static partial void LogMerchantMismatch(ILogger logger, string transId, string merchant, string expectedMerchant);
}
