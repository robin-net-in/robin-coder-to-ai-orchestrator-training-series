# Recipe & Meal Planner — Project Memory

Canonical project context for Claude. Keep edits surgical.

## Stack
- Backend: .NET 8 minimal APIs + EF Core 8
- Database: MySQL 8
- Frontend: Angular (latest) + Angular Material
- Tests: xUnit (unit/integration), Playwright (E2E, added later)

## Repo Layout
- `db/migrations/` — named SQL migrations (source of truth)
- `api/` — .NET 8 minimal API, EF Core, repositories, endpoints
- `web/` — Angular standalone app
- `tests/` — xUnit projects; Playwright added later

## Conventions (load-bearing)
- **Schema-first.** SQL migration is the source of truth. Entities mirror migrations — never the other way around. No `dotnet ef migrations add`.
- **Named SQL migrations only.** Format: `NNN_short_name.sql` (e.g. `001_initial.sql`). No EF auto-numbering, no timestamps.
- **Repository pattern.** All data access through `IRepository<T>`. Handlers/endpoints never touch `DbContext` directly.
- **DTOs are `record` types.** Immutable, value-equality.
- **`System.Text.Json` only.** No Newtonsoft.Json.
- **Angular standalone components.** No NgModules. Use `provideRouter`, `provideHttpClient`.
- **Material 3** for UI primitives; theme tokens in one place.

## Don't
- LINQ-to-SQL (`System.Data.Linq`) — use EF Core via repositories.
- Add npm packages without a bundle-size justification in the PR.
- Bypass `IRepository<T>` from endpoints, services, or tests.
- Put secrets, connection strings, or tokens in prompts, commits, or CLAUDE.md.

## Workflow
- Migration first → apply → mirror entity → repository → endpoint → test → UI.
- One feature, one named migration. Never edit an applied migration; add a new one.
- Diff-first for any file Claude creates or rewrites.

## Glossary
- **Constraint** — a rule that filters or scores candidate recipes for a Plan (e.g. vegan, no-nuts, budget, pantry-aware). Constraints are composable and live in the domain layer.
- **Plan** — a meal plan: an ordered set of Recipe slots over a date range (e.g. 7 days × 3 meals), produced by applying Constraints to the Recipe catalogue.
- **Pantry** — the set of ingredients the user currently has on hand. Drives pantry-aware Constraints and the shopping-list export (Plan ingredients minus Pantry).
