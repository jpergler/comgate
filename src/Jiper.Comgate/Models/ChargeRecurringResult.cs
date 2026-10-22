namespace Jiper.Comgate.Models;

/// <summary>
/// A charged Recurring payment.
/// </summary>
/// <param name="TransId">ComGate's identifier of the new Payment, e.g. <c>AB12-CD34-EF56</c> (<c>transId</c>).</param>
public sealed record ChargeRecurringResult(string TransId);