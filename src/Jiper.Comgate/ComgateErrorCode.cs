namespace Jiper.Comgate;

/// <summary>
/// A non-zero result code that ComGate documents (the API's <c>code</c>).
/// </summary>
/// <remarks>
/// The meaning of some codes differs slightly between operations. A code ComGate adds later becomes
/// <see cref="Unknown"/>; <see cref="ComgateException.RawCode"/> always carries the number.
/// </remarks>
public enum ComgateErrorCode
{
    /// <summary>A code this library doesn't know. See <see cref="ComgateException.RawCode"/>.</summary>
    Unknown = 0,

    /// <summary>Unknown error (1100).</summary>
    UnknownError = 1100,

    /// <summary>The specified language is not supported (1102).</summary>
    LanguageNotSupported = 1102,

    /// <summary>The method is incorrectly specified (1103).</summary>
    MethodIncorrectlySpecified = 1103,

    /// <summary>Unable to load the Payment (1104).</summary>
    UnableToLoadPayment = 1104,

    /// <summary>The Payment price is not supported (1107).</summary>
    PriceNotSupported = 1107,

    /// <summary>Database error (1200).</summary>
    DatabaseError = 1200,

    /// <summary>Unknown e-shop (1301).</summary>
    UnknownEshop = 1301,

    /// <summary>Missing link or language (1303).</summary>
    MissingLinkOrLanguage = 1303,

    /// <summary>Invalid category (1304).</summary>
    InvalidCategory = 1304,

    /// <summary>The product description is missing (1305).</summary>
    ProductDescriptionMissing = 1305,

    /// <summary>Choose the correct method (1306).</summary>
    ChooseCorrectMethod = 1306,

    /// <summary>The chosen Payment method is not allowed (1308).</summary>
    MethodNotAllowed = 1308,

    /// <summary>Wrong amount (1309).</summary>
    WrongAmount = 1309,

    /// <summary>Unknown currency (1310).</summary>
    UnknownCurrency = 1310,

    /// <summary>Invalid identifier of the Client's bank account (1311).</summary>
    InvalidAccount = 1311,

    /// <summary>The e-shop does not allow Recurring payments (1316).</summary>
    RecurringPaymentsNotAllowed = 1316,

    /// <summary>The method does not support Recurring payments (1317).</summary>
    MethodDoesNotSupportRecurring = 1317,

    /// <summary>The Payment that initiated Recurring payments was not found (1318).</summary>
    InitialPaymentNotFound = 1318,

    /// <summary>The Payment cannot be set up because of a problem on the bank's side (1319).</summary>
    BankProblem = 1319,

    /// <summary>Invalid email for Recurring payments (1320).</summary>
    InvalidEmailForRecurring = 1320,

    /// <summary>Unexpected result from the database (1399).</summary>
    UnexpectedDatabaseResult = 1399,

    /// <summary>Bad request or wrong query (1400).</summary>
    BadRequest = 1400,

    /// <summary>The refunded Payment is in the cancelled status (1401).</summary>
    RefundedPaymentCancelled = 1401,

    /// <summary>The Refund amount is higher than allowed (1402).</summary>
    RefundAmountTooHigh = 1402,

    /// <summary>Unexpected error (1500).</summary>
    UnexpectedError = 1500,
}