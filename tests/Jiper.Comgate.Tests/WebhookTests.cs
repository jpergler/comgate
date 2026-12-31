using System.Net;
using System.Text;

using Jiper.Comgate.Models;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Seam C: the Webhook endpoint on an in-memory ASP.NET Core test server.
/// </summary>
public sealed class WebhookTests
{
    private const string Path = "/comgate/notification";
    private const string SkPath = "/comgate/sk/notification";

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-8")]
    [InlineData(null)]
    public async Task ValidJsonNotificationGets200AndReachesHandler(string? contentType)
    {
        List<ComgateNotification> received = [];
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(Path, (notification, _) =>
        {
            received.Add(notification);
            return Task.CompletedTask;
        }));

        using HttpResponseMessage response = await host.PostAsync(
            Path, WebhookTestHost.NotificationJson(WebhookTestHost.DefaultSecret), contentType);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ComgateNotification notification = Assert.Single(received);
        Assert.Equal(ComgateNotification.ParseJson(WebhookTestHost.NotificationJson(WebhookTestHost.DefaultSecret)), notification);
        Assert.Equal(CannedResponses.TransId, notification.TransId);
        Assert.Equal(PaymentStatus.Paid, notification.Status);
        Assert.Equal(100.00m, notification.Amount);
    }

    [Theory]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("application/x-www-form-urlencoded; charset=UTF-8")]
    public async Task ValidFormNotificationGets200AndReachesHandler(string contentType)
    {
        List<ComgateNotification> received = [];
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(Path, (notification, _) =>
        {
            received.Add(notification);
            return Task.CompletedTask;
        }));

        using HttpResponseMessage response = await host.PostAsync(
            Path, WebhookTestHost.NotificationForm(WebhookTestHost.DefaultSecret), contentType);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ComgateNotification.ParseForm(WebhookTestHost.NotificationForm(WebhookTestHost.DefaultSecret)), Assert.Single(received));
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("")]
    [InlineData(WebhookTestHost.SkSecret)]
    public async Task WrongSecretGets401WithoutInvokingHandler(string secret)
    {
        int calls = 0;
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(Path, (_, _) =>
        {
            calls++;
            return Task.CompletedTask;
        }));

        using HttpResponseMessage response = await host.PostJsonAsync(Path, secret);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData(Path, WebhookTestHost.DefaultSecret, WebhookTestHost.SkMerchant)]
    [InlineData(SkPath, WebhookTestHost.SkSecret, WebhookTestHost.DefaultMerchant)]
    public async Task AnotherMerchantGets401WithoutInvokingHandler(string path, string secret, string merchant)
    {
        int calls = 0;
        Task Handler(ComgateNotification notification, CancellationToken cancellationToken)
        {
            calls++;
            return Task.CompletedTask;
        }

        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app =>
        {
            app.MapComgateWebhook(Path, Handler);
            app.MapComgateWebhook(SkPath, WebhookTestHost.SkKey, Handler);
        });

        using HttpResponseMessage response = await host.PostJsonAsync(path, secret, merchant);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("not json", "application/json")]
    [InlineData("{\"transId\":\"AB12-CD34-EF56\"}", "application/json")]
    [InlineData("transId=AB12-CD34-EF56&status=PAID", "application/x-www-form-urlencoded")]
    public async Task MalformedBodyGets400WithoutInvokingHandler(string body, string? contentType)
    {
        int calls = 0;
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(Path, (_, _) =>
        {
            calls++;
            return Task.CompletedTask;
        }));

        using HttpResponseMessage response = await host.PostAsync(Path, body, contentType);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, calls);
    }

    [Theory]
    [InlineData("wrong-secret", WebhookTestHost.DefaultMerchant, "PAID", "the secret doesn't match")]
    [InlineData(WebhookTestHost.DefaultSecret, WebhookTestHost.SkMerchant, "PAID", "it is for merchant 300000, the account is 123456")]
    [InlineData(WebhookTestHost.DefaultSecret, WebhookTestHost.DefaultMerchant, "", "has no 'status'")]
    public async Task RejectionIsLoggedWithTransIdAndReasonButNoSecret(string secret, string merchant, string status, string reason)
    {
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(
            app => app.MapComgateWebhook(Path, static (_, _) => Task.CompletedTask));

        string body = WebhookTestHost.NotificationJson(secret, merchant)
            .Replace("\"PAID\"", $"\"{status}\"", StringComparison.Ordinal);
        using HttpResponseMessage response = await host.PostAsync(Path, body, "application/json");

        string message = Assert.Single(host.Log.Messages);
        Assert.StartsWith("Warning: ", message, StringComparison.Ordinal);
        Assert.Contains(CannedResponses.TransId, message, StringComparison.Ordinal);
        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnlyPostIsMapped()
    {
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(
            app => app.MapComgateWebhook(Path, static (_, _) => Task.CompletedTask));

        using HttpResponseMessage response = await host.Client.GetAsync(Path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task HandlerFailurePropagatesSoComgateRetries()
    {
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(
            app => app.MapComgateWebhook(Path, static (_, _) => throw new InvalidOperationException("Order store is down.")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => host.PostJsonAsync(Path));
    }

    [Fact]
    public async Task HandlerTakesDefaultClientToRecheckStatus()
    {
        List<PaymentStatus?> statuses = [];
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(
            Path,
            async (notification, comgate, cancellationToken) =>
                statuses.Add((await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken)).Status)));

        using HttpResponseMessage response = await host.PostJsonAsync(Path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([PaymentStatus.Paid], statuses);
        Assert.Equal(
            new Uri($"https://payments.comgate.cz/v2.0/payment/transId/{CannedResponses.TransId}.json"),
            host.DefaultHandler.SingleRequest.Uri);
        Assert.Empty(host.SkHandler.Requests);
    }

    [Fact]
    public async Task HandlerTakesTwoServices()
    {
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(
            Path,
            static (ComgateNotification notification, IComgateClient comgate, Recorder recorder, CancellationToken _) =>
            {
                recorder.Calls.Add(comgate);
                recorder.Calls.Add(notification);
                return Task.CompletedTask;
            }));

        using HttpResponseMessage response = await host.PostJsonAsync(Path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Recorder recorder = GetRecorder(host);
        Assert.Collection(
            recorder.Calls,
            static comgate => Assert.IsType<IComgateClient>(comgate, exactMatch: false),
            static notification => Assert.IsType<ComgateNotification>(notification));
    }

    [Fact]
    public async Task KeyedWebhookVerifiesAgainstKeyedSecretAndResolvesKeyedClient()
    {
        int calls = 0;
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(
            SkPath,
            WebhookTestHost.SkKey,
            async (notification, comgate, cancellationToken) =>
            {
                calls++;
                await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
            }));

        using HttpResponseMessage defaultSecret = await host.PostJsonAsync(SkPath, WebhookTestHost.DefaultSecret);
        using HttpResponseMessage skSecret = await host.PostJsonAsync(SkPath, WebhookTestHost.SkSecret, WebhookTestHost.SkMerchant);

        Assert.Equal(HttpStatusCode.Unauthorized, defaultSecret.StatusCode);
        Assert.Equal(HttpStatusCode.OK, skSecret.StatusCode);
        Assert.Equal(1, calls);
        Assert.Equal(
            "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("300000:" + WebhookTestHost.SkSecret)),
            host.SkHandler.SingleRequest.Authorization);
        Assert.Empty(host.DefaultHandler.Requests);
    }

    [Fact]
    public async Task KeyedWebhookResolvesKeyedClientAmongOtherServices()
    {
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app => app.MapComgateWebhook(
            SkPath,
            WebhookTestHost.SkKey,
            static async (ComgateNotification notification, Recorder recorder, IComgateClient comgate, CancellationToken cancellationToken) =>
            {
                recorder.Calls.Add(notification);
                await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
            }));

        using HttpResponseMessage response = await host.PostJsonAsync(SkPath, WebhookTestHost.SkSecret, WebhookTestHost.SkMerchant);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(GetRecorder(host).Calls);
        Assert.Single(host.SkHandler.Requests);
        Assert.Empty(host.DefaultHandler.Requests);
    }

    [Fact]
    public async Task DefaultAndKeyedWebhooksSitSideBySide()
    {
        List<string> received = [];
        await using WebhookTestHost host = await WebhookTestHost.StartAsync(app =>
        {
            app.MapComgateWebhook(Path, (_, _) =>
            {
                received.Add("default");
                return Task.CompletedTask;
            });
            app.MapComgateWebhook(SkPath, WebhookTestHost.SkKey, (_, _) =>
            {
                received.Add("sk");
                return Task.CompletedTask;
            });
        });

        using HttpResponseMessage toDefault = await host.PostJsonAsync(Path, WebhookTestHost.DefaultSecret);
        using HttpResponseMessage toSk = await host.PostJsonAsync(SkPath, WebhookTestHost.SkSecret, WebhookTestHost.SkMerchant);
        using HttpResponseMessage skToDefault = await host.PostJsonAsync(Path, WebhookTestHost.SkSecret);

        Assert.Equal(HttpStatusCode.OK, toDefault.StatusCode);
        Assert.Equal(HttpStatusCode.OK, toSk.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, skToDefault.StatusCode);
        Assert.Equal(["default", "sk"], received);
    }

    [Fact]
    public void EmptyKeyIsRejected()
    {
        WebApplication app = WebApplication.CreateSlimBuilder().Build();

        Assert.Throws<ArgumentException>(() => app.MapComgateWebhook(Path, "", static (_, _) => Task.CompletedTask));
    }

    private static Recorder GetRecorder(WebhookTestHost host)
    {
        return host.Services.GetRequiredService<Recorder>();
    }
}
