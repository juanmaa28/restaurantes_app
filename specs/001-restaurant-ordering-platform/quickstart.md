# Quickstart: Restaurant Ordering Platform — Core Workflows

**Date**: 2026-05-12
**Plan**: [plan.md](./plan.md)

This guide walks a developer (or test agent) through running the platform locally and
exercising the four acceptance flows from the spec, end-to-end, with **no external services**.

---

## Prerequisites

- **.NET 9 SDK** installed (`dotnet --list-sdks` should show `9.x`).
- An HTTP client: `curl`, PowerShell `Invoke-RestMethod`, Postman, or the included `*.http`
  files (see `Host/RestaurantesApp.Host/Requests/` once the implementation lands).

No database, broker, container runtime, or external account is required.

---

## Build and run

From the repository root:

```pwsh
dotnet build RestaurantesApp.sln
dotnet run --project src/Host/RestaurantesApp.Host
```

The host listens on `http://localhost:5180` by default (configurable via
`ASPNETCORE_URLS`). The composition root wires up all five contexts; integration events are
dispatched in-process; persistence is in-memory only and resets on every restart.

To run the full test suite:

```pwsh
dotnet test
```

Expected: all unit / Application / Infrastructure / Architecture / Integration tests pass
in under ~30 seconds total on a developer machine.

---

## Seed data (development profile)

When `ASPNETCORE_ENVIRONMENT=Development` (default for `dotnet run`), the host seeds:

- One Platform Administrator: `admin@local / admin123`.
- One Restaurant Manager: `manager@local / manager123` (linked to a seeded restaurant).
- Two Customers: `alice@local / alice123`, `bob@local / bob123`.
- Two Couriers: `courier1@local / courier1pw`, `courier2@local / courier2pw`.
- One seeded restaurant with one menu, one category ("Pizzas"), and two available products
  ("Margherita" @ $12.00 and "Coke" @ $3.50).

Seeded passwords are intentionally weak — the seed runs only in Development.

---

## End-to-end walkthrough (mirrors spec acceptance scenarios)

The snippets below use `curl`. Set `BASE=http://localhost:5180` first. Replace `<...>` with
IDs returned by the previous call.

### 0. Login as the Customer

```pwsh
$BASE = "http://localhost:5180"
$resp = curl -s -X POST $BASE/api/identity/login -H "Content-Type: application/json" `
  -d '{ "email": "alice@local", "password": "alice123" }'
# Extract $resp.token → set $CUSTOMER_TOKEN
```

Repeat for `manager@local`, `courier1@local`, `admin@local`.

### 1. (US1) Browse the menu and place an order

```pwsh
# Browse — anonymous-readable too, but using customer token here:
curl -H "Authorization: Bearer $CUSTOMER_TOKEN" "$BASE/api/catalog/restaurants/<rid>/menu"

# Place:
curl -X POST "$BASE/api/orders" `
  -H "Authorization: Bearer $CUSTOMER_TOKEN" -H "Content-Type: application/json" `
  -d '{
    "restaurantId": "<rid>",
    "paymentMethod": "Card",
    "lines": [
      { "productId": "<margherita-id>", "quantity": 2 },
      { "productId": "<coke-id>", "quantity": 1 }
    ]
  }'
```

Expected: **201 Created**, order in state `pending`, `paymentId` populated (Payments
already created a `Pending` Payment via the integration event).

### 2. (US2) Configure the deterministic authorizer and advance payment

```pwsh
# In Development, configure the in-memory card authorizer to APPROVE the next attempt:
curl -X POST "$BASE/__dev/payments/authorizer/configure" `
  -H "Content-Type: application/json" `
  -d '{ "method": "Card", "outcome": "approve" }'
```

After approval, `PaymentApprovedIntegrationEvent` flows to Ordering and unblocks the
`confirm` gate (FR-013).

### 3. (US1 continued) Drive the order lifecycle

Each call is from the restaurant manager. Capture the `Version` from the previous GET and
send it back via `If-Match`.

```pwsh
$VER = (curl -s -H "Authorization: Bearer $MANAGER_TOKEN" "$BASE/api/orders/<oid>" | ConvertFrom-Json).version

curl -X POST "$BASE/api/orders/<oid>/confirm"          -H "Authorization: Bearer $MANAGER_TOKEN" -H "If-Match: $VER"
curl -X POST "$BASE/api/orders/<oid>/start-preparing"  -H "Authorization: Bearer $MANAGER_TOKEN" -H "If-Match: <new ver>"
curl -X POST "$BASE/api/orders/<oid>/mark-ready"       -H "Authorization: Bearer $MANAGER_TOKEN" -H "If-Match: <new ver>"
```

`mark-ready` publishes `OrderReadyForPickupIntegrationEvent` → Delivery enqueues and tries
to assign. With courier1 set to `Available`, the delivery is assigned automatically.

### 4. (US3) Courier handles the delivery

```pwsh
# Courier checks their assignment:
curl -H "Authorization: Bearer $COURIER1_TOKEN" "$BASE/api/delivery/couriers/<cid>/assignments?active=true"

# Accept, pick up, deliver:
curl -X POST "$BASE/api/delivery/deliveries/<did>/accept"           -H "Authorization: Bearer $COURIER1_TOKEN"
curl -X POST "$BASE/api/delivery/deliveries/<did>/mark-picked-up"   -H "Authorization: Bearer $COURIER1_TOKEN"
curl -X POST "$BASE/api/delivery/deliveries/<did>/mark-delivered"   -H "Authorization: Bearer $COURIER1_TOKEN"
```

After `mark-delivered`, Ordering moves the order to `delivered`. For COD orders, Payments
moves the payment to `Approved` at this point (FR-014).

### 5. Read the audit history

```pwsh
curl -H "Authorization: Bearer $MANAGER_TOKEN" "$BASE/api/orders/<oid>/history"
```

Expected: an ordered list of every state transition with `triggeredBy` and `at` (FR-029,
SC-006).

### 6. (US4) Verify authorization

```pwsh
# Courier attempts to edit a menu — must be rejected:
curl -X POST "$BASE/api/catalog/restaurants/<rid>/categories" `
  -H "Authorization: Bearer $COURIER1_TOKEN" -H "Content-Type: application/json" `
  -d '{ "name": "Hacked", "displayOrder": 0 }'
```

Expected: **403 Forbidden** with `ProblemDetails` indicating the missing permission
`Catalog.ManageMenu`.

```pwsh
# Customer attempts to advance their own order — must be rejected:
curl -X POST "$BASE/api/orders/<oid>/start-preparing" `
  -H "Authorization: Bearer $CUSTOMER_TOKEN" -H "If-Match: <ver>"
```

Expected: **403 Forbidden**.

### 7. Cancellation rules

```pwsh
# Customer cancels their own pending order — allowed:
curl -X POST "$BASE/api/orders/<oid>/cancel" -H "Authorization: Bearer $CUSTOMER_TOKEN" -H "If-Match: <ver>" -d '{}'

# Customer attempts to cancel an out_for_delivery order — rejected:
# Expected: 409 with type "/errors/invalid-order-state-transition"
```

---

## Verifying success criteria

| Criterion | How to verify |
|---|---|
| **SC-001** menu in < 2 minutes | `POST /restaurants` + `POST /categories` + `POST /products` → menu visible via `GET /menu`. |
| **SC-002** order placement < 30s | Time `POST /api/orders` end-to-end; integration tests measure. |
| **SC-003** every transition acks or fails clearly | Integration test `OrderLifecycle_AllInvalidTransitions_AreRejected` exercises the full transition matrix and asserts every illegal call returns 409. |
| **SC-004** role matrix 100% enforced | Integration test `Authorization_RoleMatrix_AllowsAndDeniesPerSpec` walks every role × every protected endpoint. |
| **SC-005** terminal orders have a coherent payment status | Integration test `Order_ReachesTerminalState_HasConsistentPaymentStatus`. |
| **SC-006** complete audit history | `GET /orders/{id}/history` returns ordered transitions for every test scenario. |
| **SC-007** runs locally with no external infra | This quickstart. No external services consulted. |
| **SC-008** ≥ 3 payment methods exercised end-to-end | Integration suite includes one scenario per method. |

---

## Troubleshooting

- **Port 5180 in use** → set `ASPNETCORE_URLS=http://localhost:<free>` before `dotnet run`.
- **Token expired (401)** → re-login.
- **Stale order version (409 `order-concurrency-conflict`)** → re-fetch the order, use the
  new `Version` in `If-Match`. The architecture intentionally surfaces concurrency rather
  than swallowing it.
- **Card payment never approves** → confirm you called `__dev/payments/authorizer/configure`
  with `outcome: approve`. The stub defaults to leaving authorization in `Pending` until
  configured, by design.
