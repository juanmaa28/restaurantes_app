# Phase 0 Research: Restaurant Ordering Platform — Core Workflows

**Date**: 2026-05-12
**Plan**: [plan.md](./plan.md)
**Spec**: [spec.md](./spec.md)

The technology stack is fully specified by the user (C# 13, .NET 9, ASP.NET Core, MediatR,
FluentValidation, xUnit). What requires deliberate decision is **how** to apply that stack
under the constitution's principles given the "no external infrastructure" constraint. The
items below resolve every meaningful design choice that would otherwise leak into Phase 1.

---

## R-001 — Bounded contexts and their boundaries

**Decision**: Five contexts: **Catalog**, **Ordering**, **Payments**, **Delivery**,
**Identity**.

- **Catalog** owns Restaurant, Menu, Category, Product, availability.
- **Ordering** owns Order, OrderLine, lifecycle states, cancellation policy, audit history.
- **Payments** owns Payment, payment method strategies, authorization workflow, refunds.
- **Delivery** owns Courier, Delivery, assignment queue, pickup/delivery confirmation.
- **Identity** owns User, Role, Permission, authentication, current-user resolution.

**Rationale**: These match the spec's distinct lifecycles (Constitution Principle V — each
must be independently deployable). They also map cleanly to the four user stories: US1
spans Catalog+Ordering; US2 is Payments; US3 is Delivery; US4 is Identity.

**Alternatives considered**:
- *Combining Catalog and Ordering into one "Restaurant" context*: rejected — they have
  different change cadences (menus mutate constantly, orders are immutable once placed) and
  different lifecycle semantics. Coupling them would force shared persistence later.
- *Combining Payments and Ordering*: rejected — the constitution forbids shared persistence
  and the two have orthogonal failure modes (a payment provider outage must not block the
  order domain).
- *Carving out a separate "Inventory" context*: rejected as out of scope per spec
  Assumptions; future-extensible without disturbing this boundary set.

---

## R-002 — Inter-context communication mechanism

**Decision**: Two abstractions, both defined in `BuildingBlocks.Application` (interfaces) and
implemented in-memory in each context's `Infrastructure`:

1. **Synchronous calls** between contexts go through a per-context **published client**
   interface owned by the *callee* context, e.g.
   `RestaurantesApp.Identity.Application.Abstractions.ICurrentUserService`. The caller
   context references **only the interface contract**, never the callee's Domain.
2. **Asynchronous events** go through `IIntegrationEventBus` with strongly-typed
   `IIntegrationEvent` records, also owned by `BuildingBlocks` (event types live in a per-
   context `*.Application.Contracts.IntegrationEvents` namespace).

In-memory implementations: a thread-safe in-process `IIntegrationEventBus` that dispatches
to registered handlers synchronously after the unit-of-work commits (outbox-shaped behavior
honoring the production replacement).

**Rationale**: This honors Principle V's prohibition on direct cross-context references and
makes the swap to real HTTP/gRPC or a real broker a Composition-Root edit only.

**Alternatives considered**:
- *Direct method calls into another context's services*: rejected — violates Principle V.
- *Reflection-based event dispatch*: rejected — opaque, untestable, hard to evolve.
- *A single shared "Application.Contracts" project across contexts*: rejected — would
  become the de-facto god module that Principle VII forbids. Each context publishes its own
  contracts; consumers reference those contracts only.

**Integration events introduced by this feature**:

| Event | Owner context | Consumed by |
|---|---|---|
| `OrderPlacedIntegrationEvent` | Ordering | Payments (triggers payment record) |
| `OrderConfirmedIntegrationEvent` | Ordering | (none yet — future notifications) |
| `OrderReadyForPickupIntegrationEvent` | Ordering | Delivery (triggers assignment) |
| `OrderCancelledIntegrationEvent` | Ordering | Payments (refund if captured), Delivery |
| `PaymentApprovedIntegrationEvent` | Payments | Ordering (unblocks past-confirmed states) |
| `PaymentDeclinedIntegrationEvent` | Payments | Ordering (surface to customer) |
| `DeliveryPickedUpIntegrationEvent` | Delivery | Ordering (state → out_for_delivery) |
| `DeliveryCompletedIntegrationEvent` | Delivery | Ordering (state → delivered), Payments (COD approval) |

---

## R-003 — In-memory persistence with production-faithful semantics

**Decision**: Per-aggregate-type, thread-safe in-memory stores backed by
`ConcurrentDictionary<TId, TAggregateSnapshot>` where `TAggregateSnapshot` is a small
record `(AggregateRoot Aggregate, long Version)`.

- **Optimistic concurrency**: every aggregate carries a `Version` (long). Repositories
  perform compare-and-swap on save; mismatched version throws `DomainConcurrencyException`,
  surfaced as `409 Conflict` by the API layer.
- **Unit of Work**: `IUnitOfWork.SaveChangesAsync` runs as a single atomic commit per
  request. The in-memory implementation snapshots the change set, validates versions
  against the live store under a per-aggregate lock, then commits or rolls back.
- **Unique constraints**: enforced through a parallel `ConcurrentDictionary<TUniqueKey,
  TId>` index per constraint (e.g., per-restaurant unique product name within a category).
- **Domain events / integration events**: published only after a successful commit, mirroring
  the outbox pattern.

**Rationale**: Constitution Principle VI requires that the in-memory phase honor the
observable behaviors a future production adapter will exhibit. Without concurrency tokens
and atomic UoW today, real-world race bugs go undetected and surface only after the EF Core
migration.

**Alternatives considered**:
- *Plain `Dictionary` + locks*: rejected — easy to drift toward unsafe access; concurrency
  bugs would hide.
- *Snapshot per command*: rejected — does not enforce inter-aggregate UoW semantics.
- *Event sourcing in-memory*: rejected — overkill for this phase; cleanly addable later
  per aggregate if Payments needs it.

---

## R-004 — Order state machine implementation

**Decision**: A pure-Domain state machine on the `Order` aggregate. State transitions are
methods on the aggregate (`Confirm()`, `StartPreparing()`, `MarkReady()`,
`MarkOutForDelivery()`, `MarkDelivered()`, `Cancel(reason, by)`). Each method enforces the
transition table and raises a corresponding `DomainEvent` recorded into the audit history
(an entity owned by the Order aggregate).

Transition matrix:

```
pending     → confirmed   (Confirm)
confirmed   → preparing   (StartPreparing)
preparing   → ready       (MarkReady)
ready       → out_for_delivery (MarkOutForDelivery, only when a delivery is assigned)
out_for_delivery → delivered (MarkDelivered)
pending|confirmed|preparing → cancelled (Cancel)
```

Any other request raises `InvalidOrderStateTransitionException` (Domain), surfaced as a
domain failure `Result` by the Application layer and translated to `409 Conflict` by the API.

**Rationale**: Centralizing the state machine in the aggregate enforces FR-007/FR-011
deterministically and lets unit tests cover every legal and illegal transition without any
infrastructure.

**Alternatives considered**:
- *State machine library (Stateless)*: rejected — adds a dependency for no domain benefit
  and obscures the rules in configuration code rather than in aggregate methods.
- *State stored as an enum mutated externally*: rejected — anemic model, violates DDD.

---

## R-005 — CQRS pipeline with MediatR

**Decision**: MediatR `IRequest<Result<T>>` for commands, `IRequest<TResponse>` for queries.
Cross-cutting concerns are MediatR `IPipelineBehavior<,>` implementations registered in this
order:

1. `LoggingBehavior` — structured logging with request name and correlation ID.
2. `ValidationBehavior` — runs all registered `IValidator<TRequest>` (FluentValidation);
   any validation failure short-circuits with a `Result.Invalid(errors)` (no exceptions
   thrown for expected failures, per Principle IV).
3. `UnitOfWorkBehavior` — wraps command handlers in `IUnitOfWork.SaveChangesAsync`. Skipped
   for queries.
4. `IntegrationEventDispatchBehavior` — drains queued integration events after the UoW
   commit.

**Rationale**: Each behavior is a single class with one responsibility (SRP). Adding a new
cross-cutting concern (e.g., metrics) is a new class — no edits to existing behaviors (OCP).

**Alternatives considered**:
- *Manual command handlers without MediatR*: rejected — user specified MediatR; also
  re-implementing the dispatcher would violate "don't reinvent" common sense.
- *Behaviors inline in handlers*: rejected — violates Principle IV ("never inlined").

---

## R-006 — Authentication and authorization without external providers

**Decision**: A self-contained Identity context that issues opaque bearer tokens (random
`Guid`-derived strings) on `POST /identity/login` and exchanges them via an in-memory
`ITokenStore`. ASP.NET Core authentication uses a custom `AuthenticationHandler` that reads
the token, resolves the user via `ITokenStore`, and populates the `HttpContext.User`
ClaimsPrincipal with role claims.

Authorization is two-layered:

1. **Endpoint-level role policy**: ASP.NET Core authorization policies declared per role
   (e.g., `[Authorize(Policy = "RestaurantManager")]`). Coarse-grained.
2. **Domain-level ownership check**: enforced inside the appropriate aggregate or its
   Application service (e.g., a Restaurant Manager can only act on their own restaurant)
   via `ICurrentUserService` injected into the Application layer.

`ICurrentUserService` lives in `Identity.Application.Abstractions`. Other contexts depend
**only** on this interface — not on Identity's Domain.

**Rationale**: Honors "no external auth provider" while still preserving the structure that
will later swap to OIDC/JWT by replacing the `AuthenticationHandler` and the
`ITokenStore` implementation. Splits coarse role gates from fine ownership gates per
Principle III (Interface Segregation).

**Alternatives considered**:
- *No authentication at all in this phase, just a stub claim header*: rejected — would
  fail to deliver US4 acceptance criteria and would make swapping later harder.
- *JWT signing key in code today*: rejected — overkill for in-memory phase; opaque tokens
  are simpler and equally swappable.

---

## R-007 — Payment authorization strategy

**Decision**: A `IPaymentMethodStrategy` interface with one implementation per supported
method (Card, DigitalWallet, CashOnDelivery). Each strategy declares its authorization
shape:

- `CardPaymentStrategy` / `DigitalWalletPaymentStrategy`: call an injected
  `IExternalPaymentAuthorizer` port (in-memory deterministic stub today). Configurable
  to approve, decline, or fail per test scenario.
- `CashOnDeliveryStrategy`: returns `Pending` immediately and waits for the
  `DeliveryCompletedIntegrationEvent` to approve.

Adding a new payment method is a new strategy class with no edits to existing strategies
(Principle III — OCP).

**Rationale**: Strategy + DI cleanly satisfies the per-method approval workflows in FR-013
and FR-014 and lets the in-memory authorizer drive deterministic test scenarios.

**Alternatives considered**:
- *Switch statement on PaymentMethod enum inside one handler*: rejected — god handler,
  violates SRP and OCP.
- *External provider SDKs*: explicitly forbidden by user constraints; future work.

---

## R-008 — Validation strategy with FluentValidation

**Decision**: One `AbstractValidator<TRequest>` per command/query, registered automatically
in each context's `AddXxxApplication()` DI extension via `AddValidatorsFromAssembly`. The
`ValidationBehavior` runs them as part of the MediatR pipeline (R-005). Domain invariants
remain in the aggregate; FluentValidation handles **input-shape** validation (non-empty,
positive numbers, GUID formats, etc.), never business rules.

**Rationale**: Clear separation per Principle VII (no business logic outside Domain).
FluentValidation in the pipeline avoids littering handlers with `if (input.X == null)`.

**Alternatives considered**:
- *DataAnnotations attributes*: rejected — limited expressiveness, couples request DTOs to
  attribute syntax, harder to compose conditional rules.
- *Custom in-house validator*: rejected — reinvents an excellent existing tool.

---

## R-009 — Inter-context order ↔ payment ↔ delivery coordination

**Decision**: All coordination is via integration events listed in R-002, mediated by the
in-process `IIntegrationEventBus`. Concrete handler placements:

- `Payments` subscribes to `OrderPlacedIntegrationEvent` → creates a `Payment` in `Pending`.
- `Ordering` subscribes to `PaymentApprovedIntegrationEvent` / `PaymentDeclinedIntegrationEvent`
  → enforces the FR-013 gate on advancing past `confirmed`.
- `Delivery` subscribes to `OrderReadyForPickupIntegrationEvent` → triggers assignment.
- `Ordering` subscribes to `DeliveryPickedUpIntegrationEvent` and
  `DeliveryCompletedIntegrationEvent` → moves order state forward.
- `Payments` subscribes to `DeliveryCompletedIntegrationEvent` → for COD orders, approves
  the pending payment.
- `Payments` and `Delivery` subscribe to `OrderCancelledIntegrationEvent` for refund and
  for releasing the assignment, respectively.

**Rationale**: Single-direction event flow keeps each context's Application layer ignorant
of the others' domain models — they consume thin contracts only.

**Alternatives considered**:
- *Ordering orchestrates Payments and Delivery via direct method calls (orchestration
  saga)*: rejected — couples Ordering to internals of other contexts, violates Principle V.
- *External choreography via a broker*: deferred; the in-memory bus is the same shape and
  swaps cleanly when a real broker is added later.

---

## R-010 — Concurrency, time, and identity primitives

**Decision**:

- `IClock` (`UtcNow`) — in-memory adapter returns `DateTimeOffset.UtcNow`; tests use a
  controllable `TestClock`.
- `IIdGenerator` (`NewId()` → `Guid`) — in-memory adapter returns `Guid.NewGuid()`; tests
  use a deterministic sequential generator. No domain code calls `DateTime.UtcNow` or
  `Guid.NewGuid()` directly (Principle VI — even time/IDs are ports).
- Concurrency tokens: `Version` long on every aggregate root, incremented on save by the
  repository.

**Rationale**: These three abstractions make every handler deterministically testable and
hold the line on Principle VI even for primitives developers often hard-wire.

---

## R-011 — Architecture tests as automated enforcement

**Decision**: A dedicated xUnit project `RestaurantesApp.Architecture.Tests` uses simple
reflection over loaded assemblies to assert:

1. `*.Domain` assemblies reference no type from `Microsoft.AspNetCore.*`,
   `MediatR.*`, `FluentValidation.*`, `Microsoft.EntityFrameworkCore.*`, or any
   `*.Infrastructure` / other context's namespace.
2. `*.Application` assemblies reference no type from `Microsoft.AspNetCore.*`,
   `Microsoft.EntityFrameworkCore.*`, or any other context's namespaces.
3. No public class in `*.Application` or `*.Domain` has a name ending in `Manager`,
   `Helper`, `Utils`, `Common`, or `Shared` (Principle VII).
4. Each command/query handler is the sole implementer of its `IRequestHandler<,>` closed
   interface within its context (Principle IV — one handler per request).

A failed assertion fails the build. This is the "automated enforcement" the constitution
asks for before any production adapter ships (Development Workflow & Quality Gates).

**Rationale**: Manual review degrades over time; reflection assertions don't.

**Alternatives considered**:
- *NetArchTest / ArchUnitNET libraries*: viable but introduce a dependency. Initial impl
  uses plain reflection; we can adopt a library later if rules grow.
- *Roslyn analyzers*: heavier setup; can be added incrementally for the same enforcement.

---

## R-012 — Test strategy alignment with the constitution

**Decision**:

- **Domain tests** (`*.Domain.Tests`): pure xUnit, zero DI, zero mocks. Construct aggregates
  and call methods. Cover every state transition, every invariant, every value-object
  validation.
- **Application tests** (`*.Application.Tests`): xUnit + NSubstitute. Each handler is
  exercised against substitute ports (repositories, clock, IDs, integration bus,
  ICurrentUserService). Cover happy paths, validation failures, concurrency failures,
  authorization failures.
- **Infrastructure tests** (`*.Infrastructure.Tests`): exercise the in-memory adapter
  against the Application port contract (a shared "port contract" test fixture). Same
  contract will run against EF Core later — same tests, different adapter, no test code
  changes.
- **Architecture tests** (R-011).
- **Integration tests** (`Integration.Tests`): `WebApplicationFactory`-driven HTTP tests
  exercising acceptance scenarios end-to-end against the composed Host with in-memory
  infrastructure for every context.

**Rationale**: Mirrors the constitution's Development Workflow section. Each test type
proves a different property; together they enforce the principles automatically.

---

## R-013 — Solution layout, package versions, and tooling

**Decision**:

- One `RestaurantesApp.sln` at repo root with all 26 projects (5 contexts × 4 + BuildingBlocks
  + Host + 5×3 unit projects + Architecture + Integration).
- NuGet versions: MediatR 12.x, FluentValidation 11.x and `FluentValidation.DependencyInjectionExtensions`,
  xUnit 2.9.x, FluentAssertions 6.x, NSubstitute 5.x, `Microsoft.AspNetCore.Mvc.Testing` 9.x
  for Integration tests. Pin via `Directory.Packages.props` (Central Package Management).
- C# nullable enabled, implicit usings enabled, `TreatWarningsAsErrors=true`, latest
  language version.

**Rationale**: Central Package Management keeps the 26-project solution coherent. Treating
warnings as errors plus nullable-on enforces baseline quality.

---

## Summary

No `[NEEDS CLARIFICATION]` markers remain. Every Phase 0 decision is grounded in the
constitution and the spec. Phase 1 (data model, contracts, quickstart) can begin.
