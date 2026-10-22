# Comgate REST v2.0 API — overview

> **Summary**: server base URL, auth model, the three endpoints needed for MVP integration (create, status, recurring), and the canonical request/response shapes.
>
> **When to read this**: writing or reviewing any code that calls `payments.comgate.cz`. Also when the user asks "what URL", "what fields", "how do I authenticate".

## Base URL

```
https://payments.comgate.cz
```

All Server-to-Server calls go to this host. **HTTPS only.** Never call `http://`. The host is geo-redundant; clients must follow the redirect URL returned by `/v2.0/payment.json` exactly (`pay1.comgate.cz`, `pay2.comgate.cz`, …) — do not rewrite subdomains.

## Authentication (Server-to-Server)

REST v2.0 uses HTTP Basic auth in the `Authorization` header:

```
Authorization: Basic base64(merchant:secret)
```

Where `merchant` is the shop identifier and `secret` is the per-link API password. Both come from the [Comgate Client Portal](https://portal.comgate.cz/) under *Integrace → Nastavení obchodů → … → Propojení obchodu*.

A single shop can have multiple links, each with its own `merchant`/`secret` pair.

`secret` **must** be read from an environment variable. Hardcoding it (or committing it to git) is a security incident.

## Endpoint cheatsheet (current scope)

| Op | Method | Path | Purpose |
|---|---|---|---|
| create | POST | `/v2.0/payment.json` | Open a new payment; returns `transId` and a `redirect` URL. |
| status | GET | `/v2.0/payment/transId/{transId}.json` | Fetch the current state of a payment. |
| recurring (not yet) | POST | `/v2.0/recurring.json` | Charge a subsequent recurring payment off-session. |
| cancel | PUT | `/v2.0/payment/transId/{transId}/cancel.json` | Cancel a pending payment. |

`/v2.0/refund.json`, `/v2.0/refundPos.json`, `/v2.0/method.json`, `/v2.0/appleDomainAssociation.json`, `/v2.0/config.json` exist but are **out of scope** for this skill version.

For full schemas, look up the relevant operationId in `openapi/INDEX.md`, then read the lines you need from `openapi/en_v2.yaml`.

## Create payment — request body (JSON)

Required fields:

| Field | Type | Notes |
|---|---|---|
| `price` | integer | Smallest currency unit (cents/haléře). Must be ≥ 1 CZK / 0.1 EUR / 1 PLN / 100 HUF / 1 USD / 1 GBP. |
| `curr` | string | ISO 4217. Allowed: `CZK`, `EUR`, `PLN`, `HUF`, `USD`, `GBP`, `RON`, `HRK`, `NOK`, `SEK`. |
| `label` | string | 1–16 chars. Shown to the payer. |
| `refId` | string | Merchant-side variable symbol / order number. Not required to be unique. |
| `method` | string | `ALL` lets the payer choose. Or a specific method code from `/v2.0/method.json`. |
| `email` | string | Payer email. Required unless `phone` is given (one of the two is mandatory). |
| `phone` | string | Payer phone in `+420...` format. Required unless `email` is given. |
| `fullName` | string | Payer name, e.g. "Jan Novák". |

Recommended optional fields:

| Field | Type | Notes |
|---|---|---|
| `test` | boolean | `true` = sandbox payment. **Default `true` in dev**, `false` only in production via env. |
| `country` | string | Default `CZ`. Use `SK`, `PL`, `ALL`, etc. for non-CZ flows. |
| `lang` | string | ISO 639-1, default `cs`. Use `en`, `sk`, `pl`, … to control payer-facing strings. |
| `preauth` | boolean | `true` = pre-authorize card; capture must be requested separately. Card-only. |
| `initRecurring` | boolean | `true` on the *initial* payment of a recurring series. |
| `verification` | boolean | `true` for a card-verification (no charge) flow. |

Address and delivery fields (`billingAddrCity`, `homeDeliveryStreet`, `category`, …) are optional but recommended for fraud scoring on card payments.

## Create payment — response

```json
{
  "code": 0,
  "message": "OK",
  "transId": "AB12-CD34-EF56",
  "redirect": "https://pay1.comgate.cz/init?id=AB12-CD34-EF56"
}
```

- `code = 0` means success. Any other code indicates failure (see `error-codes.md`).
- `transId` is the Comgate ID — store it on the order.
- `redirect` is the URL the merchant must send the payer to. **Use it verbatim** — do not parse, rewrite, or substitute the host.

## Status check — response shape

`GET /v2.0/payment/transId/{transId}.json` returns the canonical payment state. Key fields:

| Field | Type | Notes |
|---|---|---|
| `transId` | string | Comgate ID. |
| `status` | enum | `PENDING`, `PAID`, `CANCELLED`, `AUTHORIZED`. See `states.md`. |
| `price` | integer | Smallest currency unit. |
| `curr` | string | ISO 4217. |
| `refId` | string | Echo of the merchant's reference. |
| `method` | string | Method actually used. |
| `paymentErrorReason` | string | If `CANCELLED`: `NO_FUNDS`, `CUSTOMER_CLICK`, `REJECTED_BY_BANK`, … |

Always re-check status server-side **after** receiving a PUSH notification before fulfilling the order.

## Redirect after payment (browser-facing)

The Comgate gateway redirects the payer back to one of three URLs configured in the portal:
- `success` URL — payer thinks they paid (status may still be `PENDING`).
- `pending` URL — outcome unknown (e.g. bank transfer).
- `cancelled` URL — payer aborted or method failed.

These URLs receive `transId` and `refId` as **GET params**. They are **not authoritative** — the payer can forge them. Always re-query `/v2.0/payment/transId/{transId}.json` server-side before treating an order as paid.

## Currency / amount rules

- `price` is **always** in the smallest unit. `1000` = 10.00 CZK.
- Minimum and maximum amounts vary by currency — the API rejects out-of-range values (see `error-codes.md`).
- `HUF` does **not** accept fractional units; the price must end in `00`.

## Common pitfalls

- Sending `price` as a float or as a major unit ("10.00") → API error 1100.
- Using `Authorization: Bearer <secret>` → 401. It is **Basic** auth.
- Calling `/v1.0/*` endpoints from JSON code expecting `application/x-www-form-urlencoded` to work → mix-up of API versions.
- Forwarding the payer to `payments.comgate.cz/transId` instead of the returned `redirect` URL → works only as a fallback and may break in the future.
