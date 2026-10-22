using Jiper.Comgate.Models;

namespace Jiper.Comgate;

/// <summary>
/// A client for the ComGate payment gateway REST API v2.0, with one method per API operation.
/// </summary>
/// <remarks>
/// The client never retries a request. Payment creation has no idempotency key, so retrying it can
/// create a second Payment.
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
    /// <returns>The Payment, with Amounts in major units.</returns>
    /// <exception cref="ArgumentException"><paramref name="transId"/> is null, empty or white space. Nothing was sent.</exception>
    /// <exception cref="ComgateException">
    /// ComGate rejected the request (for example, the Payment doesn't exist), answered with an error,
    /// or returned a status this library can't read.
    /// </exception>
    Task<PaymentStatusResult> GetPaymentStatusAsync(string transId, CancellationToken cancellationToken = default);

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
}