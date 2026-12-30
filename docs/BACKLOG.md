# Backlog

Things to do later that aren't in the current plan. Remove an item when it ships.

## Known issues

- Ordering many squads at once finds every path in one tick (up to 113 ms at 2,960 soldiers). Spread it over
  ticks before the large-scale milestone.
- Player builds pace some frames at about 8.3 ms. Cause unknown; our 120 FPS cap is Editor-only and is not in
  the build.
- A squad blocked by enemies keeps its order and stays "moving". Combat should resolve this.
- A squad that stops next to water or a wall narrows to single file, because columns are fitted to the clearance
  at the squad's centre. The column's tail can point into the obstacle, where soldiers bunch up. The order preview
  shows this faithfully.
- Dragging to set formation width is a possible addition to the drag order. Ask first.
