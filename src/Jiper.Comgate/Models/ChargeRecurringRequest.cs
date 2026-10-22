namespace Jiper.Comgate.Models;

/// <summary>
/// A request to charge a Recurring payment (POST <c>/v2.0/recurring.json</c>) based on an earlier Payment
/// created with <see cref="CreatePaymentRequest.InitRecurring"/>.
/// </summary>
/// <remarks>
/// The payer does not take part. Business rules such as the minimum Amount or label length are enforced
/// by ComGate, not by this library. Test mode comes from <see cref="ComgateOptions.TestMode"/>.
/// </remarks>
public sealed record ChargeRecurringRequest
{
    /// <summary>
    /// ComGate's identifier of the Payment that initiated recurrence, e.g. <c>AB12-CD34-EF56</c> (<c>initRecurringId</c>).
    /// </summary>
    public required string InitRecurringId { get; init; }

    /// <summary>
    /// The Amount in major units, e.g. <c>10.50m</c> (sent as <c>price</c> in minor units).
    /// </summary>
    /// <remarks>
    /// An Amount with more than two decimal places, or one whose minor units don't fit an <see cref="int"/>,
    /// throws <see cref="ArgumentException"/> before any request is sent.
    /// </remarks>
    public required decimal Amount { get; init; }

    /// <summary>The currency of <see cref="Amount"/> (<c>curr</c>).</summary>
    public required Currency Currency { get; init; }

    /// <summary>A short description of the product, 1–16 characters (<c>label</c>).</summary>
    public required string Label { get; init; }

    /// <summary>The merchant's reference, e.g. an order number or variable symbol; need not be unique (<c>refId</c>).</summary>
    public required string RefId { get; init; }

    /// <summary>The identifier of the merchant's bank account to transfer the money to (<c>account</c>).</summary>
    public string? Account { get; init; }

    /// <summary>A product identifier shown as "Product" in the daily CSV (<c>name</c>).</summary>
    public string? ProductName { get; init; }
}