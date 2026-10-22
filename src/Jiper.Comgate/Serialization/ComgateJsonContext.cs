using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ComgateResponse))]
[JsonSerializable(typeof(CreatePaymentBody))]
[JsonSerializable(typeof(CreatePaymentResponse))]
internal sealed partial class ComgateJsonContext : JsonSerializerContext;