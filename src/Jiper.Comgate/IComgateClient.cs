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
}