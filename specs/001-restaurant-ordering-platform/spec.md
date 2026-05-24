# Feature Specification: Restaurant Ordering Platform — Core Workflows

**Feature Branch**: `001-restaurant-ordering-platform`
**Created**: 2026-05-12
**Status**: Draft
**Input**: User description: "Build a restaurant management and food ordering platform that allows
restaurants to manage menus, receive customer orders, process payments, coordinate deliveries,
and manage users through a scalable service-oriented system. The platform should simulate the
core workflows of a food delivery ecosystem similar to Rappi or Uber Eats internally, focusing
on restaurant operations and order lifecycle management."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Menu Management & End-to-End Order Lifecycle (Priority: P1)

A restaurant publishes its menu (categories, products with prices and availability) on the
platform. A customer browses available menus, builds an order with multiple products and
quantities from one restaurant, and submits it. The order then moves through its lifecycle
states — **pending → confirmed → preparing → ready → out for delivery → delivered** — with the
restaurant advancing the state at each step. Either party can cancel under the allowed rules.

**Why this priority**: This is the minimum useful slice of the platform. Without menu
publication and order lifecycle, nothing else has anything to act on. Payment, delivery, and
user/role features all assume an order already exists and is moving through its states.

**Independent Test**: Using API calls only (no UI), a tester can register a restaurant, create
a menu with categories and products, simulate a customer that places an order against that
menu, and drive the order through every lifecycle state to a terminal state (delivered or
cancelled), observing the correct state transitions and rejections of invalid ones. Payment
and delivery can be stubbed (mark order paid/delivered manually) for this story alone.

**Acceptance Scenarios**:

1. **Given** a registered restaurant with no menu, **When** the restaurant creates a category
   "Pizzas" and a product "Margherita" priced at $12 with availability "available", **Then**
   the menu lists the category and product as browsable.
2. **Given** an available menu, **When** a customer places an order containing 2× Margherita
   and 1× "Coke" (also available), **Then** the order is created in state `pending` with
   correct line totals and grand total.
3. **Given** an order in `pending`, **When** the restaurant confirms it, **Then** the order
   moves to `confirmed`. Subsequent transitions to `preparing`, `ready`, `out_for_delivery`,
   and `delivered` are accepted only in that sequence.
4. **Given** an order in `pending`, **When** the customer cancels it, **Then** the order moves
   to `cancelled` and cannot be revived.
5. **Given** an order in `out_for_delivery`, **When** any party attempts to cancel, **Then**
   the cancellation is rejected with a clear reason.
6. **Given** a product whose availability is set to "unavailable", **When** a customer attempts
   to add it to an order, **Then** the order is rejected before being created.

---

### User Story 2 - Payment Processing with Multiple Methods & Approval (Priority: P2)

When an order is placed, the customer chooses a payment method. The platform routes the
payment through an approval workflow appropriate to the method: card and digital-wallet
payments require an external authorization (simulated in this phase) before the order may move
beyond `confirmed`; cash-on-delivery is recorded as approved when the courier marks the order
delivered. Payments can succeed, be declined, or be refunded on cancellation after capture.

**Why this priority**: Payment is a hard requirement for any real ordering platform but the
core menu/order loop is demonstrable without it. Promoting it to P2 lets the team validate the
core domain first, then layer payments on top using the same lifecycle hooks.

**Independent Test**: Given an order in `pending`, a tester can submit a payment via each
supported method, observe the correct approval flow (immediate for card/wallet success,
deferred for cash-on-delivery), see the order blocked from advancing past `confirmed` if
payment is declined for card/wallet, and verify that a refund is recorded when a paid order is
cancelled.

**Acceptance Scenarios**:

1. **Given** an order in `pending` with a card payment, **When** the simulated authorization
   approves, **Then** the payment is recorded as `approved` and the order is allowed to move
   to `confirmed`.
2. **Given** an order in `pending` with a card payment, **When** the simulated authorization
   declines, **Then** the payment is recorded as `declined`, the order remains `pending` (or
   is auto-cancelled per the cancellation rules), and the customer can retry with another
   method.
3. **Given** an order with cash-on-delivery, **When** the order is `out_for_delivery` and the
   courier marks it `delivered`, **Then** the payment is recorded as `approved` at that same
   moment.
4. **Given** a `delivered` order with an `approved` card payment that is later disputed and
   refunded, **When** the refund is recorded, **Then** the payment status changes to
   `refunded` and the order's payment summary reflects the refund.
5. **Given** the platform supports at least three distinct payment methods, **When** a
   customer creates an order, **Then** they can choose any of them and the system applies the
   method-specific approval rules.

---

### User Story 3 - Delivery Assignment & Tracking (Priority: P3)

Once an order reaches `ready`, the platform assigns it to a courier. The courier accepts the
assignment, picks the order up (moving the order to `out_for_delivery`), and completes it
(moving the order to `delivered`). The current delivery status and the assigned courier are
visible at any moment via the platform's API.

**Why this priority**: Delivery is essential to the full simulation but the order lifecycle
can be exercised end-to-end without a real courier (US1 lets the restaurant advance states
manually). Adding real courier coordination is additive value.

**Independent Test**: With an order at `ready` and at least one available courier, a tester
can trigger assignment, see the courier marked as assigned, simulate the courier accepting and
picking up the order (state → `out_for_delivery`), then completing it (state → `delivered`),
and query the delivery's status at every step.

**Acceptance Scenarios**:

1. **Given** an order has reached `ready` and at least one courier is available, **When**
   delivery assignment runs, **Then** the order is linked to exactly one courier and the
   courier's status becomes "assigned".
2. **Given** an assigned delivery, **When** the courier marks the order picked up, **Then**
   the order state moves to `out_for_delivery` and the pickup timestamp is recorded.
3. **Given** an order in `out_for_delivery`, **When** the courier marks it delivered, **Then**
   the order state moves to `delivered` and the delivery timestamp is recorded.
4. **Given** no courier is available when an order reaches `ready`, **When** assignment is
   attempted, **Then** the order remains in `ready` and is queued for the next available
   courier, observable via the API.
5. **Given** an assigned courier rejects or fails to confirm the assignment within the allowed
   window, **When** the rejection is recorded, **Then** the order is re-queued for assignment
   to another courier.

---

### User Story 4 - User & Role-Based Access Control (Priority: P3)

The platform recognizes distinct user roles — **Customer**, **Restaurant Manager**,
**Restaurant Staff**, **Courier**, and **Platform Administrator** — each with a defined set of
permitted actions. Every authenticated API call is checked against the caller's role, and any
unauthorized action is rejected.

**Why this priority**: Until other capabilities exist, role enforcement has nothing meaningful
to gate. P1–P3 above can run with a single trusted-actor stub during initial development; this
story replaces that stub with real role-based authorization.

**Independent Test**: A tester registers one user of each role, then attempts a representative
action that should be allowed and one that should be denied for each role (e.g., a Courier
trying to edit a menu, a Customer trying to advance an order to `preparing`) and verifies
allow/deny outcomes match the role matrix.

**Acceptance Scenarios**:

1. **Given** a user with role `Restaurant Manager`, **When** they create or update a menu for
   their restaurant, **Then** the action succeeds; **When** they attempt the same on another
   restaurant's menu, **Then** the action is rejected.
2. **Given** a user with role `Customer`, **When** they place an order or cancel their own
   pending order, **Then** the action succeeds; **When** they attempt to advance an order to
   `preparing` or assign a courier, **Then** the action is rejected.
3. **Given** a user with role `Courier`, **When** they accept an assignment or mark a delivery
   complete, **Then** the action succeeds; **When** they attempt to edit a menu or change an
   order's contents, **Then** the action is rejected.
4. **Given** a user with role `Platform Administrator`, **When** they query any restaurant,
   order, payment, or delivery for oversight, **Then** the action succeeds.
5. **Given** an unauthenticated request, **When** it targets any non-public endpoint,
   **Then** it is rejected.

---

### Edge Cases

- A customer attempts to add a product that becomes unavailable between browsing and order
  submission: the order is rejected with a clear reason and no partial order is created.
- A restaurant deletes or unpublishes a menu category while orders for those products are in
  progress: in-progress orders are not affected; the category simply stops appearing to new
  customers.
- Concurrent state transitions on the same order (e.g., two restaurant staff members both try
  to advance the same order): exactly one transition wins; the other is rejected with a stale-
  state error and the latest state is returned.
- A payment authorization arrives after the order has already been cancelled by the customer:
  the platform records the authorization but immediately refunds it; the order stays
  `cancelled`.
- A courier marks an order delivered for which the cash-on-delivery payment fails to be
  collected: the delivery is marked complete but the payment is recorded as `failed` and the
  case is surfaced for administrator review.
- A restaurant publishes a product with a price of zero or a negative price: the product is
  rejected at creation; only strictly positive prices are accepted.
- An order is created with zero line items or with a non-positive quantity on any line: the
  order is rejected at submission.

## Requirements *(mandatory)*

### Functional Requirements

**Menu management**

- **FR-001**: The system MUST allow a Restaurant Manager to create, update, and remove menu
  categories scoped to their own restaurant.
- **FR-002**: The system MUST allow a Restaurant Manager to create, update, and remove
  products within a category, each carrying a name, description, strictly positive price, and
  availability state.
- **FR-003**: The system MUST allow availability to be toggled per product without deleting
  the product.
- **FR-004**: The system MUST expose, for any caller, a read-only view of each restaurant's
  current menu, listing only products in available state.

**Order placement and lifecycle**

- **FR-005**: The system MUST allow a Customer to place an order against exactly one
  restaurant, containing one or more line items with positive integer quantities of available
  products.
- **FR-006**: The system MUST compute and persist line totals and the order grand total at
  the moment of order creation using the prices in effect at that moment.
- **FR-007**: The system MUST manage the order lifecycle through the states `pending`,
  `confirmed`, `preparing`, `ready`, `out_for_delivery`, `delivered`, and `cancelled`, and MUST
  enforce that transitions follow the defined order (forward only, except cancellation).
- **FR-008**: The system MUST allow the Customer to cancel their own order while it is
  `pending`.
- **FR-009**: The system MUST allow the Restaurant Manager or Staff to cancel an order in
  states `pending`, `confirmed`, or `preparing` and MUST require a cancellation reason from
  the restaurant side.
- **FR-010**: The system MUST reject any cancellation attempt once the order has reached
  `out_for_delivery` or later.
- **FR-011**: The system MUST reject any state transition that is not permitted by the
  lifecycle, returning a clear, machine-readable error.

**Payments**

- **FR-012**: The system MUST support at least three payment methods: card, digital wallet,
  and cash-on-delivery.
- **FR-013**: The system MUST treat card and digital-wallet payments as requiring external
  authorization (simulated in the initial release), and MUST NOT allow such an order to move
  past `confirmed` until authorization is `approved`.
- **FR-014**: The system MUST treat cash-on-delivery as approved at the moment the order is
  marked `delivered`.
- **FR-015**: The system MUST record every payment with its method, status (`pending`,
  `approved`, `declined`, `failed`, `refunded`), amount, and the order it belongs to.
- **FR-016**: The system MUST allow a refund to be recorded against an `approved` payment when
  the associated order is cancelled after payment capture, and MUST mark the payment
  `refunded`.

**Deliveries**

- **FR-017**: The system MUST assign a `ready` order to exactly one available courier when one
  exists, and MUST record the assignment timestamp and courier identifier.
- **FR-018**: The system MUST allow an assigned courier to confirm pickup, which moves the
  order to `out_for_delivery` and records the pickup timestamp.
- **FR-019**: The system MUST allow the courier to mark the order `delivered`, recording the
  delivery timestamp and, for cash-on-delivery orders, triggering payment approval per FR-014.
- **FR-020**: The system MUST queue `ready` orders that have no available courier and MUST
  attempt assignment again whenever a courier becomes available.
- **FR-021**: The system MUST expose the current delivery status and assigned courier (if
  any) for any order, to authorized callers.

**Users and roles**

- **FR-022**: The system MUST support at least the roles `Customer`, `Restaurant Manager`,
  `Restaurant Staff`, `Courier`, and `Platform Administrator`.
- **FR-023**: The system MUST authenticate every non-public API request and MUST reject
  unauthenticated requests.
- **FR-024**: The system MUST enforce a role-based permission matrix on every action,
  rejecting any action the caller's role does not permit; rejections MUST include the missing
  permission.
- **FR-025**: A Restaurant Manager or Staff MUST only be permitted to act on resources
  belonging to their own restaurant.
- **FR-026**: A Customer MUST only be permitted to act on their own orders.

**Cross-cutting**

- **FR-027**: The system MUST handle concurrent updates to the same order such that exactly
  one update succeeds and others fail with a stale-state error referencing the current state.
- **FR-028**: The system MUST expose all capabilities through a programmatic API suitable for
  scripted testing, without requiring any graphical user interface.
- **FR-029**: The system MUST record an auditable history of every order's state transitions,
  including who triggered each transition and when.

### Key Entities *(include if feature involves data)*

- **Restaurant**: A registered establishment that publishes menus and fulfills orders. Has an
  identity, a name, a set of staff/manager users, and one or more menus.
- **Menu**: The published list of what a restaurant currently sells. Composed of categories.
- **Category**: A grouping of products within a menu (e.g., "Pizzas", "Drinks"). Belongs to
  exactly one menu.
- **Product**: A purchasable item within a category. Carries a name, description, price, and
  availability state.
- **Customer**: A user who browses menus and places orders.
- **Order**: A customer's purchase request against a single restaurant. Contains one or more
  line items, a lifecycle state, a payment reference, and (after assignment) a delivery
  reference. Has an immutable history of state transitions.
- **Order Line Item**: A single product + quantity within an order, with the price captured at
  order time.
- **Payment**: The financial settlement for an order. Has a method, a status, and an amount.
- **Delivery**: The physical fulfillment of an order. Has an assigned courier, pickup
  timestamp, delivery timestamp, and status.
- **Courier**: A user who accepts deliveries, transports orders, and marks them delivered.
- **User**: Any authenticated actor in the system. Carries one or more roles that determine
  permitted actions.
- **Role**: A named set of permitted actions (Customer, Restaurant Manager, Restaurant Staff,
  Courier, Platform Administrator).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A restaurant can go from "no menu" to "menu with at least one browsable
  category and product" in under 2 minutes of API interaction by a single operator.
- **SC-002**: A customer can place an order from a published menu and receive an order
  confirmation in under 30 seconds of submission, under nominal load.
- **SC-003**: 100% of order state transitions are either accepted with the correct resulting
  state or rejected with a clear, machine-readable reason — no silently dropped or partially
  applied transitions in scripted concurrency tests.
- **SC-004**: 100% of attempted role-violating actions are rejected in the authorization
  matrix verification test, across all roles and all guarded actions.
- **SC-005**: Every order that reaches a terminal state (`delivered` or `cancelled`) has a
  consistent payment status (`approved`, `refunded`, `failed`, or `declined`) — no order ends
  in an indeterminate financial state.
- **SC-006**: For every order, a complete and ordered audit history of state transitions can
  be retrieved that accounts for the order's journey from creation to terminal state.
- **SC-007**: The full ordering simulation — restaurant onboarding, menu publication, order
  placement, payment, delivery, role enforcement — can be executed end-to-end on a local
  developer machine with no external infrastructure dependencies.
- **SC-008**: At least three distinct payment methods are exercised end-to-end in the
  acceptance test suite with their method-specific approval rules verified.

## Assumptions

- The platform is **backend-only** in this phase. No graphical user interface is in scope; all
  interactions occur via a programmatic API and are validated through scripted/API-driven
  tests. (Stated in input.)
- The platform initially runs **locally with in-memory persistence** and no external services
  (no real payment gateway, no real geo-routing, no real SMS/email). External integrations —
  payment authorization in particular — are **simulated** with deterministic stubs that can
  succeed, decline, or be configured per test case. (Constrained by the project's
  architecture, per the constitution.)
- **One order = one restaurant.** Multi-restaurant carts are out of scope for this feature.
  This matches Rappi/Uber Eats default behavior.
- **Order lifecycle states** are the five named by the user plus two intermediate states
  implied by the workflow — `ready` (kitchen has finished preparation, awaiting pickup) and
  `out_for_delivery` (courier has picked up). These are industry-standard and are required for
  the delivery story to be coherent.
- **Supported payment methods** are card, digital wallet, and cash-on-delivery. These cover
  the three approval-workflow shapes (synchronous external auth, synchronous external auth,
  deferred-on-delivery) needed to exercise the payment domain. Additional methods can be added
  later without changing the workflow shapes.
- **Roles** are Customer, Restaurant Manager, Restaurant Staff, Courier, and Platform
  Administrator. This set is sufficient to model permission boundaries; finer-grained roles
  (e.g., separate "owner" vs. "manager") can be added later.
- **Cancellation rules** balance customer freedom and restaurant protection: customers may
  cancel only while `pending`; restaurants may cancel through `preparing` with a reason; no
  cancellation is permitted once an order is `out_for_delivery`.
- **Pricing** is captured at order creation; later menu price changes do not affect already-
  placed orders.
- **Taxes, discounts, promotions, tipping, multi-currency, and inventory tracking** are out of
  scope for this feature. They are anticipated as future extensions but are not required to
  validate the core workflows.
- **Geographic delivery routing** is out of scope. Courier assignment in this feature is a
  simple availability queue; real routing/optimization is a future capability.
- **Notifications** (push, email, SMS) are out of scope. Lifecycle state changes are
  observable via the API; downstream notification adapters are anticipated as future
  extensions.
