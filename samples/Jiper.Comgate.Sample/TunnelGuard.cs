namespace Jiper.Comgate.Sample;

/// <summary>
/// A tunnel makes the whole app public. This lets requests from outside reach only the Webhook and the return page;
/// the page that creates Payments and shows Notifications stays on localhost.
/// </summary>
internal sealed class TunnelGuard(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        HttpRequest request = context.Request;
        bool isLocal = request.Host.Host is "localhost" or "127.0.0.1" or "[::1]" && !request.Headers.ContainsKey("Cf-Ray");
        if (isLocal || request.Path == SamplePaths.Webhook || request.Path == SamplePaths.Return)
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }
}
