# Phase 1: Movement and Rendering Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Squads that find their way across a map with a bridge and a gap, controlled with RTS controls, plus evidence that animated soldiers can scale.

**Architecture:** The map is plain data in `RTS.Sim`; paths are found per squad on a clearance grid; soldiers follow formation slots with local separation. The client only reads `IWorldView` and issues commands.

**Spec:** `docs/superpowers/specs/2026-12-30-rts-architecture-design.md` (§4.3, §4.5, §8 Phase 1)

## Global Constraints

- All Phase 0 constraints hold (engine-free Sim, commands only, 20 Hz, no per-tick allocation or LINQ).
- Friendly squads pass through each other at reduced speed; enemy squads block each other (decided by the user).
- One path per squad, never per soldier. No Unity NavMesh.
- Formations here are shapes only: Line, Loose, Wedge, Square. Shield wall and spear wall arrive with combat.
- New state goes into `StateHash`; new commands into `CommandSerializer` and `CommandTests`.
- Numbers (speeds, spacing, slowdown 0.5, cell size 1 m, soldier radius 0.4 m) are placeholders in one `MovementSettings` struct.

## Review Focus

- Order onto water or outside the map: squad goes to the nearest reachable point, never hangs.
- Destination unreachable (enclosed area): no full-map search every tick; path once per order.
- Two friendly squads crossing on the bridge: both get across.
- Squad wider than the gap: narrows, then re-forms; no soldier left behind.
- Drag-select that is really a click (under 6 px), and recalling an empty control group.

---

### Task 1: Map and navigation grid
**Files:** `Sim/Map/MapDefinition.cs`, `Sim/Map/NavGrid.cs`, `Tests/EditMode/NavGridTests.cs`
**Produces:** `MapDefinition(int width, int height, bool[] blocked)`, `static MapDefinition FromRows(params string[] rows)` (`#` blocked, `.` open, first row is north), `static MapDefinition Open(int width, int height)`; `NavGrid(MapDefinition)`, `bool IsWalkable(Vector2)`, `float Clearance(Vector2)`, `Vector2 NearestWalkable(Vector2)`. World origin is the map centre. `Simulation(uint seed, MapDefinition map)`.

- [x] Tests: `FromRows_OrientsNorthUp`, `Clearance_GrowsAwayFromWalls`, `OutsideMap_NotWalkable`, `NearestWalkable_FromWater_ReturnsShore`
- [x] See them fail, implement, see them pass, commit

### Task 2: Pathfinding
**Files:** `Sim/Movement/Pathfinder.cs`, `Tests/EditMode/PathfinderTests.cs`
**Produces:** `bool Pathfinder.Find(Vector2 from, Vector2 to, float preferredClearance, List<Vector2> path)`; returns false and ends at the closest reachable point when `to` is unreachable. A* over 8 neighbours without corner cutting, extra cost below `preferredClearance`, stable tie-break, then line-of-sight smoothing.

- [x] Tests: `Find_CrossesBridge`, `Find_NoCornerCutting`, `Find_PrefersWideRoute`, `Find_Unreachable_EndsNearest`, `Find_SameInput_SamePath`
- [x] See them fail, implement, pass, commit

### Task 3: Formations and squad movement
**Files:** `Sim/Movement/Formation.cs`, `Sim/Movement/SquadMovement.cs`, `Sim/Commands.cs`, `Sim/CommandSerializer.cs`, `Sim/IWorldView.cs`, tests
**Produces:** `enum FormationType { Line, Loose, Wedge, Square }`; `static Vector2 Formation.Slot(FormationType, int index, int count, int maxColumns, float spacing)`; `MoveSquadCommand(..., Vector2? facing = null)`; `SetFormationCommand(PlayerId, SquadId, FormationType)`; `SquadState.Formation`; `IWorldView.PathLength(int squad)`, `PathPoint(int squad, int i)`.
The anchor follows the path, faces its direction of travel, and takes the ordered facing on arrival. `maxColumns` comes from the clearance at the anchor. The anchor slows when soldiers lag.

- [x] Tests: `Slot_NoTwoSoldiersShare` (every type, counts 1–60), `Slot_RespectsMaxColumns`, `Move_ArrivesWithOrderedFacing`, `SetFormation_UnknownValue_Rejected`
- [x] See them fail, implement, pass, commit

### Task 4: Soldier movement and blocking
**Files:** `Sim/Movement/SpatialHash.cs`, `Sim/Movement/SoldierMovement.cs`, `Tests/EditMode/CrossingTests.cs`
Separation within a squad and against enemies, none between friendly squads. Soldiers never enter blocked cells. A soldier without line of sight to its slot follows the anchor's breadcrumb trail. Friendly overlap halves squad speed; enemy soldiers ahead stop the anchor.

- [x] Tests on a bridge-and-gap map: `Bridge_TwoFriendlySquadsCross_NoneStuckAfter30s` (seeds 1–20: every soldier within 3 m of its slot), `Gap_WideSquad_NarrowsAndReforms`, `Soldiers_NeverInBlockedCell` (checked every tick), `EnemySquads_Block`, `FriendlySquads_SlowWhilePassing`
- [x] See them fail, implement, pass, commit

### Task 5: Test map in Unity
**Files:** `Content/MapAsset.cs` (new `RTS.Content` assembly: size plus blocked rectangles, `MapDefinition ToDefinition()`), `Client/MapView.cs`, `App/MatchRunner.cs`, `Data/TestMap.asset`, `Scenes/Battle.unity`
A 128 × 128 m map with a river, one bridge and one narrow gap. The scene's view is built from the same data the simulation uses.

- [x] Implement, enter Play Mode, order a squad across, capture and inspect the Game view, commit

### Task 6: Selection and orders
**Files:** `Client/Selection.cs`, `Client/OrderLayout.cs`, `Client/SquadOrders.cs`, `Client/SelectionBox.cs`, `Tests/EditMode/ClientLogicTests.cs`
**Produces:** `Selection` (set, add with Shift, `Assign(int group)`, `Recall(int group)`); `OrderLayout.Destinations(Vector2 target, Vector2 facing, IReadOnlyList<float> widths, List<Vector2> result)`.
Left click or drag selects; right click moves; right drag also sets facing; Ctrl+1–9 assigns, 1–9 recalls; Z/X/C/V choose Line/Loose/Wedge/Square.

- [x] Tests: `Recall_EmptyGroup_KeepsSelection`, `Destinations_SquadsDoNotOverlap`, `Destinations_SingleSquad_IsTarget`
- [x] See them fail, implement, pass, try in Play Mode, commit

### Task 7: Performance measurement
**Files:** `DevTools/PerfOverlay.cs` (new `RTS.DevTools` assembly), `App/MatchRunner.cs`
Overlay shows frame and tick time (p95 over 60 s), tick number, and toggles path and slot drawing. A scripted run orders all squads about and writes the p95 values to a file.

- [x] Player build (not Editor), run 200 soldiers: p95 frame ≤ 16.6 ms and p95 tick ≤ 4 ms. Record results and PC specs in `docs/performance.md`; commit

### Task 8: Animation spike (throwaway)
**Files:** `Assets/_Spike/VertexAnimation/`
A generated low-poly soldier (300–600 triangles) with a synthetic walk cycle baked to a texture, drawn instanced by a URP shader.

- [x] Measure 1,000 and 3,000 instances in a player build; record frame times and what the result means for buying character art in `docs/performance.md`; commit
- [ ] Ask the user to try the controls and approve Phase 1
