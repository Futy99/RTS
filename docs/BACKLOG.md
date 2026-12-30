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
