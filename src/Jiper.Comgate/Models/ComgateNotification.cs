using System.Security.Cryptography;
using System.Text;

using Jiper.Comgate.Serialization;

namespace Jiper.Comgate.Models;

/// <summary>
/// A Notification ComGate sends to the merchant's Webhook when a Payment's status changes.
/// </summary>
/// <remarks>
/// <para>
/// A Notification is only a hint to re-check the Payment status, never proof of payment. Even when
/// <see cref="VerifySecret"/> succeeds, call <see cref="IComgateClient.GetPaymentStatusAsync"/> with
/// <see cref="TransId"/> and act on the status it returns, not on the values here.
/// </para>
/// <para>
/// ComGate sends every value as a string; they are converted to the same types the client uses.
/// Optional values ComGate sends empty are <see langword="null"/>. The secret echoed in the body is kept
/// only for <see cref="VerifySecret"/> and is never exposed, including by <see cref="object.ToString"/>.
/// </para>
/// </remarks>
public sealed record ComgateNotification
{
    /// <summary>ComGate's identifier of the Payment, e.g. <c>AB12-CD34-EF56</c> (<c>transId</c>).</summary>
    public required string TransId { get; init; }

    /// <summary>The e-shop identifier in ComGate (<c>merchant</c>).</summary>
    public required string Merchant { get; init; }

    /// <summary>
    /// The Payment status the Notification claims (<c>status</c>), or <see langword="null"/> for a value this
    /// library doesn't know. Re-check it with <see cref="IComgateClient.GetPaymentStatusAsync"/> before acting.
    /// </summary>
    public PaymentStatus? Status { get; init; }

    /// <summary>The status exactly as ComGate sent it (<c>status</c>).</summary>
    public required string RawStatus { get; init; }

    /// <summary>Whether the Payment was created in Test mode (<c>test</c>).</summary>
    public required bool IsTest { get; init; }

    /// <summary>The Amount in major units, e.g. <c>100.00m</c> (<c>price</c>, received in minor units).</summary>
    public required decimal Amount { get; init; }

    /// <summary>The currency of the Amount (<c>curr</c>).</summary>
    public required Currency Currency { get; init; }

    /// <summary>The short description of the product (<c>label</c>).</summary>
    public required string Label { get; init; }

    /// <summary>The merchant's reference given when the Payment was created (<c>refId</c>).</summary>
    public required string RefId { get; init; }

    /// <summary>The Payment method the payer used (<c>method</c>).</summary>
    public PaymentMethod? Method { get; init; }

    /// <summary>The payer's identifier in the merchant's system (<c>payerId</c>).</summary>
    public string? PayerId { get; init; }

    /// <summary>The payer's email (<c>email</c>).</summary>
    public string? Email { get; init; }

    /// <summary>The payer's phone number (<c>phone</c>).</summary>
    public string? Phone { get; init; }

    /// <summary>The payer's full name (<c>full_name</c>).</summary>
    public string? PayerFullName { get; init; }

    /// <summary>The product identifier given when the Payment was created (<c>name</c>).</summary>
    public string? ProductName { get; init; }

    /// <summary>The identifier of the merchant's bank account the money is transferred to (<c>account</c>).</summary>
    public string? Account { get; init; }

    /// <summary>The variable symbol, when available (<c>vs</c>).</summary>
    public string? VariableSymbol { get; init; }

    /// <summary>
    /// Why the payer's last attempt to pay was rejected (<c>paymentErrorReason</c>), or
    /// <see cref="PaymentErrorReason.Unknown"/> for a value this library doesn't know.
    /// </summary>
    public PaymentErrorReason? ErrorReason { get; init; }

    /// <summary>The error reason exactly as ComGate sent it (<c>paymentErrorReason</c>).</summary>
    public string? RawErrorReason { get; init; }

    // Internal so that the record's generated ToString and any serializer leave it out.
    internal string? Secret { get; init; }

    /// <summary>
    /// Parses the raw body of a Notification, choosing the format by the request's content type.
    /// </summary>
    /// <param name="body">The raw request body.</param>
    /// <param name="contentType">
    /// The request's <c>Content-Type</c>. <c>application/x-www-form-urlencoded</c> reads the body as a form
    /// (v1.0-style Notifications), a JSON type reads it as JSON (v2.0 Payments). When it is
    /// <see langword="null"/> or another type, a body starting with <c>{</c> is read as JSON, anything else as a form.
    /// </param>
    /// <returns>The Notification. Its secret is not verified yet; call <see cref="VerifySecret"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="body"/> is null.</exception>
    /// <exception cref="FormatException">
    /// The body is malformed, or a required field is missing or can't be read. The message names the field
    /// and the <c>transId</c> when the body has one, never another value.
    /// </exception>
    public static ComgateNotification Parse(string body, string? contentType = null)
    {
        ArgumentNullException.ThrowIfNull(body);

        string mediaType = contentType?.Split(';', 2)[0].Trim() ?? "";
        bool isJson;
        if (mediaType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
        {
            isJson = false;
        }
        else if (mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase))
        {
            isJson = true;
        }
        else
        {
            isJson = body.AsSpan().TrimStart().StartsWith("{", StringComparison.Ordinal);
        }

        return isJson ? ParseJson(body) : ParseForm(body);
    }

    /// <summary>
    /// Parses the raw JSON body of a Notification, as ComGate sends it for v2.0 Payments.
    /// </summary>
    /// <param name="body">The raw request body, a JSON object.</param>
    /// <returns>The Notification. Its secret is not verified yet; call <see cref="VerifySecret"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="body"/> is null.</exception>
    /// <exception cref="FormatException">
    /// The body is not a JSON object, or a required field is missing or can't be read. The message names the
    /// field and the <c>transId</c> when the body has one, never another value.
    /// </exception>
    public static ComgateNotification ParseJson(string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        return NotificationFields.ToNotification(NotificationFields.FromJson(body));
    }

    /// <summary>
    /// Parses the raw form-urlencoded body of a Notification, as ComGate sends it for v1.0-style Payments.
    /// </summary>
    /// <param name="body">The raw request body, e.g. <c>transId=AB12-CD34-EF56&amp;status=PAID&amp;…</c>.</param>
    /// <returns>The Notification. Its secret is not verified yet; call <see cref="VerifySecret"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="body"/> is null.</exception>
    /// <exception cref="FormatException">
    /// A required field is missing or can't be read. The message names the field and the <c>transId</c> when the
    /// body has one, never another value.
    /// </exception>
    public static ComgateNotification ParseForm(string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        return NotificationFields.ToNotification(NotificationFields.FromForm(body));
    }

    /// <summary>
    /// Checks in constant time that the secret ComGate echoed in the Notification is the secret of a merchant account.
    /// </summary>
    /// <remarks>
    /// Pass the options of the account the Webhook belongs to: the default account's
    /// <c>IOptions&lt;ComgateOptions&gt;.Value</c>, or a keyed account's <c>IOptionsMonitor&lt;ComgateOptions&gt;.Get(key)</c>.
    /// A matching secret only shows the Notification came from someone who knows it. It is still a hint:
    /// re-check the Payment status before acting.
    /// </remarks>
    /// <param name="options">The merchant account to verify against.</param>
    /// <returns>
    /// <see langword="true"/> when the secrets match; <see langword="false"/> when they differ, or when either is
    /// missing or empty.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public bool VerifySecret(ComgateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrEmpty(Secret) || string.IsNullOrEmpty(options.Secret))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(options.Secret));
    }
}
