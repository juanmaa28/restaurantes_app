<!--
SYNC IMPACT REPORT
==================
Version change: 0.0.0 (uninitialized template) → 1.0.0 (initial ratification)
Bump rationale: MAJOR — first concrete adoption of the constitution. All placeholder
tokens replaced with binding principles and governance rules.

Modified principles (placeholder → final):
- [PRINCIPLE_1_NAME]        → I. Domain-Driven Design & Pure Domain Model (NON-NEGOTIABLE)
- [PRINCIPLE_2_NAME]        → II. Clean Architecture & Dependency Rule (NON-NEGOTIABLE)
- [PRINCIPLE_3_NAME]        → III. SOLID Discipline (NON-NEGOTIABLE)
- [PRINCIPLE_4_NAME]        → IV. CQRS & Single-Responsibility Handlers
- [PRINCIPLE_5_NAME]        → V. Microservice-Oriented Bounded Contexts
- (added) PRINCIPLE_6_NAME  → VI. Infrastructure-Agnostic Persistence & Production-Ready Abstractions
- (added) PRINCIPLE_7_NAME  → VII. Explicit Contracts, No God Classes, Thin Controllers

Added sections:
- Technology & Architectural Constraints (replaces [SECTION_2_NAME])
- Development Workflow & Quality Gates (replaces [SECTION_3_NAME])

Removed sections: none.

Templates requiring updates:
- ✅ .specify/templates/plan-template.md — Constitution Check gate is principle-driven;
     existing "[Gates determined based on constitution file]" placeholder remains valid and
     will resolve against this constitution's gates on next /speckit-plan run. No structural
     edit required.
- ✅ .specify/templates/spec-template.md — No principle-driven mandatory section changes;
     remains compatible (functional requirements and success criteria stay technology-agnostic).
- ✅ .specify/templates/tasks-template.md — Task categorization remains compatible. Setup,
     Foundational, per-User-Story phases, and Polish align with the layering and bounded-context
     principles below. No structural edit required.
- ✅ CLAUDE.md — Existing file delegates context to the active plan; no contradiction with this
     constitution. No edit required.

Follow-up TODOs: none. RATIFICATION_DATE set to today (2026-05-12) since this is the first
ratification of a previously empty template.
-->

# Restaurantes-App Constitution

## Core Principles

### I. Domain-Driven Design & Pure Domain Model (NON-NEGOTIABLE)

The system MUST be modeled around explicit bounded contexts (e.g., Catalog, Ordering,
Delivery, Restaurant, Payments) derived from the ubiquitous language of the food-delivery
domain. Each bounded context MUST own its aggregates, entities, value objects, domain
events, and invariants.

The Domain layer MUST be pure C#: zero references to ASP.NET Core, EF Core, MediatR, HTTP,
serialization libraries, persistence providers, logging frameworks, or any infrastructure
SDK. Domain types MUST express business rules through behavior (methods on aggregates,
value-object validation in constructors), not anemic data bags mutated from outside.

Rationale: a pure domain is the only stable asset across a multi-year platform evolution.
Infrastructure choices (in-memory today, a real database and message bus tomorrow) will
change; the domain must survive those swaps unchanged.

### II. Clean Architecture & Dependency Rule (NON-NEGOTIABLE)

Source code MUST be organized into concentric layers — Domain, Application, Infrastructure,
Presentation (API) — and dependencies MUST point inward only. Concretely:

- Domain depends on nothing outside itself.
- Application depends only on Domain and on its own abstractions (ports/interfaces).
- Infrastructure depends on Application and Domain to implement Application's ports.
- Presentation (ASP.NET Core hosts/controllers/minimal APIs) depends on Application and
  composes Infrastructure via dependency injection at the composition root only.

No inward layer MAY reference an outer one, even transitively. Cross-layer types crossing
boundaries MUST be explicit DTOs or domain types — never EF entities, framework primitives,
or `HttpContext`.

Rationale: the dependency rule is what makes the in-memory phase reversible. Violations
silently chain the domain to today's infrastructure, defeating the entire architecture.

### III. SOLID Discipline (NON-NEGOTIABLE)

All production code MUST adhere to the five SOLID principles:

- **Single Responsibility**: every class, command/query handler, entity, domain service,
  controller action, and module MUST have exactly one reason to change. No "Manager",
  "Helper", or "Service" classes that aggregate unrelated concerns.
- **Open/Closed**: business rules, pricing strategies, delivery workflows, validation
  pipelines, and similar policies MUST be extensible via new types (strategy, decorator,
  pipeline behavior) without editing existing implementations.
- **Liskov Substitution**: every interface implementation MUST be fully interchangeable
  with siblings under the interface's contract — no surprise exceptions, no `NotSupported`
  members, no behavior that diverges from the abstraction's stated semantics.
- **Interface Segregation**: interfaces MUST be small and role-focused. No `IRepository`
  exposing twenty methods that most consumers ignore; split by capability
  (e.g., `IOrderReader`, `IOrderWriter`).
- **Dependency Inversion**: high-level policy (Application, Domain) MUST depend on
  abstractions; concretions live in Infrastructure and are bound at the composition root.

Rationale: SOLID is non-negotiable here because the platform is explicitly designed to
scale from in-memory simulation to distributed services. Each violation becomes geometric
debt at that transition.

### IV. CQRS & Single-Responsibility Handlers

Reads and writes MUST be modeled as separate Commands and Queries. Each command and each
query MUST have exactly one handler, and that handler MUST do one thing: orchestrate the
use case. Cross-cutting concerns (validation, logging, transactions, idempotency) MUST be
implemented as pipeline behaviors or decorators, not inlined inside handlers.

Query models MAY be optimized for read paths (projections, read-side DTOs) and MUST NOT
return domain aggregates directly to the API. Commands MUST return a result type that
encodes success or failure explicitly (Result/Either pattern or equivalent); commands MUST
NOT throw exceptions for expected business outcomes.

Rationale: clean read/write separation is what later allows independent scaling, event
sourcing, or projected read models without touching command logic.

### V. Microservice-Oriented Bounded Contexts

Even while the system runs as a single process, each bounded context MUST be structured as
an independently deployable unit: its own project/assembly, its own application service
layer, its own in-memory persistence implementation, and its own contracts.

The following are prohibited:

- Sharing the same in-memory store, repository instance, or persistence model across
  bounded contexts.
- Direct references from one context's Domain or Application layer to another's internals.
- Synchronous in-process method calls between contexts that bypass an explicit contract
  (HTTP client interface, integration-event handler, or messaging abstraction).

Inter-context communication MUST go through one of: (a) a versioned synchronous contract
(`IXxxClient` abstraction with an in-memory adapter today, an HTTP/gRPC adapter later), or
(b) integration events published through an in-process event bus abstraction whose
production counterpart will be a real broker.

Rationale: this is the only way the "local in-memory" phase can graduate to real
microservices without a rewrite.

### VI. Infrastructure-Agnostic Persistence & Production-Ready Abstractions

All persistence, messaging, time, identity generation, and external integrations MUST be
expressed in the Application layer as interfaces (ports). Infrastructure MUST provide
in-memory adapters today and MUST be replaceable by production adapters
(EF Core, PostgreSQL, RabbitMQ, Redis, etc.) without changing the Application or Domain
layers.

In-memory implementations MUST behave like their production counterparts in observable
ways: enforce concurrency semantics where relevant (optimistic concurrency tokens, unique
constraints), respect transactional boundaries (Unit of Work), and surface the same
failure modes (not-found, conflict, duplicate). Tests MUST be able to swap adapters
without modification.

Rationale: in-memory ≠ throw-away. If the in-memory phase silently ignores concurrency or
constraints, the architecture lies and the production migration will surface bugs that
were always present but invisible.

### VII. Explicit Contracts, No God Classes, Thin Controllers

The following anti-patterns are prohibited in all layers:

- "God" classes, services, or managers that span multiple use cases or aggregates.
- Generic catch-all utility classes (`Utils`, `Helpers`, `Common`, `Shared`) whose only
  unifying theme is "static methods we couldn't place". Cross-cutting helpers MUST live in
  cohesive, narrowly-named modules.
- Business logic in controllers / minimal API endpoints. Endpoints MUST translate HTTP to
  a command/query, dispatch it, and translate the result back to HTTP. No branching on
  domain state, no validation beyond input shape, no repository access.
- Business logic inside infrastructure adapters (repositories, message handlers, HTTP
  clients). Infrastructure adapts; it does not decide.
- Direct construction of dependencies (`new SomeRepository()`) inside Domain or
  Application code. Composition belongs at the composition root.

Every public type at a layer boundary MUST have an explicit contract (interface, request,
or response DTO). Implicit coupling via shared mutable state, statics, or service
locators is forbidden.

Rationale: these rules are the practical defenses that make principles I–VI survive
contact with day-to-day development pressure.

## Technology & Architectural Constraints

- **Language & Framework**: C# (latest LTS) on ASP.NET Core. The system is backend-only;
  no UI projects are part of this constitution's scope.
- **Local-First Runtime**: The system MUST run end-to-end on a developer machine with no
  external infrastructure — no Docker, no database server, no broker, no cloud SDKs — by
  composing in-memory adapters at the composition root. A single `dotnet run` (or the
  solution's equivalent) MUST be sufficient to start every service.
- **Production-Ready Abstractions**: Every infrastructure concern (persistence, messaging,
  clock, identifiers, external HTTP) MUST be behind an Application-layer port with at
  least one in-memory implementation. Adding a real implementation later MUST require
  changes only in Infrastructure and the composition root.
- **Project Layout**: Each bounded context MUST be physically separated into projects:
  `Context.Domain`, `Context.Application`, `Context.Infrastructure`, `Context.Api`
  (or equivalent host). A shared `BuildingBlocks` project MAY exist for framework-level
  primitives (Result types, base aggregate, domain event abstractions) but MUST NOT
  contain business logic or context-specific code.
- **Forbidden Couplings**: shared persistence stores across contexts; direct project
  references from one context's Domain/Application to another's; framework types
  (`HttpContext`, EF `DbContext`, ASP.NET attributes) appearing in Domain or Application.
- **Configuration**: All adapter selection MUST be configurable. The in-memory profile is
  the default; switching profiles MUST NOT require code changes outside the composition
  root.

## Development Workflow & Quality Gates

- **Plan Constitution Check**: Every `/speckit-plan` run MUST evaluate the proposed
  design against Principles I–VII before Phase 0 research and again after Phase 1 design.
  Any violation MUST be recorded in the plan's Complexity Tracking table with an explicit
  justification or the design MUST be revised.
- **Code Review Gates**: Pull requests MUST be rejected if they introduce any of:
  business logic in controllers or infrastructure; framework references in Domain;
  shared persistence across contexts; god/utility classes; multi-responsibility handlers;
  cross-context internal references; or new infrastructure code without a corresponding
  Application-layer port.
- **Tests**: Domain and Application code MUST be unit-testable without any infrastructure.
  Integration tests for a bounded context MUST run entirely against in-memory adapters and
  MUST be deterministic and free of cross-context dependencies.
- **Definition of Done**: A feature is complete only when (a) the relevant bounded
  context's principles are not violated, (b) commands/queries follow CQRS as specified,
  (c) in-memory adapters honor the same observable semantics expected of a future
  production adapter, and (d) no new generic utility class was introduced.
- **Architectural Drift Detection**: Layer boundaries SHOULD be enforced mechanically
  (project references, analyzer rules, or architecture tests) wherever feasible.
  Manually-policed boundaries are acceptable in the in-memory phase but MUST be replaced
  by automated enforcement before any non-in-memory adapter ships.

## Governance

This constitution supersedes all other development practices, style guides, and ad-hoc
conventions within this repository. In any conflict, the constitution wins; conflicting
documents MUST be updated.

- **Amendment Procedure**: Amendments MUST be proposed by editing this file via a pull
  request that includes (a) the updated principle or section, (b) a Sync Impact Report at
  the top of the file describing version, modified/added/removed items, and downstream
  template impact, and (c) a brief migration note when existing code would violate the
  amendment.
- **Versioning Policy** (semantic):
  - **MAJOR**: removing or fundamentally redefining a principle, or any backward-
    incompatible governance change.
  - **MINOR**: adding a new principle or section, or materially expanding existing
    guidance.
  - **PATCH**: wording clarifications, typo fixes, non-semantic refinements.
- **Compliance Review**: Every `/speckit-plan`, `/speckit-tasks`, and code review MUST
  verify compliance with the principles above. Violations MUST be either fixed before
  merge or recorded with explicit justification in the plan's Complexity Tracking
  section; unjustified violations block merge.
- **Runtime Guidance**: `CLAUDE.md` and the active feature plan are the runtime guidance
  documents for AI-assisted development; both MUST defer to this constitution on
  architectural questions.

**Version**: 1.0.0 | **Ratified**: 2026-05-12 | **Last Amended**: 2026-05-12
