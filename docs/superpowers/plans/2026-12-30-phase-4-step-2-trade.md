# Phase 4 slice 1, step 2: roads and trade wagons

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Tick each `- [ ]` as you go.

**Goal:** main buildings and outposts get roads from the map edge; bought wagons drive them and pay Supply; enemies raid them.
**Architecture:** roads and wagons are simulation state in `RTS.Sim` (`Economy/Roads.cs`, `Economy/Trade.cs`). Wagons are not squads: they follow a fixed polyline and never collide.
**Spec:** `docs/superpowers/specs/2026-12-30-economy-logistics-design.md`, "Step 2: trade".

## Global constraints

- Unity 6000.7.1f1. `RTS.Sim` and `RTS.AI` stay engine-free; state changes only through commands.
- New commands need a `CommandSerializer` case and `CommandTests` sample; new state goes in `StateHash`.
- Wagon: cost 100, health 200, 4 m/s, about 1.5 Supply/s while unharmed, at most 3 per main building or outpost.
- Placeholders not in the spec *(calls)*: a wagon is hit within 1.5 m plus reach; arrows do 0.25 of their damage to it.
- Load = 1.5 x round-trip seconds, so every road earns the same per minute. Test first; commit per task.

## Review focus

- No route to an edge or main road: no road, no wagons, no freeze (task 1).
- A wagon destroyed on the tick it would arrive pays nothing (task 2).
- A very short road must not pay every tick (task 2: length floor of 2 m).
- A road must not make a depot site unbuildable (task 1).
- A squad raiding a wagon that dies goes idle where it is (task 3).

## Task 1: roads

**Files:** create `Sim/Economy/Roads.cs`; modify `Sim/{SimState,IWorldView,Simulation}.cs`, `Sim/Economy/Construction.cs`; test `TradeTests.cs`.
**Produces:** `internal sealed class Road { Vector2[] Points; float Length; Vector2 At(float distance, out Vector2 direction) }`;
`BuildingData.Road` (null without one); `int IWorldView.RoadLength(int building)`, `Vector2 IWorldView.RoadPoint(int building, int index)`, points from the map edge to the building.

- [ ] Tests: `Main_HasRoadToNearestEdge`, `Road_GoesAroundBlockedGround`, `Outpost_GetsRoadOnlyWhenFinished`
  (starts where the main road does), `EnclosedOutpost_HasNoRoad`, `Road_CannotBeBuiltOn`, `Road_LeavesSitesFree`.
- [ ] Dijkstra from the ring of cells around the building: main road to any edge cell; outpost spur to any cell of
  its owner's main road. Cells near walls cost double; cells within 3 m of a site cost 100 more.
- [ ] Commit `feat: route roads to every outpost`.

## Task 2: wagons and income

**Files:** create `Sim/Economy/Trade.cs`; modify `Commands`, `CommandSerializer`, `SimState`, `IWorldView`, `Simulation`,
`Economy/{EconomyRules,Construction}.cs`, the rules asset.
**Produces:** `BuyWagonCommand(PlayerId player, int building)`; `WagonState { PlayerId Owner; int Building; Vector2 Position, Facing; float Health, MaxHealth; bool Returning }`; `IWorldView.WagonCount`, `Wagon(int)`, `bool CanBuyWagon(PlayerId, int building)`; destroyed wagons keep their row.

- [ ] Tests: `BuyWagon_ChargesAndStartsAtTheEdge`, `BuyWagon_Refused` (barracks, unfinished, enemy's, fourth,
  too poor, no road), `Delivery_PaysOncePerRoundTrip`, `LongAndShortRoads_EarnTheSame`, `ShortRoad_DoesNotPayEveryTick`,
  `DestroyedBuilding_LosesItsWagons`, `RulesAsset_HasWagonNumbers`.
- [ ] Commit `feat: add trade wagons earning supply`.

## Task 3: raiding

**Files:** modify `Commands`, `CommandSerializer`, `SimState`, `IWorldView`, `Simulation`, `Combat/{Engagement,Siege,Archery}.cs`, `Economy/Trade.cs`; test `RaidTests.cs`.
**Produces:** `AttackWagonCommand(PlayerId player, SquadId squad, int wagon)`; `SquadState.TargetWagon` (-1 if none).

- [ ] Tests: `OrderedSquad_DestroysWagon`, `IdleSoldiers_HitPassingWagon`, `Archers_ShootWagons`,
  `Builders_And_MarchingSquads_LeaveWagons`, `Raid_EndsWhenWagonDies`, `DeadWagon_PaysNothing`, `Raid_Refused`
  (builders, own wagon, dead wagon).
- [ ] Melee squads aim where the wagon will be, not where it is (they are no faster than it). Soldiers prefer
  soldiers, then wagons, then buildings. Wagon damage lands before wagons move and pay.
- [ ] Commit `feat: let soldiers raid trade wagons`.

## Task 4: what you see and click

**Files:** create `Client/TradeView.cs`; modify `Client/{BuildingView,CommandPanel,SquadOrders,BattleHud}.cs`, `App/MatchRunner.cs`.

- [ ] Roads drawn on the ground; wagons as carts, with cargo only when loaded, moving smoothly between ticks.
- [ ] `P` or the button buys a wagon where the fewest are. Right click on an enemy wagon sends `AttackWagonCommand`.
  Labels: wagons per building (n/3), health of damaged wagons.
- [ ] Check in Play Mode with a screenshot. Commit `feat: show roads and trade wagons`.

## Task 5: the computer opponent trades and raids

**Files:** `AI/SkirmishOpponent.cs`, `OpponentTests.cs`.

- [ ] Tests: `Opponent_BuysAndReplacesWagons`, `Opponent_RaidsExposedWagon`; the 20 of 20 win still holds.
- [ ] Buys once it has two squads and nothing to save for. Cavalry raids wagons more than 20 m from their main
  building; on the attack, any squad raids wagons within reach. Commit `feat: teach opponent to use wagons`.

## Task 6: verify and hand over

- [ ] All tests, console clean, build, benchmark within budget, playtest zip, `PROGRESS.md`, `CLAUDE.md`,
  `BACKLOG.md`. Commit `feat: hand over trading step`.
