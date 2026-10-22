using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

internal sealed class CreatePaymentBody
{
    [JsonPropertyName("test")] public bool Test { get; init; }
    [JsonPropertyName("price")] public int Price { get; init; }
    [JsonPropertyName("curr")] public Currency Currency { get; init; }
    [JsonPropertyName("label")] public required string Label { get; init; }
    [JsonPropertyName("refId")] public required string RefId { get; init; }
    [JsonPropertyName("method")] public required string Method { get; init; }
    [JsonPropertyName("email")] public string? Email { get; init; }
    [JsonPropertyName("phone")] public string? Phone { get; init; }
    [JsonPropertyName("fullName")] public string? FullName { get; init; }
    [JsonPropertyName("country")] public Country? Country { get; init; }
    [JsonPropertyName("lang")] public string? Language { get; init; }
    [JsonPropertyName("account")] public string? Account { get; init; }
    [JsonPropertyName("name")] public string? Name { get; init; }
    [JsonPropertyName("billingAddrCity")] public string? BillingAddrCity { get; init; }
    [JsonPropertyName("billingAddrStreet")] public string? BillingAddrStreet { get; init; }
    [JsonPropertyName("billingAddrPostalCode")] public string? BillingAddrPostalCode { get; init; }
    [JsonPropertyName("billingAddrCountry")] public string? BillingAddrCountry { get; init; }
    [JsonPropertyName("delivery")] public Delivery? Delivery { get; init; }
    [JsonPropertyName("homeDeliveryCity")] public string? HomeDeliveryCity { get; init; }
    [JsonPropertyName("homeDeliveryStreet")] public string? HomeDeliveryStreet { get; init; }
    [JsonPropertyName("homeDeliveryPostalCode")] public string? HomeDeliveryPostalCode { get; init; }
    [JsonPropertyName("homeDeliveryCountry")] public string? HomeDeliveryCountry { get; init; }
    [JsonPropertyName("category")] public Category? Category { get; init; }
    [JsonPropertyName("preauth")] public bool? Preauth { get; init; }
    [JsonPropertyName("initRecurring")] public bool? InitRecurring { get; init; }
    [JsonPropertyName("verification")] public bool? Verification { get; init; }
    [JsonPropertyName("expirationTime")] public string? ExpirationTime { get; init; }
    [JsonPropertyName("dynamicExpiration")] public bool? DynamicExpiration { get; init; }
    [JsonPropertyName("url_paid")] public string? UrlPaid { get; init; }
    [JsonPropertyName("url_cancelled")] public string? UrlCancelled { get; init; }
    [JsonPropertyName("url_pending")] public string? UrlPending { get; init; }
    [JsonPropertyName("chargeUnregulatedCardFees")] public bool? ChargeUnregulatedCardFees { get; init; }
    [JsonPropertyName("enableApplePayGooglePay")] public bool? EnableApplePayGooglePay { get; init; }

    public static CreatePaymentBody From(CreatePaymentRequest request, bool test, string paramName)
    {
        return new CreatePaymentBody
        {
            Test = test,
            Price = WireFormat.ToMinorUnits(request.Amount, paramName),
            Currency = request.Currency,
            Label = request.Label,
            RefId = request.RefId,
            Method = WireFormat.RequireValue(request.Method.Value, nameof(CreatePaymentRequest.Method), paramName),
            Email = request.Email,
            Phone = request.Phone,
            FullName = request.FullName,
            Country = request.Country,
            Language = request.Language is { } language
                ? WireFormat.RequireValue(language.Value, nameof(CreatePaymentRequest.Language), paramName)
                : null,
            Account = request.Account,
            Name = request.ProductName,
            BillingAddrCity = request.BillingAddress?.City,
            BillingAddrStreet = request.BillingAddress?.Street,
            BillingAddrPostalCode = request.BillingAddress?.PostalCode,
            BillingAddrCountry = request.BillingAddress?.Country,
            Delivery = request.Delivery,
            HomeDeliveryCity = request.HomeDeliveryAddress?.City,
            HomeDeliveryStreet = request.HomeDeliveryAddress?.Street,
            HomeDeliveryPostalCode = request.HomeDeliveryAddress?.PostalCode,
            HomeDeliveryCountry = request.HomeDeliveryAddress?.Country,
            Category = request.Category,
            Preauth = request.Preauthorization,
            InitRecurring = request.InitRecurring,
            Verification = request.Verification,
            ExpirationTime = request.Expiration is { } expiration ? WireFormat.ToExpiration(expiration, paramName) : null,
            DynamicExpiration = request.DynamicExpiration,
            UrlPaid = request.PaidUrl?.OriginalString,
            UrlCancelled = request.CancelledUrl?.OriginalString,
            UrlPending = request.PendingUrl?.OriginalString,
            ChargeUnregulatedCardFees = request.ChargeUnregulatedCardFees,
            EnableApplePayGooglePay = request.EnableApplePayGooglePay,
        };
    }
}

internal sealed class CreatePaymentResponse : ComgateResponse
{
    [JsonPropertyName("transId")] public string? TransId { get; set; }
    [JsonPropertyName("redirect")] public string? Redirect { get; set; }
}