# Antigravity workspace kit — Recipe & Meal Planner

Drop-in `.antigravity/workspace.yaml` for the planner. Mirrors the Claude Code sub-agents kit (`21_claude_subagents/`) — same six lanes (backend, frontend, db, tester, security, reviewer) in Antigravity's native YAML form.

## Install

```bash
mkdir -p .antigravity
cp 22_antigravity_workspace/.antigravity/workspace.yaml .antigravity/
```

Antigravity reads the file on session start. Then in the workspace agent task input:

```
"Run backend, frontend, db agents on shopping-list export.
Reviewer integrates. Plan first."
```

## What's in the file

| Lane | Files owned | Tools | Model | Introduced |
|---|---|---|---|---|
| `backend` | `api/**` (excluding `api/Legacy/**`) | edit / read / bash / search | sonnet | Day 2 |
| `frontend` | `web/**` | edit / read / bash / search | sonnet | Day 2 |
| `db` | `db/migrations/**` | edit / read / bash | sonnet | Day 2 |
| `tester` | `tests/**` | edit / read / bash | sonnet | Day 3 |
| `security` | all files (read-only) | read / bash / search | **opus** | Day 4 |
| `reviewer` | n/a | read / bash / search (**no edit**) | sonnet | Day 2 |

## Notable design decisions

- **Lane file globs are non-overlapping** so two lanes can't edit the same file simultaneously. The reviewer integrates at the boundary.
- **`api/Legacy/`** is excluded from the backend lane — it's the Day 2 refactor target, not a place for new behaviour.
- **Reviewer has no `edit` permission.** This is enforced at the tool level, not just by instruction. If a fix is needed, the reviewer hands back to the relevant lane.
- **Security is read-only across the whole repo.** It can audit anywhere but only the orchestrator can ask it to apply a `[fix now]` item.
- **Hooks** auto-run `dotnet build` / `ng build` pre-commit, the test suite pre-push, and reviewer + security scanner on PR open.

## Pairs with

- **Claude Code equivalent:** `21_claude_subagents/` — same lanes, Markdown frontmatter format.
- **Kiro equivalent:** `23_kiro_shopping_spec/` — spec-driven feature workflow.
- **Trainer playbook D2.5** — how the demos invoke these agents.
- **CLAUDE.md** — every lane reads this before any task.

## Customise

Each agent's `instructions:` block is the system prompt. Tighten as your team learns what works:

- If a lane drifts (edits outside its file glob), tighten the file globs or sharpen the instruction.
- If the reviewer is too lenient, add the missed pattern to CLAUDE.md's "Don't" list — the reviewer reads CLAUDE.md and enforces every "Don't".
- The `parallelism.lanes_in_parallel` array decides which lanes can run concurrently. Extend cautiously — concurrent edits to the same file end in tears.
