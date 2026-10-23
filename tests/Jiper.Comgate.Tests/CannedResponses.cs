using System.Net;
using System.Net.Http.Headers;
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

    /// <summary>The <c>code</c> / <c>message</c> response of cancel, refund, refundPos and preauth capture/release, response 200.</summary>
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

    /// <summary>GET /v2.0/transferList/date/{date}.json, response 200.</summary>
    public static HttpResponseMessage TransferList()
    {
        return Json(
            HttpStatusCode.OK,
            """
            [
              {"transferId":1234567,"transferDate":"2023-01-25","accountCounterparty":"0/0000","accountOutgoing":"123456789/0000","variableSymbol":"12345678"},
              {"transferId":"1234568","transferDate":"2023-01-25","accountCounterparty":"","accountOutgoing":"123456789/0000","variableSymbol":""}
            ]
            """);
    }

    /// <summary>
    /// GET /v2.0/singleTransfer/transferId/{transferId}.json, response 200, with one row and every documented field.
    /// </summary>
    public static HttpResponseMessage TransferDetail(
        string createdAt = "2023-01-06 14:11:30",
        string paidAt = "\"2023-01-06 14:21:30\"",
        string processorFee = "\"-0,15\"",
        string billingMonth = "null",
        string product = "null")
    {
        return Json(
            HttpStatusCode.OK,
            $$"""
            [
              {
                "typ": 1,
                "Merchant": "123456",
                "Datum založení": "{{createdAt}}",
                "Datum zaplacení": {{paidAt}},
                "Datum převodu": "2023-01-10",
                "Měsíc fakturace": {{billingMonth}},
                "ID Comgate": "{{TransId}}",
                "Metoda": "Card payment",
                "Produkt": {{product}},
                "Popis": "description eshop payment",
                "E-mail plátce": "name.lastname@email.cz",
                "Variabilní symbol plátce": "123456789",
                "Variabilní symbol převodu": "987654321",
                "ID od klienta": "1234",
                "Měna": "EUR",
                "Potvrzená částka": "10,00",
                "Převedená částka": "9,65",
                "Poplatek celkem": "0,35",
                "Poplatek mezibankovní": "0,25",
                "Poplatek asociace": "0,25",
                "Poplatek zpracovatel": {{processorFee}},
                "Typ karty": "EU_UNREGULATED"
              }
            ]
            """);
    }

    /// <summary>The first bytes of a ZIP archive, as returned by the daily downloads.</summary>
    public static readonly byte[] ZipBytes = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x00, 0x00];

    /// <summary>GET /v2.0/csvSingleTransfer/transferId/{transferId}.json or aboSingleTransfer, response 200.</summary>
    public static HttpResponseMessage SingleTransferFile(string field, string fileName, string content)
    {
        string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(content));
        return Json(HttpStatusCode.OK, $$"""{"code":0,"message":"OK","nazev":"{{fileName}}","{{field}}":"{{base64}}"}""");
    }

    /// <summary>GET /v2.0/csvDownload/date/{date} or aboDownload, response 200.</summary>
    public static HttpResponseMessage Zip(string? fileName = null)
    {
        ByteArrayContent content = new(ZipBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        if (fileName is not null)
        {
            content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = fileName };
        }

        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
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