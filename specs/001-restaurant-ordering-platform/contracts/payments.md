# Payments API Contract

**Context**: Payments
**Base path**: `/api/payments`
**Auth**: Bearer token. Customer sees own; Restaurant Manager sees own-restaurant orders'
payments; Platform Administrator sees all.

Payment records are created **implicitly** by Payments in response to
`OrderPlacedIntegrationEvent` — there is no public "create payment" endpoint. Customers
interact with payments by retrying with a different method (which creates a new Payment
linked to the same Order, marking the previous one as `Declined`/`Failed`).

---

## Read

### `GET /api/payments/{paymentId}`
- **200**:
  ```json
  {
    "id": "guid",
    "orderId": "guid",
    "method": "Card" | "DigitalWallet" | "CashOnDelivery",
    "status": "Pending" | "Approved" | "Declined" | "Failed" | "Refunded",
    "amount": { "amount": 37.50, "currency": "USD" },
    "authorizedAt": "datetime?",
    "refundedAt": "datetime?",
    "history": [
      { "from": "Pending", "to": "Approved", "at": "datetime", "note": "string?" }
    ]
  }
  ```
- **403** / **404** standard.

### `GET /api/payments?orderId={orderId}`
List all payment records for an order (a retry creates a new record).

---

## Actions

### `POST /api/payments/{paymentId}/retry-with`
Customer-initiated retry after a `Declined` or `Failed` payment.
- **Request**: `{ "method": "Card" | "DigitalWallet" | "CashOnDelivery" }`
- **201**: returns the new Payment record. Side effects: runs the method's strategy.
- **409** if the order is no longer in a state that accepts payment retry (e.g., already
  cancelled).

### `POST /api/payments/{paymentId}/refund`
Refund an `Approved` payment after the associated order was cancelled (FR-016). Requires
`Payments.RecordRefund` (Restaurant Manager for own-restaurant orders, or Administrator).
- **Request**: `{ "reason": string }`
- **204** on success. **409** if payment is not `Approved`.

---

## Test-only helpers (host-side, dev-only profile)

When the host runs with `ASPNETCORE_ENVIRONMENT=Development`, the in-memory external
authorizer exposes a deterministic control endpoint for tests:

### `POST /__dev/payments/authorizer/configure`
- **Request**: `{ "method": "Card" | "DigitalWallet", "outcome": "approve" | "decline" | "fail", "appliesToOrderId": "guid?" }`
- Sets the deterministic outcome for the next (or specifically-targeted) external
  authorization attempt of that method.

These endpoints are gated to development environment only and are never exposed in
production builds.

---

## Status flow

```
       (created)
          |
          v
       Pending  -- (strategy approves) --> Approved -- (order cancelled) --> Refunded (terminal)
          |
          +--- (declined) ---> Declined (terminal for this payment; retry creates a new one)
          +--- (transport fails) ---> Failed (terminal; retry creates a new one)
```

Cash-on-Delivery payments stay in `Pending` until `DeliveryCompletedIntegrationEvent` is
consumed, at which point they move to `Approved` (FR-014).
