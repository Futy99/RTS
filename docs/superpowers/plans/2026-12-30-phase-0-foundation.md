# Phase 0: Foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** A headless, testable simulation driven by commands, plus a minimal scene that shows it running in Unity.

**Architecture:** `RTS.Sim` is engine-free and owns all state. `RTS.Client` draws it and turns input into commands. `RTS.App` runs the fixed tick and wires the two.

**Tech Stack:** Unity 6000.7.1f1, URP, Input System, Unity Test Framework (NUnit), Unity pipeline CLI.

**Spec:** `docs/superpowers/specs/2026-12-30-rts-architecture-design.md`

## Global Constraints

- `RTS.Sim`: `noEngineReferences: true`, `System.Numerics.Vector2`, no mutable statics, no unseeded randomness, no wall clock, no allocation or LINQ per tick.
- Fixed tick 20 Hz. Camera never affects the simulation.
- One GameObject per soldier is forbidden; soldiers are drawn instanced.
- Create only assemblies that have code now (no AI, Content, DevTools yet).
- The preview's straight-line movement and input are a pulled-forward slice of Phase 1, not its finished design.

## Review Focus

- NaN/infinite position in a command: rejected, state unchanged.
- Command for a missing squad or another player's squad: rejected.
- Move order to the squad's current position: no NaN, facing kept.
- Spawn count of 0, negative or huge: rejected (valid range 1–500).
- Long frame hitch: at most 5 catch-up ticks per frame (checked by inspection, `MatchRunner`).

---

### Task 1: Assemblies and simulation core (test first)

**Files:** `Assets/_Game/Scripts/Sim/` (`RTS.Sim.asmdef`, `Ids.cs`, `Commands.cs`, `CommandSerializer.cs`, `SimRandom.cs`, `IWorldView.cs`, `Simulation.cs`), `Assets/_Game/Tests/EditMode/` (`RTS.Tests.EditMode.asmdef`, `SimulationTests.cs`, `CommandTests.cs`)

**Produces:**
- `readonly struct PlayerId(byte Value)`, `readonly struct SquadId(int Value)`
- `abstract class Command { PlayerId Player }`; `SpawnSquadCommand(PlayerId, Vector2 position, Vector2 facing, int count)`; `MoveSquadCommand(PlayerId, SquadId, Vector2 destination)`
- `static CommandSerializer.Serialize(Command): byte[]`, `Deserialize(byte[]): Command`
- `Simulation(uint seed) : IWorldView`, `Enqueue(Command)`, `Step()`, `ulong StateHash()`, `int RejectedCommands`
- `IWorldView { int Tick; int SoldierCount; int SquadCount; Vector2 SoldierPosition(int); SquadState Squad(int) }`

- [x] Write tests: 10,000 ticks run; same seed + commands give equal hash; different seed differs; squad reaches destination within 0.1; every `Command` subclass (found by reflection) round-trips; the four Review Focus command cases
- [x] Recompile and confirm it fails because the types are missing
- [x] Implement the files
- [x] `unity command script recompile`, then `unity command test run --mode editor`: all pass

### Task 2: Visible preview in Unity

**Files:** `Assets/_Game/Scripts/Client/` (`RTS.Client.asmdef`, `SoldierRenderer.cs`, `RtsCamera.cs`, `SquadOrders.cs`), `Assets/_Game/Scripts/App/` (`RTS.App.asmdef`, `MatchRunner.cs`), `Assets/_Game/Art/` (two instanced materials, ground material), `Assets/_Game/Scenes/Battle.unity`

**Consumes:** Task 1.
**Produces:** `SoldierRenderer.Capture(IWorldView)`, `Draw(IWorldView, float alpha)`; `SquadOrders.Poll(IWorldView, PlayerId, Action<Command>)`

- [x] Implement: 2 players × 5 squads × 20 soldiers; left-click selects a squad, right-click moves it; WASD pans, wheel zooms
- [x] Recompile; build the scene through the pipeline; add it to Build Settings
- [x] Enter Play Mode; confirm the tick advances, 200 soldiers exist, a move command moves a squad, console has no errors; capture the Game view and look at it
