namespace Jiper.Comgate.Models;

/// <summary>
/// A created Payment.
/// </summary>
/// <param name="TransId">ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c> (<c>transId</c>).</param>
/// <param name="Redirect">
/// Where to send the payer to pay (<c>redirect</c>). Store and use it as is; don't rewrite its host.
/// </param>
public sealed record CreatePaymentResult(string TransId, Uri Redirect);