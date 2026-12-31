# Backlog

Things to do later that aren't in the current plan. Remove an item when it ships.

## Known issues

- Ordering many squads at once finds every path in one tick (up to 113 ms at 2,960 soldiers). Spread it over
  ticks before the large-scale milestone.
- Player builds pace some frames at about 8.3 ms. Cause unknown; our 120 FPS cap is Editor-only and is not in
  the build.
- Dragging to set formation width is a possible addition to the drag order. Ask first.
- Unit types are hard to tell apart by shape at the default zoom; squad labels carry it. Needs better art.
- The placeholder opponent only attacks the best-suited squad: no flanking, holding back or formations.
- A squad under a move order doesn't hit back at enemies beside or behind it.
- Skirmish: rally points, cancelling recruitment or a foundation, choosing which barracks recruits.
- The computer opponent always builds the same way; it doesn't flank, retreat damaged squads or rebuild an army
  before attacking again.
- Buildings are plain blocks; no hit or collapse effects.
- Between two computer players the south side wins most matches (8 of 10 even without resource sites). Find the
  cause before using computer matches to judge balance.
- The computer opponent rebuilds a lost outpost at once, however contested (up to 18 outposts in one match).
- A depot that has lost its range looks the same as a paying one.
- Cavalry the computer opponent sent raiding stays out afterwards instead of coming home.
- A destroyed wagon just vanishes: no wreck or effect.
- A squad already chasing a wagon is slow to catch it: it is no faster than the wagon unless mounted.
- Very large battles still have one-off slow ticks (26 ms at 1,000 soldiers).

## Zones

- Nothing alerts you when a zone is being taken or your points are running low.
- The computer opponent sends one squad per zone and doesn't weigh which zone matters.

## From the user's first playtest (2026-12-30)

- Matches aren't entertaining yet. Come back to how units behave, control and feel once the systems exist.
- Unit health bars and unit experience (XP isn't in the GDD; needs design).
- Proper in-game menus for buildings and units, and a settings menu including graphics.
- Art and effects, after the systems.
- Maps will be generated and much bigger (spec Phase 5); the current map is only a prototype.
