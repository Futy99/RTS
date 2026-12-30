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
| 4 Economy and logistics | Slice 1, step 1 (builders, outposts, depots) built; the user has not tried it |
| 5–6 | Not started |

- Branch: `phase-4-building` (contains Phases 0–3). `main` is still the initial commit; nothing merged.
- 122 EditMode tests pass. Performance and match lengths are in `performance.md`.
- A match: builders put up a barracks, outposts and depots; recruit; destroy the enemy main building. Keys: `Q`
  barracks, `E` outpost, `I` depot, `O` builders, right click a foundation with builders to work on it.
  Computer against computer: 4–9 min.
- Playtest build: `Builds/RTS-playtest.zip` (not in git; rebuild after changes).
- No independent code review of Phases 2–4 (self-review only).

## Next step

**The user tries step 1.** Then write the plan for step 2 (roads and trade wagons) from
`superpowers/specs/2026-12-30-economy-logistics-design.md`. They ran step 1 in one session, without subagents.

- `ProjectSettings/ProjectSettings.asset` and `ProjectSettings/Packages/com.unity.dedicated-server` show as
  changed; not from this work, left uncommitted.
- A test must never loop without a limit: it freezes the open Editor.
- The two-process replication spike (throwaway, end of Phase 3 in spec §8) is still not done.

## Decisions



- 2026-12-30: Phase 4 in three slices; slice 1 in two steps (building, then trade). Wagons are their own entity.
- 2026-12-30: build the basic systems first, then improve unit behaviour and feel one item at a time (`BACKLOG.md`).
- 2026-12-30: no computer-against-computer win rates or match lengths until the MVP is functionally complete.
- Architecture proposal approved. Its working assumptions (M1, M3–M5) apply as tunable values.
- M3: friendly squads pass through each other slowly; enemy squads block.
- M2: reference PC is the development machine; weaker setups get tested later.
- Phase 2 plan approved with its proposed calls (squad sizes, swordsmen, move breaks off, flank bonus).

## Calls made while building, for the user to confirm

- The Phase 3 placeholders (table in `superpowers/plans/2026-12-30-phase-3-skirmish.md`): M6 destroy the main
  building to win, M7 4 Supply/s and 300 to start. (M8, construction without workers, is replaced by builder crews.)
- Matches use `SkirmishMap` (rotationally symmetric). The older `TestMap` gave one side a large edge.
- "Archers beat spearmen" is tested as archers behind a spear screen beating equal-cost spears, not head-on.
- Squads all decide on the same tick; staggering them favoured one side in mirror fights.
- Step 1: depot sites at (±16,±36), (±35,∓15), (±32,±10); only a depot may be built on or beside a site.
- Step 1: the computer opponent expands only on its own half, and saves for it once it has two squads.
