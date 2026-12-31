namespace Jiper.Comgate.Models;

/// <summary>
/// A Payment and its current status (GET <c>/v2.0/payment/transId/{transId}.json</c>).
/// </summary>
/// <remarks>
/// Optional values ComGate sends empty are <see langword="null"/>.
/// </remarks>
public sealed record PaymentStatusResult
{
    /// <summary>ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c> (<c>transId</c>).</summary>
    public required string TransId { get; init; }

    /// <summary>
    /// The Payment's status (<c>status</c>), or <see langword="null"/> for a value this library doesn't know.
    /// </summary>
    public PaymentStatus? Status { get; init; }

    /// <summary>The status exactly as ComGate sent it (<c>status</c>).</summary>
    public required string RawStatus { get; init; }

    /// <summary>Whether the Payment was created in Test mode (<c>test</c>).</summary>
    public required bool IsTest { get; init; }

    /// <summary>The Amount in major units, e.g. <c>100.00m</c> (<c>price</c>, received in minor units).</summary>
    public required decimal Amount { get; init; }

    /// <summary>The currency of the Amount and fees (<c>curr</c>).</summary>
    public required Currency Currency { get; init; }

    /// <summary>The short description of the product (<c>label</c>).</summary>
    public required string Label { get; init; }

    /// <summary>The merchant's reference given when the Payment was created (<c>refId</c>).</summary>
    public required string RefId { get; init; }

    /// <summary>The payer's identifier in the merchant's system (<c>payerId</c>).</summary>
    public string? PayerId { get; init; }

    /// <summary>The Payment method the payer used (<c>method</c>).</summary>
    public PaymentMethod? Method { get; init; }

    /// <summary>The identifier of the merchant's bank account the money is transferred to (<c>account</c>).</summary>
    public string? Account { get; init; }

    /// <summary>The payer's email (<c>email</c>).</summary>
    public string? Email { get; init; }

    /// <summary>The payer's phone number (<c>phone</c>).</summary>
    public string? Phone { get; init; }

    /// <summary>The product identifier given when the Payment was created (<c>name</c>).</summary>
    public string? ProductName { get; init; }

    /// <summary>The name of the payer's bank account (<c>payerName</c>).</summary>
    public string? PayerName { get; init; }

    /// <summary>The payer's bank account number (<c>payerAcc</c>).</summary>
    public string? PayerAccount { get; init; }

    /// <summary>
    /// The transaction fee in major units (<c>fee</c>), or <see langword="null"/> when ComGate doesn't deduct
    /// fees automatically for the e-shop and sends <c>unknown</c>.
    /// </summary>
    public decimal? Fee { get; init; }

    /// <summary>The variable symbol, when available (<c>vs</c>).</summary>
    public string? VariableSymbol { get; init; }

    /// <summary>
    /// The expiration of the payer's card as ComGate sends it (<c>cardValid</c>). Available for Payments that
    /// initiate Recurring payments, except Apple Pay and Google Pay.
    /// </summary>
    public string? CardExpiration { get; init; }

    /// <summary>The masked number of the payer's card, available for Payments that initiate Recurring payments (<c>cardNumber</c>).</summary>
    public string? CardNumber { get; init; }

    /// <summary>The surcharge applied for an unregulated card type, in major units (<c>appliedFee</c>).</summary>
    public decimal? AppliedFee { get; init; }

    /// <summary>
    /// The kind of card the surcharge was decided by (<c>appliedFeeType</c>), or <see cref="Models.AppliedFeeType.Unknown"/>
    /// for a value this library doesn't know.
    /// </summary>
    public AppliedFeeType? AppliedFeeType { get; init; }

    /// <summary>The applied fee type exactly as ComGate sent it (<c>appliedFeeType</c>).</summary>
    public string? RawAppliedFeeType { get; init; }

    /// <summary>
    /// Why the payer's last attempt to pay was rejected (<c>paymentErrorReason</c>), or
    /// <see cref="PaymentErrorReason.Unknown"/> for a value this library doesn't know.
    /// </summary>
    public PaymentErrorReason? ErrorReason { get; init; }

    /// <summary>The error reason exactly as ComGate sent it (<c>paymentErrorReason</c>).</summary>
    public string? RawErrorReason { get; init; }
}
