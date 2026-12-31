# Zone Capture and Victory Points Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Armies capture zones on the map, and owned zones drain the opponent's Victory Points until one side loses.

**Architecture:** Zones are map data. A new `Territory` system in `RTS.Sim` owns capture, drain and the points victory, after the combat systems each tick. The client draws zones and points from `IWorldView`; the computer opponent reads the same view and uses ordinary move and attack commands.

**Tech Stack:** Unity 6000.7.1f1, URP, C#, NUnit EditMode tests, `unity command` against the open Editor.

**Spec:** `docs/superpowers/specs/2026-12-31-zones-victory-points-design.md`

## Global Constraints

- `RTS.Sim` and `RTS.AI` have no engine references; state changes only through commands; no allocations or LINQ per tick.
- New simulation state goes into `Simulation.StateHash`. No new command types are needed.
- Numbers live in data: capture 20 s, neutralise 20 s, 200 points, 1 point per 3 s per owned zone, zone radius 8 m.
- Zones are map data; nothing may assume three zones or this map. A map with no zones plays as before.
- No computer-against-computer win rates or match lengths.
- A test must never loop without a limit: it freezes the open Editor.
- Commits: `feat:` or `fix:` followed by exactly five words, with the attribution line from the session.

## Review Focus

- A match already won: zones and points must stop changing (Task 2).
- A squad wiped out mid-capture: progress runs back, it doesn't stick (Task 1).
- A map with no zones: no points appear and nothing drains (Tasks 1, 5).
- A depot site next to a zone stays buildable on both sides (Task 3).
- The new middle crossing: squads actually path through it (Task 3).

## Running tests

```bash
unity command script recompile </dev/null            # then: unity command script recompile_status until completed
unity command test run --mode editor --filter TerritoryTests </dev/null
```

Add `--caller plugin --skill unity-pipeline`. Expected before implementing: compile errors or failures; after: all pass. Each task ends with the whole EditMode suite passing.

---

### Task 1: Zones and capture

**Files:**
- Create: `Assets/_Game/Scripts/Sim/Territory/ZoneDefinition.cs`, `TerritoryRules.cs`, `Territory.cs`
- Modify: `Sim/Map/MapDefinition.cs`, `Content/MapAsset.cs`, `Sim/Units/CombatRules.cs`, `Sim/SimState.cs`, `Sim/IWorldView.cs`, `Sim/Simulation.cs`
- Test: `Assets/_Game/Tests/EditMode/TerritoryTests.cs`

**Interfaces (Produces):**
- `readonly struct ZoneDefinition(Vector2 centre, float radius)` with `Centre`, `Radius`.
- `MapDefinition(int width, int height, bool[] blocked, Vector2[] sites = null, ZoneDefinition[] zones = null)`, `IReadOnlyList<ZoneDefinition> Zones`.
- `MapAsset`: serialized `_zones`, an array of a `[Serializable] struct Zone { Vector2 centre; float radius; }`.
- `[Serializable] class TerritoryRules { float CaptureSeconds = 20f; int StartingPoints = 200; float DrainSeconds = 3f; }`, exposed as `CombatRules.Territory`.
- `SimState.Zones`: list of `ZoneData { int Owner = -1; int Capturer = -1; int Progress /* ticks */; bool Contested; }`.
- `readonly struct ZoneState { Vector2 Position; float Radius; int Owner; int Capturer; float Progress /* 0..1 */; bool Contested; }`
- `IWorldView.ZoneCount`, `ZoneState Zone(int index)`.
- `Territory(SimState state, CombatRules rules, IReadOnlyList<ZoneDefinition> zones)` with `void Step()`, called in `Simulation.Step` after `_siege.Resolve()`.

- [ ] **Step 1: Write the failing tests**

Fixture: `new MapDefinition(128, 128, new bool[128*128], zones: new[] { new ZoneDefinition(Vector2.Zero, 8f) })`; squads spawned with `Battle.Spawn` at the origin or far away (x = ±40); use `Battle.Harmless()` rules where both sides are present.

| Test | Assertions |
|---|---|
| `Capture_OneSquad_TakesZoneIn20Seconds` | after 19 s `Owner == -1`, `Capturer == 0`, `Progress` ≈ 0.95; after 20.5 s `Owner == 0`, `Progress == 0`, `Capturer == -1` |
| `Capture_TwoSquads_IsNoFaster` | two Blue squads inside, after 19 s `Owner == -1` |
| `Capture_EnemyInside_Freezes` | Blue 10 s alone, then spawn Red inside: `Contested`, progress unchanged after 15 s |
| `Capture_Builders_NeitherTakeNorContest` | builders alone 30 s: `Owner == -1`, `Progress == 0`; Blue spearmen plus Red builders: captured in 20.5 s |
| `Capture_AttackersLeave_ProgressRunsBack` | 10 s inside, then `Move` out: `Progress` falls, and is 0 within 20 s more |
| `Capture_SquadWipedOut_ProgressRunsBack` | 10 s inside, then kill it with a Red squad that moves away: progress returns to 0 |
| `Zone_OwnerLeaves_StaysOwned` | capture, move out, run 60 s: `Owner == 0` |
| `Zone_Owned_PassesThroughNeutral` | Blue owns and leaves, Red enters: after 20.5 s of presence `Owner == -1`; after 40.5 s `Owner == 1` |
| `Zone_OwnerAlone_RestoresIt` | Red half-neutralises and leaves, Blue enters: `Progress` returns to 0, `Owner == 0` |
| `Map_WithoutZones_HasNone` | `Sim.ZoneCount == 0` and stepping works |
| `StateHash_IncludesZones` | two runs with the same commands match; a run where the squad captures differs from one on the same map with the zone elsewhere |

Times that depend on a squad walking in or out count from `Progress > 0`, not from the order.

- [ ] **Step 2: Run them and see them fail**
- [ ] **Step 3: Implement**

`Territory.Step`, per zone: presence = alive soldiers of non-Builders squads within `Radius` of `Centre`; find whether none, one player, or several. `captureTicks = round(CaptureSeconds * TicksPerSecond)`.

```
contested = several
if several: nothing changes
else if one player P, P != Owner, and (Capturer == -1 or Capturer == P):
    Capturer = P; Progress++
    if Progress == captureTicks:
        Owner = (Owner == -1 ? P : -1); Progress = 0; Capturer = -1
else if Progress > 0:            // nobody, the owner, or another side than Capturer
    Progress--; if Progress == 0: Capturer = -1
```

- [ ] **Step 4: Run `TerritoryTests`, then the whole suite**
- [ ] **Step 5: Commit** `feat: add capturable zones to simulation`

---

### Task 2: Victory Points and the points win

**Files:**
- Modify: `Sim/Territory/Territory.cs`, `Sim/SimState.cs`, `Sim/IWorldView.cs`, `Sim/Simulation.cs`
- Test: `Tests/EditMode/VictoryPointTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces: `IWorldView.VictoryPoints(PlayerId player)` (int). `SimState.Points` and `SimState.Drain` (`int[256]`), points set to `StartingPoints` for every player in the constructor of `Simulation`.

- [ ] **Step 1: Write the failing tests**

Fixture: main buildings for both players at (0, ±45) through `Skirmish.Building`, zones at x = -30, 0, 30 (radius 8), rules with `CaptureSeconds = 1`, `StartingPoints = 10`, `DrainSeconds = 3`.

| Test | Assertions |
|---|---|
| `Drain_OneZone_TakesPointEvery3Seconds` | Blue captures one; 15 s later Red has 5, Blue 10 |
| `Drain_TwoZones_DrainTwiceAsFast` | Red loses 10 points in 15 s |
| `Drain_BothSides_AtOnce` | one zone each: both lose equally |
| `Points_ReachZero_WinsMatch` | Blue holds a zone: `Winner == 0` once Red is at 0; points never go below 0 |
| `Points_BothZeroTogether_WaitForMoreZones` | one zone each from the same tick: both at 0, `Winner == -1`; Blue takes the third: `Winner == 0` |
| `MainDestroyed_StillWins` | existing rule still sets `Winner` with points untouched |
| `AfterWinner_NothingChanges` | after a win, run 30 s with the loser entering a zone: owner and points unchanged |
| `Drain_PlayerWithoutMain_IsIgnored` | only Blue has a main building: capturing drains nobody and sets no winner |

- [ ] **Step 2: Run and see them fail**
- [ ] **Step 3: Implement**

`Territory.Step` returns at once when `Winner >= 0`. Participants are players with `HasHadMain`. After capture, each owned zone adds 1 to `Drain[p]` of every other participant; when `Drain[p] >= round(DrainSeconds * TicksPerSecond)` subtract that and take one point (not below 0). Then: if exactly one participant is above 0 and another is at 0, that one wins; if all are at 0, the one owning strictly most zones wins, otherwise nobody yet. Add owner, capturer, progress, points and drain to `StateHash`.

- [ ] **Step 4: Run the tests, then the whole suite**
- [ ] **Step 5: Commit** `feat: drain points from owned zones`

---

### Task 3: No building in zones, and the third crossing

**Files:**
- Modify: `Sim/Economy/Construction.cs` (takes the zones; `CanPlace` only, not `TrySpawn`), `Sim/Simulation.cs`, `Assets/_Game/Data/SkirmishMap.asset`, `Assets/_Game/Data/CombatRules.asset` (re-saved so it shows the territory numbers)
- Test: `TerritoryTests.cs`, `DepotTests.cs`

**Interfaces:** Consumes `MapDefinition.Zones`.

- [ ] **Step 1: Write the failing tests**

| Test | Assertions |
|---|---|
| `Placement_InsideZone_Refused` | with a main building at (0, -20) and a zone at the origin: a barracks whose footprint comes within 8 m of the centre is refused, one just clear of it is accepted |
| `SkirmishZones_AreSymmetricAndOpen` | the map has 3 zones; `-zone.Centre` is a zone too; every zone centre cell is walkable |
| `SkirmishMap_MiddleCrossing_IsUsed` | a squad ordered from (0, -15) to (0, 15) arrives within 15 s (at 5 m/s the bridges are too far round) |
| `SkirmishSites_AreSymmetricAndBuildable` | unchanged and still passing |

- [ ] **Step 2: Run and see them fail**
- [ ] **Step 3: Implement**

Refuse when the distance from a zone centre to the closest point of the footprint is less than `Radius` (strictly: the sites at (±32, ∓10) touch theirs at exactly 8 m).

Edit the map with a script run by `script eval --file` from the scratchpad: replace the blocked rect `{36,60,56,8}` with `{36,60,24,8}` and `{68,60,24,8}` (cells; a crossing 8 m wide in the middle), and set zones at (-32, 0), (0, 0), (32, 0), radius 8.

- [ ] **Step 4: Run the whole suite** (trade and opponent tests use this map)
- [ ] **Step 5: Commit** `feat: add middle crossing and zones`

---

### Task 4: The computer opponent takes zones

**Files:**
- Modify: `Assets/_Game/Scripts/AI/SkirmishOpponent.cs`
- Test: `Tests/EditMode/OpponentTests.cs`

**Interfaces:** Consumes `IWorldView.ZoneCount`, `Zone(i)`.

- [ ] **Step 1: Write the failing tests**

Test rules are a copy of the asset's (`JsonUtility.FromJson<CombatRules>(JsonUtility.ToJson(asset.Rules))`), never the asset itself; `Match` takes them as an optional argument.

| Test | Assertions |
|---|---|
| `Opponent_CapturesZones` | `Match(1, Red)`, play 3 min: all three zones have `Owner == 1` |
| `Opponent_RetakesZone` | Blue spearmen capture the middle zone and move away before Red arrives; Red owns it within 3 min |
| `Opponent_WinsByPoints_AgainstIdle` | main building health 1e7: `Winner == 1`, `VictoryPoints(Blue) == 0`, no rejected commands, within 15 min |

`Opponent_AttacksNearbyEnemyOutpost` gets `StartingPoints = 100000`, so the match can't end before the attack it tests.

- [ ] **Step 2: Run and see them fail**
- [ ] **Step 3: Implement**

In `Think`, before the existing squad orders, and only when the base isn't threatened:
- A zone **needs a squad** if the opponent doesn't own it, or an enemy holds progress on it or contests it.
- For each such zone keep the non-builder squad already heading there (`Destination` within the radius); otherwise send the nearest free one (alive, not fighting, not after a wagon) with a `MoveSquadCommand` to the centre.
- While attacking, at most `(army + 1) / 2` squads are on zones; otherwise any number.
- A zone squad with an enemy squad inside its zone attacks the best one (`BestEnemy` around the zone), unless already targeting it.
- Zone squads are remembered in a reused `HashSet<int>`, and the raid and attack loops skip them.

- [ ] **Step 4: Run `OpponentTests`, then the whole suite**
- [ ] **Step 5: Commit** `feat: teach opponent to take zones`

---

### Task 5: Show zones and points, and hand over

**Files:**
- Create: `Assets/_Game/Scripts/Client/ZoneView.cs`
- Modify: `Client/BuildingView.cs` (creates and draws it, as it does `TradeView`), `Client/BattleHud.cs`, `docs/PROGRESS.md`, `docs/BACKLOG.md`, `docs/performance.md`

**Interfaces:**
- Consumes: `IWorldView.Zone`, `VictoryPoints`.
- Produces: `ZoneView(Transform parent, Material[] playerMaterials, Material neutral)`, `void Draw(IWorldView world)`.

- [ ] **Step 1: Implement the view**

Per zone, a ground ring at its radius in the owner's material (neutral otherwise) and an inner ring in the capturer's material, radius `Radius * Progress`, hidden at 0. In the HUD: a label over each zone only while something happens (`Contested`, or `Capturing 40%` / `Neutralising 40%`), and top centre `You 200 (1 zone)   Enemy 185 (2 zones)`, shown only when `ZoneCount > 0`. No scene changes.

- [ ] **Step 2: See it in Play Mode**

Enter Play Mode, send a squad to the middle zone, take screenshots while capturing and once owned, and check the console has no errors. Expected: rings, labels and points visible and correct.

- [ ] **Step 3: Check the budgets**

Build the player and run `-benchmark <file>`. Expected at 200 soldiers: p95 frame ≤ 16.6 ms, p95 tick ≤ 4 ms. Record in `docs/performance.md`.

- [ ] **Step 4: Update `PROGRESS.md` and `BACKLOG.md`**

Slice 2 built and waiting for the user to try; the calls listed in the spec; next step slice 3. Backlog: no alert when a zone is being taken; the opponent's zone play is basic.

- [ ] **Step 5: Commit** `feat: show zones and victory points`
