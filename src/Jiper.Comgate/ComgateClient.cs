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
                query: "",
                JsonContent.Create(body, ComgateJsonContext.Default.CreatePaymentBody),
                ComgateJsonContext.Default.CreatePaymentResponse,
                hasEnvelope: true,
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
                query: "",
                content: null,
                ComgateJsonContext.Default.PaymentStatusResponse,
                hasEnvelope: true,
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
    public async Task<ChargeRecurringResult> ChargeRecurringAsync(ChargeRecurringRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ChargeRecurringBody body = ChargeRecurringBody.From(request, _testMode, nameof(request));

        ChargeRecurringResponse response = await SendAsync(
                HttpMethod.Post,
                "v2.0/recurring.json",
                query: "",
                JsonContent.Create(body, ComgateJsonContext.Default.ChargeRecurringBody),
                ComgateJsonContext.Default.ChargeRecurringResponse,
                hasEnvelope: true,
                cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrEmpty(response.TransId))
        {
            throw new ComgateException("ComGate charged the Recurring payment but returned no transId.")
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
        }

        return new ChargeRecurringResult(response.TransId);
    }

    /// <inheritdoc/>
    public async Task CancelPaymentAsync(string transId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);

        await SendAsync(
                HttpMethod.Delete,
                $"v2.0/payment/transId/{Uri.EscapeDataString(transId)}.json",
                query: "",
                content: null,
                ComgateJsonContext.Default.ComgateResponse,
                hasEnvelope: true,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task RefundAsync(RefundRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RefundBody body = RefundBody.From(request, _testMode, nameof(request));

        await SendAsync(
                HttpMethod.Post,
                "v2.0/refund.json",
                query: "",
                JsonContent.Create(body, ComgateJsonContext.Default.RefundBody),
                ComgateJsonContext.Default.ComgateResponse,
                hasEnvelope: true,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task RefundPosAsync(PosRefundRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        PosRefundBody body = PosRefundBody.From(request, nameof(request));

        await SendAsync(
                HttpMethod.Post,
                "v2.0/refundPos.json",
                query: "",
                JsonContent.Create(body, ComgateJsonContext.Default.PosRefundBody),
                ComgateJsonContext.Default.ComgateResponse,
                hasEnvelope: true,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PaymentMethodDetails>> GetPaymentMethodsAsync(
        GetPaymentMethodsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        string query = PaymentMethodsQuery.From(request, nameof(request));

        PaymentMethodsResponse response = await SendAsync(
                HttpMethod.Get,
                "v2.0/method.json",
                query,
                content: null,
                ComgateJsonContext.Default.PaymentMethodsResponse,
                hasEnvelope: false,
                cancellationToken)
            .ConfigureAwait(false);

        if (response.Methods is null || response.Methods.Exists(static method => string.IsNullOrWhiteSpace(method.Id)))
        {
            throw new ComgateException("ComGate returned no list of Payment methods, or a method without an id.");
        }

        return response.Methods.ConvertAll(static method => new PaymentMethodDetails
        {
            Id = new PaymentMethod(method.Id!),
            Group = method.Group,
            GroupLabel = method.GroupLabel,
            Name = method.Name,
            ShortName = method.ShortName,
            Description = method.Description,
            Logo = WireFormat.ToUri(method.Logo),
            Logo120Centered = WireFormat.ToUri(method.Logo120Centered),
            Logo240 = WireFormat.ToUri(method.Logo240),
            Logo240Centered = WireFormat.ToUri(method.Logo240Centered),
            Logo150Square = WireFormat.ToUri(method.Logo150Square),
            Logo100Square = WireFormat.ToUri(method.Logo100Square),
        });
    }

    /// <inheritdoc/>
    public async Task<string> GetApplePayDomainAssociationAsync(Currency? currency = null, CancellationToken cancellationToken = default)
    {
        string query = currency is { } value
            ? "?currency=" + ComgateEnumConverter<Currency>.ToWireValue(value)
            : "";

        ApplePayDomainAssociationResponse response = await SendAsync(
                HttpMethod.Get,
                "v2.0/appleDomainAssociation.json",
                query,
                content: null,
                ComgateJsonContext.Default.ApplePayDomainAssociationResponse,
                hasEnvelope: false,
                cancellationToken)
            .ConfigureAwait(false);

        return string.IsNullOrEmpty(response.FileContent)
            ? throw new ComgateException("ComGate returned no Apple Pay domain association file content.")
            : response.FileContent;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Transfer>> GetTransferListAsync(DateOnly transferDate, CancellationToken cancellationToken = default)
    {
        List<TransferResponse> response = await SendForArrayAsync(
                $"v2.0/transferList/date/{transferDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.json",
                TestQuery,
                ComgateJsonContext.Default.ListTransferResponse,
                cancellationToken)
            .ConfigureAwait(false);

        return response
            .Select(item => item?.ToTransfer()
                ?? throw new ComgateException("ComGate returned a Transfer without transferId or transferDate."))
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<TransferPayment>> GetTransferDetailAsync(long transferId, CancellationToken cancellationToken = default)
    {
        // Rows are read one by one, so that an unreadable row can be reported by its index and typ.
        List<JsonElement> rows = await SendForArrayAsync(
                string.Create(CultureInfo.InvariantCulture, $"v2.0/singleTransfer/transferId/{transferId}.json"),
                TestQuery,
                ComgateJsonContext.Default.ListJsonElement,
                cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(ReadTransferRow).ToList();
    }

    /// <summary>
    /// Reads a row of the Transfer detail, or throws naming the row's index, its <c>typ</c> and the field that is
    /// missing or invalid, but no value that could be personal data.
    /// </summary>
    private static TransferPayment ReadTransferRow(JsonElement row, int index)
    {
        if (row.ValueKind != JsonValueKind.Object)
        {
            throw new ComgateException(string.Create(
                CultureInfo.InvariantCulture,
                $"ComGate returned Transfer row {index} as {row.ValueKind} instead of an object."));
        }

        string type = TransferRowType(row);
        TransferPaymentResponse? response;
        try
        {
            response = row.Deserialize(ComgateJsonContext.Default.TransferPaymentResponse);
        }
        catch (JsonException exception)
        {
            throw new ComgateException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"ComGate returned Transfer row {index} (typ {type}) with an invalid {FieldName(exception.Path)}."),
                exception);
        }

        return response?.ToPayment()
            ?? throw new ComgateException(string.Create(
                CultureInfo.InvariantCulture, $"ComGate returned Transfer row {index} (typ {type}) without typ."));
    }

    /// <summary>The row's <c>typ</c> as sent, for error messages, or <c>missing</c>.</summary>
    private static string TransferRowType(JsonElement row)
    {
        foreach (JsonProperty property in row.EnumerateObject())
        {
            if (string.Equals(property.Name, "typ", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind switch
                {
                    JsonValueKind.String when property.Value.GetString() is { Length: > 0 and <= 20 } text => $"'{text}'",
                    JsonValueKind.Number => property.Value.GetRawText(),
                    _ => property.Value.ValueKind.ToString(),
                };
            }
        }

        return "missing";
    }

    /// <summary>The key a JSON path such as <c>$['Datum založení']</c> or <c>$.typ</c> points to.</summary>
    private static string FieldName(string? path)
    {
        string? key = path switch
        {
            ['$', '[', '\'', .. var rest] => rest.Split("']")[0],
            ['$', '.', .. var rest] => rest.Split('.', '[')[0],
            _ => null,
        };

        return string.IsNullOrEmpty(key) ? "value" : $"'{key}'";
    }

    /// <inheritdoc/>
    public async Task CapturePreauthorizationAsync(string transId, decimal? amount = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);
        CapturePreauthorizationBody body = new()
        {
            Amount = amount is { } value ? WireFormat.ToMinorUnits(value, nameof(amount)) : null,
        };

        await SendForPreauthorizationAsync(
                HttpMethod.Put,
                transId,
                JsonContent.Create(body, ComgateJsonContext.Default.CapturePreauthorizationBody),
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ReleasePreauthorizationAsync(string transId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transId);

        await SendForPreauthorizationAsync(HttpMethod.Delete, transId, null, cancellationToken).ConfigureAwait(false);
    }

    private string TestQuery => _testMode ? "?test=true" : "?test=false";

    /// <inheritdoc/>
    public async Task<ComgateFile?> GetSingleTransferCsvAsync(long transferId, CancellationToken cancellationToken = default)
    {
        SingleTransferFileResponse? response = await TrySendAsync(
                string.Create(CultureInfo.InvariantCulture, $"v2.0/csvSingleTransfer/transferId/{transferId}.json"),
                TestQuery,
                ComgateJsonContext.Default.SingleTransferFileResponse,
                cancellationToken)
            .ConfigureAwait(false);

        return response is null ? null : ToFile(response, response.Csv, "csv");
    }

    /// <inheritdoc/>
    public async Task<ComgateFile?> GetSingleTransferAboAsync(
        long transferId,
        AboVersion? version = null,
        AboEncoding? encoding = null,
        CancellationToken cancellationToken = default)
    {
        SingleTransferFileResponse? response = await TrySendAsync(
                string.Create(CultureInfo.InvariantCulture, $"v2.0/aboSingleTransfer/transferId/{transferId}.json"),
                AboQuery(version, encoding),
                ComgateJsonContext.Default.SingleTransferFileResponse,
                cancellationToken)
            .ConfigureAwait(false);

        return response is null ? null : ToFile(response, response.Abo, "abo");
    }

    /// <inheritdoc/>
    public Task<ComgateFile?> DownloadDailyCsvAsync(DateOnly day, CancellationToken cancellationToken = default)
    {
        return DownloadDailyAsync("csv", day, TestQuery, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ComgateFile?> DownloadDailyAboAsync(
        DateOnly day,
        AboVersion? version = null,
        AboEncoding? encoding = null,
        CancellationToken cancellationToken = default)
    {
        return DownloadDailyAsync("abo", day, AboQuery(version, encoding), cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<GatewayConfigurationResult> UpdateConfigurationAsync(GatewayConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        GatewayConfigurationBody body = GatewayConfigurationBody.From(configuration, nameof(configuration));

        GatewayConfigurationResponse response = await SendAsync(
                HttpMethod.Post,
                "v2.0/config.json",
                query: "",
                JsonContent.Create(body, ComgateJsonContext.Default.GatewayConfigurationBody),
                ComgateJsonContext.Default.GatewayConfigurationResponse,
                hasEnvelope: true,
                cancellationToken)
            .ConfigureAwait(false);

        return response.ToResult()
            ?? throw new ComgateException("ComGate returned a gateway configuration with a logo or background that isn't a base64 data URI.")
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
    }

    private async Task<ComgateFile?> DownloadDailyAsync(string format, DateOnly day, string query, CancellationToken cancellationToken)
    {
        string dayText = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string path = $"v2.0/{format}Download/date/{dayText}";

        using HttpResponseMessage response = await SendForResponseAsync(
                HttpMethod.Get, path, query, content: null, ["application/zip", "application/json"], cancellationToken)
            .ConfigureAwait(false);
        byte[] content = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NoContent || content.Length == 0)
        {
            return null;
        }

        if (IsJson(response.Content.Headers.ContentType, content))
        {
            ComgateResponse? envelope = TryDeserialize(Encoding.UTF8.GetString(content), ComgateJsonContext.Default.ComgateResponse);
            if (envelope?.Code is not (0 or null))
            {
                throw CreateException($"ComGate rejected GET /{path}", envelope, response.StatusCode);
            }

            throw new ComgateException($"ComGate answered GET /{path} with JSON instead of a ZIP archive.")
            {
                RawCode = envelope?.Code,
                ComgateMessage = Redact(envelope?.Message),
                StatusCode = response.StatusCode,
            };
        }

        ContentDispositionHeaderValue? disposition = response.Content.Headers.ContentDisposition;
        string fileName = SafeFileName(disposition?.FileNameStar ?? disposition?.FileName) ?? $"{format}-{dayText}.zip";
        return new ComgateFile(fileName, content);
    }

    private ComgateFile ToFile(SingleTransferFileResponse response, string? base64, string field)
    {
        string? fileName = SafeFileName(response.FileName);
        if (fileName is null || base64 is null)
        {
            throw new ComgateException($"ComGate returned a Transfer statement without nazev or {field}.")
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
        }

        try
        {
            return new ComgateFile(fileName, Convert.FromBase64String(base64));
        }
        catch (FormatException exception)
        {
            throw new ComgateException($"ComGate returned a Transfer statement whose {field} isn't valid base64.", exception)
            {
                RawCode = response.Code,
                ComgateMessage = Redact(response.Message),
            };
        }
    }

    /// <summary>
    /// Builds the query string of an ABO operation: the version and encoding when set, and always Test mode.
    /// </summary>
    private string AboQuery(AboVersion? version, AboEncoding? encoding)
    {
        StringBuilder query = new("?");
        if (version is { } aboVersion)
        {
            query.Append("type=").Append(ComgateEnumConverter<AboVersion>.ToWireValue(aboVersion)).Append('&');
        }

        if (encoding is { } aboEncoding)
        {
            query.Append("encoding=").Append(ComgateEnumConverter<AboEncoding>.ToWireValue(aboEncoding)).Append('&');
        }

        return query.Append(TestQuery.AsSpan(1)).ToString();
    }

    /// <summary>
    /// Sends a request to <c>/v2.0/preauth/transId/{transId}.json</c>, whose response carries only the
    /// <c>code</c> / <c>message</c> envelope. A 204 No Content, which the YAML documents next to 200, counts as success.
    /// </summary>
    private async Task SendForPreauthorizationAsync(
        HttpMethod method,
        string transId,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        string path = $"v2.0/preauth/transId/{Uri.EscapeDataString(transId)}.json";
        (string json, HttpStatusCode statusCode) = await SendCoreAsync(method, path, "", content, cancellationToken).ConfigureAwait(false);

        if (statusCode == HttpStatusCode.NoContent)
        {
            return;
        }

        ComgateResponse result = Deserialize(json, ComgateJsonContext.Default.ComgateResponse, method, path, statusCode);
        if (result.Code is not 0)
        {
            throw CreateException($"ComGate rejected {method} /{path}", result, statusCode);
        }
    }

    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The path relative to the base address. Error messages quote it, so it carries no data.</param>
    /// <param name="query">The query string including its leading <c>?</c>, or an empty string.</param>
    /// <param name="content">The request body, if any.</param>
    /// <param name="responseType">The type to read the response as.</param>
    /// <param name="hasEnvelope">
    /// Whether every response carries the <c>code</c> / <c>message</c> envelope. When it doesn't, a missing
    /// <c>code</c> means success and only a non-zero one is an error.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    private async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        string query,
        HttpContent? content,
        JsonTypeInfo<TResponse> responseType,
        bool hasEnvelope,
        CancellationToken cancellationToken)
        where TResponse : ComgateResponse
    {
        (string json, HttpStatusCode statusCode) = await SendCoreAsync(method, path, query, content, cancellationToken).ConfigureAwait(false);
        TResponse result = Deserialize(json, responseType, method, path, statusCode);

        if (hasEnvelope ? result.Code is not 0 : result.Code is not (null or 0))
        {
            throw CreateException($"ComGate rejected {method} /{path}", result, statusCode);
        }

        return result;
    }

    /// <summary>
    /// Sends a GET whose successful response is a bare JSON array rather than the <c>code</c> / <c>message</c> envelope.
    /// An empty body (HTTP 204) reads as an empty list; an envelope instead of the array is treated as an error.
    /// </summary>
    private async Task<List<TItem>> SendForArrayAsync<TItem>(
        string path,
        string query,
        JsonTypeInfo<List<TItem>> responseType,
        CancellationToken cancellationToken)
    {
        HttpMethod method = HttpMethod.Get;
        (string json, HttpStatusCode statusCode) = await SendCoreAsync(method, path, query, null, cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        if (json.AsSpan().TrimStart().StartsWith("{"))
        {
            ComgateResponse envelope = Deserialize(json, ComgateJsonContext.Default.ComgateResponse, method, path, statusCode);
            throw CreateException($"ComGate rejected {method} /{path}", envelope, statusCode);
        }

        return Deserialize(json, responseType, method, path, statusCode);
    }

    /// <summary>
    /// Sends a GET whose response carries the <c>code</c> / <c>message</c> envelope, or returns <see langword="null"/>
    /// when ComGate answers 204 No Content.
    /// </summary>
    private async Task<TResponse?> TrySendAsync<TResponse>(
        string path,
        string query,
        JsonTypeInfo<TResponse> responseType,
        CancellationToken cancellationToken)
        where TResponse : ComgateResponse
    {
        HttpMethod method = HttpMethod.Get;
        (string json, HttpStatusCode statusCode) = await SendCoreAsync(method, path, query, null, cancellationToken).ConfigureAwait(false);
        if (statusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        TResponse result = Deserialize(json, responseType, method, path, statusCode);
        if (result.Code is not 0)
        {
            throw CreateException($"ComGate rejected {method} /{path}", result, statusCode);
        }

        return result;
    }

    private async Task<(string Json, HttpStatusCode StatusCode)> SendCoreAsync(
        HttpMethod method,
        string path,
        string query,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendForResponseAsync(method, path, query, content, ["application/json"], cancellationToken)
            .ConfigureAwait(false);
        string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return (json, response.StatusCode);
    }

    /// <summary>
    /// Sends an authenticated request and returns the response, or throws when its HTTP status isn't a success.
    /// </summary>
    private async Task<HttpResponseMessage> SendForResponseAsync(
        HttpMethod method,
        string path,
        string query,
        HttpContent? content,
        string[] accept,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, new Uri(BaseAddress, path + query));
        request.Headers.Authorization = _authorization;
        foreach (string mediaType in accept)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(mediaType));
        }

        request.Content = content;

        HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            ComgateResponse? envelope = TryDeserialize(json, ComgateJsonContext.Default.ComgateResponse);
            throw CreateException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"ComGate answered {method} /{path} with HTTP {(int)response.StatusCode} ({response.StatusCode})"),
                envelope,
                response.StatusCode);
        }
    }

    private static T Deserialize<T>(string json, JsonTypeInfo<T> typeInfo, HttpMethod method, string path, HttpStatusCode statusCode)
    {
        try
        {
            return JsonSerializer.Deserialize(json, typeInfo)
                ?? throw new JsonException("The response body is null.");
        }
        catch (JsonException exception)
        {
            throw new ComgateException($"ComGate answered {method} /{path} with a response that could not be read.", exception)
            {
                StatusCode = statusCode,
            };
        }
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

    /// <summary>
    /// Returns the file name without any directory part, or <see langword="null"/> when nothing usable is left.
    /// </summary>
    private static string? SafeFileName(string? fileName)
    {
        string? name = fileName?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        name = name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
        return string.IsNullOrWhiteSpace(name) || name is "." or ".." ? null : name;
    }

    private static bool IsJson(MediaTypeHeaderValue? contentType, byte[] content)
    {
        if (contentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
        {
            return true;
        }

        foreach (byte b in content)
        {
            if (b is not ((byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
            {
                return b == (byte)'{';
            }
        }

        return false;
    }
}