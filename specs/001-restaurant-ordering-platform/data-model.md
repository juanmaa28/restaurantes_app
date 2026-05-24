# Phase 1 Data Model: Restaurant Ordering Platform — Core Workflows

**Date**: 2026-05-12
**Plan**: [plan.md](./plan.md)

This document defines the **domain model** per bounded context. It is technology-agnostic at
the field level — primitive types (`string`, `int`, `Guid`, etc.) are mentioned only to
disambiguate intent. EF Core, JSON, or any other serialization format is **out of scope**
here. Every aggregate has its own concurrency `Version` (long) field — omitted from each
listing for brevity but always present.

Legend:

- **AR** = aggregate root
- **E** = entity owned by an aggregate
- **VO** = value object
- **DE** = domain event (intra-context)
- **IE** = integration event (cross-context)

---

## Context: Catalog

Owns the restaurants' published offerings.

### Aggregates

#### Restaurant (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `RestaurantId` (VO wrapping `Guid`) | Identity |
| `Name` | `string` | Required, 1–120 chars |
| `OwnerUserId` | `UserId` (VO, opaque to Catalog) | Cross-context reference, treated as an opaque ID |
| `IsActive` | `bool` | A restaurant can be deactivated by Admin |

Owns one **Menu** (1:1 within this feature).

**Invariants**: Name non-empty and trimmed. A deactivated restaurant cannot publish new
products (enforced by domain methods).

#### Menu (E, owned by Restaurant)

Represents the published list. Composed of categories.

| Field | Type | Notes |
|---|---|---|
| `RestaurantId` | `RestaurantId` | Owner |
| `Categories` | `IReadOnlyList<Category>` | 0..N |

#### Category (E, owned by Menu)

| Field | Type | Notes |
|---|---|---|
| `Id` | `CategoryId` (VO/`Guid`) | Identity within the menu |
| `Name` | `string` | Required, unique within menu, 1–60 chars |
| `Products` | `IReadOnlyList<Product>` | 0..N |
| `DisplayOrder` | `int` | For listing order |

**Invariants**: Name unique within a Menu.

#### Product (E, owned by Category)

| Field | Type | Notes |
|---|---|---|
| `Id` | `ProductId` (VO/`Guid`) | Identity within the menu |
| `Name` | `string` | Required, unique within Category, 1–120 chars |
| `Description` | `string` | Optional, 0–1024 chars |
| `Price` | `Money` (VO: `decimal Amount`, `Currency`) | **Strictly positive** |
| `Availability` | `Availability` enum: `Available`, `Unavailable` | Default `Available` |

**Invariants**: Price > 0 (enforced in `Money` constructor). Name unique within Category.

### Value Objects (Catalog)

- **Money** — `Amount: decimal` (> 0), `Currency: string` (ISO-4217, default `"USD"`).
  Arithmetic operators preserve currency; mixed-currency operations throw.
- **RestaurantId**, **CategoryId**, **ProductId** — strongly-typed `Guid` wrappers.

### Domain Events (Catalog)

- `ProductAvailabilityChangedDomainEvent(ProductId, RestaurantId, NewAvailability)`

### Integration Events Published (Catalog)

None in this feature. (Future: `RestaurantOnboardedIntegrationEvent`.)

### Validation rules summary

- Product `Price` MUST be > 0 (Edge case in spec).
- Category name unique within Menu; Product name unique within Category.
- Only Restaurant Manager owning the Restaurant may mutate its menu (ownership check in
  Application layer via `ICurrentUserService`).

---

## Context: Ordering

Owns orders, lifecycle states, audit history.

### Aggregates

#### Order (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `OrderId` (VO/`Guid`) | Identity |
| `CustomerUserId` | `UserId` | Opaque cross-context reference |
| `RestaurantId` | `RestaurantId` | Opaque cross-context reference |
| `Lines` | `IReadOnlyList<OrderLine>` | 1..N, immutable after creation |
| `State` | `OrderState` enum | See state machine below |
| `Grand Total` | `Money` | Computed from lines at creation |
| `PaymentId` | `PaymentId?` | Set when Payments creates the payment record |
| `DeliveryId` | `DeliveryId?` | Set when Delivery assigns a courier |
| `CancellationReason` | `string?` | Required when restaurant cancels |
| `History` | `IReadOnlyList<OrderStateTransition>` | Audit trail |
| `PlacedAt` | `DateTimeOffset` | Set at creation |

#### OrderLine (E, owned by Order)

| Field | Type | Notes |
|---|---|---|
| `ProductId` | `ProductId` | Opaque snapshot from Catalog |
| `ProductName` | `string` | Snapshot at order time |
| `UnitPrice` | `Money` | Snapshot at order time |
| `Quantity` | `int` | > 0 |
| `LineTotal` | `Money` | `UnitPrice × Quantity`, computed |

**Invariants**: Quantity > 0; LineTotal currency matches UnitPrice currency.

#### OrderStateTransition (E, owned by Order)

| Field | Type | Notes |
|---|---|---|
| `From` | `OrderState` | |
| `To` | `OrderState` | |
| `TriggeredBy` | `UserId` | Who caused the transition |
| `At` | `DateTimeOffset` | |
| `Reason` | `string?` | Filled on cancellations |

### State machine (Order)

```
                +-----------+
                |  pending  |
                +-----+-----+
                      |
              Confirm |             Cancel (customer or restaurant)
                      v                     +------------+
                +-----+-----+ -------------> | cancelled  |
                | confirmed |                +------------+
                +-----+-----+                      ^
                      |                            |
        StartPreparing|                            | Cancel (restaurant w/ reason)
                      v                            |
                +-----+-----+ ---------------------+
                | preparing |
                +-----+-----+
                      |
              MarkReady|
                      v
                +-----+-----+
                |   ready   |
                +-----+-----+
                      |
       MarkOutForDelivery|  (only if delivery assigned)
                      v
            +---------+----------+
            |  out_for_delivery  |
            +---------+----------+
                      |
              MarkDelivered|
                      v
                +-----+-----+
                | delivered | (terminal)
                +-----------+
```

Cancellation from `out_for_delivery` or `delivered` is **prohibited** (FR-010).

### Domain Events (Ordering)

- `OrderPlacedDomainEvent`
- `OrderConfirmedDomainEvent`
- `OrderStartedPreparingDomainEvent`
- `OrderMarkedReadyDomainEvent`
- `OrderOutForDeliveryDomainEvent`
- `OrderDeliveredDomainEvent`
- `OrderCancelledDomainEvent(reason, triggeredBy)`

### Integration Events Published (Ordering)

- `OrderPlacedIntegrationEvent(OrderId, CustomerUserId, RestaurantId, Total, RequestedPaymentMethod)`
- `OrderConfirmedIntegrationEvent(OrderId)`
- `OrderReadyForPickupIntegrationEvent(OrderId, RestaurantId)`
- `OrderCancelledIntegrationEvent(OrderId, Reason, AtState)`

### Integration Events Consumed (Ordering)

- `PaymentApprovedIntegrationEvent` → unblocks past-`confirmed` progression for card/wallet
- `PaymentDeclinedIntegrationEvent` → marks order as payment-blocked (still `pending`)
- `DeliveryPickedUpIntegrationEvent` → `MarkOutForDelivery`
- `DeliveryCompletedIntegrationEvent` → `MarkDelivered`

### Validation rules

- Order MUST have ≥ 1 line, every line quantity > 0 (FR-005, edge cases).
- A product whose `Availability` is `Unavailable` at order-creation time causes immediate
  rejection — coordinated via `ICatalogReadService` port (Ordering → Catalog read contract).
- Customer can only cancel **own** orders; ownership check in Application via
  `ICurrentUserService`.

---

## Context: Payments

Owns the financial settlement of orders.

### Aggregates

#### Payment (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `PaymentId` (VO/`Guid`) | Identity |
| `OrderId` | `OrderId` | Opaque cross-context reference |
| `Method` | `PaymentMethod` enum: `Card`, `DigitalWallet`, `CashOnDelivery` | Per FR-012 |
| `Amount` | `Money` | Matches Order total at creation |
| `Status` | `PaymentStatus` enum: `Pending`, `Approved`, `Declined`, `Failed`, `Refunded` | |
| `AuthorizedAt` | `DateTimeOffset?` | When approval was received |
| `RefundedAt` | `DateTimeOffset?` | When refund was recorded |
| `History` | `IReadOnlyList<PaymentStatusTransition>` | Audit trail |

#### PaymentStatusTransition (E)

| Field | Type | Notes |
|---|---|---|
| `From` | `PaymentStatus` | |
| `To` | `PaymentStatus` | |
| `At` | `DateTimeOffset` | |
| `Note` | `string?` | e.g., "External auth approved", "COD on delivery" |

### Domain Events (Payments)

- `PaymentApprovedDomainEvent`
- `PaymentDeclinedDomainEvent`
- `PaymentFailedDomainEvent`
- `PaymentRefundedDomainEvent`

### Integration Events Published (Payments)

- `PaymentApprovedIntegrationEvent(PaymentId, OrderId)`
- `PaymentDeclinedIntegrationEvent(PaymentId, OrderId, Reason)`
- `PaymentRefundedIntegrationEvent(PaymentId, OrderId)`

### Integration Events Consumed (Payments)

- `OrderPlacedIntegrationEvent` → create Payment in `Pending`; run method strategy.
- `OrderCancelledIntegrationEvent` → if `Approved`, refund.
- `DeliveryCompletedIntegrationEvent` → for `CashOnDelivery` payments, approve.

### Strategy abstraction

- `IPaymentMethodStrategy` (interface) — `AuthorizeAsync(Payment)`. Three implementations
  (one per method). `Card` and `DigitalWallet` delegate to `IExternalPaymentAuthorizer` (the
  in-memory deterministic stub).

### Validation rules

- A Payment cannot move from `Declined` → `Approved`. Only valid transitions:
  - `Pending → Approved | Declined | Failed`
  - `Approved → Refunded`
- `Amount > 0`.

---

## Context: Delivery

Owns courier assignment and physical fulfillment.

### Aggregates

#### Courier (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `CourierId` (VO/`Guid`) | Identity |
| `UserId` | `UserId` | Opaque cross-context reference |
| `Status` | `CourierStatus` enum: `Available`, `Assigned`, `Busy`, `OffDuty` | |
| `CurrentDeliveryId` | `DeliveryId?` | Set while assigned/busy |

#### Delivery (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `DeliveryId` (VO/`Guid`) | Identity |
| `OrderId` | `OrderId` | Opaque cross-context reference |
| `RestaurantId` | `RestaurantId` | Opaque cross-context reference |
| `AssignedCourierId` | `CourierId?` | Set on assignment |
| `Status` | `DeliveryStatus` enum: `Queued`, `Assigned`, `PickedUp`, `Completed`, `ReQueued` | |
| `AssignedAt` | `DateTimeOffset?` | |
| `PickedUpAt` | `DateTimeOffset?` | |
| `CompletedAt` | `DateTimeOffset?` | |

#### Domain Events

- `DeliveryQueuedDomainEvent`
- `DeliveryAssignedDomainEvent(CourierId)`
- `DeliveryPickedUpDomainEvent`
- `DeliveryCompletedDomainEvent`
- `DeliveryReQueuedDomainEvent(Reason)`

### Integration Events Published (Delivery)

- `DeliveryPickedUpIntegrationEvent(OrderId, CourierId, At)`
- `DeliveryCompletedIntegrationEvent(OrderId, CourierId, At)`

### Integration Events Consumed (Delivery)

- `OrderReadyForPickupIntegrationEvent` → enqueue Delivery, attempt assignment.
- `OrderCancelledIntegrationEvent` → release any assigned courier, mark Delivery as
  `ReQueued` then closed (or directly closed; chosen: closed-with-reason).

### State machine (Delivery)

```
queued → assigned → picked_up → completed
        ^
        |
      requeued (from assigned, on courier-rejection or order-cancel)
```

`Queued` ↔ `ReQueued` flips on courier rejection. Terminal: `Completed`.

### Validation rules

- A Courier in `OffDuty` cannot be assigned.
- A Delivery in `Completed` cannot be modified.

---

## Context: Identity

Owns users, roles, authentication, and the role-permission matrix.

### Aggregates

#### User (AR)

| Field | Type | Notes |
|---|---|---|
| `Id` | `UserId` (VO/`Guid`) | Identity |
| `Email` | `EmailAddress` (VO) | Unique |
| `PasswordHash` | `PasswordHash` (VO) | Salted hash, in-memory; format-compatible with later prod swap |
| `DisplayName` | `string` | 1–120 chars |
| `Roles` | `IReadOnlySet<RoleName>` | ≥ 1 |
| `IsActive` | `bool` | Admin-controlled |
| `RestaurantId` | `RestaurantId?` | Set for Restaurant Manager / Staff (their employer) |

### Value Objects

- **EmailAddress** — RFC-5322 minimal validation; normalized lowercase.
- **PasswordHash** — opaque; constructed via `IPasswordHasher` Application port (in-memory
  implementation uses PBKDF2 with fixed salt-per-user; swap-ready for Argon2).
- **RoleName** — closed set: `Customer`, `RestaurantManager`, `RestaurantStaff`, `Courier`,
  `PlatformAdministrator`.

### Aggregates / Services (Identity Application)

- **TokenStore** (in-memory port `ITokenStore`): map opaque token → `UserId` with TTL.
- **PermissionMatrix** (immutable in-memory table): `RoleName → IReadOnlySet<Permission>`.
  Queried by `ICurrentUserService.HasPermission(Permission)`.

### Domain Events

- `UserCreatedDomainEvent`
- `UserDeactivatedDomainEvent`
- `UserRolesChangedDomainEvent`

### Integration Events

None in this feature (other contexts query via `ICurrentUserService`, not via events).

### Validation rules

- Email unique system-wide.
- A `RestaurantManager` or `RestaurantStaff` MUST have a `RestaurantId`.
- A `Courier` MUST NOT have a `RestaurantId`.

---

## Permission Matrix (initial)

| Permission | Customer | RestaurantManager | RestaurantStaff | Courier | PlatformAdministrator |
|---|:-:|:-:|:-:|:-:|:-:|
| `Catalog.ReadMenu`             | ✓ | ✓ | ✓ | ✓ | ✓ |
| `Catalog.ManageMenu` (own restaurant) |   | ✓ | ✓ |   | ✓ |
| `Ordering.PlaceOrder`          | ✓ |   |   |   |   |
| `Ordering.CancelOwnOrder`      | ✓ |   |   |   | ✓ |
| `Ordering.AdvanceOrderState` (own restaurant) |   | ✓ | ✓ |   | ✓ |
| `Ordering.CancelOrder` (own restaurant, w/ reason) |   | ✓ | ✓ |   | ✓ |
| `Payments.RecordRefund` (own restaurant orders) |   | ✓ |   |   | ✓ |
| `Payments.ReadAny`             |   |   |   |   | ✓ |
| `Delivery.AcceptAssignment`    |   |   |   | ✓ |   |
| `Delivery.MarkPickedUp`        |   |   |   | ✓ |   |
| `Delivery.MarkDelivered`       |   |   |   | ✓ |   |
| `Identity.ManageUsers`         |   |   |   |   | ✓ |
| `Platform.ReadAny`             |   |   |   |   | ✓ |

(Authoritative source lives in `Identity.Application.Authorization.PermissionMatrix`.)

---

## Cross-context reference rules

- `UserId`, `RestaurantId`, `OrderId`, `PaymentId`, `DeliveryId`, `CourierId`,
  `ProductId`, `CategoryId` are **opaque IDs** when crossing contexts. No context dereferences
  another context's aggregate to read fields — it queries through a published port (e.g.,
  `ICatalogReadService.GetProductSnapshotAsync(ProductId)`).
- All cross-context **state changes** flow through integration events. No synchronous
  cross-context writes.
