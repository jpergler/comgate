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
```

A non-zero ComGate result code or a non-success HTTP status throws `ComgateException`.

## Retries

The client never retries requests. Payment creation has no idempotency key, so retrying a timed-out POST can create a second payment. If you add resilience to the `HttpClient`, retry GET operations only.

## Development

- `docs/comgate/` — vendored ComGate API spec and notes (source of truth for the client).
- `docs/adr/` — architecture decisions.
- `CONTEXT.md` — domain glossary.

Integration tests against ComGate's test mode run only when credentials are provided, either via environment variables or user secrets:

```sh
dotnet user-secrets --project tests/Jiper.Comgate.Tests set Comgate:Merchant <merchant-id>
dotnet user-secrets --project tests/Jiper.Comgate.Tests set Comgate:Secret <secret>
```

Without them, the integration tests are skipped.

## Releasing

Push a tag `v<version>` (e.g. `v0.1.0-preview.1`); the release workflow packs and publishes to nuget.org. The version comes from the tag (MinVer).

## License

MIT
