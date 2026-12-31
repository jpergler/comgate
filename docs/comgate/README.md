# ComGate API reference (vendored)

Copied from [comgate-payments/claude-plugin](https://github.com/comgate-payments/claude-plugin)
at commit `db9f514bb1995639efc0f72c9147409d55aab451` (2026-05-04), under the MIT license in `LICENSE`.

- `openapi-v2.yaml` — REST API v2.0 spec; source of truth where the other files disagree.
- `api-overview.md`, `webhooks.md`, `states.md`, `error-codes.md`, `security-checklist.md` — supporting notes.

## Known deviations

Differences between the real API (seen in Test mode) and the vendored spec. The client
follows the real API; each entry says which operation is affected and how the client handles it.

- **Notification, payer's name.** `webhooks.md` shows `fullName`; ComGate sends `full_name`, as its [web documentation](https://apidoc.comgate.cz/en/push-notifikace/) says. The client reads `full_name`. Seen in Test mode, 2026-12-31 (`tests/Jiper.Comgate.Tests/Fixtures/Notification/paid-test-mode.json`).
