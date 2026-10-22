using System.Net;
using System.Text;

namespace Jiper.Comgate.Tests;

/// <summary>
/// Responses based on the examples in <c>docs/comgate/openapi-v2.yaml</c>.
/// </summary>
internal static class CannedResponses
{
    public const string TransId = "AB12-CD34-EF56";
    public const string RecurringTransId = "XY98-ZW76-VU54";
    public const string Redirect ="https://payments.comgate.cz/client/instructions/index?id=AB12-CD34-EF56";

    /// <summary>POST /v2.0/payment.json, response 201.</summary>
    public static HttpResponseMessage CreatePaymentCreated()
    {
        return Json(HttpStatusCode.Created, $$"""{"code":0,"message":"OK","transId":"{{TransId}}","redirect":"{{Redirect}}"}""");
    }

    /// <summary>POST /v2.0/recurring.json, response 200.</summary>
    public static HttpResponseMessage RecurringCharged()
    {
        return Json(HttpStatusCode.OK, $$"""{"code":0,"message":"OK","transId":"{{RecurringTransId}}"}""");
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