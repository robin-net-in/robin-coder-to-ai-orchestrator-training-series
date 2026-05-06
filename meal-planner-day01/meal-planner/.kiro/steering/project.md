---
inclusion: always
---

# Project steering — Recipe & Meal Planner

Personal meal-planning app: recipes, weekly plans, pantry-aware shopping lists. Use this steering doc on every task in this workspace; cite the rule you're applying when generating spec, design, or implementation tasks.

## Stack
- **Backend:** .NET 8 minimal APIs, EF Core, xUnit
- **DB:** MySQL 8
- **Frontend:** Angular (latest) + Angular Material, standalone components
- **E2E:** Playwright (later phase)

## Architecture (non-negotiable)
- **Schema-first.** The SQL migration is the source of truth. Entities mirror migrations — never generate migrations from entity changes.
- **Named SQL migrations only.** Format `NNN_short_description.sql` (e.g. `004_add_pantry_items.sql`). No EF auto-numbered migrations.
- **Repository pattern.** All data access goes through `IRepository<T>`. Handlers/endpoints depend on repositories, never on `DbContext` directly.
- **DTOs are `record` types.** Immutable, value-based equality.
- **JSON:** `System.Text.Json` only. No Newtonsoft.
- **Angular:** standalone components, `provideRouter`, `provideHttpClient`. No `NgModule` declarations in new code.

## Workspace layout
```
/api          .NET 8 minimal API host
/api.tests    xUnit tests
/db/migrations  Named .sql files, applied in order
/web          Angular app
/e2e          Playwright suite (later)
```

## Spec-driven workflow
When Kiro generates a spec (requirements → design → tasks), the implementation task list for any schema or endpoint change must follow this sequence:
1. Schema change → write the migration SQL first.
2. Update the EF entity to match the new schema.
3. Update/extend the `IRepository<T>` implementation.
4. Wire the endpoint, returning a `record` DTO.
5. Add xUnit coverage for the handler + repository query.

Spec tasks that skip a step should be flagged in design review.

## Don't generate
- LINQ-to-SQL queries outside the repository layer — keep them in the repository (LINQ-to-entities or explicit SQL there).
- New npm dependencies without a bundle-size justification in the PR.
- Code that injects `DbContext` into handlers.
- Secrets, connection strings, or tokens in any artifact (spec, code, hook output).

## Glossary (use exactly)
- **Constraint:** A user-defined rule applied when generating a plan (e.g. "no pork", "≤ 30 min weekdays", "budget €60/week"). Constraints filter or score recipe candidates.
- **Plan:** A concrete weekly assignment of recipes to meal slots (date × meal-type). Plans are versioned; editing produces a new revision.
- **Pantry:** The user's current on-hand ingredient inventory. Subtracted from a Plan's required ingredients to produce the shopping list.
