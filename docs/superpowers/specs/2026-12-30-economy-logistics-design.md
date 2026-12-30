# Phase 4, slice 1: building, outposts and trade

**Status:** waiting for the user's approval. Written 2026-12-30.
**Source:** conversation with the user, `../design.txt` §4–6, and the architecture spec. Lines marked
*(call)* were filled in by Claude, not decided by the user.

## Why

The first playtest was "a start" but not entertaining. The user wants the basic systems in place first, then
to improve feel one item at a time. This slice gives the map places to expand to, things to build and defend,
and an enemy supply line to attack.

## What changes from the GDD and architecture spec

- No workers (GDD §4, M13). Income comes from the main building, resource depots and trade wagons.
- Trade wagons bring Supply in from the map edge, instead of carrying it from resource nodes (GDD §5).
- Outposts can be built anywhere outside enemy range (M10). No capture is needed.
- Builders construct every building (replaces the M8 assumption).
- No stored or raidable stock at outposts (M12). Roads are automatic and wagons stay on them (M11).

## Slices of Phase 4

1. **This one:** building, outposts, depots, roads, trade wagons.
2. Zone capture and Victory Points.
3. Fog of war, towers, walls, gates, more units.

## Step 1: building

**Builder crews** are a squad of 2 with a cart, selected and moved like any squad. They can't attack and can
be killed. You start with one crew and recruit more at the main building.

**Placing:** click a building button, a ghost follows the mouse (for an outpost, with its range circle), click
again to place. Supply is paid on placing. A foundation appears with almost no health.

**Constructing:** order a crew onto your unfinished building. Health and progress rise while it works. A crew
called away leaves the progress as it is. More crews build faster *(call)*. Enemies can attack foundations.

**Where you can build:**
- An outpost: anywhere free that is not inside an enemy's range circle.
- Barracks: inside your main building's or a finished outpost's circle, and outside every enemy circle.
- Only the main building and finished outposts have circles *(call)*.

**Resource sites** are fixed points in the map data, placed symmetrically on the current map.

**Resource depot:** built on a resource site, inside your range. It adds steady income once finished. One per
site. The main building's circle counts as range too *(call)*.

**Losing things:** what is destroyed is lost, with no refund. A depot whose outpost is destroyed stays but
pays nothing until your range covers it again.

## Step 2: trade

**Roads:** at match start each main building has a road to the nearest map edge. A finished outpost *(call)*
adds a road by the shortest passable route to your main road. Roads stay permanently, go around blocked ground
and can't be built on *(call)*. They don't speed up soldiers *(call)*.

**Trade wagons:** bought at the main building or a finished outpost, at most 3 each. They can't be controlled.
A wagon drives from the map edge to its building, pays its load on arrival, drives back empty and repeats
*(call: the return trip)*. The load grows with the road's length, so every wagon earns about the same per minute:
a long road costs nothing extra in income but is more exposed *(call, open: see review note below)*.

**Raiding:** enemy soldiers can be ordered to attack a wagon, and idle ones hit wagons in reach; archers
shoot them *(call)*. Wagons never stop, flee or get blocked. A destroyed wagon loses its load and must be
bought again. If an outpost is destroyed, its wagons are lost *(call)*.

## Computer opponent

Step 1: builds with crews and replaces them, expands to sites with an outpost and depot, attacks enemy
outposts and depots. Step 2: buys and replaces wagons, and raids yours. It plays by the player's rules.

## Placeholder numbers *(all calls, data-driven, to tune)*

| Thing | Cost | Health | Build time | Effect |
|---|---|---|---|---|
| Outpost | 150 | 1500 | 25 s | range 15 m |
| Depot | 150 | 800 | 20 s | +3 Supply/s |
| Barracks | 200 | 1200 | 20 s | as now |
| Builder crew | 75 | low | as other units | |
| Trade wagon | 100 | 200 | at once | about 1.5 Supply/s while unharmed, 4 m/s |

Main building: range 22 m and 4 Supply/s, as now.

**Review note.** On the current map the main building is about 19 m from the edge behind it, so its wagons make
short, well-protected trips. With a fixed load they would be both the safest and by far the most profitable.

## Constraints and non-goals

- Project rules apply: commands only, engine-free simulation, no per-soldier GameObjects, headless tests.
- Not in this slice: capture, Victory Points, fog, towers, walls, repair, cancelling a foundation, road
  upgrades, real art, the final menus, map generation.
- Nothing may depend on the current map: sites are map data and roads are computed.
- Failure even if it works: wagons or builders that need constant attention, or raids that never matter.

## Approaches

**Wagons.** A (chosen by the user): their own simulation entity following a road, never blocked. B: a one-man
squad with automatic orders, reusing combat, but enemy squads would stop it and formation rules don't fit.

**First outpost.** Capturing a site, building anywhere, or both were offered. The user chose building
anywhere, with builders, and no building inside enemy range.

## Done when

- Step 1: a headless test builds an outpost and depot with a crew and sees income rise; placement inside enemy
  range is refused; losing the outpost stops the depot. The computer opponent expands in headless matches.
- Step 2: a destroyed wagon pays nothing; a delivered one pays once; outposts get a connected road on any map
  where a route exists. The computer opponent trades and raids.
- Both: matches finish, tests pass, frame and tick budgets hold at 200+ soldiers, and the user has tried it.

## Left to the builder

Data layout, road-finding, how construction progress is stored, UI layout with the current controls, and the
visuals for ghost, circle, roads, sites and wagons.
