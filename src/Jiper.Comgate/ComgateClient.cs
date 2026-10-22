using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Jiper.Comgate.Models;
using Jiper.Comgate.Serialization;

namespace Jiper.Comgate;

/// <summary>
/// The ComGate REST API v2.0 client.
/// </summary>
/// <remarks>
/// The client owns all HTTP specifics: it calls <c>https://payments.comgate.cz</c> with absolute URLs and
/// sends Basic authentication on every request, so it never changes the <see cref="HttpClient"/> it is given.
/// Prefer registering it with <c>services.AddComgate(...)</c>.
/// </remarks>
public sealed class ComgateClient : IComgateClient
{
    private static readonly Uri BaseAddress = new("https://payments.comgate.cz/");

    private readonly HttpClient _httpClient;
    private readonly AuthenticationHeaderValue _authorization;
    private readonly string _secret;
    private readonly bool _testMode;

    /// <summary>
    /// Creates a client for one merchant account.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its base address and default headers are not used.</param>
    /// <param name="options">The merchant account. <see cref="ComgateOptions.TestMode"/> must be set.</param>
    /// <exception cref="ArgumentException"><paramref name="options"/> is missing the merchant, the secret or Test mode.</exception>
    public ComgateClient(HttpClient httpClient, ComgateOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ComgateOptionsValidator.ThrowIfInvalid(options);

        _httpClient = httpClient;
        _secret = options.Secret;
        _testMode = options.TestMode!.Value;
        _authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.Merchant}:{options.Secret}")));
    }

    /// <inheritdoc/>
    public async Task<CreatePaymentResult> CreatePaymentAsync(CreatePaymentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        CreatePaymentBody body = CreatePaymentBody.From(request, _testMode, nameof(request));

        CreatePaymentResponse response = await SendAsync(
                HttpMethod.Post,
                "v2.0/payment.json",
                JsonContent.Create(body, ComgateJsonContext.Default.CreatePaymentBody),
                ComgateJsonContext.Default.CreatePaymentResponse,
                cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrEmpty(response.TransId)
            || !Uri.TryCreate(response.Redirect, UriKind.Absolute, out Uri? redirect))
        {
            throw new ComgateException("ComGate created the Payment but returned no transId or no valid redirect URL.")
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
        }

        return new CreatePaymentResult(response.TransId, redirect);
    }

    /// <inheritdoc/>
    public async Task<PaymentStatusResult> GetPaymentStatusAsync(string transId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);

        PaymentStatusResponse response = await SendAsync(
                HttpMethod.Get,
                $"v2.0/payment/transId/{Uri.EscapeDataString(transId)}.json",
                null,
                ComgateJsonContext.Default.PaymentStatusResponse,
                cancellationToken)
            .ConfigureAwait(false);

        return response.ToResult()
            ?? throw new ComgateException("ComGate returned a Payment status without one of transId, status, test, price, curr, label or refId.")
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
    }

    /// <inheritdoc/>
    public async Task CapturePreauthorizationAsync(string transId, decimal? amount = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);
        CapturePreauthorizationBody body = new()
        {
            Amount = amount is { } value ? WireFormat.ToMinorUnits(value, nameof(amount)) : null,
        };

        await SendAsync(
                HttpMethod.Put,
                PreauthorizationPath(transId),
                JsonContent.Create(body, ComgateJsonContext.Default.CapturePreauthorizationBody),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ReleasePreauthorizationAsync(string transId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);

        await SendAsync(HttpMethod.Delete, PreauthorizationPath(transId), null, cancellationToken).ConfigureAwait(false);
    }

    private static string PreauthorizationPath(string transId)
    {
        return $"v2.0/preauth/transId/{Uri.EscapeDataString(transId)}.json";
    }

    /// <summary>
    /// Sends a request whose response carries only the <c>code</c> / <c>message</c> envelope.
    /// A 204 No Content, which the YAML documents next to 200, counts as success.
    /// </summary>
    private Task<ComgateResponse> SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken cancellationToken)
    {
        return SendAsync(
            method, path, content, ComgateJsonContext.Default.ComgateResponse, cancellationToken, noContentResult: new ComgateResponse { Code = 0 });
    }

    private async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        HttpContent? content,
        JsonTypeInfo<TResponse> responseType,
        CancellationToken cancellationToken,
        TResponse? noContentResult = null)
        where TResponse : ComgateResponse
    {
        using HttpRequestMessage request = new(method, new Uri(BaseAddress, path));
        request.Headers.Authorization = _authorization;
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Content = content;

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            ComgateResponse? envelope = TryDeserialize(json, ComgateJsonContext.Default.ComgateResponse);
            throw CreateException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"ComGate answered {method} /{path} with HTTP {(int)response.StatusCode} ({response.StatusCode})"),
                envelope,
                response.StatusCode);
        }

        if (noContentResult is not null && response.StatusCode == HttpStatusCode.NoContent)
        {
            return noContentResult;
        }

        TResponse result;
        try
        {
            result = JsonSerializer.Deserialize(json, responseType)
                ?? throw new JsonException("The response body is null.");
        }
        catch (JsonException exception)
        {
            throw new ComgateException($"ComGate answered {method} /{path} with a response that could not be read.", exception)
            {
                StatusCode = response.StatusCode,
            };
        }

        if (result.Code is not 0)
        {
            throw CreateException($"ComGate rejected {method} /{path}", result, response.StatusCode);
        }

        return result;
    }

    private ComgateException CreateException(string prefix, ComgateResponse? envelope, HttpStatusCode statusCode)
    {
        string? comgateMessage = Redact(envelope?.Message);
        StringBuilder message = new(prefix);
        if (envelope?.Code is { } code)
        {
            message.Append(CultureInfo.InvariantCulture, $" with code {code}");
        }

        if (!string.IsNullOrEmpty(comgateMessage))
        {
            message.Append(": ").Append(comgateMessage);
        }

        message.Append('.');
        return new ComgateException(message.ToString())
        {
            RawCode = envelope?.Code,
            ComgateMessage = comgateMessage,
            StatusCode = statusCode,
        };
    }

    private string? Redact(string? text)
    {
        return text?.Replace(_secret, "***", StringComparison.Ordinal);
    }

    private static T? TryDeserialize<T>(string json, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        try
        {
            return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize(json, typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}