# Phase 4, slice 2: zone capture and Victory Points

**Status:** written from the conversation, waiting for the user's approval.
**Source:** conversation with the user, `../design.txt` §7 and the architecture spec §4.4. Lines marked
*(call)* were filled in by Claude; the other numbers are placeholders the user saw and let stand.

## Why

The basic systems come first, feel is improved afterwards. Zones give armies somewhere they have to meet and
a way to win besides destroying the main building.

## What the user chose

- Zones give Victory Points only: no Supply and no building range. Outposts and depots remain the economy.
- A captured zone stays yours until the enemy takes it, with or without soldiers in it.

## Rules

**Zones** are circles in the map data. A zone is neutral or owned by one player.

**Capturing** *(all numbers adjustable)*
- Soldiers of one side inside the circle and no enemy inside: progress rises. 20 s takes a neutral zone.
- The number of soldiers or squads makes no difference to speed.
- Soldiers of both sides inside: progress freezes.
- An enemy zone is first neutralised (20 s, its drain stops at the end of that), then captured (20 s).
- Builders and wagons neither capture nor contest *(call)*.
- If the capturing side leaves before finishing, progress runs back to where it was, at the same speed
  *(call)*. An owner's soldiers alone in their zone restore it the same way *(call)*.
- Nothing can be built inside a zone *(call)*.

**Victory Points**
- Each player starts with 200.
- Each zone you own takes 1 point from your opponent every 3 s. Both sides drain at once; nothing cancels.
- At 0 you lose. Destroying the enemy main building also still wins *(both active at once, GDD §18.7 stays
  open)*.
- If both would reach 0 on the same tick, both stay at 0 and the first to own more zones wins *(call)*.

With all three zones, a match ends about 3½ minutes after the third is taken.

## Map

The skirmish map gets a third crossing in the middle of the river, and a zone of radius 8 m *(call)* on each of
the three crossings. The layout stays rotationally symmetric. Depot sites stay where they are *(call)*.

## What the player sees

- Each zone's circle on the ground, coloured neutral or by owner, with capture progress and a contested state.
- Both players' points and the number of zones each owns, always on screen.
- Zones can't be selected; you capture by moving squads into them with the existing orders.

## Computer opponent

It sends squads to take neutral zones, retakes its opponent's, and defends one being taken when it has a squad
free. It still attacks buildings and raids wagons. It gets the same information and commands as the player, and
doesn't have to be clever in this slice.

## Approaches

**A. Zones as map data plus a territory system in the simulation (chosen).** Capture and drain are simulation
state, tested headless; the client only draws them.

**B. A zone as a neutral building that is attacked and taken over.** Reuses building code, but stalling capture
by presence doesn't fit a thing with health, so the capture rules would be written anyway.

Claude proposed A as the only sensible one and the user approved going ahead.

## Constraints and non-goals

- Project rules apply: commands only, engine-free simulation, new state in `Simulation.StateHash`, numbers in
  data assets.
- Zones and their positions are map data; nothing may assume three zones or this map.
- Not in this slice: income or building zones, special-location effects, fog, teams, selectable victory modes,
  alerts and sounds, a minimap, computer-against-computer win rates.
- Failure even if it works: zones that can be ignored, or a match decided before the player notices the points.

## Done when

- Headless tests: a squad alone captures in the set time, two squads no faster; an enemy freezes it; taking an
  owned zone passes through neutral; the owner keeps it after leaving; drain matches the rate; 0 points ends
  the match.
- The computer opponent captures zones and wins by points against an idle player.
- Existing tests pass, budgets hold at 200+ soldiers, and the user has tried it.

## Left to the builder

Data layout, how progress and drain are counted in ticks, how the circles and HUD are drawn, and where the
opponent's zone decisions sit among its existing ones.
