# Payment states

> **Summary**: a Comgate payment moves through `PENDING` → `PAID` / `AUTHORIZED` / `CANCELLED`. Only `PAID` (and conditionally `AUTHORIZED`) means the merchant should fulfill. `CANCELLED` and `PAID` are final.
>
> **When to read this**: deciding what to do in the webhook handler, writing tests for state machines, or answering "what does PENDING mean".

## States

| State | Final? | Meaning | Merchant action |
|---|---|---|---|
| `PENDING` | No | Created, outcome unknown. | Wait. Do not fulfill. Do not display "paid". |
| `AUTHORIZED` | Conditional | Card pre-authorization succeeded; funds reserved but not captured. | Capture later via the pre-auth confirm endpoint, or release. Order may proceed only if your business logic captures on fulfillment. |
| `PAID` | Yes | Funds settled. | Fulfill the order. Show the success screen. |
| `CANCELLED` | Yes | Aborted, expired, rejected, or merchant-cancelled. | Mark order as cancelled. Do not fulfill. |

## Sequence

```
              ┌─────────┐
              │ PENDING │
              └────┬────┘
       ┌──────────┼──────────────┐
       v          v              v
┌────────────┐ ┌──────┐ ┌───────────────┐
│ AUTHORIZED │ │ PAID │ │   CANCELLED   │
└─────┬──────┘ └──────┘ └───────────────┘
      │ (capture or release)
      v
   PAID / CANCELLED
```

Both `PAID` and `CANCELLED` are sticky. Once a payment lands there, it stays. `AUTHORIZED` is final from the gateway's perspective but transitions to `PAID` (full or partial capture) or `CANCELLED` (release) when the merchant calls the corresponding API.

## Payment attempts (`pokus o platbu`)

A single payment can comprise multiple **attempts** — each with its own state. This shows up only in mobile flows that use native Apple Pay / Google Pay buttons; standard redirect integrations only see the parent payment state.

Rules summarized from the Comgate docs:

1. Each attempt has its own state.
2. **One successful attempt** (`PAID` or `AUTHORIZED`) is enough — the parent payment moves to that state and any other open attempts go `CANCELLED`.
3. A `CANCELLED` attempt does **not** end the payment; the payer can try again as long as the parent is still `PENDING`.
4. Cancelling the parent (e.g. by timeout) cancels every open attempt.
5. The payer cannot resubmit after the parent reaches `PAID`, `AUTHORIZED`, or `CANCELLED`.

## What the merchant must enforce

- Treat **only `PAID`** as "money received and settled".
- Treat `AUTHORIZED` as "money reserved" — useful for delayed-capture flows; otherwise, capture immediately upon receiving this state.
- Never treat `PENDING` as success.
- After receiving any PUSH notification, re-fetch via `GET /v2.0/payment/transId/{transId}.json` and trust **that** state, not the PUSH payload (see `webhooks.md`).
- Make state changes idempotent — `PAID → PAID` should be a no-op.

## Failure reasons

When `status = CANCELLED`, the response (and the PUSH) often includes `paymentErrorReason`:

| Code | Meaning |
|---|---|
| `NO_FUNDS` | Insufficient funds. |
| `CUSTOMER_CLICK` | Payer cancelled at the gateway. |
| `REJECTED_BY_BANK` | Bank declined. |
| `EXPIRED` | Payment expired before completion. |
| `TECHNICAL_ERROR` | Gateway / acquirer error. |

Use these to drive user-facing messaging (e.g. suggest a different method on `NO_FUNDS`).
