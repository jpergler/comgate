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
    /// Maps the item to a row, or returns <see langword="null"/> when a required field is missing.
    /// </summary>
    public TransferPayment? ToPayment()
    {
        if (Type is not { } type || string.IsNullOrEmpty(Merchant) || CreatedAt is not { } createdAt
            || TransferDate is not { } transferDate || string.IsNullOrEmpty(TransId) || Currency is not { } currency
            || Amount is not { } amount || TransferredAmount is not { } transferredAmount)
        {
            return null;
        }

        return new TransferPayment
        {
            Type = type,
            Merchant = Merchant,
            CreatedAt = createdAt,
            PaidAt = PaidAt,
            TransferDate = transferDate,
            BillingMonth = BillingMonth,
            TransId = TransId,
            MethodName = WireFormat.NullIfEmpty(MethodName),
            ProductName = WireFormat.NullIfEmpty(ProductName),
            Label = WireFormat.NullIfPlaceholder(Label),
            Email = WireFormat.NullIfEmpty(Email),
            VariableSymbol = WireFormat.NullIfPlaceholder(VariableSymbol),
            TransferVariableSymbol = WireFormat.NullIfEmpty(TransferVariableSymbol),
            RefId = WireFormat.NullIfEmpty(RefId),
            Currency = currency,
            Amount = amount,
            TransferredAmount = transferredAmount,
            Fee = Fee,
            InterbankFee = InterbankFee,
            AssociationFee = AssociationFee,
            ProcessorFee = ProcessorFee,
            CardType = WireFormat.NullIfEmpty(CardType),
        };
    }
}