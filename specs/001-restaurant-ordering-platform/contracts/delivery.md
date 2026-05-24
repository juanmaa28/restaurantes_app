# Delivery API Contract

**Context**: Delivery
**Base path**: `/api/delivery`
**Auth**: Bearer token. Couriers act on assignments offered to them; Restaurant Manager and
Platform Administrator can read any delivery in their scope.

Deliveries are created **implicitly** in response to `OrderReadyForPickupIntegrationEvent`.
No public "create delivery" endpoint.

---

## Courier registration

### `POST /api/delivery/couriers`
Register a courier. Requires `PlatformAdministrator`.
- **Request**: `{ "userId": guid, "status": "Available" | "OffDuty" }`
- **201**: `{ "id": guid, "userId": guid, "status": ... }`

### `PATCH /api/delivery/couriers/{courierId}/status`
Courier toggles availability (self) or admin toggles (others).
- **Request**: `{ "status": "Available" | "OffDuty" }`
- **204** on success.

---

## Deliveries

### `GET /api/delivery/deliveries/{deliveryId}`
- **200**:
  ```json
  {
    "id": "guid",
    "orderId": "guid",
    "restaurantId": "guid",
    "assignedCourierId": "guid?",
    "status": "Queued" | "Assigned" | "PickedUp" | "Completed" | "ReQueued",
    "assignedAt": "datetime?",
    "pickedUpAt": "datetime?",
    "completedAt": "datetime?"
  }
  ```

### `GET /api/delivery/deliveries?status=Queued`
Read queue snapshot. Visible to Platform Administrator only.

### `GET /api/delivery/couriers/{courierId}/assignments?active=true`
A courier's open assignment(s). Courier sees their own; admin sees any.

---

## Courier actions on an assignment

### `POST /api/delivery/deliveries/{deliveryId}/accept`
Courier accepts an offered assignment. Idempotent for the assigned courier.
- **204** on success.
- **409** if delivery is no longer offered to this courier (re-queued or assigned to another).

### `POST /api/delivery/deliveries/{deliveryId}/reject`
Courier rejects; delivery moves to `ReQueued` and assignment re-attempted (FR-020).
- **Request**: `{ "reason": string? }`
- **204** on success.

### `POST /api/delivery/deliveries/{deliveryId}/mark-picked-up`
Courier confirms pickup. Side effect: publishes `DeliveryPickedUpIntegrationEvent`; Ordering
moves order to `out_for_delivery` (FR-018).
- **204** on success.
- **409** if not in `Assigned` state.

### `POST /api/delivery/deliveries/{deliveryId}/mark-delivered`
Courier completes the delivery. Side effect: publishes
`DeliveryCompletedIntegrationEvent`; Ordering → `delivered`; Payments (COD) → `Approved`
(FR-019).
- **204** on success.
- **409** if not in `PickedUp` state.

---

## Status flow

```
queued ───(assign)──→ assigned ──(accept)──→ assigned ──(mark-picked-up)──→ picked_up ──(mark-delivered)──→ completed
   ↑                          │                                                            (terminal)
   │       (reject / timeout) │
   └──────── requeued ────────┘
```

`Queued` and `ReQueued` are observable but logically equivalent for assignment purposes
(both are "available for assignment"). The distinction exists for audit purposes.
