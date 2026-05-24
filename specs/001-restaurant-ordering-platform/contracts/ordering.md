# Ordering API Contract

**Context**: Ordering
**Base path**: `/api/orders`
**Auth**: Bearer token. Permissions and ownership are enforced per endpoint.

---

## Place / Read

### `POST /api/orders`
Place a new order. Requires `Ordering.PlaceOrder` (Customer).
- **Request**:
  ```json
  {
    "restaurantId": "guid",
    "paymentMethod": "Card" | "DigitalWallet" | "CashOnDelivery",
    "lines": [
      { "productId": "guid", "quantity": 2 },
      { "productId": "guid", "quantity": 1 }
    ]
  }
  ```
- **201**: full order representation (see GET below). Side effects: publishes
  `OrderPlacedIntegrationEvent`; Payments creates a `Pending` payment.
- **400**: empty lines, non-positive quantities.
- **409**: any product unavailable at order-creation time → order rejected, no record kept.

### `GET /api/orders/{orderId}`
Read a single order. Customer can read own orders; Restaurant Manager/Staff can read orders
for their restaurant; Platform Administrator can read any.
- **200**:
  ```json
  {
    "id": "guid",
    "customerUserId": "guid",
    "restaurantId": "guid",
    "state": "pending" | "confirmed" | "preparing" | "ready" | "out_for_delivery" | "delivered" | "cancelled",
    "lines": [
      { "productId": "guid", "productName": "string", "unitPrice": { "amount": 12.50, "currency": "USD" }, "quantity": 2, "lineTotal": { "amount": 25.00, "currency": "USD" } }
    ],
    "grandTotal": { "amount": 37.50, "currency": "USD" },
    "paymentId": "guid?",
    "deliveryId": "guid?",
    "placedAt": "2026-05-12T14:30:00Z",
    "cancellationReason": "string?"
  }
  ```
- **403**: not authorized to read.

### `GET /api/orders/{orderId}/history`
Audit trail (FR-029).
- **200**: `{ "transitions": [ { "from": string, "to": string, "triggeredBy": guid, "at": datetime, "reason": "string?" } ] }`

### `GET /api/orders?customerUserId=...` or `?restaurantId=...&state=...`
List orders. The server forces filters compatible with the caller's role:
- Customer: implicitly filters by their own `customerUserId`.
- Restaurant Manager/Staff: forced filter by their `restaurantId`.
- Platform Administrator: no implicit filter.

---

## Lifecycle transitions

Each transition is a separate endpoint to keep handlers SRP-clean. All require an
`If-Match: "<currentVersion>"` header for optimistic concurrency (FR-027). The body may
include trace metadata; transition-specific fields are noted below. Successful transitions
return **204 No Content**; the new state is fetched via `GET`.

### `POST /api/orders/{orderId}/confirm`
Requires `Ordering.AdvanceOrderState` and restaurant ownership. From `pending` → `confirmed`.
Blocked if the order's payment method is Card/DigitalWallet and Payment is not yet `Approved`
(FR-013).

### `POST /api/orders/{orderId}/start-preparing`
Restaurant. `confirmed` → `preparing`.

### `POST /api/orders/{orderId}/mark-ready`
Restaurant. `preparing` → `ready`. Side effect: publishes
`OrderReadyForPickupIntegrationEvent` → Delivery enqueues + assigns.

### `POST /api/orders/{orderId}/mark-out-for-delivery`
Triggered internally by `DeliveryPickedUpIntegrationEvent`. Exposed externally only to
Platform Administrator for manual overrides.

### `POST /api/orders/{orderId}/mark-delivered`
Triggered internally by `DeliveryCompletedIntegrationEvent`. Exposed externally only to
Platform Administrator for manual overrides.

### `POST /api/orders/{orderId}/cancel`
Cancel an order.
- **Request**: `{ "reason": string? }` (required if cancelled by Restaurant/Admin)
- Allowed callers and states:
  - Customer (own order) — only while `pending`.
  - Restaurant Manager/Staff — `pending` | `confirmed` | `preparing`, MUST supply reason.
  - Platform Administrator — `pending` | `confirmed` | `preparing` | `ready`, MUST supply reason.
- **204** on success. **409** if state forbids cancellation (FR-010).

---

## Error responses (ProblemDetails)

- `400` — input validation (`type: "/errors/validation"`).
- `401`, `403`, `404` — standard.
- `409` — domain rule violation:
  - `type: "/errors/invalid-order-state-transition"` — illegal transition.
  - `type: "/errors/order-payment-not-approved"` — confirm blocked by payment gate (FR-013).
  - `type: "/errors/order-concurrency-conflict"` — `If-Match` version mismatch (FR-027).
  - `type: "/errors/order-product-unavailable"` — product unavailable at submission.

All ProblemDetails responses include `instance` (order ID URL) and an `errors` array where
applicable.
