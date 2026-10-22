# Hand-written client instead of one generated from OpenAPI

The client is written by hand, with `docs/comgate/openapi-v2.yaml` as the reference, not generated with Kiota or NSwag. The API has about 20 operations, and much of it a generator can't map to good .NET types: string-typed booleans and amounts, money in three different wire formats, Czech JSON keys, error codes returned inside HTTP 200 responses, and places where the spec contradicts itself. A typed, idiomatic, AOT-safe surface is the point of this library, and generated code would undo that.

## Consequences

When ComGate changes the API, we update the vendored spec, diff it, and change the code by hand. Nothing regenerates automatically.
