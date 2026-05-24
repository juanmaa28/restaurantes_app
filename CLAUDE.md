<!-- SPECKIT START -->
For additional context about technologies to be used, project structure,
shell commands, and other important information, read the current plan at
`specs/001-restaurant-ordering-platform/plan.md`.

Supporting artifacts in the same folder:
- `spec.md` — feature specification (user stories, requirements, success criteria)
- `research.md` — Phase 0 technical decisions (bounded contexts, integration events,
  in-memory persistence semantics, auth approach, etc.)
- `data-model.md` — aggregates, value objects, invariants, state machines per context
- `contracts/` — REST contracts per bounded context (catalog, ordering, payments,
  delivery, identity)
- `quickstart.md` — how to run and exercise the platform locally

Architectural rules of the road live in `.specify/memory/constitution.md` (v1.0.0).
They are binding; in any conflict between the plan/spec and the constitution, the
constitution wins.
<!-- SPECKIT END -->
