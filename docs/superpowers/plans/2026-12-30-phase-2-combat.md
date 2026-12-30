# Phase 2 Combat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox syntax.

**Goal:** a 100 vs 100 battle that the user and two others want to play again.

**Architecture:** all combat lives in `RTS.Sim` behind commands, with unit numbers in `CombatRules`. Soldiers keep
their array index for life (the dead stay as dead rows) and each living one has a slot rank in its squad. The
opponent is a separate engine-free `RTS.AI` assembly that only reads `IWorldView` and issues commands.

**Spec:** `docs/superpowers/specs/2026-12-30-rts-architecture-design.md` (§4.2, §4.3, §8 Phase 2), GDD §8-9.

## Global Constraints
- Sim and AI: no `UnityEngine`, no wall clock, no unseeded randomness, no mutable statics, stable iteration order.
- No allocations or LINQ in per-tick or per-frame loops. New state goes in `StateHash`; new commands in
  `CommandSerializer` and `CommandTests`.
- 20 Hz tick. Every number is a placeholder held in `CombatRules`.
- 200 soldiers: p95 frame <= 16.6 ms, p95 tick <= 4 ms in a player build.
- No morale, split/merge, terrain bonuses or economy.

## Review Focus
- Orders on dead squads or dead targets (mid-order, mid-flight arrows): ignored or ended, never an exception.
- A whole army dying: selection, HUD, opponent and camera keep working; a winner is shown; restart works.
- Fights next to water or a wall: nobody enters blocked cells, squads do not collapse to single file.
- A squad attacking across water: it goes round by the crossing.
- Pause and time scale: commands given while paused apply on resume, nothing advances while paused.

## Interfaces shared by the tasks
- `enum UnitType : byte { Spearmen, Swordsmen, Archers, Cavalry }`; `enum Stance : byte { Defend, Aggressive, Hold }`
- `CombatRules { UnitDefinition[] Units; UnitDefinition this[UnitType]; ... }`; `new Simulation(seed, map, rules = null)`
- `SpawnSquadCommand(player, position, facing, count, UnitType type = Spearmen)`
- `AttackSquadCommand(player, squad, target)`; `SetStanceCommand(player, squad, stance)`
- `SquadState` adds `Type, Stance, Alive, Target (int, -1 none), Post, Moving, Fighting`
- `IWorldView` adds `bool Alive(i)`, `float Health(i)`, `int SquadOfSoldier(i)`, `IReadOnlyList<SimEvent> Events`
- `FormationType` adds `ShieldWall, SpearWall`
- `RTS.AI.SimpleOpponent(PlayerId).Think(IWorldView, Action<Command>)`

## Tasks
Each task: write the named tests, watch them fail, implement, run all EditMode tests, commit.

### Task 1: Units, health and death
- [ ] Tests: `Spawn_UsesUnitHealth`, `Damage_AtZeroHealth_SoldierDiesAndSquadClosesRanks` (living soldiers hold
      ranks 0..Alive-1), `Dead_Squad_RejectsOrders`
- [ ] `Sim/Units/*`, dead rows in `SimState`, `Damage` resolution with a `Died` event

### Task 2: Melee, attack orders and narrowing
- [ ] Tests: `Melee_AdjacentEnemies_LoseHealthAndDie`, `Attack_ApproachesAndEngages`, `Attack_TargetWiped_Ends`,
      `Attack_AcrossWater_GoesRound`, `Move_OutOfMelee_Disengages`, `Flank_HitsHarder`,
      `Order_BesideWater_DoesNotCollapseToColumn`
- [ ] `Sim/Combat/Melee.cs`, `Sim/Combat/Engagement.cs`, `SquadRoute.Layout` (width measured across the facing)

### Task 3: Stances and leash
- [ ] Tests: `Hold_DoesNotChase`, `Defend_ChasesWithinLeashAndReturns`, `Aggressive_ChasesFurther`,
      `Stance_NeverLeavesLeash` (every tick)
- [ ] `SetStanceCommand`, post = last ordered destination

### Task 4: Archers
- [ ] Tests: `Volley_DamagesAfterTravelDelay`, `Volley_NeverHitsFriends`, `Archers_HoldAtRange`
- [ ] `Sim/Combat/Archery.cs`, `Volley` event

### Task 5: Cavalry charge
- [ ] Tests: `Charge_AddsDamage`, `Charge_IntoBracedSpears_Cancelled`
- [ ] squad momentum in `SquadMovement`, used by `Melee`

### Task 6: Shield and spear wall
- [ ] Tests: `ShieldWall_ReducesArrowDamage`, `Wall_WrongUnit_Rejected`, `SpearWall_FlankIsWeak`, `Wall_IsSlower`
- [ ] formation modifiers

### Task 7: Simple opponent
- [ ] Tests: `Opponent_AttacksAfterDelay`, `Opponent_OnlyCommandsOwnSquads`, `Opponent_BeatsIdlePlayer`
- [ ] `AI/SimpleOpponent.cs` and asmdef

### Task 8: Battle presentation, controls and tools
- [ ] Unit shapes, corpses, arrows, strike lunge; right-click enemy attacks; stance and wall keys; HUD with
      winner; pause, time scale, restart, spawn, target overlay; 104 vs 104 armies
- [ ] Verify in Play Mode with screenshots

### Task 9: Balance, performance and build
- [ ] Tests: `Mirror_WinsRoughlyEvenly` (45-55% over 200 seeds, each type), `Counter_WinsAtEqualCost` (>= 70%:
      Spear>Cavalry, Sword>Spear, Cavalry>Archers, Cavalry>Sword, Archers>Spear)
- [ ] Tune `CombatRules`; Windows build; benchmark at 200 soldiers; update `performance.md`, `PROGRESS.md`
