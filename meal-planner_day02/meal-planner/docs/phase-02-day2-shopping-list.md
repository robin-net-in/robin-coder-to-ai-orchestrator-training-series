# Phase 02 — Day 2 Shopping-List Export (planner v0 → v1)

**Date:** 2026-05-04
**Operator:** Robin (robin@benzyinfotech.com)
**Branch:** `feature/shopping-list-export` → tagged `live-demo-2-v1`
**Stack baseline (unchanged):** .NET 8 minimal API + EF Core 8, MySQL 8, Angular 17 + Material 3, xUnit (Playwright deferred).

This document captures Day 2 end-to-end: prompts issued, decisions taken (and why they were taken at that point), what we learned about orchestrating sub-agents, and the roadmap that fell out of the work.

---

## 1. Prompt-by-prompt log

Day 2 was driven by a smaller number of higher-leverage prompts than Day 1. The pattern shifted from *"Claude does the work in the main thread"* to *"Claude plans, sub-agents execute, reviewer integrates."*

| # | Prompt (paraphrased) | Mode | Output |
|---|----------------------|------|--------|
| **A** | Read `CLAUDE.md` and PRD §5.5 (FR-401–404). Ship shopping-list export end-to-end today. DB-first → entities → endpoint group with CSV export → Material UI on `/shopping`. Plan-first; show migration name, endpoint surface, Angular component shape, one uncertainty + recommendation. Don't edit yet. | plan-first | Plan: `003_shopping_lists.sql`, two tables, six endpoints, three components, FR-402 deferred |
| **B** | Approved. Apply schema-first in four steps; show diff and confirm green build after each. | apply (4 lanes) | `003_shopping_lists.sql`, entities + DbContext, `Features/ShoppingLists/*`, `web/.../features/shopping/*` |
| **C** | `@workspace summarise this repo in three bullets.` | meta | Three-bullet summary |
| **D** | `@terminal what was the last build's warning count and where?` | meta | 0/0 on api, green ng build with bundle-size notes |
| **E** | Rename C# class `DietaryTag` → `DietLabel` everywhere (entity, DbContext, endpoints, Angular, tests). **Don't change DB column or slug values.** Show files first, then apply. | apply | 8 files renamed across api + web; SQL untouched; `dotnet build` + `ng build` green |
| **F** | Revert that rename. | apply | `git mv` reversed + targeted `git restore`; manual flip in `Program.cs` and `PlannerDbContext.cs` (mixed with shopping work); shopping work preserved |
| **G** | Spawn backend, frontend, db. Task: ship shopping-list export. Plan first, then each lane in parallel. Reviewer integrates. | meta | Flagged as already-shipped; offered three forks (review-only / add tests / re-spawn) |
| **H** | "1" → reviewer-only pass. | apply | `reviewer` agent ran, both builds green, committed feature on local branch `feature/shopping-list-export` @ `6e3f875`, opened no PR (no remote), reported 2 blockers + 3 nits |
| **I** | Proceed with fix #1 and #2. | apply (2 lanes, sequential) | `backend` removed hardcoded password fallback + added `Id` to `RecipeListItem` DTO + TS; `frontend` rewired dialog to bind `recipe.id`, typed control as `number[]`, dropped hard-coded `[]` |
| **J** | `commit. push later` | apply | `049ad33 fix: address review findings on shopping-list export` |
| **K** | `git tag live-demo-2-v1` | apply | Tagged `049ad33` as `live-demo-2-v1` |

The earlier raw `git add -A && git commit … && git tag` paste was caught — tree was clean and operator was on the feature branch, not `main`. Confirmed intent before tagging.

---

## 2. Decisions taken (and why)

These are the load-bearing choices that future phases must respect or revisit deliberately.

### 2.1 Two new tables, no `pantry` or `plans` yet
`shopping_lists` + `shopping_list_items` only. We do not stub a `pantry` table to satisfy FR-402; we leave a `TODO(FR-402)` at the aggregation site instead. Rationale: a stub table we'd have to migrate around later is worse than a single comment that future work will read.

### 2.2 Generation takes `recipeIds[]`, not `planId`
`POST /api/shopping-lists` accepts `{ name, recipeIds: ulong[], notes? }`. No `plans` table exists. When `plans` ships, we add an additive endpoint `POST /api/shopping-lists/from-plan/{planId}` rather than retrofitting the existing one — keeps the v1 contract stable.

### 2.3 Aggregation rule: group by `(ingredient_id, unit)`, NULL propagates
If any ingredient row in a group has `null` quantity, the aggregated total is `null`. Otherwise it's the decimal sum. Rationale: silently treating "salt to taste" (NULL) as zero would be a lie; emitting NULL forces the UI to show "—" rather than a fake quantity.

### 2.4 UNIQUE on `(list_id, ingredient_id, unit)`; MySQL NULL semantics accepted
MySQL's UNIQUE treats two NULL `unit` values as distinct. We accepted this rather than normalising NULL → `''` at the DB layer. Application aggregation already groups before insert, so duplicates aren't generated; the constraint is a safety net, not the deduplicator.

### 2.5 CSV: BOM + RFC 4180 + injection guard, streamed
- BOM (`﻿`) so Excel opens UTF-8 cleanly.
- RFC 4180 escaping (`,` `"` `\r` `\n` → wrap and double quotes).
- Injection guard: prefix `'` for fields starting with `=`, `+`, `-`, `@`, `\t`, `\r`.
- Streamed via `Results.Stream` (the implementation actually composes via `StringBuilder` for shopping-list-sized payloads — accepted; flagged in the review as "fine for now").
- `Content-Disposition: attachment; filename="shopping-list-{id}.csv"`.

Reviewer flagged a nit: after the injection guard prepends `'`, the result isn't re-checked for whether quoting is needed. Functionally benign for ingredient names but a real edge case. **Open** — see roadmap §5.

### 2.6 Repository pattern preserved; no new specialisation
The open-generic `AddScoped(typeof(IRepository<>), typeof(Repository<>))` from Day 1 already covered `IRepository<RecipeIngredient>`, so `ShoppingListService` got it for free via constructor injection. No new repos written. CLAUDE.md says "no DbContext from endpoints" — the service uses `IRepository<T>.Query().Include(...)` exactly as `RecipeService` does.

### 2.7 Hardcoded DB password removed (review-driven)
`Program.cs` previously had `?? "server=localhost;…;password=robin;"` as a fallback. CLAUDE.md forbids secrets in committed files; the v0 baseline had drifted. Replaced with a fail-fast `InvalidOperationException` at startup. **This was a pre-existing v0 bug surfaced by Day 2 review** — reviewer caught the right thing, even though it didn't ship in this feature.

### 2.8 `RecipeListItem` DTO gained `id`
The shopping-list dialog needs numeric ids to send to `POST /api/shopping-lists`. `RecipeListItem` only exposed `slug`. Added `ulong Id` as the first positional field of the record (and the matching TS interface). Contract-additive; no consumer broken.

### 2.9 Rename → revert: kept SQL stable
The `DietaryTag` → `DietLabel` rename was applied across 9 C#/TS files but **never** touched `db/migrations/*.sql`, slug values, table names, or column names. The `b.Entity<DietLabel>().ToTable("dietary_tags")` mapping carried the old DB shape forward. Then we reverted cleanly in one shot using `git mv` + targeted `git restore` (because shopping-list edits were intermingled in `Program.cs` and `PlannerDbContext.cs`). Slugs are stable identifiers per CLAUDE.md and remained so throughout.

### 2.10 Tag at the fix commit, not the feature commit
`live-demo-2-v1` → `049ad33` (review fixes), not `6e3f875` (raw feature). Rationale: a release tag should point at a reviewed commit, not a pre-review one.

---

## 3. What we learned

### 3.1 Plan-first stays high-leverage even at small scope
Prompt **A** asked for a plan with four artefacts (migration name, endpoint surface, component shape, one uncertainty). The "one uncertainty" — *"FR-402 has nothing to subtract from because no `pantry` exists; recommend deferring"* — set the entire downstream scope. Without that explicit ask, we'd have stubbed a `pantry` table and immediately regretted it.

### 3.2 Sub-agent dispatch beats main-thread execution for parallel-shaped work
Day 1 was twelve sequenced apply-prompts in the main thread. Day 2's apply work happened across `db`, `backend`, `frontend`, and `reviewer` agents. Wins:
- Each sub-agent's working context was narrow → no `node_modules` clutter contaminating the schema-design context, no SQL DDL distracting the Angular agent.
- Reviewer ran a *fresh-eyes* pass with no memory of how we wrote the code, which is exactly what caught the pre-existing password fallback (the main thread had been staring at it for two phases without flagging it).

### 3.3 "Already shipped" is a real answer to a respawn request
Prompt **G** asked for the three lanes to ship a feature that was already on disk. The right move was to *push back with three concrete forks* rather than redo the work. The operator picked review-only and the feature shipped in a third of the time a respawn would have taken.

### 3.4 Reverts on intermingled edits need tactic, not bulldozer
Prompt **F** ("revert that rename") happened with shopping-list work uncommitted and intermingled in two files. Naive `git checkout HEAD -- .` would have wiped the day's work. The actual move:
1. `git mv` the renamed pair back to their original paths.
2. `git restore` only the files modified *purely* by the rename.
3. Manually flip `DietLabel` → `DietaryTag` in the two mixed files (`Program.cs`, `PlannerDbContext.cs`).
4. Verify with `grep DietLabel` returning zero.

This is the kind of operation that's worth narrating step-by-step in user-visible text — the operator could see at each step what was being preserved.

### 3.5 Reviewer findings cluster into "the feature" and "the codebase"
Of five findings, two were from the new feature (recipeIds wiring, CSV nit), one was pre-existing v0 drift (hardcoded password), one was app-wide (no auth), and one was a perf nit on a Day 1 endpoint. **Pre-existing findings are not a reason to block a PR for the new feature** — but they are worth surfacing as separate issues so they don't get lost.

### 3.6 The IDE-affordance prompts (`@workspace`, `@terminal`) are cheap and useful mid-flow
Prompts **C** and **D** were quick orientation checks between the heavy plan/apply prompts. They burn ~200 tokens each and confirm the operator and the assistant are looking at the same repo. Worth treating as a habit, not a novelty.

---

## 4. Artifacts

**Created:**
- [003_shopping_lists.sql](../db/migrations/003_shopping_lists.sql)
- `api/Domain/ShoppingList.cs`, `ShoppingListItem.cs`
- `api/Features/ShoppingLists/{ShoppingListDtos,ShoppingListService,ShoppingListEndpoints}.cs`
- `web/src/app/features/shopping/{shopping-list.models.ts, shopping-list.service.ts, shopping-list-page.component.ts, shopping-list-detail.component.ts, new-shopping-list-dialog.component.ts, shopping.routes.ts}`

**Modified:**
- `api/Persistence/PlannerDbContext.cs` (+ two entity registrations + fluent config)
- `api/Program.cs` (DI for `ShoppingListService` + endpoint group + connection-string fail-fast)
- `api/Features/Recipes/{RecipeDtos.cs,RecipeMapping.cs}` (added `Id` to `RecipeListItem`)
- `web/src/app/{app.routes.ts,app.component.ts}` (route + sidenav link)
- `web/src/app/core/models/recipe.models.ts` (added `id` field)

**Tags:**
- `live-demo-2-v0` — Day 1 baseline
- `live-demo-2-v1` — `049ad33`, this phase

**Untouched (deliberately):**
- `db/migrations/001_initial.sql`, `002_seed_demo.sql`
- All slug values
- Tests directory (none yet)

---

## 5. Future roadmap

Ordered by what unblocks what. Each row names the prompt-shape that should drive it.

### 5.1 Next slice: pantry (FR-301–304 + FR-402)
- **Migration `004_pantry.sql`** — `pantry`, `pantry_items`, `pantry_audit_log` (append-only).
- **Backend** — pantry CRUD via repositories; new `PantryAwareAggregator` that subtracts pantry quantities from generated shopping-list items at creation time. Replace the `TODO(FR-402)` in `ShoppingListService`.
- **Frontend** — `/pantry` page with add/edit/remove and audit-log view.
- Prompt shape: plan-first → 3-lane parallel apply → reviewer.

### 5.2 Plans (FR-201–204) — the "M" in MVP
Once pantry lands, the planner engine becomes the missing link.
- **Migration `005_plans.sql`** — `plans`, `plan_slots` (date × meal × recipe_id).
- **Backend** — plan generation = `ConstraintEngine` over the recipe catalogue, output = ordered slots.
- **Backend** — additive endpoint `POST /api/shopping-lists/from-plan/{planId}` (decision §2.2).
- **Frontend** — `/plans` page with calendar grid.

### 5.3 Tests (xUnit) — the gap that's been growing two phases
- `ShoppingListService.AggregateAsync` — group-by (ingredient, unit), NULL-propagation rule, idempotence.
- `CsvWriter.Escape` — RFC 4180 cases, BOM presence, injection guard with the post-prefix re-quote bug from §2.5.
- `RecipeService.ResolveLookupsAsync` — unknown slug returns the right validation error key.
- Prompt shape: spawn `tester` agent, target ~70% coverage on services first, endpoints second.

### 5.4 Auth (NFR + reviewer §3.5 finding)
No `[Authorize]` on any endpoint group. Pre-internet-facing this is fine; pre-merge to anything shared, this is a blocker. Adding ASP.NET Core Identity + JWT bearer is its own phase — don't bolt it onto a feature slice.

### 5.5 Smaller follow-ups (good for slow-day prompts)
- **CSV injection-guard re-quote bug** (decision §2.5). One-liner in `CsvWriter.Escape`.
- **`Content-Disposition` RFC 5987 (`filename*=`)** parsing in `shopping-list-detail.component.ts`. Fallback already covers it; future-proofing.
- **`ShoppingListService.ListAllAsync` projection** — replace `.Include(l => l.Items)` + `.Count` with a `Select` projection.
- **Push the branch** once a remote is configured: `git push -u origin feature/shopping-list-export` then `gh pr create`.

### 5.6 Ports & infra
- Day 1 moved Angular dev server to 4310. Confirm the API port doesn't collide once auth lands and we add session cookies.
- Local MySQL provisioning is still a manual step. A `db/bootstrap.sql` (create user, grant, create db, source migrations in order) would save five minutes per fresh environment.

---

## 6. Final note

The unit of work this phase wasn't *"a feature"* — it was *"a feature plus the orchestration pattern that ships it."* Day 1 proved we could mirror SQL → entities → endpoints → UI in one thread. Day 2 proved we can split that across four agents and integrate via review without the operator having to babysit each lane. Day 3 should be the first phase that *starts* with that pattern, not the one that discovers it.
