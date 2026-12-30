# Phase 3: MVP skirmish

**Goal:** a full 1v1 match from start to victory: Supply, a barracks, recruitment, a computer opponent that plays
the same game, and one victory condition.
**Spec:** architecture spec §8 (Phase 3), GDD §16.
**Branch:** `phase-3-skirmish`.

## Calls (all placeholders, data-driven; change any)

| Topic | Call |
|---|---|
| Victory (M6) | Destroy the enemy main building. No rebuilding until Phase 4 |
| Income (M7) | Main building pays 4 Supply/s; start with 300 |
| Construction (M8) | Supply and time, no workers. Only the barracks can be built |
| Where to build | Within 22 m of your main building, on free ground with a 1 m margin |
| Recruitment | One barracks recruits all four types; queue of 5; full squads only; no cancel |
| Buildings | Main 6x6 m, 4000 health. Barracks 4x4 m, 1200 health, cost 200, 20 s |
| Damage to buildings | Melee hits them when in reach; archers shoot them for a quarter; no building shoots back |
| Start | Main building, one spearman and one swordsman squad |

## Tasks

1. **Economy and buildings** (`Sim/Economy/`): `EconomyRules`, `BuildingData`, Supply, `SpawnBuildingCommand`
   (match setup), `PlaceBuildingCommand`, footprints block the `NavGrid`, construction time, `IWorldView`
   additions (`BuildingCount`, `Building(i)`, `Supply(player)`, `CanPlace`, `Winner`).
   Tests `EconomyTests`: income, placement rules, construction time, paths go round, hash and serialization.
2. **Recruitment:** `RecruitCommand`, training queue, squad appears on the barracks' side facing the middle.
   Tests: cost, queue limit, not before built, squad appears after its train time.
3. **Attacking buildings and victory:** `AttackBuildingCommand`, soldiers crowd the walls, arrows, destruction
   frees the ground, winner. Tests `SiegeTests`.
4. **Opponent:** `SkirmishOpponent` replaces `SimpleOpponent`: builds, recruits counters, defends, attacks.
   Tests: no rejected commands; beats an idle player in 20 of 20 matches.
5. **Client and app:** building view, Supply panel with buttons and keys (Q barracks; R T Y U recruit),
   right-click attack on buildings, match setup, Victory/Defeat.
6. **Verify:** simulated-input run, Play Mode match without console errors, match length recorded, build and
   200-soldier benchmark, docs.

## Not in this phase

Outposts, workers, wagons, walls, fog (Phase 4). Rally points, cancelling recruitment (backlog).
The two-process replication spike comes after the match has been played.
