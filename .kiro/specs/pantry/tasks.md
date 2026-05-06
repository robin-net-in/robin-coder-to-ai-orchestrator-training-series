# Pantry — Tasks

DB-first. T01 must land before any code task. Each task is one PR-sized unit.

## Today (Day 4)

- [x] **T01 — Migration `db/migrations/005_pantry.sql`.**
  Create `pantry_items` and `pantry_audit_log` per design.md. Apply locally,
  verify schema with `SHOW CREATE TABLE`. Source of truth — code mirrors
  this, never the other way.

- [x] **T02 — EF entities `PantryItem`, `PantryAuditEntry`.**
  Mirror the migration exactly (types, nullability, column names via
  `[Column]`). Register in `MealPlannerDbContext`. Add `DbSet<>` properties.
  No new migration produced (schema-first).

- [x] **T03 — Repository layer.**
  `PantryRepository : IRepository<PantryItem>` (uses base) + new
  `IPantryAuditRepository` exposing `AppendAsync` only. Add `Upsert` helper
  on PantryRepository that inserts-or-adjusts and returns
  `(PantryItem item, decimal? quantityBefore)` for the audit caller.

- [x] **T04 — Endpoints `/api/pantry` (GET list, GET by id, POST upsert).**
  Minimal-API group in `api/Features/Pantry/PantryEndpoints.cs`.
  DTOs as `record`. Scope every query by `ICurrentUser.UserId`.
  Cross-tenant id → `404`. No `RequireAuthorization()` yet (Day 5 phase).

- [x] **T05 — Endpoints (PATCH adjust, DELETE remove, GET audit).**
  PATCH writes `adjusted` audit row, DELETE writes `removed` and relies on
  `ON DELETE SET NULL` to preserve the audit trail.

- [x] **T06 — xUnit coverage.**
  Tests for: upsert idempotency (2 POSTs → 1 item, 2 audit rows),
  cross-tenant 404, DELETE preserves audit, validation rejections,
  audit append-only (compile-time: no Update/Delete on the interface).

## Day 5

- **T07 — Auth wiring.** Add `RequireAuthorization()` to every
  `/api/pantry/*` endpoint and update `ICurrentUser` to read from JWT
  claims rather than the demo stub.

- **T08 — DB-level audit lock.** Migration `006_pantry_audit_lock.sql`
  with `BEFORE UPDATE` / `BEFORE DELETE` triggers on `pantry_audit_log`
  that `SIGNAL SQLSTATE '45000'`.

- **T09 — Angular pantry page.** Standalone component, Material list +
  add/edit dialog. Wire into router. No `NgModule`.

- **T10 — Audit drawer (frontend).** Side drawer showing audit trail
  for the selected pantry item.

- **T11 — Playwright E2E.** Add → adjust → delete; verify audit visible
  after delete.

- **T12 — Security review pass.** Re-run /security-review on the diff.
  Confirm: no raw SQL, no DTO over-posting of `actor_user_id`, no PII
  in logs, rate-limit policy applied.
