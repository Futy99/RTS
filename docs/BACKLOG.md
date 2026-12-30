# Backlog

Things to do later that aren't in the current plan. Remove an item when it ships.

## Formation preview while ordering (requested by the user)

While right-click dragging, show briefly on the ground where the units will stand. Use the common RTS approach
(as in Total War):

- While the button is held: a ghost marker for every soldier at its destination slot, plus a facing arrow,
  updating with the drag.
- After release: the markers stay for about a second and fade. A plain right-click shows them the same way.
- Keep the current meaning of the drag (direction = facing). Dragging to set formation width is a possible
  later addition; ask first.

Notes: client only, no new command. Use the same `OrderLayout` and `Formation.Slot` as the real order, so the
preview can't disagree with it, including narrowing near obstacles (needs `NavGrid` clearance at the target).
Fits before or early in Phase 2.

## Known issues

- Ordering many squads at once finds every path in one tick (up to 113 ms at 2,960 soldiers). Spread it over
  ticks before the large-scale milestone.
- Player builds pace some frames at about 8.3 ms. Cause unknown; our 120 FPS cap is Editor-only and is not in
  the build.
- A squad blocked by enemies keeps its order and stays "moving". Combat should resolve this.
