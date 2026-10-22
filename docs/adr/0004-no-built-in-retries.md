# No built-in retries

The library is a thin typed HTTP wrapper and never retries a request. Payment creation has no idempotency key, so retrying a POST that timed out can create a second payment. Consumers who want resilience add it to the `HttpClient` themselves (for example with `Microsoft.Extensions.Http.Resilience`), and the README warns that only GET operations are safe to retry blindly.
