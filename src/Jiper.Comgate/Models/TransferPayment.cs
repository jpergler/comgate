namespace Jiper.Comgate.Models;

/// <summary>
/// One row of a Transfer, a row of the Transfer detail (GET <c>/v2.0/singleTransfer/transferId/{transferId}.json</c>):
/// a Payment, a refund, or a fee ComGate charged, such as the monthly gateway fee.
/// </summary>
/// <remarks>
/// <para>
/// ComGate sends the row with Czech keys; each property names the key it comes from. Amounts are in major units
/// and fees can be negative.
/// </para>
/// <para>
/// Only <see cref="Type"/> is guaranteed. ComGate's documentation describes Payment rows, but other row types leave
/// out values that don't apply to them: a fee row has no Payment, so its <see cref="TransId"/> is
/// <see langword="null"/>. Every other value is <see langword="null"/> when ComGate sends it empty or not at all,
/// and so are <see cref="Label"/> and <see cref="VariableSymbol"/> when ComGate sends <c>-</c>, as it does on
/// refund rows.
/// </para>
/// </remarks>
public sealed record TransferPayment
{
    /// <summary>
    /// The type of the row as ComGate sends it (<c>typ</c>): <c>1</c> for a Payment, <c>2</c> for a refund; fee rows
    /// come with other values.
    /// </summary>
    public required int Type { get; init; }

    /// <summary>The e-shop's identifier in ComGate (<c>Merchant</c>).</summary>
    public string? Merchant { get; init; }

    /// <summary>When the Payment was created (<c>Datum založení</c>, received in Europe/Prague time).</summary>
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the Payment was paid (<c>Datum zaplacení</c>, received in Europe/Prague time).</summary>
    public DateTimeOffset? PaidAt { get; init; }

    /// <summary>The day of the Transfer (<c>Datum převodu</c>).</summary>
    public DateOnly? TransferDate { get; init; }

    /// <summary>The billing month of the Payment (<c>Měsíc fakturace</c>).</summary>
    public int? BillingMonth { get; init; }

    /// <summary>
    /// ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c> (<c>ID ComGate</c>), or <see langword="null"/>
    /// on a row that has no Payment of its own, such as a fee row.
    /// </summary>
    public string? TransId { get; init; }

    /// <summary>
    /// The Payment method the payer used, as a localized label such as <c>Card payment</c> rather than a
    /// method code (<c>Metoda</c>).
    /// </summary>
    public string? MethodName { get; init; }

    /// <summary>The product identifier given when the Payment was created (<c>Produkt</c>).</summary>
    public string? ProductName { get; init; }

    /// <summary>The short description of the product given when the Payment was created (<c>Popis</c>).</summary>
    public string? Label { get; init; }

    /// <summary>The payer's email (<c>E-mail plátce</c>).</summary>
    public string? Email { get; init; }

    /// <summary>The variable symbol of the Payment (<c>Variabilní symbol plátce</c>).</summary>
    public string? VariableSymbol { get; init; }

    /// <summary>The variable symbol of the Transfer (<c>Variabilní symbol převodu</c>).</summary>
    public string? TransferVariableSymbol { get; init; }

    /// <summary>The merchant's reference given when the Payment was created (<c>ID od klienta</c>).</summary>
    public string? RefId { get; init; }

    /// <summary>The currency of the Amounts and fees (<c>Měna</c>).</summary>
    public Currency? Currency { get; init; }

    /// <summary>The confirmed Amount of the Payment (<c>Potvrzená částka</c>).</summary>
    public decimal? Amount { get; init; }

    /// <summary>The Amount sent to the merchant's account, usually less the fee (<c>Převedená částka</c>).</summary>
    public decimal? TransferredAmount { get; init; }

    /// <summary>The total fee: interbank, association and processor fee together (<c>Poplatek celkem</c>).</summary>
    public decimal? Fee { get; init; }

    /// <summary>The fee received by the card issuer (<c>Poplatek mezibankovní</c>).</summary>
    public decimal? InterbankFee { get; init; }

    /// <summary>The fee received by the card association (<c>Poplatek asociace</c>).</summary>
    public decimal? AssociationFee { get; init; }

    /// <summary>The fee charged by the processor (<c>Poplatek zpracovatel</c>).</summary>
    public decimal? ProcessorFee { get; init; }

    /// <summary>The type of the payer's card as ComGate sends it, e.g. <c>EU_UNREGULATED</c> (<c>Typ karty</c>).</summary>
    public string? CardType { get; init; }
}