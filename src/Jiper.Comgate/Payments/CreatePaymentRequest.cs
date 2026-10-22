namespace Jiper.Comgate;

/// <summary>
/// A request to create a Payment (POST <c>/v2.0/payment.json</c>).
/// </summary>
/// <remarks>
/// Business rules such as minimum Amounts, label length or "email or phone" are enforced by ComGate,
/// not by this library. Test mode comes from <see cref="ComgateOptions.TestMode"/>.
/// </remarks>
public sealed record CreatePaymentRequest
{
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

    /// <summary>The Payment method or method selection expression (<c>method</c>).</summary>
    public required PaymentMethod Method { get; init; }

    /// <summary>The payer's email (<c>email</c>). ComGate requires an email or a phone number.</summary>
    public string? Email { get; init; }

    /// <summary>The payer's phone number in international format, e.g. +420777112233 (<c>phone</c>).</summary>
    public string? Phone { get; init; }

    /// <summary>The payer's full name (<c>fullName</c>).</summary>
    public string? FullName { get; init; }

    /// <summary>The country that limits the offered Payment methods; ComGate defaults to CZ (<c>country</c>).</summary>
    public Country? Country { get; init; }

    /// <summary>The language of the gateway's instructions; ComGate defaults to Czech (<c>lang</c>).</summary>
    public Language? Language { get; init; }

    /// <summary>The identifier of the merchant's bank account to transfer the money to (<c>account</c>).</summary>
    public string? Account { get; init; }

    /// <summary>A product identifier shown as "Product" in the daily CSV (<c>name</c>).</summary>
    public string? ProductName { get; init; }

    /// <summary>The billing address (<c>billingAddrCity</c>, <c>billingAddrStreet</c>, <c>billingAddrPostalCode</c>, <c>billingAddrCountry</c>).</summary>
    public PayerAddress? BillingAddress { get; init; }

    /// <summary>How the order is delivered (<c>delivery</c>).</summary>
    public DeliveryMethod? DeliveryMethod { get; init; }

    /// <summary>
    /// The delivery address, used with <see cref="Jiper.Comgate.DeliveryMethod.HomeDelivery"/>
    /// (<c>homeDeliveryCity</c>, <c>homeDeliveryStreet</c>, <c>homeDeliveryPostalCode</c>, <c>homeDeliveryCountry</c>).
    /// </summary>
    public PayerAddress? HomeDeliveryAddress { get; init; }

    /// <summary>What the basket contains (<c>category</c>).</summary>
    public BasketCategory? BasketCategory { get; init; }

    /// <summary>Whether to create a card Preauthorization instead of a normal Payment (<c>preauth</c>).</summary>
    public bool? Preauthorization { get; init; }

    /// <summary>Whether the Payment initiates Recurring payments (<c>initRecurring</c>).</summary>
    public bool? InitRecurring { get; init; }

    /// <summary>Whether to create a verification Payment (<c>verification</c>).</summary>
    public bool? Verification { get; init; }

    /// <summary>
    /// How long the Payment stays payable (<c>expirationTime</c>). ComGate allows 30 minutes to 7 days
    /// and defaults to the Client Portal setting.
    /// </summary>
    /// <remarks>
    /// The value must be a positive whole number of minutes; it is sent as days, hours or minutes
    /// (e.g. <c>7d</c>, <c>2h</c>, <c>90m</c>). Any other value throws <see cref="ArgumentException"/>.
    /// </remarks>
    public TimeSpan? Expiration { get; init; }

    /// <summary>Whether dynamic expiration is enabled; ComGate defaults to the Client Portal setting (<c>dynamicExpiration</c>).</summary>
    public bool? DynamicExpiration { get; init; }

    /// <summary>
    /// Where the payer returns after paying (<c>url_paid</c>). It may contain <c>${id}</c> and <c>${refId}</c> placeholders.
    /// </summary>
    public Uri? PaidUrl { get; init; }

    /// <summary>Where the payer returns after cancelling (<c>url_cancelled</c>).</summary>
    public Uri? CancelledUrl { get; init; }

    /// <summary>Where the payer returns when the outcome is not known yet (<c>url_pending</c>).</summary>
    public Uri? PendingUrl { get; init; }

    /// <summary>
    /// Whether fees for unregulated cards are passed on to the payer (<c>chargeUnregulatedCardFees</c>).
    /// Requires activation by ComGate.
    /// </summary>
    public bool? ChargeUnregulatedCardFees { get; init; }

    /// <summary>Whether Apple Pay and Google Pay are offered for this Payment (<c>enableApplePayGooglePay</c>).</summary>
    public bool? EnableApplePayGooglePay { get; init; }
}