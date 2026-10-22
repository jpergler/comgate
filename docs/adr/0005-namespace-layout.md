# Two public namespaces: the client in the root, its model in `.Models`

The root namespace `Jiper.Comgate` holds only the entry points: `IComgateClient`, `ComgateClient`, `ComgateOptions`, `ComgateException`, `ComgateErrorCode` and the `ComgateValue` attribute. All request and result records, enums and value structs live in `Jiper.Comgate.Models`, the way the Azure SDK uses `.Models` sub-namespaces. The library ends up with roughly 70–90 model types, and a consumer is usually an e-shop with its own `Currency`, `Country` or address types. Keeping the model out of the root means a file that only registers the client or catches `ComgateException` doesn't import them. The plural `Models` follows the .NET guideline to use plural namespace names where appropriate.

`Models` has no further sub-namespaces. Folders below `Models/` (`Payments/`, `Values/`, later `Transfers/`, `Notifications/`) only organise the source files, so the folder-must-match-namespace rule is off for public code. Model names stay specific enough to avoid clashes on their own: `PayerAddress`, `BasketCategory`, `DeliveryMethod`. The extension methods follow Microsoft's guidance for library authors instead: `AddComgate` is in `Microsoft.Extensions.DependencyInjection`, and the webhook mapping goes in `Microsoft.AspNetCore.Builder`.

Internal code isn't part of the public contract. It sits under its own namespaces (today `Jiper.Comgate.Serialization`) and can be reorganised by feature at any time.

## Consequences

A file that calls the client needs two `using` directives. Moving a public type between the root and `Models` is a breaking change.