# Comgate PUSH notifications (webhooks) — security and handling

> **Summary**: Comgate calls the merchant's webhook URL every time a payment changes state. The handler must (1) verify authenticity by constant-time comparing the echoed `secret`, (2) be idempotent, (3) re-check the canonical status, (4) respond `2xx` only after success.
>
> **When to read this**: writing the webhook handler, reviewing security of an existing one, debugging a forged-notification report, or answering "how do I verify the webhook".

## What Comgate sends

For payments created via REST v2.0, the PUSH is `application/json` with this shape (subset shown — see `push_notifikace` source for full list):

```json
{
  "transId": "AB12-CD34-EF56",
  "merchant": "123456",
  "test": "false",
  "price": "10000",
  "curr": "CZK",
  "label": "Beatles - Help",
  "refId": "2010102600",
  "method": "CARD",
  "email": "info@customer.com",
  "fullName": "Jan Novak",
  "secret": "gx4q8OV3TJt6noJnfhjqJKyX3Z6Ych0y",
  "status": "PAID"
}
```

For payments created via the legacy v1.0 (HTTP POST) API, the PUSH arrives as `application/x-www-form-urlencoded` with the same field names. **This skill targets v2.0 only**, so the templates handle JSON.

## Authentication model

There is no HMAC header. Comgate authenticates the PUSH by **echoing the merchant's `secret`** in the body. The merchant's handler must:

1. Parse the body.
2. Read the local `secret` from an env var.
3. **Constant-time compare** the received `secret` to the local one.
4. Reject (HTTP 401) on mismatch.

In addition, an IP allowlist (from `https://payments.comgate.cz/ips-v4`) should restrict who can even reach the handler. The `secret` echo is a second layer in case the network controls fail.

## Constant-time comparison — by language

| Language | Function |
|---|---|
| PHP | `hash_equals($expected, $received)` |
| Node.js | `crypto.timingSafeEqual(Buffer.from(expected), Buffer.from(received))` |
| Java / Kotlin | `MessageDigest.isEqual(expected.toByteArray(), received.toByteArray())` |
| Swift | Use `Data(SHA256.hash(data: ...))` equality on hashed values, or implement byte-by-byte XOR-accumulator |
| Python | `hmac.compare_digest(expected, received)` |

Always normalize length first (`if len != len: reject` is fine — the secret length is fixed for a given merchant).

## Defense in depth: re-check status

Even after the `secret` matches, the handler must call `GET /v2.0/payment/transId/{transId}.json` and use the **server-side** `status` to drive business logic. This protects against:

- Stolen `secret` replayed against a different merchant's webhook URL (the canonical status would not match).
- Race conditions where the PUSH overtakes a state change.
- Bugs in the merchant's parser misinterpreting fields.

This is **officially recommended** by Comgate. Skill-generated handlers always include the re-check. Do not remove it.

## Idempotency

Comgate retries the PUSH up to **1000 times** if it does not get an HTTP 2xx response. The handler **must** be safe to call repeatedly with the same `transId`:

- Use a unique constraint on `transId` in your DB (preferred).
- Or a TTL cache (Redis `SET NX EX 86400`) keyed by `transId`.
- On duplicate: log, skip business side effects, return `200 OK`.

The skill scaffolds either pattern depending on the project's existing storage.

## Response contract

| HTTP code | Meaning to Comgate |
|---|---|
| 200, 201, 202, 204, 205 | Accepted; will not retry. |
| anything else | Failure; will retry. |

Return 2xx **only** after:
1. Signature matched.
2. Status re-checked.
3. Business side effects completed (or deduplicated).

If signature does not match, return 401. Do not return 200 to "make it stop" — that hides the attack.

## Allowed source IPs

The list is published at `https://payments.comgate.cz/ips-v4`. Refresh once per day (cron job) or on deploy. The skill emits a comment in the handler pointing to this URL. It does not auto-fetch on every request.

If the merchant cannot enforce IP allowlist (e.g. behind a serverless proxy that rotates IPs), the `secret` check + re-status call still hold, but document the gap in the generated README.

## Handler skeleton (logic, not code)

```
1.  Read raw body.
2.  Parse JSON. On parse fail → 400.
3.  Read COMGATE_SECRET from env. If missing → 500 (mis-configuration).
4.  Constant-time compare body.secret vs COMGATE_SECRET. On mismatch → 401.
5.  Look up order by body.refId. If unknown → 404 (do not 200).
6.  GET /v2.0/payment/transId/{body.transId}.json → canonical_status.
7.  If canonical_status != body.status → log warning, trust canonical_status.
8.  If we have already processed this transId with this status → 200 (idempotent).
9.  Otherwise apply business effect (mark order paid, etc.).
10. Persist (transId, status) for idempotency.
11. Return 200.
```

The skill's templates implement this skeleton in each supported stack.

## Common bugs to avoid

- Comparing `secret` with `==` (timing-side-channel leak) — must be constant-time.
- Returning 200 in a `try / except: pass` block — masks every failure including signature mismatch.
- Treating the redirect-back URL params as authoritative (`refId` and `transId` GET params from the success URL are user-controlled).
- Logging the full request body to syslog — leaks `secret`. Always redact.
- Skipping the re-status call "for performance" — kills the second auth layer.

## Configuring the URL in the Client Portal

The merchant sets the webhook URL in the [Comgate Client Portal](https://portal.comgate.cz/) under *Integrace*. It must be:

- HTTPS.
- Reachable from Comgate's IP ranges.
- Idempotent (Comgate retries).

The Portal also accepts a comma-separated list of error-notification e-mails — recommended for monitoring.
