---
inclusion: explicit
---

# Shopping list — Requirements

Day 2 feature for the Recipe & Meal Planner. Users derive a shopping list from a weekly plan and export it to CSV for the market.

## Functional

1. A user has 0..N shopping lists.
2. A list has 0..N items, each with: name, unit, quantity, bought-state.
3. List CRUD:
   - List all (caller's only).
   - Get one by id.
   - Create new — manually, or seeded from a plan.
4. Per-list operations:
   - Mark an item as bought.
   - (Day 5+) Add or remove items.
5. **Export to CSV.**
   - Endpoint: `GET /api/shopping-lists/{id}/export.csv`.
   - Filename: `shopping-list-{id}.csv` (Content-Disposition).
   - Header row + one item per line.
   - Proper escaping for commas and embedded quotes.

## Non-functional

- All `/api/shopping-lists/*` endpoints carry `[Authorize]` once auth ships (Day 4). For now (Day 2), surface this as a known TODO in the README.
- Empty / negative quantity payloads are rejected at the endpoint with 400.
- API p95 < 1.5 s on list fetch (PRD NFR-102).
- Frontend follows the Fresh Market design system (palette, Material 3 tokens, standalone components only).
- a11y: zero critical axe violations on `/shopping` (Day 3 gate).

## Out of scope (this slice)

- Sharing lists across users / households (capstone — Day 4).
- Real-time multi-user sync.
- Mobile native app.
- Integration with grocery delivery services.
- Auto-deduction of pantry items (capstone — Day 4).

## Success criteria

- **Demo path:** vegan home cook generates a plan, opens `/shopping`, clicks Export, gets a valid CSV.
- **E2E:** `tests/playwright/specs/shopping.spec.ts` "export CSV produces a download" passes.
- **Unit:** CSV escape function unit-tested with cells containing commas, embedded quotes, leading whitespace.
- **a11y:** axe scan on `/shopping` is clean of critical violations.

## Glossary

- **Shopping list** — a user-owned collection of grocery items derived (eventually) from a meal plan.
- **Plan id** — optional FK to a meal plan; when present, the list was generated from that plan.
- **Bought state** — boolean; flipped client-side, persisted (Day 5+).
