using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ApplePayDomainAssociationResponse))]
[JsonSerializable(typeof(ComgateResponse))]
[JsonSerializable(typeof(CreatePaymentBody))]
[JsonSerializable(typeof(CreatePaymentResponse))]
[JsonSerializable(typeof(PaymentMethodsResponse))]
[JsonSerializable(typeof(PaymentStatusResponse))]
internal sealed partial class ComgateJsonContext : JsonSerializerContext;