using Jiper.Comgate.Models;
using Jiper.Comgate.Sample;

namespace Jiper.Comgate.Tests;

/// <summary>
/// What the sample app shows of a Notification. Its anonymised bodies become public test fixtures, so nothing secret
/// or personal may get through.
/// </summary>
public sealed class SampleInspectedNotificationTests
{
    private const string JsonBody = """
        {"transId":"ZZ98-YY76-XX54","merchant":"987654","test":"true","price":"10000","curr":"CZK","label":"Sample",
         "refId":"1","email":"petr@private.cz","full_name":"Petr Novotný","payer_acc":"19-2000/0800","phone":"",
         "newField":"Private","appliedFee":12,"threeDSApplied":true,"fee":null,"nested":{"a":"Private"},
         "secret":"real-secret","status":"PAID"}
        """;

    private const string FormBody =
        "transId=ZZ98-YY76-XX54&merchant=987654&test=true&price=10000&curr=CZK&label=Sample&refId=1"
        + "&email=petr%40private.cz&full_name=Petr+Novotn%C3%BD&payer_acc=19-2000%2F0800&newField=Private"
        + "&secret=real-secret&status=PAID";

    [Theory]
    [InlineData(JsonBody, "application/json", "JSON")]
    [InlineData(FormBody, "application/x-www-form-urlencoded", "form")]
    public void HidesTheSecretAndPersonalData(string body, string contentType, string format)
    {
        InspectedNotification notification = InspectedNotification.Read(body, contentType);

        Assert.Equal(format, notification.Format);
        Assert.Null(notification.ParseError);
        string shown = string.Join('\n', notification.Fields) + '\n' + Uri.UnescapeDataString(notification.AnonymizedBody!);
        Assert.All(
            ["real-secret", "petr", "Petr", "private", "Private", "Novotn", "2000", "0800"],
            value => Assert.DoesNotContain(value, shown, StringComparison.Ordinal));
        Assert.DoesNotContain("987654", notification.AnonymizedBody, StringComparison.Ordinal);
        Assert.DoesNotContain("ZZ98", notification.AnonymizedBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(JsonBody, "application/json")]
    [InlineData(FormBody, "application/x-www-form-urlencoded")]
    public void AnonymizedBodyKeepsTheFieldsAndStillParses(string body, string contentType)
    {
        InspectedNotification notification = InspectedNotification.Read(body, contentType);
        InspectedNotification anonymized = InspectedNotification.Read(notification.AnonymizedBody!, contentType);

        Assert.Equal(
            notification.Fields.Select(static field => (field.Name, field.Type)),
            anonymized.Fields.Select(static field => (field.Name, field.Type)));
        Assert.Equal(PaymentStatus.Paid, ComgateNotification.Parse(notification.AnonymizedBody!, contentType).Status);
    }

    [Fact]
    public void TellsWhichFieldsTheLibraryReads()
    {
        InspectedNotification notification = InspectedNotification.Read(JsonBody, "application/json");

        Dictionary<string, bool?> read = notification.Fields.ToDictionary(static field => field.Name, static field => field.IsRead);
        Assert.True(read["transId"]);
        Assert.True(read["email"]);
        Assert.True(read["secret"]);
        Assert.False(read["newField"]);
        Assert.False(read["payer_acc"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a body")]
    [InlineData("{not json")]
    [InlineData("""{"transId":"a","transId":"b"}""")]
    public void UnreadableBodyIsReportedWithoutItsContent(string body)
    {
        InspectedNotification notification = InspectedNotification.Read(body, "application/json");

        Assert.NotNull(notification.ParseError);
        Assert.Empty(notification.Fields);
        Assert.Null(notification.AnonymizedBody);
    }
}
