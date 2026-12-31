using Jiper.Comgate.Models;

namespace Jiper.Comgate;

/// <summary>
/// A client for the ComGate payment gateway REST API v2.0, with one method per API operation.
/// </summary>
/// <remarks>
/// The client never retries a request. Payment creation and Refunds have no idempotency key, so retrying
/// them can create a second Payment or refund twice.
/// </remarks>
public interface IComgateClient
{
    /// <summary>
    /// Creates a Payment (POST <c>/v2.0/payment.json</c>) in the Test mode set in <see cref="ComgateOptions"/>.
    /// </summary>
    /// <param name="request">The Payment to create.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The Payment's <c>transId</c> and the URL to redirect the payer to.</returns>
    /// <exception cref="ArgumentException">
    /// The request contains a value that can't be sent, such as an Amount with more than two decimal places
    /// or an expiration that isn't a whole number of minutes. Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task<CreatePaymentResult> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a Payment and its current status (GET <c>/v2.0/payment/transId/{transId}.json</c>).
    /// </summary>
    /// <param name="transId">ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The Payment, with Amounts in major units. A status this library doesn't know is <see langword="null"/>, with the
    /// original in <see cref="PaymentStatusResult.RawStatus"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="transId"/> is null, empty or white space. Nothing was sent.</exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, the Payment doesn't exist), answered with an error,
    /// or returned a response this library can't read.
    /// </exception>
    Task<PaymentStatusResult> GetPaymentStatusAsync(string transId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Charges a Recurring payment (POST <c>/v2.0/recurring.json</c>) in the Test mode set in <see cref="ComgateOptions"/>,
    /// based on an earlier Payment created with <see cref="CreatePaymentRequest.InitRecurring"/>. The payer does not take part.
    /// </summary>
    /// <param name="request">The Recurring payment to charge.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new Payment's <c>transId</c>.</returns>
    /// <exception cref="ArgumentException">
    /// The request contains a value that can't be sent, such as an Amount with more than two decimal places.
    /// Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, <see cref="ComgateErrorCode.InvalidEmailForRecurring"/>)
    /// or answered with an error. No Payment was charged.
    /// </exception>
    Task<ChargeRecurringResult> ChargeRecurringAsync(ChargeRecurringRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Captures a Preauthorization, debiting the reserved money (PUT <c>/v2.0/preauth/transId/{transId}.json</c>).
    /// Only valid once the Payment is <see cref="PaymentStatus.Authorized"/>.
    /// </summary>
    /// <param name="transId">ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c>.</param>
    /// <param name="amount">
    /// The Amount to capture, in major units of the Payment's Currency, up to the Payment's Amount.
    /// <see langword="null"/> captures the full Amount.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="transId"/> is null, empty or white space, or <paramref name="amount"/> has more than two
    /// decimal places or is too large. Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task CapturePreauthorizationAsync(string transId, decimal? amount = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Releases a Preauthorization, returning the reserved money to the payer
    /// (DELETE <c>/v2.0/preauth/transId/{transId}.json</c>).
    /// Only valid once the Payment is <see cref="PaymentStatus.Authorized"/>.
    /// </summary>
    /// <param name="transId">ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="transId"/> is null, empty or white space. Nothing was sent.</exception>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task ReleasePreauthorizationAsync(string transId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels a PENDING Payment (DELETE <c>/v2.0/payment/transId/{transId}.json</c>).
    /// </summary>
    /// <remarks>
    /// A Payment that has already been paid can't be cancelled; refund it with <see cref="RefundAsync"/> instead.
    /// </remarks>
    /// <param name="transId">ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="transId"/> is null, empty or white space. Nothing was sent.</exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, the Payment doesn't exist or isn't PENDING) or answered with an error.
    /// </exception>
    Task CancelPaymentAsync(string transId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Refunds a paid Payment in full or in part (POST <c>/v2.0/refund.json</c>) in the Test mode set in <see cref="ComgateOptions"/>.
    /// </summary>
    /// <param name="request">The Payment and the Amount to refund.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">
    /// The request has no <c>transId</c> or an Amount that can't be sent, such as one with more than two decimal places.
    /// Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, the Payment is cancelled or the Amount is higher than allowed)
    /// or answered with an error.
    /// </exception>
    Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Refunds a paid terminal (POS) Payment in full or in part (POST <c>/v2.0/refundPos.json</c>).
    /// </summary>
    /// <param name="request">The terminal Payment and the Amount to refund.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">
    /// The request has no variable symbol or an Amount that can't be sent, such as one with more than two decimal places.
    /// Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, the Amount is higher than allowed) or answered with an error.
    /// </exception>
    Task RefundPosAsync(PosRefundRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the Payment methods the e-shop can offer (GET <c>/v2.0/method.json</c>), e.g. to render a method picker.
    /// </summary>
    /// <param name="request">The filters; use <c>new GetPaymentMethodsRequest()</c> to list every enabled method.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The methods that match the filters, in ComGate's order.</returns>
    /// <exception cref="ArgumentException">
    /// The request contains a value that can't be sent, such as an Amount with more than two decimal places
    /// or an expiration that isn't a whole number of minutes. Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task<IReadOnlyList<PaymentMethodDetails>> GetPaymentMethodsAsync(
        GetPaymentMethodsRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the content of the Apple Pay domain association file (GET <c>/v2.0/appleDomainAssociation.json</c>),
    /// to serve at <c>/.well-known/apple-developer-merchantid-domain-association</c> on the e-shop's domain.
    /// </summary>
    /// <param name="currency">The currency that selects the file (<c>currency</c>); ComGate picks one when omitted.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file content, to serve as is.</returns>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task<string> GetApplePayDomainAssociationAsync(Currency? currency = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the Transfers made on a day (GET <c>/v2.0/transferList/date/{date}.json</c>). In Test mode, ComGate
    /// returns predefined sample Transfers.
    /// </summary>
    /// <param name="transferDate">The day of the Transfers, in Europe/Prague time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The Transfers, or an empty list when there were none.</returns>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request, answered with an error, or returned a Transfer this library can't read.
    /// </exception>
    Task<IReadOnlyList<Transfer>> GetTransferListAsync(DateOnly transferDate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the rows of a Transfer: its Payments, refunds and fees (GET
    /// <c>/v2.0/singleTransfer/transferId/{transferId}.json</c>). In Test mode, ComGate returns the detail of a
    /// predefined sample Transfer.
    /// </summary>
    /// <param name="transferId">ComGate's identifier of the Transfer, from <see cref="GetTransferListAsync"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// One row per Payment, refund or fee in the Transfer, with Amounts in major units. Only
    /// <see cref="TransferPayment.Type"/> is guaranteed; fee rows have no <see cref="TransferPayment.TransId"/>.
    /// </returns>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request, answered with an error, or returned a row this library can't read; the message
    /// names the row's index, its <c>typ</c> and the field.
    /// </exception>
    Task<IReadOnlyList<TransferPayment>> GetTransferDetailAsync(long transferId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads one Transfer's statement as CSV (GET <c>/v2.0/csvSingleTransfer/transferId/{transferId}.json</c>).
    /// </summary>
    /// <remarks>
    /// ComGate generates statements only for paid and transferred production Payments. In Test mode it returns a sample file.
    /// The operation only reads data, so it is safe to retry.
    /// </remarks>
    /// <param name="transferId">ComGate's identifier of the Transfer, from the Transfer list.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The CSV file with the name ComGate gave it (<c>nazev</c>), or <see langword="null"/> when ComGate answers with no content.</returns>
    /// <exception cref="ComgateException">ComGate rejected the request, answered with an error, or returned a file this library can't read.</exception>
    Task<ComgateFile?> GetSingleTransferCsvAsync(long transferId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads one Transfer's statement as ABO (GPC) (GET <c>/v2.0/aboSingleTransfer/transferId/{transferId}.json</c>).
    /// </summary>
    /// <remarks>
    /// ComGate generates statements only for paid and transferred production Payments. In Test mode it returns a sample file.
    /// The operation only reads data, so it is safe to retry.
    /// </remarks>
    /// <param name="transferId">ComGate's identifier of the Transfer, from the Transfer list.</param>
    /// <param name="version">The ABO layout (<c>type</c>), or <see langword="null"/> for ComGate's default, <see cref="AboVersion.V1"/>.</param>
    /// <param name="encoding">The character encoding (<c>encoding</c>), or <see langword="null"/> for ComGate's default, <see cref="AboEncoding.Utf8"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The ABO file with the name ComGate gave it (<c>nazev</c>), or <see langword="null"/> when ComGate answers with no content.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="version"/> or <paramref name="encoding"/> isn't a defined value. Nothing was sent.</exception>
    /// <exception cref="ComgateException">ComGate rejected the request, answered with an error, or returned a file this library can't read.</exception>
    Task<ComgateFile?> GetSingleTransferAboAsync(
        long transferId,
        AboVersion? version = null,
        AboEncoding? encoding = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the ZIP archive of the CSV statements of all Transfers made on one day (GET <c>/v2.0/csvDownload/date/{date}</c>).
    /// </summary>
    /// <remarks>
    /// ComGate generates statements only for paid and transferred production Payments. In Test mode it returns a sample archive.
    /// The operation only reads data, so it is safe to retry.
    /// </remarks>
    /// <param name="day">The day of the Transfers, in the Europe/Prague time zone.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The ZIP archive as ComGate sent it, named from the <c>Content-Disposition</c> header or <c>csv-{yyyy-MM-dd}.zip</c>,
    /// or <see langword="null"/> when ComGate answers with no content.
    /// </returns>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task<ComgateFile?> DownloadDailyCsvAsync(DateOnly day, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the ZIP archive of the ABO (GPC) statements of all Transfers made on one day (GET <c>/v2.0/aboDownload/date/{date}</c>).
    /// </summary>
    /// <remarks>
    /// ComGate generates statements only for paid and transferred production Payments. In Test mode it returns a sample archive.
    /// The operation only reads data, so it is safe to retry.
    /// </remarks>
    /// <param name="day">The day of the Transfers, in the Europe/Prague time zone.</param>
    /// <param name="version">The ABO layout (<c>type</c>), or <see langword="null"/> for ComGate's default, <see cref="AboVersion.V1"/>.</param>
    /// <param name="encoding">The character encoding (<c>encoding</c>), or <see langword="null"/> for ComGate's default, <see cref="AboEncoding.Utf8"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The ZIP archive as ComGate sent it, named from the <c>Content-Disposition</c> header or <c>abo-{yyyy-MM-dd}.zip</c>,
    /// or <see langword="null"/> when ComGate answers with no content.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="version"/> or <paramref name="encoding"/> isn't a defined value. Nothing was sent.</exception>
    /// <exception cref="ComgateException">ComGate rejected the request or answered with an error.</exception>
    Task<ComgateFile?> DownloadDailyAboAsync(
        DateOnly day,
        AboVersion? version = null,
        AboEncoding? encoding = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the e-shop's gateway configuration (POST <c>/v2.0/config.json</c>).
    /// </summary>
    /// <remarks>
    /// Sending the same values again has the same effect, so it is safe to retry.
    /// </remarks>
    /// <param name="configuration">The values to change. Only the values that are set are sent; ComGate keeps the others.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The configuration ComGate holds after the update.</returns>
    /// <exception cref="ArgumentException">
    /// An allowed IP address is empty or contains a character that can't be sent in ComGate's list format. Nothing was sent.
    /// </exception>
    /// <exception cref="ComgateException">ComGate rejected the request, answered with an error, or returned a configuration this library can't read.</exception>
    Task<GatewayConfigurationResult> UpdateConfigurationAsync(GatewayConfiguration configuration, CancellationToken cancellationToken = default);
}
