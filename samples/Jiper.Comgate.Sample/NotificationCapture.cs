namespace Jiper.Comgate.Sample;

/// <summary>
/// Records every request to the Webhook before the library reads it, with the answer the library gave. So a
/// Notification the library rejects is seen too.
/// </summary>
internal sealed class NotificationCapture(RequestDelegate next, SampleStore store)
{
    public async Task InvokeAsync(HttpContext context)
    {
        HttpRequest request = context.Request;
        if (request.Path != SamplePaths.Webhook || !HttpMethods.IsPost(request.Method))
        {
            await next(context);
            return;
        }

        request.EnableBuffering();
        string body;
        using (StreamReader reader = new(request.Body, leaveOpen: true))
        {
            body = await reader.ReadToEndAsync(context.RequestAborted);
        }

        request.Body.Position = 0;
        InspectedNotification notification = InspectedNotification.Read(body, request.ContentType);
        try
        {
            await next(context);
            store.Add(new ReceivedNotification(DateTimeOffset.Now, notification, context.Response.StatusCode, Error: null));
        }
        catch (Exception exception)
        {
            store.Add(new ReceivedNotification(
                DateTimeOffset.Now, notification, StatusCodes.Status500InternalServerError, exception.Message));
            throw;
        }
    }
}
