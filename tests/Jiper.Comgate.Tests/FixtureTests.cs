using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Every response in <c>Fixtures/</c> (real ComGate responses, anonymised) must read. See <c>Fixtures/README.md</c>.
/// </summary>
public sealed class FixtureTests
{
    public static TheoryData<string> TransferListFixtures => Fixtures("TransferList");

    public static TheoryData<string> TransferDetailFixtures => Fixtures("TransferDetail");

    [Theory]
    [MemberData(nameof(TransferListFixtures))]
    public async Task TransferListReads(string fixture)
    {
        using ComgateTestHost host = new(() => Respond("TransferList", fixture));

        IReadOnlyList<Transfer> transfers = await host.Client.GetTransferListAsync(
            new DateOnly(2023, 1, 25), TestContext.Current.CancellationToken);

        Assert.NotEmpty(transfers);
    }

    [Theory]
    [MemberData(nameof(TransferDetailFixtures))]
    public async Task TransferDetailReads(string fixture)
    {
        using ComgateTestHost host = new(() => Respond("TransferDetail", fixture));

        IReadOnlyList<TransferPayment> rows = await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken);

        Assert.NotEmpty(rows);
    }

    [Fact]
    public void NotificationReads()
    {
        string body = File.ReadAllText(Path.Combine(Directory("Notification"), "paid-test-mode.json"));

        ComgateNotification notification = ComgateNotification.Parse(body, "application/json");

        Assert.Equal("AB12-CD34-EF56", notification.TransId);
        Assert.Equal("123456", notification.Merchant);
        Assert.Equal(PaymentStatus.Paid, notification.Status);
        Assert.True(notification.IsTest);
        Assert.Equal(11m, notification.Amount);
        Assert.Equal(Currency.CZK, notification.Currency);
        Assert.Equal(new PaymentMethod("APPLEPAY"), notification.Method);
        Assert.Equal("jan.novak@example.com", notification.Email);
        Assert.Equal("Jan Novák", notification.PayerFullName);
        Assert.Equal("0123456789", notification.VariableSymbol);
        Assert.Null(notification.ProductName);
        Assert.Null(notification.ErrorReason);
        Assert.True(notification.VerifySecret(new ComgateOptions { Secret = "gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y" }));
    }

    /// <summary>Reads a fixture as the body of a 200 response.</summary>
    public static HttpResponseMessage Respond(string endpoint, string fixture)
    {
        return CannedResponses.Json(HttpStatusCode.OK, File.ReadAllText(Path.Combine(Directory(endpoint), fixture)));
    }

    private static TheoryData<string> Fixtures(string endpoint)
    {
        return new TheoryData<string>(
            System.IO.Directory.GetFiles(Directory(endpoint), "*.json").Select(Path.GetFileName).Order()!);
    }

    private static string Directory(string endpoint)
    {
        return Path.Combine(AppContext.BaseDirectory, "Fixtures", endpoint);
    }
}
