namespace Jiper.Comgate.Tests;

/// <summary>
/// A primary HTTP handler that records requests and answers with a canned response.
/// </summary>
internal sealed class FakeHttpMessageHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<RecordedRequest> Requests { get; } = [];

    public RecordedRequest SingleRequest => Assert.Single(Requests);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string? body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new RecordedRequest(
            request.Method, request.RequestUri, request.Headers.Authorization?.ToString(), request.Headers.Accept.ToString(), body));
        return respond();
    }
}

internal sealed record RecordedRequest(HttpMethod Method, Uri? Uri, string? Authorization, string Accept, string? Body);