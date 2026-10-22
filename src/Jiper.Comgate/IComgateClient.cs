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
}