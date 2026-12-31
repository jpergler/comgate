using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Seam C: a Webhook mapped with <c>MapComgateWebhook</c> on an in-memory ASP.NET Core test server, with a default
/// and a keyed (<c>sk</c>) account whose clients answer from fake primary handlers.
/// </summary>
internal sealed class WebhookTestHost : IAsyncDisposable
{
    public const string DefaultMerchant = "123456";
    public const string DefaultSecret = "default-secret";
    public const string SkKey = "sk";
    public const string SkMerchant = "300000";
    public const string SkSecret = "sk-secret";

    private readonly WebApplication _app;

    private WebhookTestHost(WebApplication app, WebhookLog log)
    {
        _app = app;
        Log = log;
    }

    public HttpClient Client { get; private set; } = null!;

    public WebhookLog Log { get; }

    public IServiceProvider Services => _app.Services;

    public FakeHttpMessageHandler DefaultHandler { get; } = new(() => CannedResponses.PaymentStatus());

    public FakeHttpMessageHandler SkHandler { get; } = new(() => CannedResponses.PaymentStatus());

    public static async Task<WebhookTestHost> StartAsync(Action<WebApplication> mapEndpoints)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();

        WebhookTestHost? host = null;
        WebhookLog logs = new();
        builder.Services.AddComgate(static options =>
            {
                options.Merchant = DefaultMerchant;
                options.Secret = DefaultSecret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => host!.DefaultHandler);
        builder.Services.AddComgate(SkKey, static options =>
            {
                options.Merchant = SkMerchant;
                options.Secret = SkSecret;
                options.TestMode = true;
            })
            .ConfigurePrimaryHttpMessageHandler(() => host!.SkHandler);
        builder.Services.AddSingleton<Recorder>();
        builder.Logging.AddProvider(logs);

        WebApplication app = builder.Build();
        mapEndpoints(app);
        host = new WebhookTestHost(app, logs);
        await app.StartAsync(TestContext.Current.CancellationToken);
        host.Client = app.GetTestClient();
        return host;
    }

    public Task<HttpResponseMessage> PostJsonAsync(string path, string secret = DefaultSecret, string merchant = DefaultMerchant)
    {
        return PostAsync(path, NotificationJson(secret, merchant), "application/json");
    }

    public Task<HttpResponseMessage> PostAsync(string path, string body, string? contentType)
    {
        StringContent content = new(body);
        content.Headers.ContentType = contentType is null ? null : System.Net.Http.Headers.MediaTypeHeaderValue.Parse(contentType);
        return Client.PostAsync(path, content, TestContext.Current.CancellationToken);
    }

    public static string NotificationJson(string secret, string merchant = DefaultMerchant)
    {
        return $$"""
            {"transId":"{{CannedResponses.TransId}}","merchant":"{{merchant}}","test":"false","price":"10000","curr":"CZK",
             "label":"Beatles - Help","refId":"2010102600","method":"CARD","email":"info@customer.com",
             "secret":"{{secret}}","status":"PAID"}
            """;
    }

    public static string NotificationForm(string secret)
    {
        return $"transId={CannedResponses.TransId}&merchant={DefaultMerchant}&test=false&price=10000&curr=CZK&label=Beatles+-+Help"
            + $"&refId=2010102600&method=CARD&email=info%40customer.com&secret={Uri.EscapeDataString(secret)}&status=PAID";
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}

/// <summary>A singleton the handlers under test write to, so tests can see what they received.</summary>
internal sealed class Recorder
{
    public List<object> Calls { get; } = [];
}

/// <summary>What the Webhook logged, as <c>level: message</c>.</summary>
internal sealed class WebhookLog : ILoggerProvider, ILogger
{
    private readonly List<string> _messages = [];

    public IReadOnlyList<string> Messages => _messages;

    public ILogger CreateLogger(string categoryName)
    {
        return categoryName == "Jiper.Comgate.AspNetCore.ComgateWebhook" ? this : NullLogger.Instance;
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        _messages.Add($"{logLevel}: {formatter(state, exception)}");
    }

    public void Dispose()
    {
    }
}
