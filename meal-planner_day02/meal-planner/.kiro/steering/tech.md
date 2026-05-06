---
inclusion: always
---

# Tech Steering — Stack & Conventions

Mirrors `CLAUDE.md`. Apply on every spec, task, and code change.

## Stack
- Backend: .NET 8 minimal APIs + EF Core 8
- Database: MySQL 8
- Frontend: Angular (latest) + Angular Material
- Tests: xUnit (unit/integration), Playwright (E2E, added later)

## Conventions (load-bearing — do not violate)
- **Schema-first.** The SQL migration is the source of truth. Entities mirror migrations — never the other way around. Never run `dotnet ef migrations add`.
- **Named SQL migrations only.** Format: `NNN_short_name.sql`. No EF auto-numbering, no timestamps.
- **Repository pattern.** All data access through `IRepository<T>`. Endpoints, handlers, and services must not reference `DbContext` directly.
- **DTOs are `record` types.** Immutable, value-equality.
- **`System.Text.Json` only.** No `Newtonsoft.Json`.
- **Angular standalone components.** No `NgModule`. Use `provideRouter`, `provideHttpClient`.
- **Material 3** primitives; theme tokens live in one place. Use `--mat-sys-*` tokens — no hardcoded colour literals in component SCSS.

## Don't
- Use LINQ-to-SQL (`System.Data.Linq`).
- Add npm packages without bundle-size justification.
- Bypass `IRepository<T>`.
- Commit secrets, connection strings, or tokens.

## Workflow Kiro must follow when generating specs/tasks
- Migration first → apply → mirror entity → repository → endpoint → test → UI.
- One feature, one named migration. Never edit an applied migration; add a new one.
- Diff-first for any file Kiro creates or rewrites.
