---
inclusion: explicit
---

# Shopping list — Tasks

Walked by the Kiro agent in order. Each task ships green builds before the next starts. T01–T06 complete the v1 demo (Day 2). T07–T12 are extension work for Day 3 / Day 4 / Day 5.

## Build (v1 / Day 2)

- [x] **T01** — Migration `db/migrations/002_add_shopping_lists.sql`. Two tables, FK with cascade, idx on plan_id. (Schema-first slice.)
- [x] **T02** — Domain entities `api/Domain/ShoppingList.cs`: `ShoppingList`, `ShoppingListItem`. Mirror the SQL exactly.
- [x] **T03** — Register `DbSet<ShoppingList>` and `DbSet<ShoppingListItem>` in `PlannerDbContext`. Configure cascade-delete relationship. `dotnet build` green.
- [x] **T04** — `api/Endpoints/ShoppingListEndpoints.cs` with `MapShoppingListEndpoints` extension method:
  - `GET /api/shopping-lists`
  - `GET /api/shopping-lists/{id}`
  - `POST /api/shopping-lists` (with input validation: 400 on empty name / negative qty)
  - `GET /api/shopping-lists/{id}/export.csv` (proper CSV escaping)
- [x] **T05** — Wire `app.MapShoppingListEndpoints();` in `api/Program.cs`. `dotnet build` green.
- [x] **T06** — Web `ShoppingListComponent` (standalone, Material). Route `/shopping` in `app.routes.ts`. Sidenav link in `AppComponent`. `ng build` green.

✅ At T06 complete the v1 demo (slide 7 of Day 2 — "Scaffold the shopping list export").

## Hardening (Day 3 / Day 4)

- [ ] **T07** — xUnit tests in `tests/MealPlanner.Api.Tests/Endpoints/ShoppingListEndpointsTests.cs`. 5 fixtures:
  - List returns empty for new user.
  - Get returns 404 for unknown id.
  - Create rejects empty name → 400.
  - Create rejects negative quantity → 400.
  - CSV escape covers commas and embedded quotes.
- [ ] **T08** — Playwright spec `tests/playwright/specs/shopping.spec.ts`. 3 tests:
  - Loads with items.
  - Toggling an item flips `bought`.
  - Export CSV produces a download with filename matching `/shopping-list-\d+\.csv/`.
- [ ] **T09** — a11y check covering `/shopping` route in `tests/playwright/specs/a11y.spec.ts`. Zero critical violations.

## Day 4 hardening

- [ ] **T10** — Add `[Authorize]` to the endpoint group. Update tests with a logged-in user fixture.
- [ ] **T11** — CSV injection mitigation: escape leading `=`, `+`, `-`, `@` in cell values. Add an xUnit fixture for it.
- [ ] **T12** — Release notes draft for v0.2.0. Run `git log v0..HEAD`, group by user-visible change, draft Added/Improved/Fixed/Internal. Human polishes tone before publish.

---

## Notes for the agent

- **Schema-first.** T01 is the migration, *then* T02 entities. Never the other way around.
- **Plan-first.** Before T04 (the endpoint group), pause and confirm the public surface with the orchestrator.
- After each task: show the diff, run the relevant build, check the box in this file.
- If a task fails its build: don't proceed. Report and propose the smallest possible fix.
- T07–T12 are unchecked deliberately — they are the Day 5 (Builder Day) starting position for attendees who pick this brief.
