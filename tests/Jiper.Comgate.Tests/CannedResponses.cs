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