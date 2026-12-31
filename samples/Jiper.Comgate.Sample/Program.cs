using Jiper.Comgate;
using Jiper.Comgate.Models;
using Jiper.Comgate.Sample;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

IConfigurationSection comgateSection = builder.Configuration.GetSection("Comgate");
if (string.IsNullOrWhiteSpace(comgateSection["Merchant"]) || string.IsNullOrWhiteSpace(comgateSection["Secret"]))
{
    Console.Error.WriteLine("""
        Set the e-shop connection to test with (in samples/Jiper.Comgate.Sample), then start again:

          dotnet user-secrets set Comgate:Merchant <merchant>
          dotnet user-secrets set Comgate:Secret <secret>

        Use a connection made for testing, not the production one: its result URL has to point to this app.
        """);
    return 1;
}

// Test mode is fixed here, whatever the configuration says: this app must never create a real Payment.
builder.Services.AddComgate(options =>
{
    comgateSection.Bind(options);
    options.TestMode = true;
});
builder.Services.AddSingleton<LocalAddress>();
builder.Services.AddSingleton<SampleStore>();
builder.Services.AddSingleton<CloudflareTunnel>();
builder.Services.AddHostedService(static services => services.GetRequiredService<CloudflareTunnel>());
builder.Services.AddRazorPages();
builder.WebHost.ConfigureKestrel(static kestrel => kestrel.Limits.MaxRequestBodySize = 64 * 1024);

WebApplication app = builder.Build();

app.UseMiddleware<TunnelGuard>();
app.UseMiddleware<NotificationCapture>();

// The Webhook under test. A Notification is only a hint, so the handler asks ComGate for the status.
app.MapComgateWebhook(
    SamplePaths.Webhook,
    static async (ComgateNotification notification, IComgateClient comgate, SampleStore store, CancellationToken cancellationToken) =>
        store.SetStatus(await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken)));

// The payer comes back from the gateway through the tunnel; the page itself is only on localhost.
app.MapGet(SamplePaths.Return, static (LocalAddress local) => Results.Redirect(local.Url));
app.MapRazorPages();

await app.RunAsync();
return 0;
