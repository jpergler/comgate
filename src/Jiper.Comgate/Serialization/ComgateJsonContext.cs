using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ChargeRecurringBody))]
[JsonSerializable(typeof(ChargeRecurringResponse))]
[JsonSerializable(typeof(ComgateResponse))]
[JsonSerializable(typeof(CreatePaymentBody))]
[JsonSerializable(typeof(CreatePaymentResponse))]
[JsonSerializable(typeof(PaymentStatusResponse))]
internal sealed partial class ComgateJsonContext : JsonSerializerContext;