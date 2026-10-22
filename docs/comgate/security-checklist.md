# Security checklist

> **Summary**: the must / must-not rules for any Comgate integration. The skill applies these to every generated file. The reviewer subagent uses them as a rubric.
>
> **When to read this**: before generating webhook handlers, before approving a PR that touches payment code, or when auditing an existing integration.

## MUST

### Authentication

- [ ] Server-to-Server requests carry `Authorization: Basic base64(merchant:secret)`.
- [ ] `merchant` and `secret` come from environment variables (`COMGATE_MERCHANT`, `COMGATE_SECRET`). Never hardcoded. Never committed.
- [ ] Generated `.env.example` contains placeholder values only.

### Webhook

- [ ] Webhook handler reads the body as raw bytes / raw string before JSON parsing (in case middleware mutates it).
- [ ] `secret` from the body is compared to `COMGATE_SECRET` using a **constant-time** function (`hash_equals` / `crypto.timingSafeEqual` / `MessageDigest.isEqual`).
- [ ] On mismatch the handler returns **HTTP 401** and writes a structured log entry. No 2xx, no silent drop.
- [ ] After signature passes, the handler re-fetches `GET /v2.0/payment/transId/{transId}.json` and uses **that** `status` for business logic.
- [ ] The handler is **idempotent**: a unique constraint on `transId` (or a TTL cache) prevents double-fulfillment on retry.
- [ ] HTTP 2xx is returned only after persistence completes successfully.

### Transport

- [ ] Base URL is `https://payments.comgate.cz`. The skill rejects `http://`.
- [ ] The webhook callback URL configured in the Comgate Client Portal is HTTPS.
- [ ] If the merchant uses an IP allowlist, it tracks `https://payments.comgate.cz/ips-v4` (refreshed daily).
- [ ] If the merchant uses CSP and embeds the gateway in an iframe, `frame-src *;` is set with a comment explaining 3D-Secure / bank redirects.

### Test mode

- [ ] Generated code reads `test` from an env var (`COMGATE_TEST`). The skill **refuses** to hardcode `test=false`.
- [ ] In dev / staging, `COMGATE_TEST=1` (true). Production must explicitly set `COMGATE_TEST=0`.
- [ ] Sandbox creds and production creds are separate; the README points this out.

### Logging and PII

- [ ] No log statement prints `secret` (request or response). Always mask.
- [ ] Card data, if it ever passes through merchant code (Apple/Google Pay token relay only), is `****`-redacted in logs and never persisted.
- [ ] Email and phone are logged at DEBUG level only.

### Storage

- [ ] Order table has `comgate_trans_id` column (unique constraint).
- [ ] The webhook handler writes the latest `status` in the same transaction as the order update.
- [ ] No `secret` ever lands in a database column.

## MUST NOT

- [ ] **No** generation of refund code in this skill version.
- [ ] **No** SOAP, **no** v1.0 HTTP POST integration.
- [ ] **No** PHP `comgate/sdk` Composer dependency. Use the templated REST client.
- [ ] **No** "disable signature check for now" — refuse and explain.
- [ ] **No** logging of full request/response bodies in production.
- [ ] **No** committing `.env`, `.env.local`, `.env.production` — generate `.env.example` only.
- [ ] **No** sandbox credentials hardcoded into the generated code or pushed to git.
- [ ] **No** trusting `transId` / `refId` from the browser-facing redirect URL as authoritative.
- [ ] **No** new package installs (`npm install <new-dep>`, `composer require <new-dep>`, `gradle implementation '<new-dep>'`) unless they are strictly required and the user has approved. The shipped templates rely only on framework primitives that are already present.
- [ ] **No** overwriting files the user wrote. Append-only into shared files (`routes/api.php`, `.env.example`, app entry, `config/services.php`); use Edit and never Write on user-authored content.

## Reviewer rubric (scored)

A reviewer classifies findings:

| Severity | Examples | Action |
|---|---|---|
| **Critical** | `secret` hardcoded, missing signature check, plaintext `secret` in logs, webhook returns 200 on mismatch. | Block PR. |
| **High** | Non-constant-time compare, missing idempotency, missing re-status check. | Fix before merging. |
| **Medium** | Missing IP allowlist guidance, hardcoded base URL string vs. config, no `frame-src` in CSP for iframe checkout. | Fix soon, do not block. |
| **Low** | Inconsistent logging level, missing comments, README missing CS variant. | Nice to fix. |

Never auto-patch; always report.

## Why each rule exists

- **Constant-time compare**: timing side channels can leak a `secret` byte-by-byte. The leak is small but real over many requests.
- **Re-status check**: the only thing standing between a forged 200 PUSH (e.g. from a stolen `secret`) and an unjust order fulfillment is the canonical status. Do not skip it.
- **Idempotency**: Comgate retries up to 1000× — without dedup, a single PUSH can fulfill 1000 orders.
- **IP allowlist**: in addition to the `secret` echo, IP filtering blocks attackers who guessed the URL and have a leaked secret from another merchant.
- **`test=true` default in dev**: makes it impossible to accidentally take a real payment from a test card during development.
- **No `.env` commit**: protects secrets when the repo is open-sourced or shared.
- **Refund out of scope**: refunds are higher-impact and operationally sensitive; merchants should issue them via the Client Portal until the skill ships a vetted refund flow.
