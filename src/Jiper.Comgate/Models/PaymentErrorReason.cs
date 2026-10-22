using System.Text.Json.Serialization;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// Why the payer's last attempt to pay was rejected (the API's <c>paymentErrorReason</c>).
/// </summary>
/// <remarks>
/// A reason ComGate adds later becomes <see cref="Unknown"/>; <see cref="PaymentStatusResult.RawErrorReason"/>
/// always carries the original value.
/// </remarks>
[JsonConverter(typeof(ComgateEnumConverter<PaymentErrorReason>))]
public enum PaymentErrorReason
{
    /// <summary>A reason this library doesn't know. See <see cref="PaymentStatusResult.RawErrorReason"/>.</summary>
    Unknown = 0,

    /// <summary>Cancelled by the payer (<c>CUSTOMER_CLICK</c>).</summary>
    [ComgateValue("CUSTOMER_CLICK")] CustomerClick,

    /// <summary>Fraud suspected (<c>FRAUD_SUSPECTED</c>).</summary>
    [ComgateValue("FRAUD_SUSPECTED")] FraudSuspected,

    /// <summary>Cancelled by the merchant (<c>ESHOP_CANCELLED</c>).</summary>
    [ComgateValue("ESHOP_CANCELLED")] EshopCancelled,

    /// <summary>Cancelled by the provider (<c>PROVIDER_REPORT</c>).</summary>
    [ComgateValue("PROVIDER_REPORT")] ProviderReport,

    /// <summary>The provider timed out (<c>PROVIDER_TIMEOUT</c>).</summary>
    [ComgateValue("PROVIDER_TIMEOUT")] ProviderTimeout,

    /// <summary>The payer timed out (<c>CUSTOMER_TIMEOUT</c>).</summary>
    [ComgateValue("CUSTOMER_TIMEOUT")] CustomerTimeout,

    /// <summary>The time limit for verification expired (<c>ACS_TIMEOUT</c>).</summary>
    [ComgateValue("ACS_TIMEOUT")] AcsTimeout,

    /// <summary>Incorrect card number or expiration date (<c>INVALID_CARDNO_EXPIRY</c>).</summary>
    [ComgateValue("INVALID_CARDNO_EXPIRY")] InvalidCardNumberOrExpiry,

    /// <summary>Incorrect CVC or CVV code (<c>INVALID_CVC</c>).</summary>
    [ComgateValue("INVALID_CVC")] InvalidCvc,

    /// <summary>The card limit was exceeded (<c>LIMIT_EXCEEDED</c>).</summary>
    [ComgateValue("LIMIT_EXCEEDED")] LimitExceeded,

    /// <summary>Insufficient balance in the account (<c>NO_FUNDS</c>).</summary>
    [ComgateValue("NO_FUNDS")] NoFunds,

    /// <summary>The bank rejected the Payment (<c>REJECTED_BY_BANK</c>).</summary>
    [ComgateValue("REJECTED_BY_BANK")] RejectedByBank,

    /// <summary>Authentication of the Payment failed (<c>3DS_AUTH_FAIL</c>).</summary>
    [ComgateValue("3DS_AUTH_FAIL")] ThreeDSecureAuthenticationFailed,

    /// <summary>The bank's time limit for the Payment expired (<c>BANK_TIMEOUT</c>).</summary>
    [ComgateValue("BANK_TIMEOUT")] BankTimeout,

    /// <summary>The payer did not grant access to their accounts (<c>BANK_FORBIDDEN</c>).</summary>
    [ComgateValue("BANK_FORBIDDEN")] BankForbidden,

    /// <summary>The payer cancelled the verification of the Payment (<c>TRANSACTION_CANCELLED</c>).</summary>
    [ComgateValue("TRANSACTION_CANCELLED")] TransactionCancelled,

    /// <summary>A third-party transaction limit was exceeded (<c>3RDPART_APP_LIMIT_EXCEEDED</c>).</summary>
    [ComgateValue("3RDPART_APP_LIMIT_EXCEEDED")] ThirdPartyAppLimitExceeded,

    /// <summary>The Payment method is temporarily unavailable (<c>UNAVAILABLE</c>).</summary>
    [ComgateValue("UNAVAILABLE")] Unavailable,

    /// <summary>The payer's account type does not support this Payment (<c>BAD_ACCOUNT_TYPE</c>).</summary>
    [ComgateValue("BAD_ACCOUNT_TYPE")] BadAccountType,

    /// <summary>No reason was specified (<c>NOT_SPECIFIED</c>).</summary>
    [ComgateValue("NOT_SPECIFIED")] NotSpecified,
}
