# Jiper.Comgate

A typed .NET library over the ComGate payment gateway REST API (v2.0). It mirrors the API's structure while hiding the API's wire-format quirks.

## Language

### Payments

**Payment**:
A single attempt by a payer to pay a merchant through the gateway, identified by ComGate's `transId` and carrying the merchant's own `refId`.
_Avoid_: Transaction, order

**Payment status**:
Where a Payment is in its lifecycle: pending, paid, cancelled or authorized. Paid and cancelled are final.
_Avoid_: State

**Preauthorization**:
A Payment whose money is only reserved (authorized) until the merchant captures or releases it.
_Avoid_: Hold, preauth (in prose)

**Recurring payment**:
A Payment charged without the payer's interaction, based on an earlier Payment created to initiate recurrence.
_Avoid_: Subscription, repeated payment

**Refund**:
Money returned to the payer from a paid Payment, in full or in part.
_Avoid_: Chargeback (that is a dispute, not a refund)

**Payment method**:
The way a payer pays (a card, a specific bank's transfer, …), or an expression selecting which methods the payer may choose from.
_Avoid_: Payment type, channel

**Notification**:
A message ComGate sends to the merchant when a Payment's status changes. It is a hint to re-check the Payment status, never proof of it.
_Avoid_: Push, callback, webhook (for the message itself)

**Webhook**:
The endpoint in the merchant's application that receives Notifications.
_Avoid_: Callback URL, push URL (except when quoting the API's `url_push`)

### Settlement

**Transfer**:
A batch payout from ComGate to the merchant's bank account, covering many Payments minus fees.
_Avoid_: Settlement, payout, převod (in code)

### Money

**Amount**:
A sum of money in major currency units (e.g. 10.50 CZK), always paired with a Currency. The API's minor-unit integers and decimal strings are wire formats, not Amounts.
_Avoid_: Price (as a type name), cents, haléře

### Gateway

**Test mode**:
Whether the gateway treats a payment as a test that moves no money. It has no default: a client must state test or production explicitly.
_Avoid_: Sandbox (ComGate has no separate sandbox host)
