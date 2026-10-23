# Jiper.Comgate

Typed .NET client for the [ComGate](https://www.comgate.cz) payment gateway REST API v2.0.

> **Work in progress.** Not yet usable; preview packages are published as `0.1.0-preview.N`.

| Package | Purpose |
|---|---|
| `Jiper.Comgate` | API client, models, notification parsing and secret verification, `AddComgate()` DI registration |
| `Jiper.Comgate.AspNetCore` | `MapComgateWebhook()` endpoint for ASP.NET Core |

Targets `net10.0`.

## Usage

```json
{
  "Comgate": {
    "Merchant": "123456",
    "Secret": "<from user secrets or environment>",
    "TestMode": true
  }
}
```

`TestMode` has no default: startup fails unless it is set to `true` or `false`, because ComGate treats a request without `test` as production.

```csharp
using Jiper.Comgate;
using Jiper.Comgate.Models;

builder.Services.AddComgate(builder.Configuration.GetSection("Comgate"));

// Inject IComgateClient:
CreatePaymentResult payment = await comgate.CreatePaymentAsync(new CreatePaymentRequest
{
    Amount = 199.90m,
    Currency = Currency.CZK,
    Label = "Order 445566",
    RefId = "445566",
    Method = PaymentMethod.All,
    Email = "payer@example.com",
}, cancellationToken);

// Store payment.TransId and redirect the payer to payment.Redirect.

PaymentStatusResult status = await comgate.GetPaymentStatusAsync(payment.TransId, cancellationToken);
if (status.Status == PaymentStatus.Paid)
{
    // Fulfil the order. status.Amount and status.Fee are in major units (Fee is null when ComGate reports "unknown").
}

// Cancel a PENDING Payment, or refund a paid one in full or in part:
await comgate.CancelPaymentAsync(payment.TransId, cancellationToken);
await comgate.RefundAsync(new RefundRequest { TransId = payment.TransId, Amount = 50m }, cancellationToken);

// Refund a terminal (POS) Payment by its variable symbol and date:
await comgate.RefundPosAsync(new PosRefundRequest
{
    VariableSymbol = "7654321",
    Amount = 50m,
    Date = new DateOnly(2026, 10, 22),
}, cancellationToken);

// List the methods to render your own picker; pass method.Id as CreatePaymentRequest.Method.
IReadOnlyList<PaymentMethodDetails> methods = await comgate.GetPaymentMethodsAsync(
    new GetPaymentMethodsRequest { Currency = Currency.CZK, Language = Language.English, Amount = 199.90m },
    cancellationToken);

// Serve this at /.well-known/apple-developer-merchantid-domain-association.
string appleFile = await comgate.GetApplePayDomainAssociationAsync(Currency.CZK, cancellationToken);
```

Reconcile payouts from the Transfers of a day:

```csharp
foreach (Transfer transfer in await comgate.GetTransferListAsync(new DateOnly(2026, 10, 21), cancellationToken))
{
    foreach (TransferPayment row in await comgate.GetTransferDetailAsync(transfer.TransferId, cancellationToken))
    {
        // row.RefId, row.TransId, row.Amount, row.TransferredAmount, row.Fee (major units; fees can be negative),
        // row.CreatedAt and row.PaidAt (with the Europe/Prague offset).
    }
}
```

A Payment created with `Preauthorization = true` only reserves the money. Once its status is `Authorized`, capture it (in full, or a lower Amount) or release it:

```csharp
await comgate.CapturePreauthorizationAsync(transId, cancellationToken: cancellationToken);  // full Amount
await comgate.CapturePreauthorizationAsync(transId, 150.00m, cancellationToken);           // part of it
await comgate.ReleasePreauthorizationAsync(transId, cancellationToken);                    // return it to the payer
```

A paid Payment created with `InitRecurring = true` can be charged again without the payer taking part:

```csharp
ChargeRecurringResult charge = await comgate.ChargeRecurringAsync(new ChargeRecurringRequest
{
    InitRecurringId = payment.TransId,
    Amount = 199.90m,
    Currency = Currency.CZK,
    Label = "Subscription",
    RefId = "445567",
}, cancellationToken);
// charge.TransId identifies the new Payment.
```

Transfer statements and daily archives download as a `ComgateFile` (file name and content bytes):

```csharp
ComgateFile? csv = await comgate.GetSingleTransferCsvAsync(transferId, cancellationToken);
ComgateFile? abo = await comgate.GetSingleTransferAboAsync(transferId, AboVersion.V2, AboEncoding.Windows1250, cancellationToken);
ComgateFile? dailyZip = await comgate.DownloadDailyCsvAsync(new DateOnly(2026, 10, 21), cancellationToken);
// null when ComGate answers 204 No Content.
```

Update the gateway configuration; only the values you set are sent:

```csharp
GatewayConfigurationResult config = await comgate.UpdateConfigurationAsync(new GatewayConfiguration
{
    Logo = new GatewayImage("image/png", await File.ReadAllBytesAsync("logo.png", cancellationToken)),
    HeaderColor = "#F2C7AF",
    NotificationUrl = new Uri("https://shop.example.com/comgate/notification"),
    AllowedIpAddresses = ["203.0.113.10/32"],
}, cancellationToken);
```

A non-zero ComGate result code or a non-success HTTP status throws `ComgateException`.

### Notifications

ComGate sends a Notification to your Webhook when a Payment's status changes: JSON for v2.0 Payments, form-urlencoded for v1.0-style ones. In ASP.NET Core, map the Webhook with `Jiper.Comgate.AspNetCore`:

```csharp
app.MapComgateWebhook("/comgate/notification", async (notification, comgate, cancellationToken) =>
{
    // A Notification is only a hint, never proof of payment: re-check the status and act on that.
    PaymentStatusResult status = await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
});

// A keyed account: verifies against its secret, and IComgateClient is that account's client.
app.MapComgateWebhook("/comgate/sk/notification", "sk", async (notification, comgate, cancellationToken) => { /* ... */ });

// Other services come from DI; give the parameter types (up to two services after the Notification).
app.MapComgateWebhook("/comgate/notification", async (ComgateNotification notification, IComgateClient comgate,
    OrderService orders, CancellationToken cancellationToken) => { /* ... */ });
```

The Webhook answers a POST: `400` for a malformed body, `401` for a wrong secret (the handler isn't invoked for either), and `200` once the handler completes. An exception from the handler propagates, so ComGate retries. It binds nothing by reflection, so it is trimming- and native AOT-safe.

Elsewhere, parse the raw body and verify the echoed secret (compared in constant time) against the account's options:

```csharp
ComgateNotification notification = ComgateNotification.Parse(rawBody, contentType); // FormatException if malformed
if (!notification.VerifySecret(options))  // IOptions<ComgateOptions>.Value, or IOptionsMonitor<ComgateOptions>.Get("sk")
{
    return 401;
}

// A Notification is only a hint, never proof of payment: re-check the status and act on that.
PaymentStatusResult status = await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
```

Answer 2xx only after your handler succeeds; ComGate retries otherwise, so handle each `TransId` idempotently. An unknown status parses as `Status = null` with the original in `RawStatus`. The secret is never exposed by the model or its `ToString()`.

### Several merchant accounts

Register each extra account under a key, with its own options (each is validated separately, so each needs its own `TestMode`), and inject it with `[FromKeyedServices]`. The unkeyed registration keeps working alongside:

```csharp
builder.Services.AddComgate(builder.Configuration.GetSection("Comgate"));
builder.Services.AddComgate("sk", builder.Configuration.GetSection("ComgateSk"));

public sealed class SlovakCheckout([FromKeyedServices("sk")] IComgateClient comgate) { /* ... */ }
```

Each key gets its own named `HttpClient` from `IHttpClientFactory`; the returned builder configures only that account's handlers.

### Without dependency injection

For consoles and scripts, construct the client directly. It sends the same requests as the registered one:

```csharp
using HttpClient httpClient = new();
ComgateClient comgate = new(httpClient, new ComgateOptions { Merchant = "123456", Secret = secret, TestMode = true });
```

## Retries

The client never retries requests. Payment creation and refunds have no idempotency key, so retrying a timed-out POST can create a second payment or refund twice. If you add resilience to the `HttpClient`, retry GET operations only.

## Development

- `docs/comgate/` — vendored ComGate API spec and notes (source of truth for the client).
- `docs/adr/` — architecture decisions.
- `CONTEXT.md` — domain glossary.

Integration tests call the real ComGate API, always in Test mode. They run only when credentials are provided, either via user secrets on the test project:

```sh
dotnet user-secrets --project tests/Jiper.Comgate.Tests set Comgate:Merchant <merchant-id>
dotnet user-secrets --project tests/Jiper.Comgate.Tests set Comgate:Secret <secret>
```

or via the environment variables `Comgate__Merchant` and `Comgate__Secret` (these win over user secrets). CI sets them from the repository secrets `COMGATE_MERCHANT` and `COMGATE_SECRET`.

Without credentials, the integration tests are reported as skipped and `dotnet test` still passes.

Integration tests carry the trait `Category=Integration`, so you can run them on their own or leave them out:

```sh
dotnet test -- --filter-trait "Category=Integration"
dotnet test -- --filter-not-trait "Category=Integration"
```

Each run creates real Test-mode Payments (visible in the Client Portal); they stay PENDING until they expire.

## Releasing

Push a tag `v<version>` (e.g. `v0.1.0-preview.1`); the release workflow packs and publishes to nuget.org. The version comes from the tag (MinVer).

## License

MIT
