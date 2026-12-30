# Progress

The handover between sessions. Keep it short and current: update it when a task or phase finishes, when the
user decides something, and before a context reset. History belongs in git and the plans.

## Where we are (2026-12-30)

| Phase (spec §8) | State |
|---|---|
| 0 Foundation | Done |
| 1 Movement and rendering | Done; the user tried it and said everything seems OK |
| 2 Combat (fun gate) | Done; the user accepted it "for now" and said to go on |
| 3 MVP skirmish | Built. The user played it: "a start", not entertaining yet; keep building systems |
| 4–6 | Not started |

- Branch: `phase-3-skirmish` (contains Phases 0–2). `main` is still the initial commit; nothing merged.
- 90 EditMode tests pass. Performance is in `performance.md`.
- A match: build a barracks, recruit, destroy the enemy main building. 2.4 min to beat an idle player; 3–8 min
  between two computer players.
- Playtest build: `Builds/RTS-playtest.zip` (not in git; rebuild after changes).
- No independent code review of Phases 2 or 3 (self-review only).

## Next step

**Continue Phase 4 slice 1, step 1 from task 3** of `superpowers/plans/2026-12-30-phase-4-step-1-building.md`, on
branch `phase-4-building` (tasks 0–2 committed: builder crews, construction by builders; 104 tests passed).
Design: `superpowers/specs/2026-12-30-economy-logistics-design.md`. Step 2 (roads, trade wagons) needs its own plan.
The user chose to run it in one session, without subagents (so the final review is a self-review).

- **First:** the Editor was frozen by a test loop when the session paused; it needs a restart. Then run all
  EditMode tests: one test helper changed after the last green run (`ConstructionTests.TicksToFinish`).
- **The game is half-way:** foundations can be placed but the player has no way to send builders until task 5.
  The computer opponent already can. `Builds/` still holds the older, complete build.
- Ledger and test script: `.superpowers/sdd/2026-12-30-phase-4-step-1-building/` (`t.sh [filter]` compiles and
  tests; git-ignored).
- `ProjectSettings/ProjectSettings.asset` and `Packages/com.unity.dedicated-server` show as changed; not from
  this work, left uncommitted.
- A test must never loop without a limit: it freezes the open Editor.
- The two-process replication spike (throwaway, end of Phase 3 in spec §8) is still not done.

## Decisions



- 2026-12-30: Phase 4 in three slices; slice 1 in two steps (building, then trade). Wagons are their own entity.
- 2026-12-30: build the basic systems first, then improve unit behaviour and feel one item at a time (`BACKLOG.md`).
- Architecture proposal approved. Its working assumptions (M1, M3–M5) apply as tunable values.
- M3: friendly squads pass through each other slowly; enemy squads block.
- M2: reference PC is the development machine; weaker setups get tested later.
- Phase 2 plan approved with its proposed calls (squad sizes, swordsmen, move breaks off, flank bonus).

## Calls made while building, for the user to confirm

- The Phase 3 placeholders (table in `superpowers/plans/2026-12-30-phase-3-skirmish.md`): M6 destroy the main
  building to win, M7 4 Supply/s and 300 to start, M8 no workers for construction.
- Matches use `SkirmishMap` (rotationally symmetric). The older `TestMap` gave one side a large edge.
- "Archers beat spearmen" is tested as archers behind a spear screen beating equal-cost spears, not head-on.
- Squads all decide on the same tick; staggering them favoured one side in mirror fights.
