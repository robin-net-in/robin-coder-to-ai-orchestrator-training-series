# Pantry — Requirements

**Source:** `artifacts/meal-planner-prd.md` §4 ("Pantry") and §5 (FR-301–FR-304).

> "Track ingredients. Maintain audit log."
> Auth required (PRD §6 Security). Append-only audit log per FR-304.

## Scope
The Pantry feature lets an authenticated user track ingredients on hand. The
pantry is later consumed by the shopping flow (FR-402: subtract pantry items
from required ingredients). Every state change is recorded in an append-only
audit log so adjustments are traceable.

## Functional requirements (verbatim mapping)

### FR-301 — Add pantry items (ingredient, quantity, unit)
A user can add a pantry item with `name`, `quantity`, `unit`, and optional
`notes` and `expires_on`. Adding the same `(name, unit)` for the same user
is treated as an upsert and emits an `adjusted` audit row.

### FR-302 — Update pantry quantities
A user can update `quantity`, `unit`, `notes`, or `expires_on` on an
existing item. Each update writes one `adjusted` audit row recording
`quantity_before` / `quantity_after`.

### FR-303 — Remove pantry items
A user can delete an item. The pantry row is removed; the audit history
is preserved via `ON DELETE SET NULL` on the audit FK, with a final
`removed` row written before the delete commits.

### FR-304 — Maintain append-only audit log
Every mutating operation writes exactly one row to `pantry_audit_log`:
`pantry_item_id` (nullable after delete), `user_id`, `actor_user_id`,
`action` ∈ {`added`,`adjusted`,`removed`}, `quantity_before`,
`quantity_after`, `occurred_at`. No UPDATE/DELETE endpoints exist on the
audit log; the repository interface exposes `AppendAsync` only. A Day-5
migration adds DB-level triggers that `SIGNAL` on UPDATE/DELETE.

## Cross-cutting (from PRD §6)
- **Auth required** on every `/api/pantry/*` endpoint (JWT, FR-002).
- Cross-tenant id → `404` (no existence disclosure).
- WCAG AA on the Angular pantry page (Day-5 task).
- No secrets in repo; logs must not include `notes` content.

## Non-functional
- p95 < 150 ms for list of ≤ 500 items (PRD §6 page-load budget).
- Audit retention: indefinite for v1 (no purge endpoint).
- Concurrency: last-write-wins on `(user_id, name_norm, unit)`; the audit
  log preserves the sequence.

## Out of scope (v1)
- Barcode scanning, OCR receipts.
- Pantry → shopping reconciliation (owned by FR-402, separate feature).
- Multi-household / shared pantries.
- Bulk import.

## Acceptance signals
- Two POSTs for the same `(name, unit)` → 1 pantry row + 2 audit rows.
- User B GET-by-id of user A's item → `404`.
- DELETE leaves audit trail intact (`pantry_item_id` set null).
- Compile-time: `IPantryAuditRepository` exposes no Update/Delete method.
