using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

/// <summary>
/// An item of the bare array GET <c>/v2.0/singleTransfer/transferId/{transferId}.json</c> returns, with Czech keys.
/// </summary>
internal sealed class TransferPaymentResponse
{
    [JsonPropertyName("typ"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? Type { get; set; }
    [JsonPropertyName("Merchant")] public string? Merchant { get; set; }
    [JsonPropertyName("Datum založení"), JsonConverter(typeof(PragueDateTimeConverter))] public DateTimeOffset? CreatedAt { get; set; }
    [JsonPropertyName("Datum zaplacení"), JsonConverter(typeof(PragueDateTimeConverter))] public DateTimeOffset? PaidAt { get; set; }
    [JsonPropertyName("Datum převodu")] public DateOnly? TransferDate { get; set; }
    [JsonPropertyName("Měsíc fakturace"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public int? BillingMonth { get; set; }
    [JsonPropertyName("ID ComGate")] public string? TransId { get; set; }
    [JsonPropertyName("Metoda")] public string? MethodName { get; set; }
    [JsonPropertyName("Produkt")] public string? ProductName { get; set; }
    [JsonPropertyName("Popis")] public string? Label { get; set; }
    [JsonPropertyName("E-mail plátce")] public string? Email { get; set; }
    [JsonPropertyName("Variabilní symbol plátce")] public string? VariableSymbol { get; set; }
    [JsonPropertyName("Variabilní symbol převodu")] public string? TransferVariableSymbol { get; set; }
    [JsonPropertyName("ID od klienta")] public string? RefId { get; set; }
    [JsonPropertyName("Měna")] public Currency? Currency { get; set; }
    [JsonPropertyName("Potvrzená částka"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? Amount { get; set; }
    [JsonPropertyName("Převedená částka"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? TransferredAmount { get; set; }
    [JsonPropertyName("Poplatek celkem"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? Fee { get; set; }
    [JsonPropertyName("Poplatek mezibankovní"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? InterbankFee { get; set; }
    [JsonPropertyName("Poplatek asociace"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? AssociationFee { get; set; }
    [JsonPropertyName("Poplatek zpracovatel"), JsonConverter(typeof(DecimalCommaConverter))] public decimal? ProcessorFee { get; set; }
    [JsonPropertyName("Typ karty")] public string? CardType { get; set; }

    /// <summary>
    /// Maps the item to a row, or returns <see langword="null"/> and the keys of the required fields that are missing.
    /// </summary>
    public TransferPayment? ToPayment(out IReadOnlyList<string> missing)
    {
        string? transId = WireFormat.NullIfEmpty(TransId);

        List<string> absent = [];
        MissingIf(Type is null, "typ");
        MissingIf(string.IsNullOrEmpty(Merchant), "Merchant");
        MissingIf(CreatedAt is null, "Datum založení");
        MissingIf(TransferDate is null, "Datum převodu");
        MissingIf(transId is null, "ID ComGate");
        MissingIf(Currency is null, "Měna");
        MissingIf(Amount is null, "Potvrzená částka");
        MissingIf(TransferredAmount is null, "Převedená částka");

        missing = absent;
        if (absent.Count > 0)
        {
            return null;
        }

        return new TransferPayment
        {
            Type = Type!.Value,
            Merchant = Merchant!,
            CreatedAt = CreatedAt!.Value,
            PaidAt = PaidAt,
            TransferDate = TransferDate!.Value,
            BillingMonth = BillingMonth,
            TransId = transId!,
            MethodName = WireFormat.NullIfEmpty(MethodName),
            ProductName = WireFormat.NullIfEmpty(ProductName),
            Label = NullIfPlaceholder(Label),
            Email = WireFormat.NullIfEmpty(Email),
            VariableSymbol = NullIfPlaceholder(VariableSymbol),
            TransferVariableSymbol = WireFormat.NullIfEmpty(TransferVariableSymbol),
            RefId = WireFormat.NullIfEmpty(RefId),
            Currency = Currency!.Value,
            Amount = Amount!.Value,
            TransferredAmount = TransferredAmount!.Value,
            Fee = Fee,
            InterbankFee = InterbankFee,
            AssociationFee = AssociationFee,
            ProcessorFee = ProcessorFee,
            CardType = WireFormat.NullIfEmpty(CardType),
        };

        void MissingIf(bool isMissing, string key)
        {
            if (isMissing)
            {
                absent.Add(key);
            }
        }
    }

    /// <summary>
    /// Returns <see langword="null"/> for a value ComGate sent empty or as <c>-</c>, which it uses on refund rows.
    /// </summary>
    private static string? NullIfPlaceholder(string? value)
    {
        return WireFormat.NullIfEmpty(value) is { } text && text.Trim() != "-" ? text : null;
    }
}
