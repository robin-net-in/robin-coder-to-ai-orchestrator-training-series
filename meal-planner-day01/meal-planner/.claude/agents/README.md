# Claude Code sub-agents — Meal Planner kit

Six paste-ready agent definitions for the Recipe & Meal Planner training project. These are the agents the Day 2 / Day 3 / Day 4 demos refer to.

## Files

| Agent | Purpose | Day introduced | Model |
|---|---|---|---|
| `backend.md` | .NET 8 + EF Core + MySQL backend lane | Day 2 (slide 14) | sonnet |
| `frontend.md` | Angular 17 + Material 3 frontend lane | Day 2 (slide 14) | sonnet |
| `db.md` | MySQL 8 schema lane | Day 2 (slide 14) | sonnet |
| `reviewer.md` | Integration + PR review (no editing) | Day 2 (slide 15) | sonnet |
| `tester.md` | xUnit + Playwright + a11y discipline | Day 3 (slide 7) | sonnet |
| `security.md` | Three hats: scanner / red / blue | Day 4 (slide 6) | opus |

## Install

Drop these into `.claude/agents/` of any planner snapshot (v1+):

```bash
mkdir -p .claude/agents
cp 21_claude_subagents/*.md .claude/agents/
```

Then in the Claude Code chat panel:

```
/agents
```

— confirms the agents are loaded.

## Use

```
/agents
> Run backend, frontend, db on shopping-list export.
> Plan first. Reviewer integrates. Stop after PR opens.
```

For Day 3 work:

```
/agents
> tester: write the failing tests for VeganConstraint (4 cases).
> When red, hand to backend for the green pass.
> reviewer: integrate when both lanes report done.
```

For Day 4:

```
/agents
> security (scanner hat): audit the codebase for OWASP-top-10 issues.
> Cap at 8 findings; triage as fix-now / plan / defer / ignore.
```

## Customise

Each file's frontmatter has:

- `name` — the agent handle (used in `/agents` invocations).
- `description` — when to use this agent. Claude Code uses this for routing.
- `tools` — which tool calls the agent can make. Trim narrower if you want a more locked-down agent.
- `model` — `sonnet` (default) or `opus` (for hard reasoning).

The Markdown body is the agent's system prompt. Tighten or relax as your team learns what works in practice. Commit changes; agents evolve like code.

## Pairs with

- **Trainer playbook v4** (Day 2 D2.5 / D2.6, Day 3 D3.1, Day 4 D4.x) — how the demos invoke these agents.
- **Planner v1 / v2 / v3** — the codebase the agents work on. v1+ snapshots ship a `.claude/agents/` folder pre-populated with the matching subset of these files.
- **CLAUDE.md** — every agent reads this before any task. Keep CLAUDE.md tight; the agents will quote it back at you.

## Lane handoff cheat-sheet

```
PLANNER (you / orchestrator)
   │
   ├──▶ backend   ─┐
   ├──▶ frontend  ─┼──▶ reviewer  ─▶  PR  ─▶  human merge
   ├──▶ db        ─┤
   └──▶ tester    ─┘     security audits in parallel (Day 4+)
```

- **Planner role lives with the trainer/orchestrator.** Sub-agents return work; you decide what's next.
- **Reviewer doesn't edit.** If a fix is needed, hand back to the relevant lane.
- **Don't auto-merge.** Human approves the PR.

## Common pitfalls

- **Two lanes editing the same file.** Resolved by the reviewer at integration. Avoid by giving each lane a non-overlapping slice in the plan.
- **Lane drift** (backend produces a frontend file). Re-prompt with stricter scope. If it keeps happening, tighten `description` in the offending agent's frontmatter.
- **Reviewer is too lenient.** Add a CLAUDE.md "Don't" rule for the missed pattern. Reviewer reads CLAUDE.md and enforces every "Don't".
- **Plan-first ignored.** Make the plan-first gate explicit in the orchestrator's prompt: *"Plan only. Don't edit yet."* Hard.
