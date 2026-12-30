# Progress

The handover between sessions. Keep it short and current: update it when a task or phase finishes, when the
user decides something, and before a context reset. History belongs in git and the plans.

## Where we are (2026-12-30)

| Phase (spec §8) | State |
|---|---|
| 0 Foundation | Done |
| 1 Movement and rendering | Done; the user tried it and said everything seems OK |
| 2 Combat (fun gate) | **Next. Not planned yet.** |
| 3–6 | Not started |

- Branch: `phase-1-movement` (contains Phase 0 too). `main` is still the initial commit; nothing merged.
- Order formation preview (ghosts and facing arrows) is built; the user hasn't tried it yet.
- 49 EditMode tests pass. Performance numbers are in `performance.md`.

## Next step

Get the user's review of the Phase 2 plan draft
(`~/.claude/plans/43138920-0bd0-47f6-9f53-e87f72953620-drafts/plan-for-review.md`). Don't start Phase 2 until
they say so; then write the detailed plan in `superpowers/plans/`.

## Decisions

- Architecture proposal approved. Its working assumptions (M1, M3–M5) apply as tunable values.
- M3: friendly squads pass through each other slowly; enemy squads block.
- M2: reference PC is the development machine; weaker setups get tested later.
