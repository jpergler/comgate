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

    /// <summary>The <c>code</c> / <c>message</c> response of cancel, refund and refundPos, response 200.</summary>
    public static HttpResponseMessage Ok()
    {
        return Json(HttpStatusCode.OK, """{"code":0,"message":"OK"}""");
    }

    /// <summary>GET /v2.0/method.json, response 200 (no code/message envelope).</summary>
    public static HttpResponseMessage PaymentMethods()
    {
        return Json(HttpStatusCode.OK, """
            {"methods":[
              {"id":"BANK_CZ_CS_P","group":"BANK","groupLabel":"Bankovní převod","name":"Česká spořitelna","name_short":"ČS",
               "description":"On-line platba přes Českou spořitelnu","logo":"https://payments.comgate.cz/assets/images/logos/BANK_CZ_CS_P.png",
               "logo_120c":"https://payments.comgate.cz/assets/images/logos/120c/BANK_CZ_CS_P.png",
               "logo_240":"https://payments.comgate.cz/assets/images/logos/240/BANK_CZ_CS_P.png",
               "logo_240c":"https://payments.comgate.cz/assets/images/logos/240c/BANK_CZ_CS_P.png",
               "logo_150s":"https://payments.comgate.cz/assets/images/logos/150s/BANK_CZ_CS_P.png",
               "logo_100s":"https://payments.comgate.cz/assets/images/logos/100s/BANK_CZ_CS_P.png"},
              {"id":"CARD_CZ_COMGATE","group":"CARD","name":"Platební karta","logo":""}
            ]}
            """);
    }

    public const string AppleDomainAssociation = "APPLE_DOMAIN_ASSOCIATION_FILE_CONTENT_PLACEHOLDER";

    /// <summary>GET /v2.0/appleDomainAssociation.json, response 200 (no code/message envelope).</summary>
    public static HttpResponseMessage ApplePayDomainAssociation()
    {
        return Json(HttpStatusCode.OK, $$"""{"fileContent":"{{AppleDomainAssociation}}"}""");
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