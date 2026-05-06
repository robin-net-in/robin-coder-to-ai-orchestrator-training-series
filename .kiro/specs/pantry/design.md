# Pantry — Design

**Source:** PRD §4 (Pantry), §5 FR-301–FR-304, §6 (Security/A11y).

## Architecture
Schema-first per CLAUDE.md. Flow:

1. SQL migration `005_pantry.sql` — source of truth.
2. EF entities `PantryItem`, `PantryAuditEntry` mirror the migration.
3. `IRepository<PantryItem>` + `IPantryAuditRepository` (append-only;
   exposes `AppendAsync` only — no Update/Delete).
4. Minimal-API endpoint group `/api/pantry`, `RequireAuthorization()`.
5. DTOs are `record` types. `PantryItemDto`, `PantryAuditEntryDto`.
6. xUnit tests cover handler + repo query + tenant isolation.

The audit write happens in the same EF transaction as the pantry mutation
(repository-level `SaveChangesAsync` brackets both inserts) so an item
mutation without its audit row is impossible.

## Schema (migration 005_pantry.sql)

```sql
CREATE TABLE `pantry_items` (
    `id`           BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `user_id`      BIGINT UNSIGNED NOT NULL,
    `name`         VARCHAR(160)    NOT NULL,
    `name_norm`    VARCHAR(160)    NOT NULL,   -- lower(trim(name)) for match
    `quantity`     DECIMAL(10,3)   NULL,
    `unit`         VARCHAR(32)     NULL,
    `notes`        VARCHAR(200)    NULL,
    `expires_on`   DATE            NULL,
    `created_at`   DATETIME(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    `updated_at`   DATETIME(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3)
                                            ON UPDATE CURRENT_TIMESTAMP(3),
    PRIMARY KEY (`id`),
    UNIQUE KEY `uq_pantry_user_name_unit` (`user_id`, `name_norm`, `unit`),
    KEY `ix_pantry_user_expires` (`user_id`, `expires_on`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE `pantry_audit_log` (
    `id`               BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `pantry_item_id`   BIGINT UNSIGNED NULL,
    `user_id`          BIGINT UNSIGNED NOT NULL,   -- owner at the time
    `actor_user_id`    BIGINT UNSIGNED NOT NULL,   -- who performed the action
    `action`           ENUM('added','adjusted','removed') NOT NULL,
    `quantity_before`  DECIMAL(10,3)   NULL,
    `quantity_after`   DECIMAL(10,3)   NULL,
    `occurred_at`      DATETIME(3)     NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    PRIMARY KEY (`id`),
    KEY `ix_audit_user_time` (`user_id`, `occurred_at`),
    KEY `ix_audit_item` (`pantry_item_id`),
    CONSTRAINT `fk_audit_item`
        FOREIGN KEY (`pantry_item_id`) REFERENCES `pantry_items`(`id`)
        ON DELETE SET NULL ON UPDATE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

The audit table intentionally has **no** `updated_at` and is never updated.
A future `006_pantry_audit_lock.sql` migration may add a DB-level trigger
denying UPDATE/DELETE; for v1 it is enforced at the repository layer.

## Endpoints

| Method | Path                       | Auth | Purpose                          | Returns                   |
|--------|----------------------------|------|----------------------------------|---------------------------|
| GET    | `/api/pantry`              | yes  | List items (filter, sort)        | `PantryItemDto[]`         |
| GET    | `/api/pantry/{id}`         | yes  | Get one (own only → else 404)    | `PantryItemDto` / 404     |
| POST   | `/api/pantry`              | yes  | Add or upsert by `(name, unit)`  | `201` + `PantryItemDto`   |
| PATCH  | `/api/pantry/{id}`         | yes  | Adjust quantity / notes / expiry | `200` + `PantryItemDto`   |
| DELETE | `/api/pantry/{id}`         | yes  | Remove (audit row preserved)     | `204`                     |
| GET    | `/api/pantry/{id}/audit`   | yes  | Audit trail for one item         | `PantryAuditEntryDto[]`   |

All endpoints scoped by `ICurrentUser.UserId`; cross-tenant id → `404`.

## DTOs (record types)
```csharp
public record PantryItemDto(long Id, string Name, decimal? Quantity,
    string? Unit, string? Notes, DateOnly? ExpiresOn,
    DateTime CreatedAt, DateTime UpdatedAt);

public record PantryAuditEntryDto(long Id, long? PantryItemId,
    string Action, decimal? QuantityBefore, decimal? QuantityAfter,
    DateTime OccurredAt);
```

## Security checklist
- [ ] `RequireAuthorization()` on every `/api/pantry/*` endpoint (deferred wiring per Day 5).
- [ ] All queries filter by `ICurrentUser.UserId`; tests prove cross-tenant 404.
- [ ] DTO validation: `name` 1–160 chars, `quantity ≥ 0`, `notes ≤ 200`.
- [ ] No raw SQL; repository uses parameterised EF only.
- [ ] Audit repo exposes `AppendAsync` only — no Update/Delete methods at all.
- [ ] `actor_user_id` always taken from `ICurrentUser`, never from the request body.
- [ ] DELETE preserves audit (`ON DELETE SET NULL`).
- [ ] Rate-limit pantry mutations once global rate-limiting middleware lands.
- [ ] Logs do not include `notes` content (may contain PII).

## Risks
- **Race on upsert:** two concurrent POSTs for the same `(user, name, unit)`
  rely on the unique index → catch `DbUpdateException` and retry as adjust.
- **Audit volume:** indefinite retention is fine for v1 household scale; revisit when multi-household lands.
