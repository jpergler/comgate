using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jiper.Comgate.Serialization;

// ComGate's keys differ in case from its documentation (e.g. "ID ComGate" vs "ID Comgate"), so keys match ignoring case.
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ApplePayDomainAssociationResponse))]
[JsonSerializable(typeof(CapturePreauthorizationBody))]
[JsonSerializable(typeof(ChargeRecurringBody))]
[JsonSerializable(typeof(ChargeRecurringResponse))]
[JsonSerializable(typeof(ComgateResponse))]
[JsonSerializable(typeof(CreatePaymentBody))]
[JsonSerializable(typeof(CreatePaymentResponse))]
[JsonSerializable(typeof(GatewayConfigurationBody))]
[JsonSerializable(typeof(GatewayConfigurationResponse))]
[JsonSerializable(typeof(PaymentMethodsResponse))]
[JsonSerializable(typeof(PaymentStatusResponse))]
[JsonSerializable(typeof(PosRefundBody))]
[JsonSerializable(typeof(RefundBody))]
[JsonSerializable(typeof(List<TransferResponse>))]
[JsonSerializable(typeof(List<JsonElement>))]
[JsonSerializable(typeof(TransferPaymentResponse))]
[JsonSerializable(typeof(SingleTransferFileResponse))]
internal sealed partial class ComgateJsonContext : JsonSerializerContext;