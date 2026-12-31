using System.Text.Json.Serialization;

using Jiper.Comgate.Models;

namespace Jiper.Comgate.Serialization;

internal sealed class PaymentStatusResponse : ComgateResponse
{
    [JsonPropertyName("test"), JsonConverter(typeof(WireBooleanConverter))] public bool? Test { get; set; }
    [JsonPropertyName("price"), JsonConverter(typeof(MinorUnitsConverter))] public decimal? Price { get; set; }
    [JsonPropertyName("curr")] public Currency? Currency { get; set; }
    [JsonPropertyName("label")] public string? Label { get; set; }
    [JsonPropertyName("refId")] public string? RefId { get; set; }
    [JsonPropertyName("payerId")] public string? PayerId { get; set; }
    [JsonPropertyName("method")] public string? Method { get; set; }
    [JsonPropertyName("account")] public string? Account { get; set; }
    [JsonPropertyName("email")] public string? Email { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("phone")] public string? Phone { get; set; }
    [JsonPropertyName("transId")] public string? TransId { get; set; }
    [JsonPropertyName("status")] public string? RawStatus { get; set; }
    [JsonPropertyName("payerName")] public string? PayerName { get; set; }
    [JsonPropertyName("payerAcc")] public string? PayerAcc { get; set; }
    [JsonPropertyName("fee"), JsonConverter(typeof(MinorUnitsConverter))] public decimal? Fee { get; set; }
    [JsonPropertyName("vs")] public string? Vs { get; set; }
    [JsonPropertyName("cardValid")] public string? CardValid { get; set; }
    [JsonPropertyName("cardNumber")] public string? CardNumber { get; set; }
    [JsonPropertyName("appliedFee"), JsonConverter(typeof(MinorUnitsConverter))] public decimal? AppliedFee { get; set; }
    [JsonPropertyName("appliedFeeType")] public string? RawAppliedFeeType { get; set; }
    [JsonPropertyName("paymentErrorReason")] public string? RawErrorReason { get; set; }

    /// <summary>
    /// Maps the response to a result, or returns <see langword="null"/> when a required field is missing.
    /// </summary>
    public PaymentStatusResult? ToResult()
    {
        if (string.IsNullOrEmpty(TransId) || string.IsNullOrEmpty(RawStatus) || Test is not { } test
            || Price is not { } price || Currency is not { } currency || Label is null || RefId is null)
        {
            return null;
        }

        string? appliedFeeType = WireFormat.NullIfEmpty(RawAppliedFeeType);
        string? errorReason = WireFormat.NullIfEmpty(RawErrorReason);
        return new PaymentStatusResult
        {
            TransId = TransId,
            Status = ComgateEnumConverter<PaymentStatus>.TryFromWireValue(RawStatus, out PaymentStatus status) ? status : null,
            RawStatus = RawStatus,
            IsTest = test,
            Amount = price,
            Currency = currency,
            Label = Label,
            RefId = RefId,
            PayerId = WireFormat.NullIfEmpty(PayerId),
            Method = WireFormat.NullIfEmpty(Method) is { } method ? new PaymentMethod(method) : null,
            Account = WireFormat.NullIfEmpty(Account),
            Email = WireFormat.NullIfEmpty(Email),
            Phone = WireFormat.NullIfEmpty(Phone),
            ProductName = WireFormat.NullIfEmpty(Name),
            PayerName = WireFormat.NullIfEmpty(PayerName),
            PayerAccount = WireFormat.NullIfEmpty(PayerAcc),
            Fee = Fee,
            VariableSymbol = WireFormat.NullIfEmpty(Vs),
            CardExpiration = WireFormat.NullIfEmpty(CardValid),
            CardNumber = WireFormat.NullIfEmpty(CardNumber),
            AppliedFee = AppliedFee,
            AppliedFeeType = appliedFeeType is null ? null : ComgateEnumConverter<AppliedFeeType>.FromWireValue(appliedFeeType),
            RawAppliedFeeType = appliedFeeType,
            ErrorReason = errorReason is null ? null : ComgateEnumConverter<PaymentErrorReason>.FromWireValue(errorReason),
            RawErrorReason = errorReason,
        };
    }
}
