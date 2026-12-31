# C# enums for closed value sets, extensible structs for open ones, own `[ComgateValue]` mapping

The spec defines no formal enums, and some of its value sets grow over time. We pick a representation by which way a value flows:

- **C# enum** for sets that are stable in practice: payment status, currency, delivery, category, country. Currency is an enum on purpose, because the library has to know each currency in order to convert amounts.
- **C# enum with an `Unknown` member plus a raw string property** for received values that ComGate extends: payment error reason, applied fee type, the Apple Pay result. A new value does not break deserialization and is not lost.
- **Payment status when received** is a nullable enum plus a raw string (`Status`, `RawStatus`), both in a Notification and in the Payment status. The set is stable, but a new value must not make the Webhook fail and ComGate resend the Notification over and over.
- **Extensible `readonly record struct`** for values we send that ComGate extends: payment method (which is also a selection expression such as `ALL-BANK_CZ_CS_P`) and language. A consumer can send a new value before the library is updated.

The original wire value of each enum member is declared with our own `[ComgateValue("...")]` attribute and read by a single AOT-safe JSON converter. We don't use `JsonStringEnumMemberName`, because the built-in converter can't fall back to `Unknown` and keep the raw value, and because the attribute is not available on net8.0 if we ever add that target.
