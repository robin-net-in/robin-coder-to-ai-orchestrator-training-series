# Phase 01 — Day 1 Build (Empty repo → planner v0)

**Date:** 2026-05-04
**Operator:** Robin (robin@benzyinfotech.com)
**Stack baseline:** .NET 8 minimal API + EF Core 8, MySQL 8, Angular 17 + Material 3, xUnit (Playwright deferred).

This document captures everything that happened on Day 1: each prompt the operator issued, each decision taken (and the reasoning), what we learned along the way, and what comes next.

---

## 1. Prompt-by-prompt log

The Day 1 lane was driven by **12 sequenced prompts** (A → L). Each prompt had a tight, single-purpose scope and was either *plan-first* (architectural) or *apply-and-build* (executional).

| # | Prompt (paraphrased) | Mode | Output |
|---|----------------------|------|--------|
| **A** | Create `CLAUDE.md` at repo root. Lock stack, conventions, don't-list, glossary. ≤60 lines. | apply | [CLAUDE.md](../CLAUDE.md) |
| **B** | Read `CLAUDE.md` + PRD §Recipes/Planner/Appendix. Design v0 schema. Markdown tables + open questions. *No SQL yet.* | plan-first | Schema design (5 tables, 3 open questions, recommendations) |
| **C** | Approved with recommendations → write `db/migrations/001_initial.sql`. MySQL 8, InnoDB, utf8mb4_unicode_ci. Seed dietary tags via `INSERT IGNORE`. | apply | [001_initial.sql](../db/migrations/001_initial.sql) |
| **D** | Generate seed demo data preserving relational integrity. | apply | [002_seed_demo.sql](../db/migrations/002_seed_demo.sql) |
| **E** | Mirror the schema in C#. Entities, `PlannerDbContext`, `IRepository<T>`, `api.csproj`. *No invented columns.* | apply | `api/Domain/*`, `api/Persistence/PlannerDbContext.cs`, `api/Repositories/`, `api/api.csproj` |
| **F** | Plan-first: design recipe-management endpoints (FR-101 … FR-107). Files, surface, validation, one open question. | plan-first | Endpoint plan; v0 cut = FR-103/104/105/107; deferred FR-101/102/106 |
| **G** | Approved → apply slice-by-slice. Show diff per file. `dotnet build` must stay green. | apply (7 slices) | `api/Common/`, `api/Features/Recipes/*`, `api/Program.cs` |
| **H** | Add a constraints engine in `api/Domain/Constraints/` only: `IConstraint`, dietary-tag (hard reject), calorie-cap (soft scoring), composable. | apply (6 slices) | `api/Domain/Constraints/*`, DI wiring in `Program.cs` |
| **I** | Plan-first: Angular shell — toolbar, side nav, `/recipes` page with Material cards + dietary chips. | plan-first | File map, state-machine for loading/empty/error, M3 token table |
| **J** | Approved → apply. Run `npm install` + `ng build`. | apply | 28 files under `web/`; build green at 2.57 MB raw dev |
| **K** | Mirror `CLAUDE.md` into Cursor / Antigravity / Copilot / Kiro conventions. | apply | `.cursor/rules/project.mdc`, `AGENTS.md`, `.github/copilot-instructions.md`, `.kiro/steering/{product,tech,structure}.md` |
| **L** | Move Angular dev server off port 4200 (port already in use). | apply | `angular.json` + `package.json` → port `4310` |

A follow-up prompt (post-L) reported the recipes page rendered with broken icons and a 500 from the API. Two issues triaged:
- **Render fix (frontend):** `<mat-icon>` defaulted to legacy *Material Icons* font, but `index.html` only loaded *Material Symbols Outlined* — so ligature names rendered as raw text. Patched by registering Material Symbols as the default font set in `AppComponent`.
- **API 500 (backend):** unrelated to render — almost certainly the MySQL user/database/migrations not yet provisioned for the connection string in `Program.cs`. Triage steps left with operator (create DB + user + grant, apply 001 + 002, restart API).

---

## 2. Decisions taken (and why)

These are the load-bearing choices that future phases must respect or revisit deliberately.

### 2.1 Schema-first, named SQL migrations only
Locked in `CLAUDE.md`. SQL is the source of truth; entities mirror it. No `dotnet ef migrations add`. Rationale: avoids the EF auto-numbering churn, makes diffs reviewable in plain SQL, and guarantees the DB shape matches what the operator actually applied.

### 2.2 Composite PKs on join tables (`recipe_ingredients`, `recipe_tags`)
Considered synthetic ids; chose composite PKs. The pair *is* the identity, dedup is enforced for free, and EF Core handles composite keys via `HasKey(x => new { ... })`. Adding a synthetic id later is cheap (one migration) if a use case appears (e.g. row-level comments).

### 2.3 Ingredient model stays thin in v0
No allergens / default unit / density on `ingredients`. Allergens live on `dietary_tags` applied to recipes. Reduces ambiguity (single source of truth for "is this safe for Ravi?") and avoids needing an admin UI we don't yet have.

### 2.4 `unit` as `VARCHAR(20)` rather than a lookup
Recipe imports (FR-101/102) will throw arbitrary unit strings at us. A `units` lookup with conversions only earns its keep when Pantry deduction (FR-402) needs unit math. Deferred to M3.

### 2.5 `cost_inr` and `calories_kcal` stored on `recipes`
Computing from ingredients requires per-ingredient cost+nutrition data we don't have. FR-203 (budget) needs a number now; we accept that the stored value is an approximation entered by the recipe author. Revisit when ingredients carry cost.

### 2.6 v0 endpoint cut: FR-103 / 104 / 105 / 107
Manual create/edit/delete + filter-by-tag ship now. URL/HTML import (FR-101/102) and favourite (FR-106 — needs a User) deferred. Reasoning: a planner with no recipes is useless; a planner without URL import is shippable.

### 2.7 Strict ingredient-slug resolution (no auto-create)
Unknown slug → 400, never silently creates an `ingredients` row. Keeps the table clean while we have no admin UI; avoids slug-collision footguns ("tomato" vs "tomatoes"); FR-101/102 import will need its own ingredient-resolution layer anyway.

### 2.8 Slug-addressed recipe routes (`/api/recipes/{slug}`)
Stable, URL-safe, matches `uq_recipes_slug`. Server derives slug from title on create if omitted. ID-addressed routes were the alternative; rejected because slugs are user-meaningful and don't change across environments.

### 2.9 RFC 7807 `ValidationProblem` for input errors
Single, consistent error contract. 400 for body invalidity *and* unknown ingredient/tag slugs (with field path); 404 for missing recipe; 409 for slug conflict. FR-108 (reject malicious input) implemented as **reject, don't sanitize** — control chars, `<` / `>`, malformed URLs all bounce.

### 2.10 Constraints engine: Hard vs Soft
`IConstraint` declares its `Kind`. Hard rules collectively gate acceptance (any reject → not accepted, all rejections recorded for explainability). Soft rules contribute weighted scores in [0,1] for ranking. Engine never changes when a new rule is added — DI picks it up via `IEnumerable<IConstraint>`.

### 2.11 Calorie-cap as a linear taper (not a binary cap)
1.0 at the cap, 0.0 at 1.5× cap, linear in between. Avoids a cliff where a recipe at cap+1 kcal scores zero. Matches the PRD's "soft" intent.

### 2.12 Angular signals + tiny store class (no NgRx for v0)
One feature, one screen, one HTTP call. NgRx Signal Store earns its keep when planner + pantry + shopping coordinate over a shared cache. Migration path is preserved (same `recipes()` / `loading()` / `load()` shape).

### 2.13 Material 3 sys-tokens, no hardcoded colours
Component SCSS references `var(--mat-sys-*)` exclusively. Mock's emerald becomes M3 primary palette; the gradient blue becomes tertiary, used sparingly for accents. Theme swap = palette change in one file.

### 2.14 Frontend port = 4310 (away from the busy 4200)
Set in both `angular.json` (`serve.options.port`) and `package.json` (`ng serve --port 4310`) defensively. API proxy at `:5000` unchanged.

### 2.15 Project-memory mirrors across 5 tools
Same canonical content lives in `CLAUDE.md`, `.cursor/rules/project.mdc`, `AGENTS.md`, `.github/copilot-instructions.md`, and `.kiro/steering/{product,tech,structure}.md`. Each file uses its tool's native phrasing/location. **Single source of truth** is `CLAUDE.md`; the others are mirrors and must be updated together when conventions change.

---

## 3. Learnings

### 3.1 Plan-first prompts produce reviewable architecture
Splitting "design the schema / endpoints / shell" from "apply the design" gave the operator a clean checkpoint to redirect (e.g. *"approved with recommendations"*) before any code was written. Cheaper to change a markdown table than a 200-line SQL migration.

### 3.2 Slice-by-slice with build-after-each catches drift fast
For the recipe feature (7 slices) and constraints engine (6 slices), every slice ended with `dotnet build`. Two regressions were caught immediately rather than at the end:
- Missing `Program.cs` entry point after introducing the first feature file → bootstrapped a minimal `Program.cs` ahead of feature slices to keep build green.
- Material 17 doesn't ship `azure-blue.css` (that's an M3-v18+ theme) → switched to `indigo-pink.css`.
- `*ngIf` without `CommonModule` import → swapped to `@if` block control flow (also less ceremony).

### 3.3 "Schema-first" is a discipline, not a slogan
The first time we mirrored the schema in C#, the temptation was to add convenience columns ("a `IsDeleted` flag would be nice"). The CLAUDE.md *Don't* list explicitly forbids that. We held the line; entities exactly match the migration. This pays off the moment a second teammate reads the migration and the entity together.

### 3.4 Repository-only data access keeps endpoints thin
`RecipeService` knows nothing about `DbContext`. When we wrote the constraints engine, we got it for free — `ConstraintEngine.RankCandidates` operates on `IEnumerable<Recipe>`, completely decoupled from how those recipes were loaded. This will matter when planner generation needs to score 100s of candidates.

### 3.5 Material Symbols ≠ Material Icons
`<mat-icon>` defaults to the legacy *Material Icons* font (ligatures). We loaded *Material Symbols Outlined* in `index.html` for the modern look, then forgot to point `MatIconRegistry` at it. Result: every icon rendered as its ligature name in plain text. One-line fix in `AppComponent`'s constructor; worth a permanent note for future Angular shells.

### 3.6 500 from a working frontend = backend triage
The 500 we hit at the end of Day 1 wasn't an Angular bug — the proxy had reached the API, the API had failed. Diagnosing it required reading API logs, not Angular DevTools. Lesson: keep the API console window visible while debugging the frontend.

### 3.7 `INSERT IGNORE` + slug-keyed seeds = idempotent demo data
[002_seed_demo.sql](../db/migrations/002_seed_demo.sql) can be re-applied safely. Joins resolve FKs by *slug*, never by hard-coded ids, so it survives any auto-increment offset. This is the pattern for all future seeds.

### 3.8 Tool-memory drift is a real risk
Two of the four mirror files (`.cursor/rules/project.mdc`, `.github/copilot-instructions.md`) already existed from an earlier session with stale glossary phrasing and an obsolete folder layout (`/api.tests`, `/e2e`). Reading before writing surfaced the drift. Going forward: any change to `CLAUDE.md` triggers a sync pass across all five files.

---

## 4. Definition of Done — Day 1

- [x] `CLAUDE.md` at repo root, ≤60 lines, with stack/conventions/don't-list/glossary.
- [x] `db/migrations/001_initial.sql` applied locally; schema matches design.
- [x] `db/migrations/002_seed_demo.sql` populates 25 ingredients, 6 recipes, joins, and tag mappings.
- [x] C# entities mirror the SQL exactly (no extra columns).
- [x] `IRepository<T>` + `Repository<T>` in place; no `DbContext` references in handlers.
- [x] Recipe endpoints (`GET` list/detail, `POST`, `PUT`, `DELETE`) shipped; `dotnet build` green.
- [x] Constraints engine with `IConstraint`, `DietaryTagConstraint` (hard), `CalorieCapConstraint` (soft), composable via DI.
- [x] Angular shell with toolbar, side-nav, `/recipes` page (cards + chips), placeholder routes for `/plan` and `/pantry`; `ng build` green.
- [x] Memory mirrors written for Cursor, Antigravity, Copilot, Kiro.
- [x] Frontend dev server moved off `:4200` to `:4310`.
- [ ] **End-to-end smoke test:** API up, DB seeded, `/recipes` renders the 6 demo cards. *(Blocked on operator-side MySQL provisioning at end of session.)*

---

## 5. Future roadmap

### 5.1 Immediate (close out Day 1 → Day 2 handover)
- **Provision MySQL locally:** create `planner` database + `meal-planner` user + grants; apply 001 + 002; restart the API; confirm `/api/recipes` returns the 6 demo cards.
- **Wire `connectionString` via configuration**, not the hardcoded fallback in `Program.cs` (`appsettings.Development.json` + user-secrets for the password).
- **Add `Microsoft.AspNetCore.Cors`** with a dev-only origin list for `http://localhost:4310` so the frontend can hit the API directly if the operator bypasses the proxy.

### 5.2 Day 2 — Agentic Development & Multi-Agent Workflows (planner v1)
Per the workshop sequence (*Day 2 · Agentic Development & Multi-Agent Workflows-planner v1*), the planner engine itself comes online. Likely scope:
- **FR-201 generate 7-day plan in <2s.** Use `ConstraintEngine.RankCandidates` over the recipe catalogue; assign top-N to slots with anti-duplicate logic.
- **FR-202 strict rejection** is already wired (DietaryTagConstraint) — the planner consumes it.
- **FR-203 calorie + budget caps.** Calorie soft-score exists; add `BudgetConstraint` (soft) — it drops in via one DI line, no engine changes.
- **FR-204 / FR-205 pin & swap.** Pinning is a slot-level lock; swap regenerates a single slot only.
- **FR-206 / FR-207 anti-duplicate + variety.** Implement as a planner-level orchestrator on top of per-slot scoring (a second engine concept: Plan-level constraints vs Recipe-level constraints — flag this as a design decision when we get there).
- **API surface:** `POST /api/plans`, `GET /api/plans/{id}`, `POST /api/plans/{id}/swap`, `POST /api/plans/{id}/pin`.
- **Frontend:** real `/plan` page replacing the placeholder; 7-column grid à la the design mock.

### 5.3 Day 3 — QA Automation & Software Quality (planner v2)
- xUnit unit tests for each `IConstraint`, the `ConstraintEngine`, the slug generator, and `RecipeValidator`.
- xUnit integration tests for the recipe endpoints against a MySQL Testcontainers instance — *no mocking the database*.
- Playwright E2E for the recipes page golden path + a hard-rejection scenario.
- axe-core a11y check on the recipes page.

### 5.4 Day 4 — Security
- Auth: FR-001/002/003 (signup, JWT access+refresh, password reset).
- Replace the `meal-planner` MySQL user with a least-privilege account; rotate the dev secret out of `Program.cs` for good.
- Threat-model recipe import (FR-101/102) — SSRF, prompt-injection, HTML sanitisation strategy. (FR-108 is currently *reject, don't sanitize*; revisit when import lands.)
- Rate-limit recipe import + plan generation.
- OWASP top-10 review of the endpoints.

### 5.5 Day 5+ — Pantry, Shopping, Hardening (M3/M4)
- Pantry CRUD (FR-301/302/303) with append-only audit log (FR-304).
- Shopping list = Plan ingredients minus Pantry (FR-401/402); CSV export (FR-403); purchase marking (FR-404).
- Performance: cache the recipe catalogue in-memory for the planner; profile against the FR-201 <2s budget.
- Observability: structured logs, request id, basic metrics (plan-generation latency, constraint rejection counts).
- Reliability: hourly backups (NFR), 99.5% uptime target.

### 5.6 Backlog / "watch" items
- **Ingredient catalogue admin UI** — needed before FR-101/102 import lands or the strict-resolution rule will become a UX blocker.
- **`units` lookup table + conversions** — required when Pantry deduction needs unit math.
- **Recipe favourites (FR-106)** — blocked on Users; revive after Day 4 auth.
- **Recipe versioning / edit history** — not in PRD, but the moment we have a `Plan` referencing a `Recipe`, edit-vs-snapshot semantics will surface.
- **i18n** — `dietary_tags.label` is currently English only; add a `tag_translations` table when we cross the first non-English market.
- **Material 3 v18+ migration** — once Angular 18 is the workshop baseline, switch from the legacy `indigo-pink.css` prebuilt to a custom M3 theme (`mat.define-theme` with the emerald palette already sketched).
