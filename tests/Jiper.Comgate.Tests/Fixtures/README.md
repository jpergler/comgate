# Response fixtures

Response bodies of ComGate's read-only endpoints and bodies of its Notifications, kept exactly as ComGate sent them except for personal data. Every
file here is read by `FixtureTests`, so a fixture that the client can't read fails the build.

- `TransferList/` — bodies of GET `/v2.0/transferList/date/{date}.json`.
- `TransferDetail/` — bodies of GET `/v2.0/singleTransfer/transferId/{transferId}.json`.
- `Notification/` — bodies ComGate posts to the Webhook. `samples/Jiper.Comgate.Sample` captures and anonymises them.

## Adding a fixture

Whenever a response from production (or Test mode) doesn't read, add it here as a regression test before fixing the
client:

1. Save the raw body (e.g. from the BackOffice log or `curl`), one file per response or per row type.
2. Anonymise it: replace e-mails, labels (`Popis`), variable symbols, `ID od klienta`, `ID ComGate`, account numbers
   and the merchant ID with made-up values of the same shape. Keep every key, the key casing, the value formats
   (strings vs numbers, decimal commas, hours without a leading zero, `-` placeholders) and every `null` exactly
   as sent.
3. Name the file `<row type>-<source>.json`, e.g. `fee-production.json`, and record where it came from below.

## Sources

| File | Source |
| --- | --- |
| `TransferDetail/payment-documented.json` | The sample in ComGate's API documentation (`docs/comgate/openapi-v2.yaml`). |
| `TransferDetail/refund-test-mode.json` | GET `?test=true`, 2026-12-08 (SP-77). |
| `TransferDetail/fee-production-reconstructed.json` | Reconstructed from the production fee row reported in SP-78 (`"ID ComGate": null`, `"Produkt": "Poplatek - provoz brány 202610"`); the other values are assumed. Replace with the anonymised production response. |
| `Notification/paid-test-mode.json` | Notification of a v2.0 Payment paid with Apple Pay in Test mode, 2026-12-31 (SP-129). |
| `TransferList/documented.json` | The sample in ComGate's API documentation. |
