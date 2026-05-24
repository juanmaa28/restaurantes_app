---
description: "Task list for Restaurant Ordering Platform — Core Workflows"
---

# Tasks: Restaurant Ordering Platform — Core Workflows

**Input**: Design documents from `specs/001-restaurant-ordering-platform/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: INCLUDED — explicitly requested in the plan input ("Unit tests for core business
logic / Test domain logic independently from infrastructure / Test command/query handlers
independently / The architecture must support future integration testing"). The architecture-
test project from research R-011 is treated as foundational, not optional.

**Organization**: Tasks are grouped by user story so each story can be implemented, tested,
and demonstrated independently. Within a story, work proceeds in this order: domain tests
→ domain → application tests → application → infrastructure tests → infrastructure → API
→ host wiring → integration test for the story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: Which user story this task belongs to (US1, US2, US3, US4). No story label
  for Setup, Foundational, or Polish phases.
- All file paths are repository-relative.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Solution scaffolding, dependency management, project structure.

- [X] T001 Create the .NET 9 solution file `RestaurantesApp.sln` at the repository root (empty solution; projects added by later tasks).
- [X] T002 [P] Create `Directory.Packages.props` at the repository root enabling Central Package Management with pinned versions: MediatR 12.x, FluentValidation 11.x + FluentValidation.DependencyInjectionExtensions, xUnit 2.9.x, FluentAssertions 6.x, NSubstitute 5.x, Microsoft.AspNetCore.Mvc.Testing 9.x, Microsoft.NET.Test.Sdk latest.
- [X] T003 [P] Create `Directory.Build.props` at the repository root setting `<TargetFramework>net9.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, `<LangVersion>latest</LangVersion>`.
- [X] T004 [P] Create/update `.gitignore` at the repository root with the standard .NET ignore set (bin/, obj/, .vs/, *.user, TestResults/, .idea/, etc.).
- [X] T005 Create the BuildingBlocks class library project at `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/RestaurantesApp.BuildingBlocks.csproj` and add it to the solution.
- [X] T006 [P] Create the Catalog four-project structure: `src/Catalog/RestaurantesApp.Catalog.Domain/`, `.../RestaurantesApp.Catalog.Application/`, `.../RestaurantesApp.Catalog.Infrastructure/`, `.../RestaurantesApp.Catalog.Api/` — each as a class library csproj. Add all four to the solution.
- [X] T007 [P] Create the Ordering four-project structure at `src/Ordering/RestaurantesApp.Ordering.{Domain,Application,Infrastructure,Api}/`. Add all four to the solution.
- [X] T008 [P] Create the Payments four-project structure at `src/Payments/RestaurantesApp.Payments.{Domain,Application,Infrastructure,Api}/`. Add all four to the solution.
- [X] T009 [P] Create the Delivery four-project structure at `src/Delivery/RestaurantesApp.Delivery.{Domain,Application,Infrastructure,Api}/`. Add all four to the solution.
- [X] T010 [P] Create the Identity four-project structure at `src/Identity/RestaurantesApp.Identity.{Domain,Application,Infrastructure,Api}/`. Add all four to the solution.
- [X] T011 Create the Host Web API project at `src/Host/RestaurantesApp.Host/RestaurantesApp.Host.csproj` (Sdk `Microsoft.NET.Sdk.Web`). Add to the solution. This is the single ASP.NET Core entry point.
- [X] T012 [P] Create the per-context unit-test project structure: for each of `Catalog`, `Ordering`, `Payments`, `Delivery`, `Identity`, create `tests/<Context>/RestaurantesApp.<Context>.{Domain,Application,Infrastructure}.Tests/` xUnit projects (15 projects total). Add all to the solution.
- [X] T013 [P] Create the Architecture tests project at `tests/Architecture/RestaurantesApp.Architecture.Tests/` (xUnit). Add to the solution.
- [X] T014 [P] Create the Integration tests project at `tests/Integration/RestaurantesApp.Integration.Tests/` (xUnit + Microsoft.AspNetCore.Mvc.Testing). Add to the solution.
- [X] T015 Wire all project references in csproj files to honor the dependency rule from plan.md: `*.Domain` references only `RestaurantesApp.BuildingBlocks`; `*.Application` references `*.Domain` + `BuildingBlocks`; `*.Infrastructure` references `*.Application`; `*.Api` references `*.Application`; `Host` references every `*.Api` and every `*.Infrastructure`. No cross-context references at Domain/Application level. Each `*.Tests` project references the corresponding production project under test.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Cross-cutting primitives every context depends on. Must complete before ANY
user story begins.

**⚠️ CRITICAL**: No user-story work may begin until this phase is complete.

- [X] T016 [P] Implement Domain primitives in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Domain/`: `AggregateRoot<TId>` (carries `Version` long for optimistic concurrency + a domain-event collection), `Entity<TId>`, `ValueObject` (abstract base with structural equality), `IDomainEvent` marker, `StronglyTypedId<TUnderlying>` helper for ID VOs.
- [X] T017 [P] Implement `Result<T>` / `Result` and `Error` record types in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Application/Results/`. Result must support `Success`, `Invalid(IReadOnlyList<Error>)`, `NotFound`, `Forbidden`, `Conflict` factory methods. No exceptions for expected business outcomes.
- [X] T018 [P] Define Application-layer abstractions in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Application/Abstractions/`: `IUnitOfWork`, `IClock`, `IIdGenerator`, `IIntegrationEvent`, `IIntegrationEventBus`, `IIntegrationEventHandler<TEvent>`, `ICurrentUserService` (interface only; default stub implementation in T025).
- [X] T019 [P] Implement MediatR pipeline behaviors in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Application/Behaviors/`: `LoggingBehavior<,>`, `ValidationBehavior<,>` (runs all registered `IValidator<TRequest>`, returns `Result.Invalid` on failure), `UnitOfWorkBehavior<,>` (wraps commands only, skips queries via marker `ICommand`), `IntegrationEventDispatchBehavior<,>` (drains queued events after UoW commit).
- [X] T020 [P] Implement exception primitives in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Domain/Exceptions/`: `DomainConcurrencyException`, `DomainRuleViolationException`. Domain code throws these only for truly exceptional / unexpected violations; expected business outcomes use `Result`.
- [X] T021 [P] Implement ProblemDetails translation helpers in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Api/Results/ResultExtensions.cs`: maps `Result` → `IResult` (`200/201/204/400/403/404/409`) with stable `type` URIs (`/errors/validation`, `/errors/concurrency-conflict`, etc.).
- [X] T022 [P] Implement in-memory infrastructure primitives in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Infrastructure/`: `SystemClock : IClock`, `GuidIdGenerator : IIdGenerator`, `InProcessIntegrationEventBus : IIntegrationEventBus` (queues events on UoW, dispatches synchronously to registered handlers after commit).
- [X] T023 [P] Implement generic `InMemoryRepository<TAggregate, TId>` base type in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Infrastructure/Persistence/` backed by `ConcurrentDictionary<TId, (TAggregate Aggregate, long Version)>`, with optimistic-concurrency save (CAS on version), unique-key index support (`AddUniqueIndex`), UoW integration (`IUnitOfWork` participation), and helpers to publish queued domain events as integration events.
- [X] T024 [P] Implement `BuildingBlocksDependencyInjection.AddBuildingBlocks(this IServiceCollection)` extension in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/DependencyInjection/` that registers SystemClock, GuidIdGenerator, the in-process event bus, the pipeline behaviors, and a default `IUnitOfWork`.
- [X] T025 [P] Implement a stub `TestActorCurrentUserService : ICurrentUserService` in `src/BuildingBlocks/RestaurantesApp.BuildingBlocks/Infrastructure/Auth/` that reads a current actor from an injected `ITestActorProvider` (configurable via the dev host); this stub will be replaced by the real Identity-backed implementation in US4.
- [X] T026 [P] Implement architecture tests in `tests/Architecture/RestaurantesApp.Architecture.Tests/LayerDependencyTests.cs` that, via reflection over loaded assemblies, assert: (a) no `*.Domain` references `Microsoft.AspNetCore.*`, `MediatR.*`, `FluentValidation.*`, `Microsoft.EntityFrameworkCore.*`, or any `*.Infrastructure`/other-context namespace; (b) no `*.Application` references `Microsoft.AspNetCore.*` or `Microsoft.EntityFrameworkCore.*` or other-context namespaces; (c) no public class in `*.Domain`/`*.Application` is named `*Manager`, `*Helper`, `*Utils`, `*Common`, `*Shared`; (d) each `IRequestHandler<,>` closed interface has exactly one implementation within its context. Failing assertion fails the build.
- [X] T027 Wire `Program.cs` in `src/Host/RestaurantesApp.Host/Program.cs`: create WebApplicationBuilder, call `services.AddBuildingBlocks()`, register ProblemDetails middleware, add MediatR with assembly scanning per registered context (initially empty; later tasks plug each context in), map `/health` endpoint, run. Host listens on `http://localhost:5180` by default.

**Checkpoint**: Foundation is ready. Architecture tests pass on an empty solution. User-story
work may now begin in parallel.

---

## Phase 3: User Story 1 — Menu Management & End-to-End Order Lifecycle (P1) 🎯 MVP

**Goal**: A restaurant can publish a menu; a customer can browse it and place an order; the
order moves through every lifecycle state to a terminal state. No real payment or delivery
required — the restaurant manager / Platform Administrator drives every state manually.

**Independent Test**: Run the integration test
`tests/Integration/RestaurantesApp.Integration.Tests/UserStory1_MenuAndLifecycleTests.cs` —
it must walk menu creation → order placement → every state transition to `delivered` (and a
parallel scenario to `cancelled`), with payment/delivery stubbed via admin override
endpoints. Spec acceptance scenarios 1–6 of US1 are covered.

### Tests for User Story 1 (write first, must FAIL before T037+) ⚠️

- [X] T028 [P] [US1] Catalog domain tests in `tests/Catalog/RestaurantesApp.Catalog.Domain.Tests/`: `MoneyTests` (positive amount only, currency arithmetic, mismatched-currency throws), `ProductTests` (price > 0, name required), `CategoryTests` (unique product names), `RestaurantTests` (unique category names within menu, deactivated restaurant rejects menu mutations).
- [X] T029 [P] [US1] Ordering domain tests in `tests/Ordering/RestaurantesApp.Ordering.Domain.Tests/OrderStateMachineTests.cs`: every legal transition succeeds and raises the right domain event; every illegal transition returns a domain failure; cancellation prohibited from `out_for_delivery` and `delivered`; `MarkOutForDelivery` only valid when a delivery is assigned; concurrent advance from same state via two version branches detected by `Version` mismatch.
- [X] T030 [P] [US1] Catalog Application handler tests in `tests/Catalog/RestaurantesApp.Catalog.Application.Tests/` using xUnit + NSubstitute: one test class per command/query, covering happy path, validation failure, not-found, conflict (duplicate name), ownership rejection.
- [X] T031 [P] [US1] Ordering Application handler tests in `tests/Ordering/RestaurantesApp.Ordering.Application.Tests/` using xUnit + NSubstitute: `PlaceOrderHandlerTests` (rejects unavailable product, snapshots price + name, computes line and grand totals, publishes `OrderPlacedIntegrationEvent`), one tests class per transition command, `CancelOrderHandlerTests` (customer pending vs restaurant pending|confirmed|preparing vs forbidden after that).
- [X] T032 [P] [US1] Catalog Infrastructure tests in `tests/Catalog/RestaurantesApp.Catalog.Infrastructure.Tests/InMemoryRestaurantRepositoryTests.cs` — port-contract style: save + retrieve roundtrip, optimistic concurrency conflict, unique-category-name index, unique-product-name-within-category index.
- [X] T033 [P] [US1] Ordering Infrastructure tests in `tests/Ordering/RestaurantesApp.Ordering.Infrastructure.Tests/InMemoryOrderRepositoryTests.cs`: save + retrieve, optimistic concurrency conflict raises `DomainConcurrencyException`, audit-history persisted with the aggregate.
- [X] T034 [US1] Integration test scaffold `tests/Integration/RestaurantesApp.Integration.Tests/UserStory1_MenuAndLifecycleTests.cs` using `WebApplicationFactory<Program>` against the composed Host; this file is created as a failing test initially and progressively unblocked as later US1 tasks land.

### Catalog Domain (US1)

- [X] T035 [P] [US1] Implement value objects in `src/Catalog/RestaurantesApp.Catalog.Domain/ValueObjects/`: `Money` (amount > 0, ISO-4217 currency, equality, operators with same-currency guard), `RestaurantId`, `CategoryId`, `ProductId` as strongly-typed `Guid` wrappers, `Availability` enum (`Available`, `Unavailable`).
- [X] T036 [US1] Implement `Product` entity in `src/Catalog/RestaurantesApp.Catalog.Domain/Entities/Product.cs` with private setters, factory `Create(name, description?, price)` enforcing `price > 0` and trimmed name, and `ChangeAvailability` / `Rename` / `Reprice` methods.
- [X] T037 [US1] Implement `Category` entity in `src/Catalog/RestaurantesApp.Catalog.Domain/Entities/Category.cs` with `AddProduct`, `RemoveProduct`, `Rename`, `Reorder`, enforcing unique product names within the category.
- [X] T038 [US1] Implement `Menu` entity in `src/Catalog/RestaurantesApp.Catalog.Domain/Entities/Menu.cs` with `AddCategory`, `RemoveCategory`, `RenameCategory`, enforcing unique category names within the menu.
- [X] T039 [US1] Implement `Restaurant` aggregate root in `src/Catalog/RestaurantesApp.Catalog.Domain/Aggregates/Restaurant.cs` extending `AggregateRoot<RestaurantId>`, owning a `Menu`, with `Deactivate`, mutation methods that route through the menu while preventing mutations when deactivated. Raises `ProductAvailabilityChangedDomainEvent` when applicable.
- [X] T040 [P] [US1] Implement domain events in `src/Catalog/RestaurantesApp.Catalog.Domain/Events/`: `ProductAvailabilityChangedDomainEvent`, `RestaurantCreatedDomainEvent`, `ProductCreatedDomainEvent`.

### Catalog Application (US1)

- [X] T041 [P] [US1] Define ports in `src/Catalog/RestaurantesApp.Catalog.Application/Abstractions/`: `IRestaurantRepository` (Add / Get / SaveChanges through UoW), `ICatalogReadService` (published port consumed by Ordering — returns `ProductSnapshot { ProductId, Name, UnitPrice, Availability, RestaurantId }`).
- [X] T042 [P] [US1] Implement Restaurant commands in `src/Catalog/RestaurantesApp.Catalog.Application/Restaurants/Commands/`: `CreateRestaurantCommand` + handler + `CreateRestaurantValidator` (admin-only — ownership gating delegated to API policy).
- [X] T043 [P] [US1] Implement Category commands in `src/Catalog/RestaurantesApp.Catalog.Application/Categories/Commands/`: `CreateCategoryCommand`, `UpdateCategoryCommand`, `DeleteCategoryCommand` + handlers + validators. Each handler reads the Restaurant aggregate, mutates via the menu, and saves through UoW. Ownership check via `ICurrentUserService` (stubbed today).
- [X] T044 [P] [US1] Implement Product commands in `src/Catalog/RestaurantesApp.Catalog.Application/Products/Commands/`: `CreateProductCommand`, `UpdateProductCommand`, `ToggleProductAvailabilityCommand`, `DeleteProductCommand` + handlers + validators.
- [X] T045 [P] [US1] Implement Catalog queries in `src/Catalog/RestaurantesApp.Catalog.Application/Restaurants/Queries/` and `.../Menus/Queries/`: `GetRestaurantQuery`, `GetMenuQuery` (returns only `Available` products to non-owners). Query handlers do not pass aggregates back — they project to read-side DTOs in `.../ReadModels/`.
- [X] T046 [P] [US1] Implement `CatalogReadService : ICatalogReadService` in `src/Catalog/RestaurantesApp.Catalog.Application/Services/CatalogReadService.cs` — used by Ordering to snapshot products at order-creation time. Reads from `IRestaurantRepository`, returns `ProductSnapshot`.
- [X] T047 [P] [US1] Implement `CatalogApplicationDependencyInjection.AddCatalogApplication(this IServiceCollection)` in `src/Catalog/RestaurantesApp.Catalog.Application/DependencyInjection/`: registers MediatR for this assembly, registers all FluentValidation validators, registers `CatalogReadService`.

### Catalog Infrastructure (US1)

- [X] T048 [P] [US1] Implement `InMemoryRestaurantRepository : IRestaurantRepository` in `src/Catalog/RestaurantesApp.Catalog.Infrastructure/Persistence/InMemoryRestaurantRepository.cs` extending the generic in-memory base + adding unique indexes for `(RestaurantId, CategoryName)` and `(CategoryId, ProductName)`.
- [X] T049 [US1] Implement `CatalogInfrastructureDependencyInjection.AddCatalogInfrastructure(this IServiceCollection)` in `src/Catalog/RestaurantesApp.Catalog.Infrastructure/DependencyInjection/` registering the repository as singleton.

### Catalog API (US1)

- [X] T050 [US1] Implement `MapCatalogEndpoints(this IEndpointRouteBuilder)` in `src/Catalog/RestaurantesApp.Catalog.Api/CatalogEndpoints.cs` mapping every route in `contracts/catalog.md`: POST restaurants, GET restaurant, GET menu, POST/PUT/DELETE categories, POST/PUT/PATCH/DELETE products. Each endpoint is one-liner that calls `mediator.Send(...)` and returns via `ResultExtensions.ToHttp()`.
- [X] T051 [US1] Implement API DTOs in `src/Catalog/RestaurantesApp.Catalog.Api/Contracts/` matching the request/response shapes in `contracts/catalog.md` (no domain types leaking through the API surface).

### Ordering Domain (US1)

- [X] T052 [P] [US1] Implement Ordering value objects in `src/Ordering/RestaurantesApp.Ordering.Domain/ValueObjects/`: `OrderId`, `Money` (reuse from BuildingBlocks if extracted; otherwise context-local copy — choose the BuildingBlocks path for DRY), `OrderState` enum (the 7 states), `RequestedPaymentMethod` enum.
- [X] T053 [US1] Implement `OrderLine` entity in `src/Ordering/RestaurantesApp.Ordering.Domain/Entities/OrderLine.cs` with immutable price/name snapshots, `Quantity > 0` invariant, computed `LineTotal`.
- [X] T054 [US1] Implement `OrderStateTransition` entity in `src/Ordering/RestaurantesApp.Ordering.Domain/Entities/OrderStateTransition.cs` capturing From / To / TriggeredBy / At / Reason.
- [X] T055 [US1] Implement `Order` aggregate root in `src/Ordering/RestaurantesApp.Ordering.Domain/Aggregates/Order.cs` extending `AggregateRoot<OrderId>`. Factory `Place(customerUserId, restaurantId, productSnapshots, requestedMethod, clock)` enforces ≥1 line, snapshots prices, computes grand total, raises `OrderPlacedDomainEvent`. State-transition methods `Confirm`, `StartPreparing`, `MarkReady`, `MarkOutForDelivery`, `MarkDelivered`, `Cancel(reason?, by)` — each enforces the state-machine table, appends an `OrderStateTransition` to the audit history, and raises the matching domain event. Returns `Result` on expected business failures.
- [X] T056 [P] [US1] Implement domain events in `src/Ordering/RestaurantesApp.Ordering.Domain/Events/`: `OrderPlacedDomainEvent`, `OrderConfirmedDomainEvent`, `OrderStartedPreparingDomainEvent`, `OrderMarkedReadyDomainEvent`, `OrderOutForDeliveryDomainEvent`, `OrderDeliveredDomainEvent`, `OrderCancelledDomainEvent`.

### Ordering Application (US1)

- [X] T057 [P] [US1] Define ports in `src/Ordering/RestaurantesApp.Ordering.Application/Abstractions/`: `IOrderRepository` (Add / Get / SaveChanges); reuse `ICatalogReadService` interface as a *referenced contract* (referenced via the published port — implementations are wired at Host).
- [X] T058 [P] [US1] Define published integration-event contracts in `src/Ordering/RestaurantesApp.Ordering.Application/Contracts/IntegrationEvents/`: `OrderPlacedIntegrationEvent`, `OrderConfirmedIntegrationEvent`, `OrderReadyForPickupIntegrationEvent`, `OrderCancelledIntegrationEvent`.
- [X] T059 [US1] Implement `PlaceOrderCommand` + handler + `PlaceOrderValidator` in `src/Ordering/RestaurantesApp.Ordering.Application/Orders/Commands/PlaceOrder/`. Handler: resolves product snapshots via `ICatalogReadService`, rejects if any product is `Unavailable`, calls `Order.Place(...)`, saves, queues `OrderPlacedIntegrationEvent`.
- [X] T060 [P] [US1] Implement transition commands in `src/Ordering/RestaurantesApp.Ordering.Application/Orders/Commands/`: `ConfirmOrderCommand`, `StartPreparingOrderCommand`, `MarkOrderReadyCommand`, `MarkOrderOutForDeliveryCommand` (admin override only in US1; later driven by delivery integration event), `MarkOrderDeliveredCommand` (admin override only in US1), `CancelOrderCommand` + handlers + validators. Each accepts an `If-Match` version, calls the aggregate method, saves through UoW, queues the matching integration event where applicable.
- [X] T061 [P] [US1] Implement queries in `src/Ordering/RestaurantesApp.Ordering.Application/Orders/Queries/`: `GetOrderQuery`, `ListOrdersQuery` (applies caller-scoped filters via `ICurrentUserService`), `GetOrderHistoryQuery`. Each returns read-side DTOs from `.../ReadModels/`.
- [X] T062 [P] [US1] Implement `OrderingApplicationDependencyInjection.AddOrderingApplication(this IServiceCollection)`.

### Ordering Infrastructure (US1)

- [X] T063 [P] [US1] Implement `InMemoryOrderRepository : IOrderRepository` in `src/Ordering/RestaurantesApp.Ordering.Infrastructure/Persistence/InMemoryOrderRepository.cs` on the generic in-memory base.
- [X] T064 [US1] Implement `OrderingInfrastructureDependencyInjection.AddOrderingInfrastructure(this IServiceCollection)`.

### Ordering API (US1)

- [X] T065 [US1] Implement `MapOrderingEndpoints(this IEndpointRouteBuilder)` in `src/Ordering/RestaurantesApp.Ordering.Api/OrderingEndpoints.cs` mapping every route in `contracts/ordering.md`. Each transition endpoint reads `If-Match` header, parses to `long Version`, forwards to the matching command. Concurrency conflict → `409` with stable `type` URI. The body of every endpoint is a one-liner that calls `mediator.Send(...)` and returns via `ResultExtensions.ToHttp()`.
- [X] T066 [US1] Implement Ordering API contract DTOs in `src/Ordering/RestaurantesApp.Ordering.Api/Contracts/` matching `contracts/ordering.md`.

### Host wiring (US1)

- [X] T067 [US1] In `src/Host/RestaurantesApp.Host/Program.cs`, call `services.AddCatalogApplication()`, `services.AddCatalogInfrastructure()`, `services.AddOrderingApplication()`, `services.AddOrderingInfrastructure()`. Bind `ICatalogReadService` to the Catalog implementation across context boundaries via DI (only contract crossed). Map endpoints with `app.MapCatalogEndpoints()` and `app.MapOrderingEndpoints()`.
- [X] T068 [US1] Seed in `src/Host/RestaurantesApp.Host/Seed/DevelopmentSeed.cs` (Development-environment only) one restaurant with a manager (configured through the stubbed `ITestActorProvider`), one menu, one "Pizzas" category with a "Margherita" @ $12 and a "Coke" @ $3.50 — matches the quickstart guide. Run on startup behind `if (env.IsDevelopment())`.
- [X] T069 [US1] Complete the US1 integration test in `tests/Integration/RestaurantesApp.Integration.Tests/UserStory1_MenuAndLifecycleTests.cs`: scenario A — admin creates a restaurant, manager creates a category and two available products, customer places an order with 2 lines, manager drives the order through every state to `delivered` via admin override; scenario B — customer cancels at `pending`; scenario C — restaurant cancels at `preparing` with reason; scenario D — illegal transitions (e.g., `pending → preparing`, cancel from `out_for_delivery`) all return 409 with the right `type` URI; scenario E — unavailable product rejects order with 409.

**Checkpoint**: US1 is fully functional. The MVP loop — publish menu, place order, advance
through lifecycle, cancel under the allowed rules — runs end-to-end via HTTP with no
payment or delivery context loaded. Stop here for the MVP demo.

---

## Phase 4: User Story 2 — Payment Processing with Multiple Methods & Approval (P2)

**Goal**: Orders are paid through one of three methods (Card, Digital Wallet,
Cash-on-Delivery), each with the right approval workflow. Card/Wallet block order
progression past `confirmed` until approved; COD is approved on delivery; cancelled paid
orders are refunded.

**Independent Test**: Run
`tests/Integration/RestaurantesApp.Integration.Tests/UserStory2_PaymentsTests.cs` —
covers spec US2 acceptance scenarios 1–5, including the deterministic stub for external
authorization.

### Tests for US2 (write first) ⚠️

- [X] T070 [P] [US2] Payments domain tests in `tests/Payments/RestaurantesApp.Payments.Domain.Tests/PaymentTests.cs`: payment status transition table — legal vs illegal (`Declined → Approved` rejected, `Pending → Refunded` rejected, `Approved → Refunded` allowed only after order-cancelled signal); `Amount > 0` invariant.
- [X] T071 [P] [US2] Payments Application handler tests in `tests/Payments/RestaurantesApp.Payments.Application.Tests/` for: `OrderPlacedIntegrationEventHandler` (creates Pending Payment, runs strategy), `RetryPaymentWithCommandHandler`, `RefundPaymentCommandHandler`, `OrderCancelledIntegrationEventHandler` (refunds if approved), `DeliveryCompletedIntegrationEventHandler` (approves COD).
- [X] T072 [P] [US2] Payments Infrastructure tests in `tests/Payments/RestaurantesApp.Payments.Infrastructure.Tests/`: `InMemoryPaymentRepositoryTests`, `DeterministicExternalAuthorizerTests`.

### Payments Domain (US2)

- [X] T073 [P] [US2] Implement Payments value objects in `src/Payments/RestaurantesApp.Payments.Domain/ValueObjects/`: `PaymentId`, `PaymentMethod` enum (`Card`, `DigitalWallet`, `CashOnDelivery`), `PaymentStatus` enum (`Pending`, `Approved`, `Declined`, `Failed`, `Refunded`).
- [X] T074 [US2] Implement `PaymentStatusTransition` entity and `Payment` aggregate in `src/Payments/RestaurantesApp.Payments.Domain/Aggregates/Payment.cs`. Factory `Create(orderId, method, amount)` produces a `Pending` payment. Methods `Approve(note?)`, `Decline(note?)`, `Fail(note?)`, `Refund(note)` — each enforces the legal-transitions table and appends to the audit history.
- [X] T075 [P] [US2] Implement domain events in `src/Payments/RestaurantesApp.Payments.Domain/Events/`: `PaymentApprovedDomainEvent`, `PaymentDeclinedDomainEvent`, `PaymentFailedDomainEvent`, `PaymentRefundedDomainEvent`.

### Payments Application (US2)

- [X] T076 [P] [US2] Define ports in `src/Payments/RestaurantesApp.Payments.Application/Abstractions/`: `IPaymentRepository`, `IExternalPaymentAuthorizer` (`AuthorizeAsync(Payment, CancellationToken) → Result<AuthorizationOutcome>` with outcomes `Approved`/`Declined`/`Failed`), `IPaymentMethodStrategy` (`Method` property + `RunInitialAuthorizationAsync(Payment)`).
- [X] T077 [P] [US2] Implement strategies in `src/Payments/RestaurantesApp.Payments.Application/Strategies/`: `CardPaymentStrategy`, `DigitalWalletPaymentStrategy` (both delegate to `IExternalPaymentAuthorizer` and apply the outcome to the Payment aggregate), `CashOnDeliveryStrategy` (leaves payment in `Pending` until delivery completes). Each is its own class — no switch statements.
- [X] T078 [P] [US2] Define published integration events in `src/Payments/RestaurantesApp.Payments.Application/Contracts/IntegrationEvents/`: `PaymentApprovedIntegrationEvent`, `PaymentDeclinedIntegrationEvent`, `PaymentRefundedIntegrationEvent`.
- [X] T079 [P] [US2] Implement integration-event handlers in `src/Payments/RestaurantesApp.Payments.Application/IntegrationEventHandlers/`: `OrderPlacedIntegrationEventHandler` (creates Payment, dispatches via strategy registry), `OrderCancelledIntegrationEventHandler` (refunds Approved Payment), `DeliveryCompletedIntegrationEventHandler` (approves the COD payment for the given order).
- [X] T080 [P] [US2] Implement commands in `src/Payments/RestaurantesApp.Payments.Application/Payments/Commands/`: `RetryPaymentWithCommand` (creates a new Payment record for the same order with a different method, marks the previous as `Declined` or `Failed`), `RefundPaymentCommand` + handlers + validators.
- [X] T081 [P] [US2] Implement queries `GetPaymentQuery` and `ListPaymentsForOrderQuery` in `src/Payments/RestaurantesApp.Payments.Application/Payments/Queries/`.
- [X] T082 [P] [US2] Implement `PaymentsApplicationDependencyInjection.AddPaymentsApplication(this IServiceCollection)` registering MediatR, validators, strategies (keyed by `PaymentMethod`), and integration-event handlers.

### Payments Infrastructure (US2)

- [X] T083 [P] [US2] Implement `InMemoryPaymentRepository : IPaymentRepository` in `src/Payments/RestaurantesApp.Payments.Infrastructure/Persistence/InMemoryPaymentRepository.cs`.
- [X] T084 [P] [US2] Implement `DeterministicExternalPaymentAuthorizer : IExternalPaymentAuthorizer` in `src/Payments/RestaurantesApp.Payments.Infrastructure/Authorizer/`: thread-safe in-memory queue of configured outcomes keyed by `(method, orderId?)`. Default behavior with no configuration: leaves payment in `Pending` (so tests must opt-in to outcomes).
- [X] T085 [US2] Implement `PaymentsInfrastructureDependencyInjection.AddPaymentsInfrastructure(this IServiceCollection)`.

### Payments API (US2)

- [X] T086 [US2] Implement `MapPaymentsEndpoints(this IEndpointRouteBuilder)` in `src/Payments/RestaurantesApp.Payments.Api/PaymentsEndpoints.cs` mapping every public route in `contracts/payments.md` (`GET /payments/{id}`, `GET /payments?orderId=...`, `POST /payments/{id}/retry-with`, `POST /payments/{id}/refund`).
- [X] T087 [US2] Implement the dev-only authorizer-control endpoint `POST /__dev/payments/authorizer/configure` in `src/Payments/RestaurantesApp.Payments.Api/DeveloperEndpoints.cs`, gated behind `IHostEnvironment.IsDevelopment()` in Host wiring.

### Cross-context wiring (US2)

- [X] T088 [US2] Add an integration-event handler in `src/Ordering/RestaurantesApp.Ordering.Application/IntegrationEventHandlers/PaymentApprovedIntegrationEventHandler.cs` and `PaymentDeclinedIntegrationEventHandler.cs` — Approved unblocks past-`confirmed` progression (sets an `IsPaymentApproved` flag on the Order aggregate consulted by `Confirm` per FR-013), Declined records a payment-blocked state without mutating the order's lifecycle.
- [X] T089 [US2] Add a domain rule + Application-level enforcement: `ConfirmOrderCommandHandler` rejects with `Result.Conflict("order-payment-not-approved")` when payment method is Card/Wallet and `IsPaymentApproved` is false. Update unit tests in `tests/Ordering/.../ConfirmOrderHandlerTests.cs` accordingly.
- [X] T090 [US2] In `Program.cs`, register Payments via `services.AddPaymentsApplication()` and `services.AddPaymentsInfrastructure()`. Map `app.MapPaymentsEndpoints()`. Map the dev-only `MapPaymentsDeveloperEndpoints()` only when `env.IsDevelopment()`.
- [X] T091 [US2] Complete the US2 integration test
  `tests/Integration/RestaurantesApp.Integration.Tests/UserStory2_PaymentsTests.cs` covering: Card approves → order can confirm; Card declines → order blocked, retry with Wallet approves; COD: payment stays Pending through the lifecycle, approved automatically on `mark-delivered`; cancellation of an Approved card payment → Refunded; all three payment methods covered (SC-008).

**Checkpoint**: US1 + US2 work together. Payment authorization is the only gate on
post-`confirmed` progression. The deterministic stub gives integration tests full control
over success/decline/fail outcomes.

---

## Phase 5: User Story 3 — Delivery Assignment & Tracking (P3)

**Goal**: When an order reaches `ready`, the platform assigns it to an available courier
who accepts, picks up, and delivers it. The order's `out_for_delivery` and `delivered`
transitions are now driven by Delivery's integration events, not by admin override.

**Independent Test**: `tests/Integration/RestaurantesApp.Integration.Tests/UserStory3_DeliveryTests.cs`
walks US3's five acceptance scenarios including the no-courier-available queue and the
courier-rejection re-assignment path.

### Tests for US3 (write first) ⚠️

- [X] T092 [P] [US3] Delivery domain tests in `tests/Delivery/RestaurantesApp.Delivery.Domain.Tests/`: `CourierTests` (status transitions, OffDuty can't be assigned), `DeliveryTests` (state machine: queued → assigned → picked_up → completed; queued ↔ requeued on reject).
- [X] T093 [P] [US3] Delivery Application handler tests in `tests/Delivery/RestaurantesApp.Delivery.Application.Tests/`: `OrderReadyForPickupIntegrationEventHandler` (enqueues + assigns to the first Available courier; queues silently when none available), `AcceptAssignmentCommandHandler`, `RejectAssignmentCommandHandler` (re-queues + attempts re-assignment), `MarkPickedUpCommandHandler`, `MarkDeliveredCommandHandler`, `OrderCancelledIntegrationEventHandler` (releases assignment).
- [X] T094 [P] [US3] Delivery Infrastructure tests in `tests/Delivery/RestaurantesApp.Delivery.Infrastructure.Tests/`.

### Delivery Domain (US3)

- [X] T095 [P] [US3] Implement Delivery VOs in `src/Delivery/RestaurantesApp.Delivery.Domain/ValueObjects/`: `CourierId`, `DeliveryId`, `CourierStatus` enum (`Available`, `Assigned`, `Busy`, `OffDuty`), `DeliveryStatus` enum (`Queued`, `Assigned`, `PickedUp`, `Completed`, `ReQueued`).
- [X] T096 [US3] Implement `Courier` aggregate in `src/Delivery/RestaurantesApp.Delivery.Domain/Aggregates/Courier.cs` with `GoAvailable`, `GoOffDuty`, `AssignTo(deliveryId)`, `MarkBusy`, `Release()` methods enforcing the courier state machine.
- [X] T097 [US3] Implement `Delivery` aggregate in `src/Delivery/RestaurantesApp.Delivery.Domain/Aggregates/Delivery.cs` with factory `Enqueue(orderId, restaurantId, clock)` and methods `AssignTo(courierId, at)`, `Reject(reason)`, `MarkPickedUp(at)`, `MarkDelivered(at)`, `Release(reason)` — each enforces the Delivery state machine and raises domain events.
- [X] T098 [P] [US3] Domain events in `src/Delivery/RestaurantesApp.Delivery.Domain/Events/`: `DeliveryQueuedDomainEvent`, `DeliveryAssignedDomainEvent`, `DeliveryPickedUpDomainEvent`, `DeliveryCompletedDomainEvent`, `DeliveryReQueuedDomainEvent`.

### Delivery Application (US3)

- [X] T099 [P] [US3] Define ports in `src/Delivery/RestaurantesApp.Delivery.Application/Abstractions/`: `ICourierRepository`, `IDeliveryRepository`, `ICourierSelector` (returns the next `Available` courier — pluggable, default FIFO).
- [X] T100 [P] [US3] Define published integration events in `src/Delivery/RestaurantesApp.Delivery.Application/Contracts/IntegrationEvents/`: `DeliveryPickedUpIntegrationEvent`, `DeliveryCompletedIntegrationEvent`.
- [X] T101 [P] [US3] Implement courier commands in `src/Delivery/RestaurantesApp.Delivery.Application/Couriers/Commands/`: `RegisterCourierCommand`, `ChangeCourierStatusCommand` + handlers + validators.
- [X] T102 [P] [US3] Implement assignment commands in `src/Delivery/RestaurantesApp.Delivery.Application/Deliveries/Commands/`: `AcceptAssignmentCommand`, `RejectAssignmentCommand`, `MarkPickedUpCommand`, `MarkDeliveredCommand` + handlers + validators.
- [X] T103 [P] [US3] Implement integration-event handlers in `src/Delivery/RestaurantesApp.Delivery.Application/IntegrationEventHandlers/`: `OrderReadyForPickupIntegrationEventHandler` (enqueue Delivery, call assignment service), `OrderCancelledIntegrationEventHandler` (release assignment).
- [X] T104 [P] [US3] Implement an `AssignmentService` (Application-internal sealed class) in `src/Delivery/RestaurantesApp.Delivery.Application/Services/AssignmentService.cs` that, given a queued Delivery, asks the `ICourierSelector` for an available Courier and links them; if none, leaves the Delivery in `Queued`. Triggered both on `OrderReadyForPickup` and whenever a courier becomes Available (FR-020).
- [X] T105 [P] [US3] Implement queries in `src/Delivery/RestaurantesApp.Delivery.Application/Deliveries/Queries/`: `GetDeliveryQuery`, `ListQueuedDeliveriesQuery`, `GetCourierActiveAssignmentsQuery`.
- [X] T106 [P] [US3] Implement `DeliveryApplicationDependencyInjection.AddDeliveryApplication(this IServiceCollection)`.

### Delivery Infrastructure (US3)

- [X] T107 [P] [US3] Implement `InMemoryCourierRepository`, `InMemoryDeliveryRepository` in `src/Delivery/RestaurantesApp.Delivery.Infrastructure/Persistence/`.
- [X] T108 [P] [US3] Implement `FifoCourierSelector : ICourierSelector` in `src/Delivery/RestaurantesApp.Delivery.Infrastructure/Routing/` — selects the longest-Available courier first.
- [X] T109 [US3] Implement `DeliveryInfrastructureDependencyInjection.AddDeliveryInfrastructure(this IServiceCollection)`.

### Delivery API (US3)

- [X] T110 [US3] Implement `MapDeliveryEndpoints(this IEndpointRouteBuilder)` in `src/Delivery/RestaurantesApp.Delivery.Api/DeliveryEndpoints.cs` mapping every route in `contracts/delivery.md`.
- [X] T111 [US3] Implement Delivery API DTOs in `src/Delivery/RestaurantesApp.Delivery.Api/Contracts/`.

### Cross-context wiring (US3)

- [X] T112 [US3] Add integration-event handlers in `src/Ordering/RestaurantesApp.Ordering.Application/IntegrationEventHandlers/`: `DeliveryPickedUpIntegrationEventHandler` (calls `MarkOrderOutForDeliveryCommand`), `DeliveryCompletedIntegrationEventHandler` (calls `MarkOrderDeliveredCommand`). These replace admin override as the *normal* trigger for those transitions in US3+.
- [X] T113 [US3] Tighten the `MarkOrderOutForDeliveryCommand` / `MarkOrderDeliveredCommand` authorization: restrict the admin-override path behind a `PlatformAdministrator` role check (enforced in handler via `ICurrentUserService` — actual role enforcement lands in US4) and accept the integration-event-driven path as the default.
- [X] T114 [US3] In `Program.cs`, register Delivery via `services.AddDeliveryApplication()` and `services.AddDeliveryInfrastructure()`; map `app.MapDeliveryEndpoints()`. Seed two couriers in development seed.
- [X] T115 [US3] Complete the US3 integration test
  `tests/Integration/RestaurantesApp.Integration.Tests/UserStory3_DeliveryTests.cs` covering all five US3 acceptance scenarios: happy-path assignment + pickup + deliver; no courier available → delivery sits `Queued`; making a courier Available triggers retry-assignment; courier rejection re-queues; cancellation releases the assignment.

**Checkpoint**: US1 + US2 + US3 work end-to-end. The order lifecycle is now driven by real
events from Payments and Delivery, not admin overrides.

---

## Phase 6: User Story 4 — User & Role-Based Access Control (P3)

**Goal**: Real Identity context — users register, log in, receive opaque bearer tokens, and
every action is gated by the role-permission matrix. The trusted-actor stub introduced in
foundational is replaced. Ownership checks (own-restaurant, own-order) become real.

**Independent Test**: `tests/Integration/RestaurantesApp.Integration.Tests/UserStory4_AuthorizationMatrixTests.cs`
exercises every (role × representative-protected-action) pair from the permission matrix in
`data-model.md`, asserting allow/deny matches the spec.

### Tests for US4 (write first) ⚠️

- [X] T116 [P] [US4] Identity domain tests in `tests/Identity/RestaurantesApp.Identity.Domain.Tests/`: `EmailAddressTests`, `PasswordHashTests`, `UserTests` (role invariants: Restaurant Manager/Staff must have RestaurantId, Courier must not; at least one role; deactivated cannot login).
- [X] T117 [P] [US4] Identity Application handler tests in `tests/Identity/RestaurantesApp.Identity.Application.Tests/`: `RegisterCustomerCommandHandlerTests` (duplicate-email rejection), `LoginCommandHandlerTests` (invalid creds, deactivated user), `ChangeUserRolesCommandHandlerTests`, `PermissionMatrixTests` (every role's permission set matches data-model.md).
- [X] T118 [P] [US4] Identity Infrastructure tests in `tests/Identity/RestaurantesApp.Identity.Infrastructure.Tests/`: `InMemoryTokenStoreTests`, `Pbkdf2PasswordHasherTests`, `BearerTokenAuthenticationHandlerTests`.

### Identity Domain (US4)

- [X] T119 [P] [US4] Implement Identity VOs in `src/Identity/RestaurantesApp.Identity.Domain/ValueObjects/`: `UserId`, `EmailAddress` (RFC-5322 minimal + lowercase normalize), `PasswordHash` (opaque, constructed only by `IPasswordHasher`), `RoleName` (closed set: `Customer`, `RestaurantManager`, `RestaurantStaff`, `Courier`, `PlatformAdministrator`).
- [X] T120 [US4] Implement `User` aggregate in `src/Identity/RestaurantesApp.Identity.Domain/Aggregates/User.cs` enforcing role invariants (Manager/Staff ⇒ RestaurantId; Courier ⇒ no RestaurantId; ≥1 role), `Deactivate`, `Activate`, `ChangeRoles`, `ChangePassword`.
- [X] T121 [P] [US4] Domain events: `UserCreatedDomainEvent`, `UserDeactivatedDomainEvent`, `UserRolesChangedDomainEvent`.

### Identity Application (US4)

- [X] T122 [P] [US4] Define ports in `src/Identity/RestaurantesApp.Identity.Application/Abstractions/`: `IUserRepository`, `ITokenStore` (issue/resolve/revoke opaque tokens with TTL), `IPasswordHasher` (hash/verify, swap-ready), and refine `ICurrentUserService` (already declared in BuildingBlocks) — Identity's *implementation* of `ICurrentUserService` reads `HttpContext.User` claims.
- [X] T123 [P] [US4] Implement `PermissionMatrix` immutable lookup in `src/Identity/RestaurantesApp.Identity.Application/Authorization/PermissionMatrix.cs` populating exactly the role→permission table in `data-model.md`. Expose `HasPermission(RoleName, Permission)` and `GetPermissions(RoleName)`.
- [X] T124 [P] [US4] Implement commands in `src/Identity/RestaurantesApp.Identity.Application/Users/Commands/`: `RegisterCustomerCommand`, `CreateUserCommand` (admin-only), `ChangeUserRolesCommand`, `DeactivateUserCommand` + handlers + validators.
- [X] T125 [P] [US4] Implement commands in `src/Identity/RestaurantesApp.Identity.Application/Authentication/Commands/`: `LoginCommand` (verify creds, issue token), `LogoutCommand` (revoke token) + handlers + validators.
- [X] T126 [P] [US4] Implement queries in `src/Identity/RestaurantesApp.Identity.Application/Users/Queries/`: `GetCurrentUserQuery`, `GetUserByIdQuery`, `GetPermissionMatrixQuery`.
- [X] T127 [P] [US4] Implement `IdentityApplicationDependencyInjection.AddIdentityApplication(this IServiceCollection)`.

### Identity Infrastructure (US4)

- [X] T128 [P] [US4] Implement `InMemoryUserRepository` in `src/Identity/RestaurantesApp.Identity.Infrastructure/Persistence/`.
- [X] T129 [P] [US4] Implement `InMemoryTokenStore : ITokenStore` in `src/Identity/RestaurantesApp.Identity.Infrastructure/Tokens/` — 128-bit random opaque tokens, base64-url encoded, 8h TTL, server-side revocation.
- [X] T130 [P] [US4] Implement `Pbkdf2PasswordHasher : IPasswordHasher` in `src/Identity/RestaurantesApp.Identity.Infrastructure/Crypto/` using PBKDF2-SHA256, per-user random salt, format-compatible with later Argon2 swap.
- [X] T131 [US4] Implement custom `BearerTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>` in `src/Identity/RestaurantesApp.Identity.Infrastructure/Authentication/` that reads `Authorization: Bearer <token>`, resolves via `ITokenStore`, and populates `ClaimsPrincipal` with role + `restaurant_id` claims.
- [X] T132 [P] [US4] Implement `RealCurrentUserService : ICurrentUserService` in `src/Identity/RestaurantesApp.Identity.Infrastructure/Auth/` that reads `IHttpContextAccessor.HttpContext.User` claims and answers `UserId`, `Roles`, `RestaurantId`, `HasPermission(...)` against the `PermissionMatrix`.
- [X] T133 [US4] Implement `IdentityInfrastructureDependencyInjection.AddIdentityInfrastructure(this IServiceCollection)` registering the repository, token store, hasher, the authentication handler under scheme name `"Bearer"`, and binding `ICurrentUserService` to `RealCurrentUserService` (overrides the foundational stub at composition root).

### Identity API (US4)

- [X] T134 [US4] Implement `MapIdentityEndpoints(this IEndpointRouteBuilder)` in `src/Identity/RestaurantesApp.Identity.Api/IdentityEndpoints.cs` mapping every route in `contracts/identity.md`. Apply `[AllowAnonymous]` only to `register-customer` and `login`.

### Apply authorization across the platform (US4)

- [X] T135 [US4] Define ASP.NET Core authorization policies in `src/Host/RestaurantesApp.Host/Authorization/Policies.cs`: one policy per `RoleName` (`Customer`, `RestaurantManager`, `RestaurantStaff`, `Courier`, `PlatformAdministrator`) and one composite policy per coarse-grained capability (e.g., `Catalog.ManageMenu` ⇒ Manager OR Staff OR Admin). Register all via `AddAuthorization`.
- [X] T136 [US4] Apply `[Authorize(Policy = ...)]` (or `.RequireAuthorization(...)`) to every endpoint in `MapCatalogEndpoints`, `MapOrderingEndpoints`, `MapPaymentsEndpoints`, `MapDeliveryEndpoints` per the permission matrix in `data-model.md`. Public endpoints (`GET /menu`) stay anonymous.
- [X] T137 [US4] Replace ownership-stub calls inside Catalog/Ordering/Payments/Delivery handlers with real `ICurrentUserService.UserId` / `.RestaurantId` checks. Update handlers' tests to assert the `403` path for cross-tenant attempts. Files affected (non-exhaustive): `Catalog.Application/.../*Handler.cs`, `Ordering.Application/Orders/Commands/.../*Handler.cs`, `Payments.Application/.../RefundPaymentCommandHandler.cs`, `Delivery.Application/Deliveries/Commands/.../AcceptAssignmentCommandHandler.cs`.
- [X] T138 [US4] In `Program.cs`, register `services.AddAuthentication("Bearer").AddScheme<...>("Bearer", ...)`, `services.AddAuthorization(...)`, `services.AddIdentityApplication()`, `services.AddIdentityInfrastructure()`. Replace `services.AddSingleton<ICurrentUserService, TestActorCurrentUserService>()` from foundational with the real registration. Map `app.MapIdentityEndpoints()`. Add `app.UseAuthentication(); app.UseAuthorization();` to the pipeline before endpoint mapping.
- [X] T139 [US4] Update the development seed in `DevelopmentSeed.cs` to seed the credentials promised by the quickstart: `admin@local/admin123`, `manager@local/manager123` linked to seeded restaurant, `alice@local/alice123`, `bob@local/bob123`, `courier1@local/courier1pw`, `courier2@local/courier2pw`.
- [X] T140 [US4] Complete the US4 integration test
  `tests/Integration/RestaurantesApp.Integration.Tests/UserStory4_AuthorizationMatrixTests.cs` — registers one user per role, logs in each, walks every cell of the permission matrix asserting allow/deny, plus the cross-tenant case (Manager of Restaurant A attempting to mutate Restaurant B's menu → 403).

**Checkpoint**: All four user stories work end-to-end. Spec acceptance scenarios for US1–US4
are covered by integration tests.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Final consistency, success-criterion verification, and quality gates.

- [ ] T141 [P] Add a concurrency integration test in `tests/Integration/RestaurantesApp.Integration.Tests/CrossCutting/OrderConcurrencyTests.cs` driving two parallel transition attempts on the same order from the same state and asserting exactly one succeeds and the other returns `409 /errors/order-concurrency-conflict` (SC-003, FR-027).
- [X] T142 [P] Add a terminal-state-coherence test in `tests/Integration/RestaurantesApp.Integration.Tests/CrossCutting/TerminalStateCoherenceTests.cs` that, for every terminal scenario (delivered-card, delivered-COD, cancelled-pending, cancelled-after-approval), asserts the payment status is one of `Approved | Refunded | Failed | Declined` — no order ends with `Pending` payment (SC-005).
- [X] T143 [P] Add an audit-history test in `tests/Integration/RestaurantesApp.Integration.Tests/CrossCutting/OrderAuditHistoryTests.cs` that, for every terminal scenario, asserts `GET /orders/{id}/history` returns an ordered transition chain from `pending` to the terminal state, with `triggeredBy` and timestamps populated on every entry (SC-006).
- [X] T144 [P] Add a payment-methods coverage test in `tests/Integration/RestaurantesApp.Integration.Tests/CrossCutting/PaymentMethodsCoverageTests.cs` exercising every supported payment method end-to-end (SC-008).
- [X] T145 [P] Extend `tests/Architecture/RestaurantesApp.Architecture.Tests/` with: `NamingTaboosTests` (re-assert no `*Manager`/`*Helper`/`*Utils` across all production assemblies after all contexts are in), `HandlerUniquenessTests` (one `IRequestHandler<,>` impl per closed type, per context), `IntegrationEventOwnershipTests` (each `IIntegrationEvent` lives only in its owning context's `Application.Contracts.IntegrationEvents` namespace).
- [ ] T146 [P] Add a `tests/Integration/RestaurantesApp.Integration.Tests/Performance/OrderPlacementLatencyTests.cs` that asserts `POST /api/orders` p95 latency < 200ms on a warmed Host with 100 placed orders (a soft local SLO mirroring SC-002).
- [ ] T147 Validate the quickstart end-to-end by running the steps in `specs/001-restaurant-ordering-platform/quickstart.md` against a fresh `dotnet run` and recording any drift between the documented commands and reality; update either the quickstart or the implementation accordingly.
- [X] T148 [P] Ensure all in-memory adapters expose a `Reset()` / `Clear()` test seam used by the Integration tests' `WebApplicationFactory` to start every test with a clean store. Files: `src/BuildingBlocks/.../Infrastructure/Persistence/InMemoryRepository.cs`, `src/Catalog/.../InMemoryRestaurantRepository.cs`, `src/Ordering/.../InMemoryOrderRepository.cs`, `src/Payments/.../InMemoryPaymentRepository.cs`, `src/Delivery/.../InMemoryCourierRepository.cs`, `.../InMemoryDeliveryRepository.cs`, `src/Identity/.../InMemoryUserRepository.cs`, `.../InMemoryTokenStore.cs`.
- [X] T149 Final consistency pass: run `dotnet build -warnaserror` and `dotnet test` from the repo root; fail the task if any warning, test, or architecture assertion fails.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies — start immediately.
- **Foundational (Phase 2)**: Depends on Setup. BLOCKS all user-story phases.
- **US1 (Phase 3)**: Depends on Foundational. No dependency on US2/US3/US4.
- **US2 (Phase 4)**: Depends on Foundational + US1 (Payments creates a record in response to Ordering's `OrderPlacedIntegrationEvent` — Ordering must exist).
- **US3 (Phase 5)**: Depends on Foundational + US1 (Delivery subscribes to Ordering's `OrderReadyForPickupIntegrationEvent`). Independent of US2 — US3 can be implemented before, after, or in parallel with US2.
- **US4 (Phase 6)**: Depends on Foundational; touches every other context's API surface (T136, T137), so it lands cleanest **after** US1 + US2 + US3 are functional. The stub `ICurrentUserService` in T025 keeps prior stories green.
- **Polish (Phase 7)**: Depends on all desired user stories being complete.

### Story Dependencies (in concrete terms)

- US1 → no prerequisites (after Foundational).
- US2 → requires US1's `OrderPlacedIntegrationEvent` (T058), `ConfirmOrderCommand` (T060), and `Order.IsPaymentApproved` extension point (added in T089).
- US3 → requires US1's `OrderReadyForPickupIntegrationEvent` (T058), `MarkOrderOutForDeliveryCommand` and `MarkOrderDeliveredCommand` (T060), and Delivery wiring (T112).
- US4 → requires every other context's endpoints + handlers to exist so the `[Authorize]` policies in T136 and the ownership checks in T137 have something to gate.

### Within Each Story

- Tests **must be written before** the implementation tasks they cover (the test tasks within each story are listed first by design).
- Domain → Application → Infrastructure → API → Host wiring → Story integration test.
- Models (VOs, entities) before aggregates; aggregates before handlers; handlers before endpoint mappings; endpoint mappings before host wiring; host wiring before the cross-context integration test.

### Parallel Opportunities

- **Within Setup**: T002, T003, T004 are parallel; T006, T007, T008, T009, T010 are parallel (each creates a different context's project tree); T012, T013, T014 are parallel.
- **Within Foundational**: T016, T017, T018, T019, T020, T021, T022, T023, T024, T025, T026 are all parallel (different files in BuildingBlocks / Architecture-tests).
- **Within US1**: all six test scaffolds (T028–T033) in parallel; Catalog and Ordering domain layers in parallel (T035–T040 || T052–T056); Catalog and Ordering Application layers in parallel after their respective domains land.
- **Across stories**: After Foundational, US1 must land first to give US2/US3 their event triggers. Once US1's Ordering integration-event contracts (T058) and the empty handler placeholders exist, US2 and US3 can proceed in parallel by different developers.
- **Polish (Phase 7)**: T141–T146 are all parallel; T147 and T149 are sequential at the end.

---

## Parallel Example: User Story 1

```bash
# All US1 tests scaffolded together (write failing first):
Task: "T028 Catalog domain tests"
Task: "T029 Ordering domain tests — Order state machine"
Task: "T030 Catalog Application handler tests"
Task: "T031 Ordering Application handler tests"
Task: "T032 Catalog Infrastructure tests"
Task: "T033 Ordering Infrastructure tests"

# Catalog and Ordering domain implementations in parallel:
Task: "T035 Catalog value objects"
Task: "T052 Ordering value objects"
Task: "T040 Catalog domain events"
Task: "T056 Ordering domain events"

# Catalog and Ordering Application commands in parallel:
Task: "T043 Catalog category commands"
Task: "T044 Catalog product commands"
Task: "T060 Ordering transition commands"
```

---

## Implementation Strategy

### MVP First (US1 only)

1. Complete Phase 1 (Setup).
2. Complete Phase 2 (Foundational) — including the architecture-test enforcement.
3. Complete Phase 3 (US1): a working end-to-end menu publish → order → lifecycle loop, with
   payment and delivery stubbed and authorization stubbed to a single trusted actor.
4. **STOP & VALIDATE**: run the US1 integration test; demo the full lifecycle via the
   quickstart commands. This is the MVP.

### Incremental Delivery

1. Setup + Foundational → foundation ready.
2. US1 → MVP shippable.
3. US2 (or US3 — independent) → next demo.
4. US3 (or US2) → next demo.
5. US4 → real authorization, demo of role enforcement.
6. Polish → sign off success criteria.

### Parallel Team Strategy

With multiple developers:

1. Pair on Setup + Foundational.
2. After Foundational:
   - Dev A: Catalog half of US1 (T028, T030, T032, T035–T051, T067 partial).
   - Dev B: Ordering half of US1 (T029, T031, T033, T052–T066, T067 partial).
   - Pair on T067–T069 (cross-cutting host wiring + integration test).
3. After US1 lands:
   - Dev A: US2 (Payments).
   - Dev B: US3 (Delivery).
   - Both reconvene for US4 (touches every context).

---

## Notes

- `[P]` tasks operate on different files with no incomplete dependencies.
- `[Story]` label maps a task to its user story for traceability.
- Each user story is independently completable, testable, and deployable.
- Verify tests fail before implementing the code they cover (TDD within each story).
- Commit after each task or each logical group.
- Stop at any **Checkpoint** to demo the slice independently.
- Avoid: god classes, generic `*Helper` / `*Manager` / `*Utils` — the architecture tests
  (T026, T145) fail the build if you slip.
- Constitution v1.0.0 governs every task. In any conflict, the constitution wins.
