# Implementation Plan: Restaurant Ordering Platform — Core Workflows

**Branch**: `001-restaurant-ordering-platform` | **Date**: 2026-05-12 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-restaurant-ordering-platform/spec.md`

## Summary

Deliver the core workflows of the restaurant ordering platform (menu management, order
lifecycle, payments, deliveries, role-based access) as a **modular monolith** in C# / .NET 9
that is shaped from day 1 as five independent **bounded contexts** (Catalog, Ordering,
Payments, Delivery, Identity), each with its own Domain / Application / Infrastructure / Api
projects, behind clean-architecture layering with strict dependency direction. Every
infrastructure concern (persistence, clock, IDs, inter-context messaging, payment
authorization) is hidden behind Application-layer ports with in-memory adapters today; the
host process composes all contexts via a single composition root. CQRS is implemented with
**MediatR**; validation with **FluentValidation** as a MediatR pipeline behavior; tests with
**xUnit**. No database, broker, container, cloud SDK, or external auth provider is used in
this phase, and none MAY leak into Domain or Application code. The structure is what enables
future extraction into real microservices without rewriting the domain.

## Technical Context

**Language/Version**: C# 13 on .NET 9 (latest LTS-compatible runtime targeted by the user)
**Primary Dependencies**: ASP.NET Core 9 (Minimal APIs), MediatR (CQRS dispatch + pipeline
behaviors), FluentValidation (validation + MediatR pipeline behavior integration), xUnit
(unit tests), FluentAssertions (assertion ergonomics in tests), NSubstitute (test doubles
for ports — chosen for terse syntax and SOLID-friendly mocking; can be swapped without
domain impact)
**Storage**: In-memory only for this phase. All persistence behind Application-layer ports
(`IXxxRepository`, `IUnitOfWork`) with thread-safe in-memory implementations that honor
optimistic concurrency. No EF Core, no SQL, no document store in this release.
**Testing**: xUnit per project. Domain and Application layers MUST be unit-testable without
any infrastructure reference. Per-context integration tests use the in-memory infrastructure
adapters of that context. A cross-context integration test project exercises end-to-end flows
through the composed host.
**Target Platform**: Local developer machine (Windows / macOS / Linux). Single `dotnet run`
launches the entire system from one host process; no Docker, no external services.
**Project Type**: Backend web service (ASP.NET Core Web API), modular-monolith deployment
shape, microservice-ready logical structure.
**Performance Goals**: Nominal local-developer load. Targets: order placement end-to-end
under 30s (SC-002); per-request handler latency sub-200ms p95 under in-memory persistence;
no blocking lock held longer than 50ms during state transitions.
**Constraints**: Backend-only (no UI). No external infrastructure of any kind in this phase.
Every external concern must have an in-memory stub behind a port. The implementation MUST
preserve the constitution's principles such that swapping in real adapters later requires
changes only in Infrastructure and the composition root.
**Scale/Scope**: 5 bounded contexts; ~12 aggregate-level entities (per data-model.md);
estimated ~25 REST endpoints across all contexts; ~30 commands/queries; target full test
suite < 30s locally.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Evaluation against [`.specify/memory/constitution.md`](../../.specify/memory/constitution.md) v1.0.0:

| Principle | Status | How the plan honors it |
|---|---|---|
| **I. DDD & Pure Domain Model (NON-NEGOTIABLE)** | ✅ Pass | Each context has a `*.Domain` project that references **only** `BuildingBlocks` (which itself contains zero infrastructure dependencies). No MediatR, EF Core, ASP.NET, FluentValidation, or logging types in Domain. Aggregates expose behavior (methods) and enforce invariants in constructors/factory methods. |
| **II. Clean Architecture & Dependency Rule (NON-NEGOTIABLE)** | ✅ Pass | Four layers per context. Dependency direction enforced by project references (`Domain` ← `Application` ← `Infrastructure`, `Api` ← `Application`, composition only in `Host`). An architecture-test project (xUnit + reflection-based assertions) will fail the build if any inward reference is violated. |
| **III. SOLID Discipline (NON-NEGOTIABLE)** | ✅ Pass | One handler per command/query (SRP). Strategy/decorator patterns for pricing & payment authorization (OCP). All ports are role-focused — `IOrderReader` vs `IOrderWriter`, `IPaymentAuthorizer` per method (ISP). Concretions composed at the host root only (DIP). LSP enforced via per-port contract tests. |
| **IV. CQRS & Single-Responsibility Handlers** | ✅ Pass | MediatR dispatches `IRequest<Result<T>>` for commands and `IRequest<TQuery>` for queries. One handler per request, no exceptions thrown for business outcomes (Result type). Validation, logging, transactions/UoW, and concurrency are MediatR pipeline behaviors — never inlined in handlers. |
| **V. Microservice-Oriented Bounded Contexts** | ✅ Pass | Five independent contexts, each with its own assemblies, application services, in-memory stores, and contracts. No cross-context project references in Domain/Application. Inter-context calls go through `IXxxClient` ports (in-memory adapter today, HTTP/gRPC later) or `IIntegrationEventBus` (in-process today, real broker later). |
| **VI. Infrastructure-Agnostic Persistence & Production-Ready Abstractions** | ✅ Pass | All persistence, clock, ID generation, authorization, and inter-context comms are Application-layer ports. In-memory adapters honor optimistic concurrency (`Version` token), unique constraints, and Unit-of-Work semantics; tests verify these observable behaviors so a future EF Core adapter does not surprise. |
| **VII. Explicit Contracts, No God Classes, Thin Controllers** | ✅ Pass | Minimal APIs translate HTTP → command/query → HTTP. No business logic in `*.Api`. No `Manager`, `Helper`, `Utils`, `Common`, or `Shared` classes. Cross-cutting primitives live in narrowly-named `BuildingBlocks` modules (`BuildingBlocks.Domain`, `BuildingBlocks.Application`). |

**Complexity Tracking**: No violations. Table omitted (see end of file).

**Gate result**: ✅ All gates pass — proceed to Phase 0 research.

**Post-design re-check (after Phase 1)**: ✅ Still passes. The Phase 1 artifacts
(`data-model.md`, `contracts/*.md`) introduce no cross-context Domain coupling, no shared
persistence, no business logic on the API surface, and no god abstractions. Every
cross-context reference is an opaque ID; every state transition lives on its aggregate; every
endpoint is a thin command/query translation. No entries added to Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/001-restaurant-ordering-platform/
├── plan.md                 # This file (/speckit-plan output)
├── spec.md                 # Feature spec
├── research.md             # Phase 0 — technical decisions resolved
├── data-model.md           # Phase 1 — aggregates, entities, invariants, transitions
├── quickstart.md           # Phase 1 — how to run locally and exercise scenarios
├── contracts/              # Phase 1 — REST contracts per bounded context
│   ├── catalog.md
│   ├── ordering.md
│   ├── payments.md
│   ├── delivery.md
│   └── identity.md
├── checklists/
│   └── requirements.md     # spec quality checklist (already passing)
└── tasks.md                # Phase 2 — created by /speckit-tasks (NOT this command)
```

### Source Code (repository root)

```text
src/
├── BuildingBlocks/
│   └── RestaurantesApp.BuildingBlocks/
│       ├── Domain/                  # AggregateRoot, Entity, ValueObject, IDomainEvent base
│       ├── Application/             # Result<T>, IUnitOfWork, IClock, IIdGenerator,
│       │                            #   IIntegrationEventBus, IIntegrationEvent
│       └── Api/                     # ProblemDetails translation helpers
│
├── Catalog/
│   ├── RestaurantesApp.Catalog.Domain/
│   ├── RestaurantesApp.Catalog.Application/
│   ├── RestaurantesApp.Catalog.Infrastructure/
│   └── RestaurantesApp.Catalog.Api/
│
├── Ordering/
│   ├── RestaurantesApp.Ordering.Domain/
│   ├── RestaurantesApp.Ordering.Application/
│   ├── RestaurantesApp.Ordering.Infrastructure/
│   └── RestaurantesApp.Ordering.Api/
│
├── Payments/
│   ├── RestaurantesApp.Payments.Domain/
│   ├── RestaurantesApp.Payments.Application/
│   ├── RestaurantesApp.Payments.Infrastructure/
│   └── RestaurantesApp.Payments.Api/
│
├── Delivery/
│   ├── RestaurantesApp.Delivery.Domain/
│   ├── RestaurantesApp.Delivery.Application/
│   ├── RestaurantesApp.Delivery.Infrastructure/
│   └── RestaurantesApp.Delivery.Api/
│
├── Identity/
│   ├── RestaurantesApp.Identity.Domain/
│   ├── RestaurantesApp.Identity.Application/
│   ├── RestaurantesApp.Identity.Infrastructure/
│   └── RestaurantesApp.Identity.Api/
│
└── Host/
    └── RestaurantesApp.Host/        # The one Web API host: composition root + endpoint mapping

tests/
├── Catalog/
│   ├── RestaurantesApp.Catalog.Domain.Tests/
│   ├── RestaurantesApp.Catalog.Application.Tests/
│   └── RestaurantesApp.Catalog.Infrastructure.Tests/
├── Ordering/         # same triple
├── Payments/         # same triple
├── Delivery/         # same triple
├── Identity/         # same triple
├── Architecture/
│   └── RestaurantesApp.Architecture.Tests/   # layer-dependency assertions (per Principle II)
└── Integration/
    └── RestaurantesApp.Integration.Tests/    # cross-context end-to-end via WebApplicationFactory
```

**Structure Decision**: A single .NET 9 solution containing five bounded contexts, each as a
four-project vertical slice (Domain / Application / Infrastructure / Api), plus a single
`BuildingBlocks` library and a single `Host` Web API that composes all contexts.

This is a modular-monolith **physical** shape over a microservices-ready **logical** shape.
Each context's Api project is an ASP.NET Core class library that exposes an
`IEndpointRouteBuilder` extension; the Host calls every context's `MapXxxEndpoints` and runs
on a single port. Because every context is already separated by assembly, has its own
in-memory store, its own MediatR registration, and its own contracts, extracting any context
into its own deployable service later is a host-level change only — Domain, Application, and
Infrastructure stay unchanged.

Project references (enforced by csproj + an architecture test):

- `*.Domain`            → `BuildingBlocks` only.
- `*.Application`       → `*.Domain`, `BuildingBlocks` (+ MediatR + FluentValidation pkg).
- `*.Infrastructure`    → `*.Application` (and through it `*.Domain`, `BuildingBlocks`).
- `*.Api`               → `*.Application` (+ ASP.NET Core).
- `Host`                → every context's `*.Api` and `*.Infrastructure` (composition root).
- Cross-context: **prohibited** except via integration-event contracts published from
  `BuildingBlocks` or via a context's published client interface (e.g.,
  `RestaurantesApp.Identity.Application.Abstractions.ICurrentUser`). Direct project
  references between two contexts' Domain/Application projects fail the architecture test.

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

No constitutional violations are introduced by this plan. Table intentionally left empty.

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| _(none)_  | _(n/a)_    | _(n/a)_                              |
