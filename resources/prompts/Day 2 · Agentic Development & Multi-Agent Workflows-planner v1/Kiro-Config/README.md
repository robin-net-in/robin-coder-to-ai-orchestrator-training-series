# Kiro spec — Shopping list (Day 2 feature)

A complete `requirements.md` / `design.md` / `tasks.md` triplet for the Day 2 shopping-list feature. Drop into `.kiro/specs/shopping-list/` of the planner repo and walk it.

## Install

```bash
mkdir -p .kiro/specs/shopping-list
cp 23_kiro_shopping_spec/{requirements,design,tasks}.md .kiro/specs/shopping-list/
```

Then in the Kiro chat panel:

```
Walk .kiro/specs/shopping-list/tasks.md. After each task:
  - show diff
  - run dotnet build (and ng build from T06 onward)
  - check the box
Stop at T06.
```

## What's in each file

| File | Content |
|---|---|
| `requirements.md` | Functional + non-functional requirements, out-of-scope, success criteria, glossary. |
| `design.md` | Architecture diagram (ASCII), schema (mirroring `002_add_shopping_lists.sql`), endpoint table, DTOs, web component plan, security checklist (Day 4), test plan, risks. |
| `tasks.md` | 12 numbered tasks. T01–T06 = v1 build (Day 2 demo). T07–T12 = Day 3 / Day 4 / Day 5 hardening. |

## Why three files

Kiro's three-doc workflow is plan-first by file structure: requirements come before design comes before tasks. The agent walks tasks in order, but each task references the design (which references the requirements). It's the most disciplined version of "plan-first" in the five-tool family.

## Pairs with

- **Trainer playbook D2.5 / D2.6 / D2.7** — how the demos walk this spec.
- **Planner v1+** — the snapshot the agent works against. T01–T06 are already implemented in `08_planner_v1/`; the spec is the artefact that produced them.
- **`.kiro/specs/pantry/`** in `08_planner_v3/` — the Day 4 capstone spec, same pattern.
- **Antigravity equivalent:** `22_antigravity_workspace/` — same lanes, YAML form.
- **Claude Code equivalent:** `21_claude_subagents/` — same lanes, sub-agent Markdown files.

## Customise

- Each file's frontmatter has `inclusion: explicit` — Kiro only loads the spec when it's named. Change to `inclusion: always` if you want it in every Kiro session.
- The design.md endpoints table tracks two columns (Day 2 auth vs Day 4 auth) — adjust as your team's auth timeline shifts.
- T11 (CSV formula injection) is a known follow-up; bump it earlier if your audit surfaces it sooner.
