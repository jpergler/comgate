# Jiper.Comgate

Typed .NET client for the [ComGate](https://www.comgate.cz) payment gateway REST API v2.0.

> **Preview.** Every operation of the ComGate REST API v2.0 is implemented and tested against ComGate's Test mode. Until 1.0, packages are published as `0.x` previews and the public API may still change between versions.

| Package | Purpose |
|---|---|
| `Jiper.Comgate` | API client, models, notification parsing and secret verification, `AddComgate()` DI registration |
| `Jiper.Comgate.AspNetCore` | `MapComgateWebhook()` endpoint for ASP.NET Core |

Targets `net10.0`. Both packages are trimming- and native AOT-compatible.

## Install

```sh
dotnet add package Jiper.Comgate --prerelease
```

If you host the Webhook in ASP.NET Core, also add the endpoint package (it references `Jiper.Comgate`, so this one line is enough there):

```sh
dotnet add package Jiper.Comgate.AspNetCore --prerelease
```

## Configuration

Each merchant account has three settings (`ComgateOptions`):

| Setting | What it is |
|---|---|
| `Merchant` | The e-shop identifier (Client Portal: e-shop settings, e-shop connection). |
| `Secret` | The API password of the e-shop connection. Sent only in the `Authorization` header and never logged or included in exception messages. |
| `TestMode` | `true` to create Payments in Test mode (no money moves), `false` for production. **Required.** |

`TestMode` has no default. ComGate treats a request without `test` as production, so a development environment that forgot the flag would silently create real Payments. Instead, options validation runs at startup and the app fails to start unless `TestMode` is set to `true` or `false` ([ADR-0002](https://github.com/jpergler/comgate/blob/main/docs/adr/0002-test-mode-has-no-default.md)). `Merchant` and `Secret` are validated the same way.

Put the non-secret values in `appsettings.json`:

```json
{
  "Comgate": {
    "Merchant": "123456",
    "TestMode": true
  }
}
```

and the secret in user secrets during development (and an environment variable or secret store in production, e.g. `Comgate__Secret`):

```sh
dotnet user-secrets set Comgate:Secret <secret>
```

Then bind the section:

```csharp
using Jiper.Comgate;
using Jiper.Comgate.Models;

builder.Services.AddComgate(builder.Configuration.GetSection("Comgate"));

// or in code:
builder.Services.AddComgate(options =>
{
    options.Merchant = "123456";
    options.Secret = builder.Configuration["Comgate:Secret"]!;
    options.TestMode = builder.Environment.IsDevelopment();
});
```

`AddComgate()` registers `IComgateClient` as a typed `HttpClient` and returns the `IHttpClientBuilder`, so you can add handlers (logging, resilience; see [Retries](#retries)).

### Several merchant accounts

Register each extra account under a key, with its own options (each is validated separately, so each needs its own `TestMode`), and inject it with `[FromKeyedServices]`. The unkeyed registration keeps working alongside:

```csharp
builder.Services.AddComgate(builder.Configuration.GetSection("Comgate"));
builder.Services.AddComgate("sk", builder.Configuration.GetSection("ComgateSk"));

public sealed class SlovakCheckout([FromKeyedServices("sk")] IComgateClient comgate) { /* ... */ }
```

Each key gets its own named `HttpClient` from `IHttpClientFactory`; the returned builder configures only that account's handlers. A keyed account's options are `IOptionsMonitor<ComgateOptions>.Get("sk")`.

### Without dependency injection

For consoles and scripts, construct the client directly. It sends the same requests as the registered one and validates the options in the constructor:

```csharp
using HttpClient httpClient = new();
ComgateClient comgate = new(httpClient, new ComgateOptions { Merchant = "123456", Secret = secret, TestMode = true });
```

## Usage

The examples below use an injected `IComgateClient comgate`. Every method takes an optional `CancellationToken`.

### Create a Payment and redirect the payer

```csharp
CreatePaymentResult payment = await comgate.CreatePaymentAsync(new CreatePaymentRequest
{
    Amount = 199.90m,
    Currency = Currency.CZK,
    Label = "Order 445566",
    RefId = "445566",              // your order number
    Method = PaymentMethod.All,    // or a specific method, e.g. one from GetPaymentMethodsAsync
    Email = "payer@example.com",
}, cancellationToken);

// Store payment.TransId with the order, then send the payer to ComGate:
return Results.Redirect(payment.Redirect.ToString());
```

Store and use `payment.Redirect` as is; don't rewrite its host. After paying, the payer comes back to the return URLs set in the Client Portal (or `PaidUrl`, `CancelledUrl` and `PendingUrl` on the request). The return is not proof of payment: check the status.

### Get its status

```csharp
PaymentStatusResult status = await comgate.GetPaymentStatusAsync(payment.TransId, cancellationToken);
switch (status.Status)
{
    case PaymentStatus.Paid:
        // Fulfil the order. status.Fee is null while ComGate reports it as "unknown".
        break;
    case PaymentStatus.Cancelled:
        // status.ErrorReason says why, when ComGate knows.
        break;
    case PaymentStatus.Pending:
    case PaymentStatus.Authorized:
        break;
    case null:
        // A status this library doesn't know; status.RawStatus has the original.
        break;
}
```

### Cancel or refund

```csharp
// Cancel a PENDING Payment:
await comgate.CancelPaymentAsync(payment.TransId, cancellationToken);

// Refund a paid Payment in full or in part:
await comgate.RefundAsync(new RefundRequest { TransId = payment.TransId, Amount = 50m }, cancellationToken);

// Refund a terminal (POS) Payment by its variable symbol and date:
await comgate.RefundPosAsync(new PosRefundRequest
{
    VariableSymbol = "7654321",
    Amount = 50m,
    Date = new DateOnly(2026, 10, 22),
}, cancellationToken);
```

### Capture a Preauthorization

A Payment created with `Preauthorization = true` only reserves the money. Once its status is `Authorized`, capture it (in full, or a lower Amount) or release it:

```csharp
await comgate.CapturePreauthorizationAsync(transId, cancellationToken: cancellationToken);  // full Amount
await comgate.CapturePreauthorizationAsync(transId, 150.00m, cancellationToken);           // part of it
await comgate.ReleasePreauthorizationAsync(transId, cancellationToken);                    // return it to the payer
```

### Charge a Recurring payment

A paid Payment created with `InitRecurring = true` can be charged again without the payer taking part:

```csharp
ChargeRecurringResult charge = await comgate.ChargeRecurringAsync(new ChargeRecurringRequest
{
    InitRecurringId = initialPayment.TransId,
    Amount = 199.90m,
    Currency = Currency.CZK,
    Label = "Subscription",
    RefId = "445567",
}, cancellationToken);
// charge.TransId identifies the new Payment; check its status like any other.
```

### List Payment methods

Render your own method picker and pass the chosen `Id` as `CreatePaymentRequest.Method`:

```csharp
IReadOnlyList<PaymentMethodDetails> methods = await comgate.GetPaymentMethodsAsync(
    new GetPaymentMethodsRequest { Currency = Currency.CZK, Language = Language.English, Amount = 199.90m },
    cancellationToken);

foreach (PaymentMethodDetails method in methods)
{
    // method.Id, method.Name, method.Description, method.Logo, ...
}

// For Apple Pay, serve this at /.well-known/apple-developer-merchantid-domain-association:
string appleFile = await comgate.GetApplePayDomainAssociationAsync(Currency.CZK, cancellationToken);
```

### Transfers and files

Reconcile payouts from the Transfers of a day (in Test mode, ComGate returns sample Transfers):

```csharp
foreach (Transfer transfer in await comgate.GetTransferListAsync(new DateOnly(2026, 10, 21), cancellationToken))
{
    foreach (TransferPayment row in await comgate.GetTransferDetailAsync(transfer.TransferId, cancellationToken))
    {
        // row.Type, row.RefId, row.TransId, row.Amount, row.TransferredAmount, row.Fee (major units; fees can be
        // negative), row.CreatedAt and row.PaidAt (with the Europe/Prague offset). Only row.Type is guaranteed.
    }
}
```

The Transfer detail has one row per item of the payout, and ComGate fills in only the values that apply to the row's type (`typ`):

| Row | `Type` | What to expect |
| --- | --- | --- |
| Payment | `1` | `TransId`, amounts and fees; `PaidAt`, `Email`, `Label` and `VariableSymbol` as given when the Payment was created. |
| Refund | `2` | `TransId` of the refunded Payment, negative amounts; `Label` and `VariableSymbol` are `null` (ComGate sends `-`). |
| Fee | other | A fee ComGate charged, e.g. the monthly gateway fee (`ProductName` such as `Poplatek - provoz brány 202610`). It has no Payment, so `TransId` is `null`. |

Every property except `Type` is nullable, since ComGate's documentation describes only Payment rows and the other types leave values out. When a row can't be read, the `ComgateException` names the row's index, its `typ` and the field, without the row's personal data.

Transfer statements and daily archives download as a `ComgateFile` (file name and content bytes), or `null` when ComGate answers `204 No Content`:

```csharp
ComgateFile? csv = await comgate.GetSingleTransferCsvAsync(transferId, cancellationToken);
ComgateFile? abo = await comgate.GetSingleTransferAboAsync(transferId, AboVersion.V2, AboEncoding.Windows1250, cancellationToken);
ComgateFile? dailyCsvZip = await comgate.DownloadDailyCsvAsync(new DateOnly(2026, 10, 21), cancellationToken);
ComgateFile? dailyAboZip = await comgate.DownloadDailyAboAsync(new DateOnly(2026, 10, 21), cancellationToken: cancellationToken);

if (csv is not null)
{
    await File.WriteAllBytesAsync(csv.FileName, csv.Content, cancellationToken);
}
```

### Update the gateway configuration

Only the values you set are sent; ComGate keeps the others:

```csharp
GatewayConfigurationResult config = await comgate.UpdateConfigurationAsync(new GatewayConfiguration
{
    Logo = new GatewayImage("image/png", await File.ReadAllBytesAsync("logo.png", cancellationToken)),
    HeaderColor = "#F2C7AF",
    NotificationUrl = new Uri("https://shop.example.com/comgate/notification"),
    AllowedIpAddresses = ["203.0.113.10/32"],
}, cancellationToken);
```

## Webhook

ComGate sends a Notification to your Webhook when a Payment's status changes: JSON for v2.0 Payments, form-urlencoded for v1.0-style ones. In ASP.NET Core, map the Webhook with `Jiper.Comgate.AspNetCore`. It parses the body, verifies the echoed secret and the merchant against the account's options, and then calls your handler with the account's `IComgateClient`:

```csharp
app.MapComgateWebhook("/comgate/notification", async (notification, comgate, cancellationToken) =>
{
    // A Notification is only a hint: re-check the status and act on that.
    PaymentStatusResult status = await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);

    if (status.Status == PaymentStatus.Paid)
    {
        // Fulfil the order once, even if this runs again for the same (TransId, Status).
    }
});

// A keyed account: verifies against its secret, and IComgateClient is that account's client.
app.MapComgateWebhook("/comgate/sk/notification", "sk", async (notification, comgate, cancellationToken) => { /* ... */ });

// Other services come from DI; give the parameter types (up to two services after the Notification).
app.MapComgateWebhook("/comgate/notification", async (ComgateNotification notification, IComgateClient comgate,
    OrderService orders, CancellationToken cancellationToken) =>
{
    PaymentStatusResult status = await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
    await orders.ApplyPaymentStatusAsync(status, cancellationToken); // idempotent on (TransId, Status)
});
```

The Webhook answers a POST: `400` for a malformed body, `401` for a wrong secret or another merchant (the handler isn't invoked for either), and `200` once the handler completes. An exception from the handler propagates, so ComGate gets `500` and redelivers. It binds nothing by reflection, so it is trimming- and native AOT-safe. Set the Webhook's URL in the Client Portal or with `GatewayConfiguration.NotificationUrl`.

#### Rejected Notifications

Your handler doesn't run for a rejected Notification, so the log is the only trace of it. The Webhook logs each one as a warning in the category `Jiper.Comgate.AspNetCore.ComgateWebhook`, with the `transId` and the reason, and never with the secret:

| Answer | Reason in the log |
|---|---|
| `400` | The field that is missing or can't be read. The `transId` is there only when the body has a readable one. |
| `401` | The secret doesn't match the account. |
| `401` | The Notification is for another merchant, with both merchants. |

#### Redelivery

[According to ComGate](https://apidoc.comgate.cz/push-notifikace/), a Notification counts as received when the answer is 200, 201, 202, 204 or 205. After any other answer, whatever the code, ComGate sends it again, up to 1000 times, and only when all attempts fail does it e-mail the merchant's contact.

So a genuine Notification answered with `401`, for example after the API password changed and `ComgateOptions.Secret` didn't, isn't lost: it comes again and passes once the secret is right. Watch the warnings above to learn about it early; ComGate's e-mail comes late.

The handler can also pass just the `TransId` to your own service. The library's types then stay in this one place, and the rest of the app doesn't depend on them:

```csharp
app.MapComgateWebhook("/comgate/notification", (ComgateNotification notification, IPaymentUpdates payments, CancellationToken cancellationToken) =>
    payments.CheckAsync(notification.TransId, cancellationToken)); // asks ComGate for the status and stores it
```

Outside ASP.NET Core, parse the raw body and verify the echoed secret (compared in constant time) against the account's options:

```csharp
ComgateNotification notification = ComgateNotification.Parse(rawBody, contentType); // FormatException if malformed
if (!notification.VerifySecret(options) || notification.Merchant != options.Merchant)  // IOptions<ComgateOptions>.Value, or IOptionsMonitor<ComgateOptions>.Get("sk")
{
    return 401;
}

PaymentStatusResult status = await comgate.GetPaymentStatusAsync(notification.TransId, cancellationToken);
```

An unknown status parses as `Status = null` with the original in `RawStatus`. The secret is never exposed by the model or its `ToString()`.

### Notifications are hints

Treat a Notification as "something changed on this Payment", never as proof of payment:

- **Re-check the status.** Call `GetPaymentStatusAsync(notification.TransId)` and act on the status ComGate returns, not on the fields of the Notification. The status call is authenticated with your secret; the Notification is only as trustworthy as the request that delivered it.
- **Process idempotently on `(TransId, Status)`.** ComGate redelivers a Notification (up to 1000 times) until your Webhook answers `2xx`, so the same one can arrive more than once, and Notifications for one Payment can arrive out of order. Record which `(TransId, Status)` pairs you have already handled and make handling one a second time a no-op, so an order is never fulfilled or credited twice.
- **Answer `2xx` only after you have handled it.** If your handler fails, let it fail (`MapComgateWebhook` lets the exception propagate) so ComGate tries again.

## Error handling

When ComGate rejects a request or answers with a non-success HTTP status, the client throws `ComgateException`:

| Property | Meaning |
|---|---|
| `Code` | The result code as a `ComgateErrorCode` (e.g. `RefundAmountTooHigh`, `InvalidEmailForRecurring`), `Unknown` for an undocumented code, or `null` when the response had none. |
| `RawCode` | The result code exactly as ComGate returned it. |
| `ComgateMessage` | ComGate's description of the error, if any. |
| `StatusCode` | The HTTP status of the response, or `null` when there was no response. |

`ComgateException` is also thrown when a successful response can't be read (for example, a required field is missing). Its `Message` never contains the merchant's secret.

```csharp
try
{
    await comgate.RefundAsync(new RefundRequest { TransId = transId, Amount = 500m }, cancellationToken);
}
catch (ComgateException exception) when (exception.Code == ComgateErrorCode.RefundAmountTooHigh)
{
    // Refund less.
}
```

Invalid input is caught before anything is sent and throws `ArgumentException` (or `ArgumentNullException` / `ArgumentOutOfRangeException`); see [Amounts](#amounts). Network failures and timeouts surface from `HttpClient` unchanged, as `HttpRequestException` or `TaskCanceledException`.

## Amounts

Every Amount (and fee) is a `decimal` in major units of the currency: `199.90m` means CZK 199.90. The client converts to and from ComGate's integer minor units (`19990`) on the wire, so you never handle cents yourself.

These inputs are rejected with `ArgumentException` before anything is sent:

- an Amount with more than two decimal places (e.g. `10.005m`), rather than silently rounding it;
- an Amount whose minor units don't fit a 32-bit integer (above about 21 million).

Other checks, such as a minimum Amount or a refund higher than the Payment, are ComGate's and come back as `ComgateException`. Fees read from ComGate can be negative, and an unknown fee reads as `null`.

## Retries

The client never retries a request ([ADR-0004](https://github.com/jpergler/comgate/blob/main/docs/adr/0004-no-built-in-retries.md)). Creating a Payment, charging a Recurring payment and refunding have no idempotency key: if a POST times out, ComGate may still have processed it, and sending it again can create a second Payment, charge the payer twice or refund twice.

Only GET operations (status, Payment methods, Transfers, statements and downloads) are safe to retry blindly. If you add resilience to the `HttpClient` (e.g. with `Microsoft.Extensions.Http.Resilience`), restrict retries to GET:

```csharp
builder.Services.AddComgate(builder.Configuration.GetSection("Comgate"))
    .AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
```

After a timed-out POST, check what happened before trying again: look the Payment up by status, or wait for its Notification.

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

### Contract tests against production

Test mode answers with sample data that doesn't cover everything production sends (e.g. fee rows in the Transfer detail). The contract tests use the same credentials as the integration tests, but in production mode: they read the Transfers of the last 92 days and fail on any Transfer or row the client can't read. They call only GET endpoints, so they can't create or change anything. Run them before every release and whenever ComGate changes its API:

```sh
dotnet test -- --filter-trait "Category=Contract"
```

Without credentials they are skipped, like the integration tests. CI leaves them out (`--filter-not-trait "Category=Contract"`), so they never run against production there even if the secrets are set.

When a production response doesn't read, add it anonymised to `tests/Jiper.Comgate.Tests/Fixtures/` (see the README there) as a regression test before fixing the client.

### Sample app

[`samples/Jiper.Comgate.Sample`](https://github.com/jpergler/comgate/tree/main/samples/Jiper.Comgate.Sample) creates a test Payment, receives its Notification through a Cloudflare tunnel and shows what ComGate really sent. Use it to check the Webhook against the real ComGate.

## Releasing

Push a tag `v<version>` (e.g. `v0.1.0-preview.1`); the release workflow packs and publishes to nuget.org. The version comes from the tag (MinVer).

## License

MIT
