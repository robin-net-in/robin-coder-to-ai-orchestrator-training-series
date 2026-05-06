# AGENTS.md — Recipe & Meal Planner

Project-wide instructions for agentic IDEs (Antigravity and any AGENTS.md-aware tool). Mirrors `CLAUDE.md`. Keep edits surgical.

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

## Build & Verification Commands
- API build:   `dotnet build api/api.csproj`
- API run:     `dotnet run --project api`
- DB apply:    apply files in `db/migrations/` in numeric order to MySQL 8
- Web install: `npm --prefix web install`
- Web build:   `npm --prefix web run build`
- Web dev:     `npm --prefix web start`

The agent should run the relevant build command after each slice of work and confirm green before moving on.

## Conventions (load-bearing — do not violate)
- **Schema-first.** The SQL migration is the source of truth. Entities mirror migrations — never the other way around. Do not run `dotnet ef migrations add`.
- **Named SQL migrations only.** Format: `NNN_short_name.sql` (e.g. `001_initial.sql`). No EF auto-numbering, no timestamps.
- **Repository pattern.** All data access goes through `IRepository<T>`. Endpoints, handlers, and services must not touch `DbContext` directly.
- **DTOs are `record` types.** Immutable, value-equality.
- **`System.Text.Json` only.** Do not introduce `Newtonsoft.Json`.
- **Angular standalone components.** No `NgModule`. Use `provideRouter`, `provideHttpClient`.
- **Material 3** for UI primitives; theme tokens live in one place.

## Don't
- Use LINQ-to-SQL (`System.Data.Linq`). Use EF Core through repositories.
- Add npm packages without a bundle-size justification in the PR.
- Bypass `IRepository<T>` from endpoints, services, or tests.
- Put secrets, connection strings, or tokens in prompts, commits, or this file.

## Workflow
- Migration first → apply → mirror entity → repository → endpoint → test → UI.
- One feature, one named migration. Never edit an applied migration; add a new one.
- Diff-first for any file the agent creates or rewrites.

## Glossary
- **Constraint** — a rule that filters or scores candidate recipes for a Plan (e.g. vegan, no-nuts, budget, pantry-aware). Constraints are composable and live in the domain layer.
- **Plan** — a meal plan: an ordered set of Recipe slots over a date range (e.g. 7 days × 3 meals), produced by applying Constraints to the Recipe catalogue.
- **Pantry** — the set of ingredients the user currently has on hand. Drives pantry-aware Constraints and the shopping-list export (Plan ingredients minus Pantry).
