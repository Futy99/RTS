# Progress

The handover between sessions. Keep it short and current: update it when a task or phase finishes, when the
user decides something, and before a context reset. History belongs in git and the plans.

## Where we are (2026-12-31)

| Phase (spec §8) | State |
|---|---|
| 0 Foundation | Done |
| 1 Movement and rendering | Done; the user tried it and said everything seems OK |
| 2 Combat (fun gate) | Done; the user accepted it "for now" and said to go on |
| 3 MVP skirmish | Built. The user played it: "a start", not entertaining yet; keep building systems |
| 4 Economy and logistics | Slice 1 accepted "for now". Slice 2 (zones, Victory Points) built; the user hasn't tried it |
| 5–6 | Not started |

- Everything through Phase 4 slice 2 is merged into local `main`; not pushed: the GitHub repository uses SHA-256 and this one SHA-1.
- 175 EditMode tests pass. Performance is in `performance.md`.
- A match: builders put up a barracks, outposts and depots; buy wagons and recruit; destroy the enemy main
  building. Keys: `Q` barracks, `E` outpost, `I` depot, `O` builders, `P` wagon; right click a foundation with
  builders to work on it, or an enemy wagon to raid it. Three zones on the river crossings: owned ones drain
  the other side's 200 points; move squads in to capture.
- Phase 4 slice 2 had an independent review; Phases 2–3 and slice 1 only self-review.

## Next step

**The user tries slice 2** (spec `superpowers/specs/2026-12-31-zones-victory-points-design.md`). After that,
slice 3: fog of war, towers, walls, gates, more units (brainstorm first).

- `ProjectSettings/Packages/com.unity.dedicated-server` shows as untracked; not from this work, left alone.
- A test must never loop without a limit: it freezes the open Editor.
- The two-process replication spike (throwaway, end of Phase 3 in spec §8) is still not done.

## Decisions

- 2026-12-31: zones give Victory Points only, and stay owned after soldiers leave.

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
- Step 2: a wagon is hit from 1.5 m beyond normal reach and takes a quarter of arrow damage (a volley of 20
  archers would otherwise destroy it at once). Both are in the rules asset.
- Step 2: a squad sent after a wagon shoots it before nearer soldiers; melee squads ride to where it will be.
- Step 2: the computer opponent raids with cavalry when a wagon is more than 20 m from its main building.
