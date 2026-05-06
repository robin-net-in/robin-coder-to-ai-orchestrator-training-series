---
inclusion: always
---

# Structure Steering — Repo Layout

Authoritative folder map. Place generated files according to this layout.

```
meal-planner/
├── db/
│   └── migrations/        # named SQL migrations (source of truth)
├── api/                   # .NET 8 minimal API
│   ├── Domain/            # entities + Constraints/ rules engine
│   ├── Persistence/       # PlannerDbContext, EF Core mappings
│   ├── Repositories/      # IRepository<T> + implementation
│   ├── Features/          # vertical slices (one folder per feature)
│   └── Common/            # cross-cutting helpers (slug, problem details)
├── web/                   # Angular standalone app
│   └── src/app/
│       ├── core/          # API clients, models, DI tokens
│       ├── shared/        # reusable components, pipes
│       └── features/      # one folder per feature (recipes, plan, pantry)
└── tests/                 # xUnit projects; Playwright added later
```

## Placement rules
- Domain rules (e.g. dietary, budget, pantry-aware Constraints) live in `api/Domain/Constraints/` only.
- Endpoints live in `api/Features/<Feature>/` and are registered via `MapXxxEndpoints()` extensions called from `Program.cs`.
- Migrations are named `NNN_short_name.sql` and live only in `db/migrations/`.
- Angular features go in `web/src/app/features/<feature>/` with their own routes file.
