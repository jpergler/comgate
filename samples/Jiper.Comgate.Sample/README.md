# Sample: a test Payment with its Notification

A small web app that runs the whole flow against the real ComGate, always in Test mode: create a Payment, pay it at the gateway, receive the Notification and check the Payment status. It references the library's source, so it tries the code you have checked out. It isn't published to NuGet.

It also shows what a Notification really contains: the format, every field with its type, and which fields the library doesn't read. The secret and personal data are masked.

## Before you start

- An **e-shop connection made for testing** in the Client Portal. The result URL belongs to the whole connection, not to a Payment. On a production connection, real Notifications would come to this app instead of the e-shop.
- The connection has to allow API calls from your IP address, if it restricts them.
- [`cloudflared`](https://developers.cloudflare.com/cloudflare-one/networks/connectors/cloudflare-tunnel/downloads/) (macOS: `brew install cloudflared`). A Cloudflare account isn't needed.

```sh
cd samples/Jiper.Comgate.Sample
dotnet user-secrets set Comgate:Merchant <merchant>
dotnet user-secrets set Comgate:Secret <secret>
dotnet run
```

## Try it

1. Open <http://localhost:5080> and choose **Start Cloudflare tunnel**.
2. Copy the **Result URL (Webhook)** to the test connection in the Client Portal. The address changes with every start of the tunnel, so repeat this each time.
3. Create a test Payment, choose **Pay** and finish it at the gateway.
4. The Notification appears on the page with the library's answer, and the Payment shows the status ComGate reports.

Payments and Notifications are kept in memory until the app stops.

If the tunnel doesn't start and you use `cloudflared` for something else, an existing `config.yml` in `~/.cloudflared` may be in the way; rename it for the time of the test. More about [quick tunnels](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/).

## What is public

While the tunnel runs, only the Webhook (`/comgate/notification`) and the return page (`/comgate/return`) answer requests from outside. The page itself works only on `localhost`.

## A Notification as a test fixture

**Copy** under a Notification gives its body with the same fields and formats but made-up values. Look through it before you commit it: the `label` and `refId` stay as sent.
