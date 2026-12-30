# Phase 4 slice 1, step 1: builders, outposts and depots

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Tick each `- [ ]` as you go.

**Goal:** builder crews construct every building, outposts open build areas, depots on resource sites add income.
**Architecture:** all state and rules in `RTS.Sim`, driven by commands. Builders are an ordinary squad type.
**Spec:** `docs/superpowers/specs/2026-12-30-economy-logistics-design.md` (approved 2026-12-30). Trade is step 2.

## Global constraints

- Unity 6000.7.1f1. `RTS.Sim` and `RTS.AI` stay engine-free; state changes only through commands.
- A new command needs a `CommandSerializer` case and a `CommandTests` sample; new state goes in `StateHash`.
- `Data/CombatRules.asset` overrides code defaults: add every new unit and building entry to it too.
- Values: outpost cost 150, health 1500, 25 s, radius 15. Depot 150, 800, 20 s, +3 Supply/s. Barracks as now.
  Builder crew: 2 soldiers, cost 75, health 60, damage 0, trains in 10 s. Main radius 22, income 4/s.
- Outpost and depot footprints are 4 m. Test first, then code; commit after each task.

## Review focus

- Foundation destroyed while a crew builds it: the crew goes idle (test in task 2).
- Foundation the crew can't reach: no progress, no freeze (task 2).
- An outpost finishing near an enemy's existing building leaves that building standing (task 3).
- The rules asset lacks a new entry: a test loads the asset and checks every type (tasks 1, 3, 4).
- Two depots ordered on one site in the same tick: the second is refused and not charged (task 4).

## Task 0: record the approval

- [x] In the spec: status approved, remove "open" from the wagon-income call. Copy this plan to
  `docs/superpowers/plans/2026-12-30-phase-4-step-1-building.md`, point `PROGRESS.md` at it.
  Commit `feat: approve design and plan building`.

## Task 1: builder crews

**Files:** `Sim/Units/{UnitType,CombatRules}.cs`, `Sim/Economy/{Production,MatchSetup}.cs`, `Sim/Simulation.cs`,
`Sim/Combat/{Engagement,Melee}.cs`, `AI/SkirmishOpponent.cs`, `Client/{UnitMeshes,BattleHud,CommandPanel}.cs`,
the rules asset; test `Tests/EditMode/BuilderTests.cs`.
**Produces:** `UnitType.Builders` (after `Cavalry`).

- [x] Tests: `Opening_GivesEachPlayerOneCrew` (2 alive); `Recruit_MainBuildingTrainsOnlyBuilders`;
  `Recruit_BarracksRefusesBuilders`; `Builders_NeverAttackOrChase` (enemy beside them keeps full health, crew
  stays put); `Builders_RefuseAttackOrders`; `RulesAsset_HasEveryUnitType`.
- [x] Widen the `> UnitType.Cavalry` checks; the AI's `stackalloc int[4]` must take five, and it must not count
  builders as army or as a threat. Placeholder mesh with a small cart. Recruit key `O`.
- [x] All EditMode tests pass. Commit `feat: add recruitable builder squad type`.

## Task 2: construction by builders

**Files:** `Sim/{Commands,CommandSerializer,SimState,IWorldView,Simulation}.cs`,
`Sim/Economy/{Construction,Production}.cs`, `Sim/Combat/Engagement.cs`, `AI/SkirmishOpponent.cs`,
`EconomyTests.cs`, `CommandTests.cs`, `BuilderTests.cs`.
**Produces:** `BuildCommand(PlayerId player, SquadId squad, int building)`; `BuildingData.Progress` (0 to 1,
replaces `BuildTicksLeft`); `SquadState.TargetBuilding` also reports the building being built.

- [x] Tests: `Foundation_StartsAtOneHealthAndStaysUnbuilt` (no crew, 60 s later still 0 progress);
  `Crew_BuildsInBuildSeconds` (from arrival, health reaches max); `TwoCrews_BuildTwiceAsFast`;
  `CrewCalledAway_KeepsProgress`; `Damage_SurvivesFurtherBuilding`; `Build_RefusesWrongTargets` (not builders,
  enemy, finished, destroyed); `FoundationDestroyed_FreesCrew`; `UnreachableFoundation_DoesNotStall`.
- [x] A crew works when stationary within 3 m of the footprint. Rate is the sum over such crews of
  `alive / squadSize / BuildSeconds`; health rises by `(max - 1) x progress gained`, capped at max.
- [x] The AI sends an idle crew to its unfinished building and recruits a crew when it has none, so
  `OpponentTests` still passes. Commit `feat: make builders construct all buildings`.

## Task 3: outposts and placement rules

**Files:** `Sim/Economy/{BuildingType,EconomyRules,Construction}.cs`, `Sim/Simulation.cs`, the asset;
test `OutpostTests.cs`.
**Produces:** `BuildingType.Outpost`; `float EconomyRules.RadiusOf(BuildingType)` (Main 22, Outpost 15, else 0);
`CanPlace` and `PlaceBuildingCommand` accept Outpost.

- [ ] Tests: `Outpost_CanBePlacedFarFromHome`; `Placement_RefusedInsideEnemyMainOrFinishedOutpost`;
  `UnfinishedOutpost_HasNoRange`; `FinishedOutpost_AllowsBarracks`; `DestroyedOutpost_EndsItsRange`;
  `NewOutpost_LeavesEnemyBuildingsStanding`.
- [ ] "Inside a circle" is measured from the building's centre. The 1 m margin and no-soldiers rules stay.
  Commit `feat: add outposts with build ranges`.

## Task 4: resource sites and depots

**Files:** `Sim/Map/MapDefinition.cs`, `Content/MapAsset.cs`, `Sim/{IWorldView,Simulation}.cs`,
`Sim/Economy/{Construction,Production}.cs`, `Data/SkirmishMap.asset`; test `DepotTests.cs`.
**Produces:** `BuildingType.Depot`; `IReadOnlyList<Vector2> MapDefinition.Sites`; `IWorldView.SiteCount`,
`Vector2 IWorldView.Site(int index)`.

- [ ] Tests: `Depot_SnapsToSiteWithin3m`; `Depot_RefusedOffSiteOrOutOfRange`; `Depot_PaysOnlyWhenBuilt`
  (+3/s over 10 s); `Depot_StopsWithoutRangeAndResumes`; `Site_HoldsOneDepot`; `OtherBuildings_CannotCoverSite`;
  `SkirmishSites_AreSymmetricAndBuildable`.
- [ ] Skirmish sites: (-12,-34), (35,-15), (-30,-5) and their negations; move any that hits blocked ground,
  keeping the symmetry. Commit `feat: add resource sites and depots`.

## Task 5: what you see and click

**Files:** `Client/{CommandPanel,BuildingView,SquadOrders,BattleHud,MapView}.cs`, `App/MatchRunner.cs`.

- [ ] Buttons and keys: `Q` barracks, `E` outpost, `I` depot, `O` builders, then the unit keys as now.
- [ ] Ghost is green or red. Placing an outpost shows its circle; while placing anything, existing own and
  enemy circles show too. The depot ghost snaps to a site. Sites are marked on the ground.
- [ ] Right click on your unfinished building with builders selected sends `BuildCommand`. Labels name the new
  buildings and show build percentage and health.
- [ ] Check in Play Mode: place, build, earn; screenshot it. Commit `feat: add building controls and ghosts`.

## Task 6: the computer opponent expands

**Files:** `AI/SkirmishOpponent.cs`, `Tests/EditMode/OpponentTests.cs`.

- [ ] Tests: `Opponent_BuildsOutpostAndDepot` (within 6 minutes, unopposed); `Opponent_ReplacesLostCrew`;
  `Opponent_AttacksNearbyEnemyOutpost`; the existing 20 of 20 win against an idle player still holds.
- [ ] Order: home depot, barracks, then outpost and depot at the nearest free site. When attacking, the nearest
  enemy outpost or depot comes before the main building. Commit `feat: teach opponent to expand outward`.

## Task 7: verify and hand over

- [ ] All tests pass; console clean; build; benchmark at 200+ soldiers within frame 16.6 ms and tick 4 ms p95.
- [ ] Record match length in `performance.md`; rebuild the playtest zip; update `PROGRESS.md`, `CLAUDE.md`
  (project state) and `BACKLOG.md`. Commit `feat: hand over building step`.
