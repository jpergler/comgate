using System.Net;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Tests;

public sealed class TransferDetailTests
{
    [Theory]
    [InlineData("true", "?test=true")]
    [InlineData("false", "?test=false")]
    public async Task SendsGetToTransferIdPathWithTestMode(string testMode, string expectedQuery)
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(), testMode);

        await host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken);

        RecordedRequest request = host.Handler.SingleRequest;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri("https://payments.comgate.cz/v2.0/singleTransfer/transferId/1234567.json" + expectedQuery), request.Uri);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task MapsEveryCzechKey()
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail());

        IReadOnlyList<TransferPayment> rows = await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken);

        Assert.Equal(
            new TransferPayment
            {
                Type = 1,
                Merchant = "123456",
                CreatedAt = new DateTimeOffset(2023, 1, 6, 14, 11, 30, TimeSpan.FromHours(1)),
                PaidAt = new DateTimeOffset(2023, 1, 6, 14, 21, 30, TimeSpan.FromHours(1)),
                TransferDate = new DateOnly(2023, 1, 10),
                BillingMonth = null,
                TransId = CannedResponses.TransId,
                MethodName = "Card payment",
                ProductName = null,
                Label = "description eshop payment",
                Email = "name.lastname@email.cz",
                VariableSymbol = "123456789",
                TransferVariableSymbol = "987654321",
                RefId = "1234",
                Currency = Currency.EUR,
                Amount = 10.00m,
                TransferredAmount = 9.65m,
                Fee = 0.35m,
                InterbankFee = 0.25m,
                AssociationFee = 0.25m,
                ProcessorFee = -0.15m,
                CardType = "EU_UNREGULATED",
            },
            Assert.Single(rows));
    }

    [Theory]
    [InlineData("\"-0,15\"", -0.15)]
    [InlineData("\"0,00\"", 0.0)]
    [InlineData("\"1234,5\"", 1234.5)]
    [InlineData("\"-12.30\"", -12.30)]
    [InlineData("-0.15", -0.15)]
    [InlineData("\"\"", null)]
    [InlineData("null", null)]
    public async Task ParsesCommaDecimal(string wire, double? expected)
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(processorFee: wire));

        IReadOnlyList<TransferPayment> rows = await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken);

        Assert.Equal(expected is { } value ? (decimal)value : null, Assert.Single(rows).ProcessorFee);
    }

    [Theory]
    [InlineData("2023-01-06 14:11:30", 1)] // winter time (CET)
    [InlineData("2023-07-06 14:11:30", 2)] // summer time (CEST)
    [InlineData("2023-03-26 01:59:59", 1)] // just before summer time starts
    [InlineData("2023-03-26 03:00:00", 2)] // just after summer time starts
    [InlineData("2023-10-29 01:59:59", 2)] // just before summer time ends
    [InlineData("2023-10-29 03:00:00", 1)] // just after summer time ends
    public async Task ReadsTimestampsInPragueTime(string wire, int expectedOffsetHours)
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(createdAt: wire, paidAt: $"\"{wire}\""));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        DateTime local = DateTime.ParseExact(wire, "yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        DateTimeOffset expected = new(local, TimeSpan.FromHours(expectedOffsetHours));
        Assert.Equal(expected, row.CreatedAt);
        Assert.Equal(expected.Offset, row.CreatedAt!.Value.Offset);
        Assert.Equal(expected, row.PaidAt);
        Assert.Equal(expected.Offset, row.PaidAt!.Value.Offset);
    }

    [Theory]
    [InlineData("2018-12-03 0:11:00", "2018-12-03T00:11:00+01:00")] // winter time (CET)
    [InlineData("2023-07-06 9:05:30", "2023-07-06T09:05:30+02:00")] // summer time (CEST)
    public async Task ReadsTimestampsWithSingleDigitHour(string wire, string expectedIso)
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(createdAt: wire, paidAt: $"\"{wire}\""));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        DateTimeOffset expected = DateTimeOffset.Parse(expectedIso, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(expected, row.CreatedAt);
        Assert.Equal(expected.Offset, row.CreatedAt!.Value.Offset);
        Assert.Equal(expected, row.PaidAt);
        Assert.Equal(expected.Offset, row.PaidAt!.Value.Offset);
    }

    [Fact]
    public async Task ReadsNullableFields()
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(paidAt: "null", billingMonth: "202301", product: "\"SKU-1\""));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        Assert.Null(row.PaidAt);
        Assert.Equal(202301, row.BillingMonth);
        Assert.Equal("SKU-1", row.ProductName);
    }

    [Fact]
    public async Task EmptyArrayIsEmptyList()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, "[]"));

        Assert.Empty(await host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task EnvelopeInsteadOfArrayThrowsWithCode()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """{"code":1400,"message":"Transfer not found"}"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.Equal(ComgateErrorCode.BadRequest, exception.Code);
        Assert.Equal("Transfer not found", exception.ComgateMessage);
    }

    [Theory]
    [InlineData("2023-01-06")]
    [InlineData("06.01.2023 14:11:30")]
    public async Task UnreadableTimestampThrows(string createdAt)
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(createdAt: createdAt));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.NotNull(exception.InnerException);
    }

    [Fact]
    public async Task UnreadableAmountThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.TransferDetail(processorFee: "\"1.234,56\""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.NotNull(exception.InnerException);
    }

    [Fact]
    public async Task RowWithOnlyTypReads()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """[{"typ":"3"}]"""));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        Assert.Equal(new TransferPayment { Type = 3 }, row);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("null")]
    public async Task EmptyOptionalValuesReadAsNull(string wire)
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            $$"""
            [{"typ":3,"Merchant":{{wire}},"Datum založení":{{wire}},"Datum převodu":{{wire}},"ID ComGate":{{wire}},
              "Měna":{{wire}},"Potvrzená částka":{{wire}},"Převedená částka":{{wire}}}]
            """));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        Assert.Equal(new TransferPayment { Type = 3 }, row);
    }

    [Fact]
    public async Task ReadsFeeRowAsProductionSendsIt()
    {
        // A fee row has no Payment of its own, so ComGate sends "ID ComGate": null (SP-78).
        using ComgateTestHost host = new(() => FixtureTests.Respond("TransferDetail", "fee-production-reconstructed.json"));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        Assert.Equal(3, row.Type);
        Assert.Null(row.TransId);
        Assert.Equal("Poplatek - provoz brány 202610", row.ProductName);
        Assert.Null(row.Email);
        Assert.Null(row.PaidAt);
        Assert.Equal(-490m, row.TransferredAmount);
    }

    [Fact]
    public async Task ReadsPaymentRefundAndFeeRowsTogether()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            """
            [
              {"typ":1,"ID ComGate":"AB12-CD34-EF56","Měna":"CZK","Potvrzená částka":"100","Převedená částka":"98"},
              {"typ":2,"ID ComGate":"TYY7-ZCI2-YQDF","Měna":"CZK","Potvrzená částka":"-50","Převedená částka":"-50"},
              {"typ":3,"ID ComGate":null,"Produkt":"Poplatek - provoz brány 202610","Měna":"CZK","Převedená částka":"-490"}
            ]
            """));

        IReadOnlyList<TransferPayment> rows = await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], rows.Select(row => row.Type));
        Assert.Equal(["AB12-CD34-EF56", "TYY7-ZCI2-YQDF", null], rows.Select(row => row.TransId));
    }

    [Fact]
    public async Task RowWithoutTypThrowsWithIndex()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            """[{"typ":1},{"Merchant":"123456","E-mail plátce":"payer@example.com"}]"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.Equal("ComGate returned Transfer row 1 (typ missing) without typ.", exception.Message);
    }

    [Theory]
    [InlineData("Datum založení", "\"06.01.2023 14:11:30\"")]
    [InlineData("Datum převodu", "\"10.01.2023\"")]
    [InlineData("Měna", "42")]
    [InlineData("Převedená částka", "\"1.234,56\"")]
    [InlineData("Měsíc fakturace", "\"říjen\"")]
    public async Task InvalidFieldThrowsNamingFieldIndexAndTyp(string key, string wire)
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(
            HttpStatusCode.OK,
            $$"""
            [
              {"typ":1},
              {"typ":"3","Popis":"Secret label","E-mail plátce":"payer@example.com","Variabilní symbol plátce":"987654","{{key}}":{{wire}}}
            ]
            """));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.Equal($"ComGate returned Transfer row 1 (typ '3') with an invalid '{key}'.", exception.Message);
        Assert.NotNull(exception.InnerException);
        Assert.DoesNotContain("payer@example.com", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret label", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("987654", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidTypThrows()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """[{"typ":"fee"}]"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.Equal("ComGate returned Transfer row 0 (typ 'fee') with an invalid 'typ'.", exception.Message);
    }

    [Fact]
    public async Task NonObjectRowThrowsWithIndex()
    {
        using ComgateTestHost host = new(() => CannedResponses.Json(HttpStatusCode.OK, """[{"typ":1},null]"""));

        ComgateException exception = await Assert.ThrowsAsync<ComgateException>(
            () => host.Client.GetTransferDetailAsync(1234567, TestContext.Current.CancellationToken));

        Assert.Equal("ComGate returned Transfer row 1 as Null instead of an object.", exception.Message);
    }

    [Fact]
    public async Task ReadsRefundRowAsTheTestModeSendsIt()
    {
        // As GET ?test=true answered on 2026-12-08: "ID ComGate" instead of the documented "ID Comgate", numbers as
        // strings and "-" for values a refund has none of.
        using ComgateTestHost host = new(() => FixtureTests.Respond("TransferDetail", "refund-test-mode.json"));

        TransferPayment row = Assert.Single(await host.Client.GetTransferDetailAsync(
            1234567, TestContext.Current.CancellationToken));

        Assert.Equal(2, row.Type);
        Assert.Equal("TYY7-ZCI2-YQDF", row.TransId);
        Assert.Equal(201812, row.BillingMonth);
        Assert.Equal(new DateTimeOffset(2018, 11, 27, 7, 44, 0, TimeSpan.FromHours(1)), row.CreatedAt);
        Assert.Null(row.Label);
        Assert.Null(row.VariableSymbol);
        Assert.Equal(-280m, row.Amount);
        Assert.Equal(-282m, row.TransferredAmount);
        Assert.Equal(-2m, row.Fee);
        Assert.Null(row.CardType);
    }
}