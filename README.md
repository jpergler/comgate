# Jiper.Comgate

Typed .NET client for the [ComGate](https://www.comgate.cz) payment gateway REST API v2.0.

> **Work in progress.** Not yet usable; preview packages are published as `0.1.0-preview.N`.

| Package | Purpose |
|---|---|
| `Jiper.Comgate` | API client, models, notification parsing and secret verification, `AddComgate()` DI registration |
| `Jiper.Comgate.AspNetCore` | `MapComgateWebhook()` endpoint for ASP.NET Core |

Targets `net10.0`.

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
