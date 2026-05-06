---
inclusion: explicit
---

# Shopping list — Design

## Architecture (component view)

```
[Web]  ShoppingListComponent
  │
  │  HTTP  (JWT bearer added Day 4)
  ▼
[API]  ShoppingListEndpoints  ────▶  IRepository<ShoppingList>
                                              │
                                              ▼
                                      PlannerDbContext
                                              │
                                              ▼
                                          MySQL 8
```

## Schema  (db/migrations/002_add_shopping_lists.sql)

Two tables. FK with `ON DELETE CASCADE` so deleting a list cleans up its items.

```sql
CREATE TABLE shopping_lists (
  id          INT NOT NULL AUTO_INCREMENT,
  name        VARCHAR(120) NOT NULL,
  plan_id     INT NULL,
  created_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY idx_shopping_lists_plan (plan_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE shopping_list_items (
  id                INT NOT NULL AUTO_INCREMENT,
  shopping_list_id  INT NOT NULL,
  name              VARCHAR(120) NOT NULL,
  unit              VARCHAR(40)  NOT NULL DEFAULT 'g',
  quantity          DECIMAL(10,2) NOT NULL DEFAULT 0,
  bought            TINYINT(1)   NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY idx_sli_list (shopping_list_id),
  CONSTRAINT fk_sli_list
    FOREIGN KEY (shopping_list_id) REFERENCES shopping_lists(id)
    ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

Schema-first reminder: this SQL is the source of truth. The C# entities below mirror it.

## Domain entities  (api/Domain/ShoppingList.cs)

```csharp
public class ShoppingList
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? PlanId { get; set; }
    public List<ShoppingListItem> Items { get; set; } = new();
}

public class ShoppingListItem
{
    public int Id { get; set; }
    public int ShoppingListId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "g";
    public decimal Quantity { get; set; }
    public bool Bought { get; set; }
}
```

Cascade delete is configured in `PlannerDbContext.OnModelCreating`.

## Endpoints  (api/Endpoints/ShoppingListEndpoints.cs)

| Method | Path                                            | Auth (Day 2) | Auth (Day 4+) | Notes                                       |
|--------|-------------------------------------------------|--------------|---------------|---------------------------------------------|
| GET    | `/api/shopping-lists`                           | public       | required      | List all (eventually scoped to caller).     |
| GET    | `/api/shopping-lists/{id}`                      | public       | required      | Get one with items.                         |
| POST   | `/api/shopping-lists`                           | public       | required      | Create from `CreateShoppingListRequest`.    |
| GET    | `/api/shopping-lists/{id}/export.csv`           | public       | required      | CSV download with proper escaping.          |

### DTOs (records)

```csharp
public record CreateShoppingListRequest(
    string Name,
    int? PlanId,
    List<CreateShoppingListItem> Items
);

public record CreateShoppingListItem(
    string Name,
    string Unit,
    decimal Quantity
);
```

### CSV escape rule

A cell that contains a comma or a double-quote is wrapped in quotes; embedded double-quotes are doubled (`"` → `""`). Newline-bearing cells are out of scope; reject them at the endpoint.

## Web  (web/src/app/shopping/shopping-list.component.ts)

- Standalone Angular component.
- Imports: `MatTableModule`, `MatCheckboxModule`, `MatButtonModule`, `MatIconModule`, `MatProgressSpinnerModule`.
- Route: `/shopping` (lazy-loaded via `loadComponent`).
- Sidenav link "Shopping list" added to `AppComponent`.
- Material table with checkbox column for `bought`.
- "Export CSV" button calls `GET /api/shopping-lists/{id}/export.csv` (opens in new tab to trigger download).

## Security checklist (becomes non-empty on Day 4)

- [ ] `[Authorize]` on the endpoint group.
- [ ] CORS: explicit-origin allowlist (already configured at app level).
- [ ] Input validation: reject empty name, negative quantity (BadRequest 400).
- [ ] CSV: no formula injection — items beginning with `=`, `+`, `-`, `@` get escape-prefixed (Day 4 hardening).
- [ ] Authorization tests in xUnit suite (Day 4).

## Test plan

- **xUnit (`tests/MealPlanner.Api.Tests/Endpoints/ShoppingListEndpointsTests.cs`):**
  - List returns empty for new user.
  - Get returns 404 for unknown id.
  - Create rejects empty name → 400.
  - Create rejects negative quantity → 400.
  - CSV escape covers commas + embedded quotes.
- **Playwright (`tests/playwright/specs/shopping.spec.ts`):**
  - Loads with items.
  - Toggling an item flips `bought` (optimistic).
  - Export CSV produces a download with filename matching `/shopping-list-\d+\.csv/`.
- **a11y (`tests/playwright/specs/a11y.spec.ts`):**
  - `/shopping?id=1` has zero critical axe violations on chromium.

## Risks & mitigations

| Risk                                  | Likelihood | Impact | Mitigation                                          |
|---------------------------------------|-----------:|-------:|-----------------------------------------------------|
| CSV formula injection (`=cmd|`)       | Low        | Medium | Add prefix-escape on Day 4 (T11).                   |
| Large list memory pressure            | Low        | Low    | Stream the CSV response (Day 3 hardening).          |
| Auth deferred to Day 4                | Certain    | Medium | Surface as a known TODO in README; ship on Day 4.   |
| Cross-user list visibility (no scope) | Certain    | Low    | Out of scope until households (Day 4 capstone).     |
