using Jiper.Comgate.Models;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Seam B: Notification parsing and secret verification, called directly.
/// </summary>
public sealed class NotificationTests
{
    private const string Secret = "gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y";

    private const string JsonBody = """
        {"transId":"AB12-CD34-EF56","merchant":"123456","test":"false","price":"10000","curr":"CZK",
         "label":"Beatles - Help","refId":"2010102600","method":"CARD","email":"info@customer.com",
         "full_name":"Jan Novak","secret":"gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y","status":"PAID"}
        """;

    private const string FormBody =
        "transId=AB12-CD34-EF56&merchant=123456&test=false&price=10000&curr=CZK&label=Beatles+-+Help"
        + "&refId=2010102600&method=CARD&email=info%40customer.com&full_name=Jan%20Novak"
        + "&secret=gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y&status=PAID";

    private static readonly ComgateOptions Account = new() { Merchant = "123456", Secret = Secret, TestMode = false };

    [Fact]
    public void MapsEveryField()
    {
        ComgateNotification notification = ComgateNotification.ParseJson(JsonBody);

        Assert.Equal("AB12-CD34-EF56", notification.TransId);
        Assert.Equal("123456", notification.Merchant);
        Assert.Equal(PaymentStatus.Paid, notification.Status);
        Assert.Equal("PAID", notification.RawStatus);
        Assert.False(notification.IsTest);
        Assert.Equal(100.00m, notification.Amount);
        Assert.Equal(Currency.CZK, notification.Currency);
        Assert.Equal("Beatles - Help", notification.Label);
        Assert.Equal("2010102600", notification.RefId);
        Assert.Equal(new PaymentMethod("CARD"), notification.Method);
        Assert.Equal("info@customer.com", notification.Email);
        Assert.Equal("Jan Novak", notification.PayerFullName);
        Assert.Null(notification.Phone);
        Assert.Null(notification.ErrorReason);
    }

    [Fact]
    public void JsonAndFormBodiesParseToEqualNotifications()
    {
        Assert.Equal(ComgateNotification.ParseJson(JsonBody), ComgateNotification.ParseForm(FormBody));
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-8")]
    [InlineData(null)]
    public void ParseReadsJsonByContentTypeOrShape(string? contentType)
    {
        Assert.Equal(ComgateNotification.ParseJson(JsonBody), ComgateNotification.Parse(JsonBody, contentType));
    }

    [Theory]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("application/x-www-form-urlencoded; charset=UTF-8")]
    [InlineData(null)]
    public void ParseReadsFormByContentTypeOrShape(string? contentType)
    {
        Assert.Equal(ComgateNotification.ParseForm(FormBody), ComgateNotification.Parse(FormBody, contentType));
    }

    [Theory]
    [InlineData("10000", "false", "PENDING", 100.00, false, PaymentStatus.Pending)]
    [InlineData("1", "true", "CANCELLED", 0.01, true, PaymentStatus.Cancelled)]
    [InlineData("0", "false", "AUTHORIZED", 0, false, PaymentStatus.Authorized)]
    public void ConvertsStringValues(string price, string test, string status, decimal amount, bool isTest, PaymentStatus expected)
    {
        ComgateNotification notification = ComgateNotification.ParseForm(
            $"transId=T&merchant=1&test={test}&price={price}&curr=EUR&label=L&refId=R&status={status}");

        Assert.Equal(amount, notification.Amount);
        Assert.Equal(isTest, notification.IsTest);
        Assert.Equal(expected, notification.Status);
        Assert.Equal(Currency.EUR, notification.Currency);
    }

    [Fact]
    public void UnknownStatusAndMethodDoNotThrow()
    {
        ComgateNotification notification = ComgateNotification.ParseJson(
            JsonBody.Replace("\"PAID\"", "\"REFUNDED\"", StringComparison.Ordinal)
                .Replace("\"CARD\"", "\"NEW_METHOD_2030\"", StringComparison.Ordinal));

        Assert.Null(notification.Status);
        Assert.Equal("REFUNDED", notification.RawStatus);
        Assert.Equal(new PaymentMethod("NEW_METHOD_2030"), notification.Method);
    }

    [Fact]
    public void UnknownErrorReasonKeepsRawValue()
    {
        ComgateNotification notification = ComgateNotification.ParseForm(FormBody + "&paymentErrorReason=SOMETHING_NEW");

        Assert.Equal(PaymentErrorReason.Unknown, notification.ErrorReason);
        Assert.Equal("SOMETHING_NEW", notification.RawErrorReason);
    }

    [Fact]
    public void AcceptsJsonNumbersAndBooleans()
    {
        ComgateNotification notification = ComgateNotification.ParseJson(
            JsonBody.Replace("\"test\":\"false\"", "\"test\":true", StringComparison.Ordinal)
                .Replace("\"price\":\"10000\"", "\"price\":2550", StringComparison.Ordinal));

        Assert.True(notification.IsTest);
        Assert.Equal(25.50m, notification.Amount);
    }

    [Theory]
    [InlineData("transId")]
    [InlineData("status")]
    [InlineData("test")]
    [InlineData("price")]
    [InlineData("curr")]
    public void MissingRequiredFieldThrowsFormatException(string field)
    {
        string body = string.Join('&', FormBody.Split('&').Where(pair => !pair.StartsWith(field + "=", StringComparison.Ordinal)));

        FormatException exception = Assert.Throws<FormatException>(() => ComgateNotification.ParseForm(body));
        Assert.Contains(field, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatErrorSaysWhichPayment()
    {
        FormatException exception = Assert.Throws<FormatException>(
            () => ComgateNotification.ParseForm(FormBody.Replace("curr=CZK", "curr=XYZ", StringComparison.Ordinal)));

        Assert.Contains("AB12-CD34-EF56", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("AB12%0AForged+log+line")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void FormatErrorLeavesOutInvalidTransId(string transId)
    {
        FormatException exception = Assert.Throws<FormatException>(() => ComgateNotification.ParseForm($"transId={transId}&status=PAID"));

        Assert.DoesNotContain("transId", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("test", "yes")]
    [InlineData("price", "10.00")]
    [InlineData("curr", "XYZ")]
    public void InvalidValueThrowsFormatException(string field, string value)
    {
        string body = FormBody.Replace(
            field + "=" + (field switch { "test" => "false", "price" => "10000", _ => "CZK" }),
            field + "=" + value,
            StringComparison.Ordinal);

        Assert.Throws<FormatException>(() => ComgateNotification.ParseForm(body));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"secret\":\"gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y\",")]
    public void MalformedJsonThrowsWithoutSecret(string body)
    {
        FormatException exception = Assert.Throws<FormatException>(() => ComgateNotification.ParseJson(body));

        Assert.DoesNotContain(Secret, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void SecretNeverAppearsInToStringOrErrors()
    {
        ComgateNotification notification = ComgateNotification.ParseJson(JsonBody);
        FormatException exception = Assert.Throws<FormatException>(
            () => ComgateNotification.ParseForm(FormBody.Replace("curr=CZK", "curr=XYZ", StringComparison.Ordinal)));

        Assert.DoesNotContain(Secret, notification.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(Secret, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void VerifiesConfiguredSecret()
    {
        Assert.True(ComgateNotification.ParseJson(JsonBody).VerifySecret(Account));
        Assert.True(ComgateNotification.ParseForm(FormBody).VerifySecret(Account));
    }

    [Theory]
    [InlineData("&secret=wrong")]
    [InlineData("&secret=gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0Y")]
    [InlineData("&secret=gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y-longer")]
    [InlineData("&secret=")]
    [InlineData("")]
    public void RejectsWrongOrMissingSecret(string secretPair)
    {
        string body = FormBody.Replace("&secret=" + Secret, secretPair, StringComparison.Ordinal);

        Assert.False(ComgateNotification.ParseForm(body).VerifySecret(Account));
    }

    [Fact]
    public void RejectsWhenAccountHasNoSecret()
    {
        ComgateNotification notification = ComgateNotification.ParseForm(FormBody.Replace(Secret, "", StringComparison.Ordinal));

        Assert.False(notification.VerifySecret(new ComgateOptions { Merchant = "123456", TestMode = false }));
    }

    [Fact]
    public void VerifiesAgainstDefaultAndKeyedAccounts()
    {
        ServiceCollection services = new();
        services.AddComgate(static options =>
        {
            options.Merchant = "100000";
            options.Secret = "default-secret";
            options.TestMode = true;
        });
        services.AddComgate("sk", static options =>
        {
            options.Merchant = "300000";
            options.Secret = "sk-secret";
            options.TestMode = true;
        });
        using ServiceProvider provider = services.BuildServiceProvider();
        ComgateOptions defaultAccount = provider.GetRequiredService<IOptions<ComgateOptions>>().Value;
        ComgateOptions skAccount = provider.GetRequiredService<IOptionsMonitor<ComgateOptions>>().Get("sk");

        ComgateNotification forDefault = ComgateNotification.ParseForm(FormBody.Replace(Secret, "default-secret", StringComparison.Ordinal));
        ComgateNotification forSk = ComgateNotification.ParseForm(FormBody.Replace(Secret, "sk-secret", StringComparison.Ordinal));

        Assert.True(forDefault.VerifySecret(defaultAccount));
        Assert.True(forSk.VerifySecret(skAccount));
        Assert.False(forDefault.VerifySecret(skAccount));
        Assert.False(forSk.VerifySecret(defaultAccount));
    }
}
