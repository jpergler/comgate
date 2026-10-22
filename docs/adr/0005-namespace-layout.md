# Two public namespaces: the client in the root, its model in `.Models`

The root namespace `Jiper.Comgate` holds only the entry points: `IComgateClient`, `ComgateClient`, `ComgateOptions`, `ComgateException`, `ComgateErrorCode` and the `ComgateValue` attribute. All request and result records, enums and value structs live in `Jiper.Comgate.Models`, the way the Azure SDK uses `.Models` sub-namespaces. The library ends up with roughly 70–90 model types, and a consumer is usually an e-shop with its own `Currency`, `Country` or address types. Keeping the model out of the root means a file that only registers the client or catches `ComgateException` doesn't import them. The plural `Models` follows the .NET guideline to use plural namespace names where appropriate.

`Models` has no further sub-namespaces and its folder no subfolders, one type per file, so every namespace matches its folder. We don't split the model by API area into namespaces such as `Models.Payments`. A typical call combines types from several areas (a request, `Currency`, `PayerAddress`), so the split would only add `using` lines for consumers, and types shared across areas would need a neutral home. The .NET design guidelines likewise say types used together belong in one namespace. Type names carry their area instead (`CreatePayment…`, `Transfer…`, `Notification…`), so related files sort next to each other. Nesting types inside requests was rejected as well, because many are shared and public nested types are discouraged. Model names stay specific enough to avoid clashes on their own: `PayerAddress`, `BasketCategory`, `DeliveryMethod`.

The extension methods follow Microsoft's guidance for library authors instead: `AddComgate` is in `Microsoft.Extensions.DependencyInjection`, and the webhook mapping goes in `Microsoft.AspNetCore.Builder`.

Internal code isn't part of the public contract. It sits under its own namespaces (today `Jiper.Comgate.Serialization`) and can be reorganised by feature, with finer namespaces, at any time.

## Consequences

A file that calls the client needs two `using` directives. `Models/` grows to roughly 70–90 files. Moving a public type to another namespace is a breaking change, so the layout can be revisited freely during previews but is fixed from 1.0.