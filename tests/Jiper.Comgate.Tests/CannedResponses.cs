using System.Net;
using System.Text;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Responses based on the examples in <c>docs/comgate/openapi-v2.yaml</c>.
/// </summary>
internal static class CannedResponses
{
    public const string TransId = "AB12-CD34-EF56";
    public const string Redirect = "https://payments.comgate.cz/client/instructions/index?id=AB12-CD34-EF56";

    /// <summary>POST /v2.0/payment.json, response 201.</summary>
    public static HttpResponseMessage CreatePaymentCreated()
    {
        return Json(HttpStatusCode.Created, $$"""{"code":0,"message":"OK","transId":"{{TransId}}","redirect":"{{Redirect}}"}""");
    }

    /// <summary>GET /v2.0/payment/transId/{transId}.json, response 200, with every documented field.</summary>
    public static HttpResponseMessage PaymentStatus(
        string status = "PAID",
        string fee = "\"250\"",
        string? errorReason = "3DS_AUTH_FAIL",
        string? appliedFeeType = "NON_EU_CONSUMER")
    {
        return Json(
            HttpStatusCode.OK,
            $$"""
            {
              "code": 0,
              "message": "OK",
              "test": "false",
              "price": "10050",
              "curr": "CZK",
              "label": "Beatles - Help",
              "refId": "2010102600",
              "payerId": "payer-7",
              "method": "CARD_CZ_CSOB_2",
              "account": "acc-1",
              "email": "platce@email.com",
              "name": "SKU-1",
              "phone": "+420777112233",
              "transId": "{{TransId}}",
              "status": "{{status}}",
              "payerName": "Jan Novák",
              "payerAcc": "123456789/0800",
              "fee": {{fee}},
              "vs": "2010102600",
              "cardValid": "12/2030",
              "cardNumber": "516844******1234",
              "appliedFee": 120,
              "appliedFeeType": "{{appliedFeeType}}",
              "paymentErrorReason": "{{errorReason}}"
            }
            """);
    }

    /// <summary>POST /v2.0/config.json, response 200, with every documented field.</summary>
    public static HttpResponseMessage Configuration(string merchant = "123123", string active = "true", string secret = "\"secret\"")
    {
        return Json(
            HttpStatusCode.OK,
            $$"""
            {
              "code": 0,
              "message": "OK",
              "merchant": {{merchant}},
              "secret": {{secret}},
              "gateway_logo": "data:image/png;base64,AQID",
              "gateway_background": "data:image/jpeg;base64,BAUG",
              "gateway_color_page": "#C2E7FF",
              "gateway_color_header": "#f2c7af",
              "gateway_signature": "Example s.r.o.",
              "url_paid": "https://www.example.com/paid?id=${id}",
              "url_cancelled": "https://www.example.com/cancelled",
              "url_pending": "https://www.example.com/pending",
              "url_push": "https://www.example.com/comgate/notification",
              "ip_addresses": "{1.1.1.1/32,2.2.2.0/24}",
              "active": {{active}}
            }
            """);
    }

    /// <summary>A ComGate error inside a successful HTTP response.</summary>
    public static HttpResponseMessage Error(int code, string message)
    {
        return Json(HttpStatusCode.Created, $$"""{"code":{{code}},"message":"{{message}}"}""");
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string json)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}