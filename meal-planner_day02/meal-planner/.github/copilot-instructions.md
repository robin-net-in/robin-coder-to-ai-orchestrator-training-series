# Copilot Instructions — Recipe & Meal Planner

Custom instructions for GitHub Copilot Chat and code completion in this repository. Mirrors `CLAUDE.md`. Apply these rules to every suggestion.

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

## Coding conventions Copilot must follow
- **Schema-first.** The SQL migration is the source of truth. When generating C# entities, mirror the migration exactly — do not invent columns. Never suggest `dotnet ef migrations add`.
- **Named SQL migrations only.** New SQL files use the format `NNN_short_name.sql` (e.g. `001_initial.sql`). No EF auto-numbering, no timestamps.
- **Repository pattern.** Generate data access through `IRepository<T>` only. Do not suggest injecting `PlannerDbContext` into endpoints, handlers, or services.
- **DTOs are `record` types** with `init`-only properties.
- **`System.Text.Json` only.** Never suggest `Newtonsoft.Json` attributes or packages.
- **Angular standalone components.** Generate components with `standalone: true` and explicit `imports`. Do not generate `NgModule` declarations. Bootstrap with `provideRouter`, `provideHttpClient`.
- **Material 3** for UI primitives. Reference `--mat-sys-*` tokens; do not hardcode colour literals.

## Suggestions Copilot must avoid
- LINQ-to-SQL (`System.Data.Linq`) — always use EF Core through repositories.
- Adding npm packages without explicit justification.
- Bypassing `IRepository<T>` from endpoints, services, or tests.
- Including secrets, connection strings, or tokens in completions.

## Workflow Copilot should reinforce
- Migration first → apply → mirror entity → repository → endpoint → test → UI.
- One feature, one named migration. Never edit an applied migration; suggest a new file instead.
- Show a diff before rewriting an existing file.

## Glossary
- **Constraint** — a rule that filters or scores candidate recipes for a Plan (e.g. vegan, no-nuts, budget, pantry-aware). Constraints are composable and live in the domain layer.
- **Plan** — a meal plan: an ordered set of Recipe slots over a date range (e.g. 7 days × 3 meals), produced by applying Constraints to the Recipe catalogue.
- **Pantry** — the set of ingredients the user currently has on hand. Drives pantry-aware Constraints and the shopping-list export (Plan ingredients minus Pantry).
