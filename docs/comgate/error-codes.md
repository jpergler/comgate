# Error codes

> **Summary**: meaning of the `code` field returned by Comgate, and recommended user-facing messaging.
>
> **When to read this**: writing error-handling branches, drafting payer-facing copy, or debugging "why is the API returning code N".

## Code table (subset)

| code | Meaning | Merchant action | Suggested user message |
|---|---|---|---|
| `0` | OK | Continue. | (no message — success) |
| `1100` | Unknown error / parsing error | Inspect request body. Often a wrong type (`price` as float). | "Payment could not be initiated. Please try again." |
| `1102` | Invalid `Authorization` header | Verify Basic auth and `merchant:secret` content. | (internal log only) |
| `1103` | Method not allowed for this merchant | Check that the chosen method is enabled for the shop. | "This payment method is not available." |
| `1200` | Database error on Comgate side | Retry with backoff. | "Temporary error, please try again." |
| `1300` | Unknown payment | `transId` not recognized. Verify it exists. | (internal log only) |
| `1301` | Payment is not in the expected state | E.g. trying to confirm a non-AUTHORIZED payment. | "Payment cannot be processed in this state." |
| `1303` | Country not supported | Wrong `country` for the chosen currency. | "Selected country/currency combination is not supported." |
| `1304` | Invalid amount | Below min or above max for the currency. | "Invalid amount." |
| `1305` | Currency not supported | Use a value from `references/api-overview.md`. | "Selected currency is not supported." |
| `1306` | Invalid `secret` | Likely env-var mismatch. | (internal log only) |
| `1308` | Invalid `lang` | Use ISO 639-1 from the supported list. | (fallback to default) |
| `1309` | Disabled merchant link | Activate the link in the Client Portal. | (internal log only) |
| `1400` | Invalid request | Generic schema validation. Inspect the field that's missing or malformed. | "Payment data is invalid." |
| `1401` | Refunded payment in CANCELLED state | Refund only `PAID` payments. | (internal log only) |
| `1402` | Refund amount higher than allowed | Check available balance. | (internal log only) |
| `1500` | Unexpected error | Retry, then contact Comgate support. | "Temporary error, please try again." |

The table is **not exhaustive**. Always log the full `code + message` pair so support can interpret it.

## When to expose the message vs. hide it

- **Expose** (after sanitization): user-actionable issues — wrong currency/country, blocked card, insufficient funds.
- **Hide** (log internally, show generic): integration failures (`1102`, `1306`), database errors, unknown errors.

Never expose the raw response body to the payer — it can leak internal IDs.

## Retry policy

For codes in the `1200`/`1500` family, retry with exponential backoff (e.g. 1s, 2s, 4s, capped at 3 attempts). Stop on success or non-retryable codes. Do not retry blindly on `1100` — fix the request first.

## Comgate support escalation

If a non-zero `code` persists across retries with the same input, escalate via the Client Portal under *Podpora* with:

- the request payload (with `secret` redacted),
- the response (full),
- the timestamp (UTC),
- the merchant ID.

The skill's logging templates make sure all of the above land in structured logs.
