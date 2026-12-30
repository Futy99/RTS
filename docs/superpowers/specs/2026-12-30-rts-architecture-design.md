# Medieval RTS: technical architecture and roadmap

**Status:** APPROVED 2026-12-30. Phase 0 is implemented (see `../plans/2026-12-30-phase-0-foundation.md`).
**Source spec:** `../design.txt` relative to the repository root (GDD v0.1). Section references (§) point there.

## 1. Intent

A paid indie medieval RTS whose identity is large formation battles, territory control and attackable logistics. The first proof is a fun single-player 1v1 with 100–200 soldiers (§16, §19). Multiplayer comes later but must not require rewriting the simulation (§2).

**Anti-goals:** infrastructure built before gameplay needs it; a scale demo that isn't fun; gameplay rules invented for things §18 leaves open.

## 2. What the design implies for the architecture

| Design statement | Implication |
|---|---|
| Host-authoritative, commands from clients (§2) | All state changes enter the simulation as serializable commands. UI and AI never mutate state directly. |
| No lockstep required (§2) | Floats are acceptable. Clients receive state. Same-machine repeatability is still worth having for tests and bug reports. |
| Thousands of soldiers (§10) | Soldiers are rows in arrays, not objects. Replication cannot send every soldier. |
| Formations are the tactical entity (§8) | The squad is the unit of orders, pathfinding, AI and replication. Soldiers follow slots. |
| Zoom must not change outcomes (§10) | Simulation detail may depend on game state (e.g. enemies nearby), **never on any camera**. A host has several cameras, so camera-based simulation LOD cannot work. |
| Headless tests (§15) | The simulation compiles and runs without scenes, GameObjects or frame timing. |
| Fog of war (§11) | Visibility is simulation state. AI reads it, and the host filters replication by it. |
| Asymmetric factions (§13) | Units, buildings and upgrades are data definitions. Code never branches on a faction. |
| Procedural maps (§11) | A map is plain data. Handmade maps and the later generator produce the same format. |

## 3. Approaches

| | A. Plain C# simulation, thin Unity presentation | B. ECS from the start | C. GameObject units with a netcode package |
|---|---|---|---|
| Testability | Best: ordinary unit tests | Possible, needs a World per test | Needs scenes and Play Mode |
| Scale | 1–3k plausible; Jobs/Burst can be added to hot loops | Highest ceiling | Poor beyond a few hundred |
| Iteration speed | Fast | Slower, more boilerplate | Fast at first, then a rewrite |
| Multiplayer | Custom replication to write | Netcode for Entities available | Per-object sync does not scale |
| GDD fit | Matches §15 | Contradicts §15 "profile first" | Contradicts §15 soldier representation |

**Recommendation: A.** The cost accepted is writing our own movement, pathfinding and replication. B is worth revisiting only if profiling shows A cannot reach the targets after algorithmic fixes and Jobs/Burst.

## 4. Proposed architecture

### 4.1 Assemblies and dependency direction

```
RTS.App ──> RTS.Client ──> RTS.Content ──> RTS.Sim
   │                                          ▲
   └────> RTS.AI ─────────────────────────────┘
(later) RTS.Net ──> RTS.Sim
```

| Assembly | Holds | May use UnityEngine |
|---|---|---|
| `RTS.Sim` | State, systems, commands, events, definitions (plain structs), seeded RNG | **No** (`noEngineReferences: true`) |
| `RTS.AI` | Decision-making; reads a player's view, emits commands | No |
| `RTS.Content` | ScriptableObject authoring, converted to Sim definitions at match start | Yes |
| `RTS.Client` | Camera, input, selection, UI, rendering, interpolation, audio | Yes |
| `RTS.App` | Composition root: builds a match, runs the tick loop, wires everything | Yes |
| `RTS.DevTools` | Spawn, time scale, overlays, inspectors | Yes |

`RTS.Net` is not created until multiplayer work starts. Splitting `Client` (audio, UI) happens only when it becomes hard to work in.

`Sim` uses `System.Numerics.Vector2` for positions on the ground plane; height comes from the map. If profiling later justifies Jobs/Burst, the engine-reference restriction is relaxed for `Unity.Collections`, `Unity.Mathematics` and `Unity.Jobs` only.

### 4.2 The simulation loop

```
input / AI / network ─> command queue ─> [tick: validate ─> systems ─> events] ─> state view ─> presentation
```

- Fixed tick, proposed **20 Hz** base: movement every tick, combat every 2nd tick (10 Hz), tactical AI every 10th (2 Hz), staggered across squads. Rendering interpolates between the last two states. All rates are provisional (§15).
- **Commands**: `{playerId, tick, type, payload}` with stable IDs, never object references. Examples: move, attack, set formation, set stance, recruit, place building, assign worker. Validation (ownership, cost, legality) happens inside Sim so a host can reuse it unchanged.
- **Events**: one-shot facts per tick (soldier died, volley fired, wagon destroyed) for audio, VFX, UI and later networking.
- **State view**: a read-only interface. Presentation and AI read it. In multiplayer a client implements the same interface from replicated data. This is the main seam that keeps multiplayer from being a rewrite.
- **Determinism for debugging**: seed plus command log reproduces a match on the same build and machine. No cross-machine guarantee.

### 4.3 Soldiers, squads and movement

- Soldier data in parallel arrays: position, velocity, health, squad, slot, state, target. IDs carry a generation counter so a reused row is not mistaken for a dead soldier. Team and unit type come from the squad.
- A squad has an anchor (position, facing, speed), a formation and a path. Soldiers steer toward their slot, with separation through a shared uniform-grid spatial hash.
- Pathfinding is per squad on a navigation grid built from map data, using A* with clearance for formation width. Narrow gaps make the formation deform into a column. Flow fields are considered only if many squads sharing destinations shows up in profiles.
- Unity NavMesh is not used: it lives outside the engine-free simulation.
- In melee, soldiers may leave their slot to fight within a leash distance, then return. This is the part that decides whether combat feels good, so it gets a dedicated phase.
- Ranged fire is resolved as squad volleys with per-soldier hits and a travel delay. Projectiles are presentation only.
- "Simplified distant simulation" (§10) is **deferred**. If needed, it applies to squads with no enemy in range, decided from game state.

### 4.4 Economy, logistics, territory

- Supply is stored per place: produced at a node, held in a local stock, carried as wagon cargo, credited on arrival. This keeps production and delivery separate (§5).
- Roads are a graph of nodes and edges. Routes are computed on it, and wagons are entities that move along edges and are targetable like any other unit.
- Zones are areas with capture state and a set of effects (VP pressure, income, build area, tactical), so one zone can serve several purposes (§7).
- Victory conditions are separate rule objects the match is configured with. This supports either selectable or simultaneous conditions, so §18.7 can stay open.

### 4.5 Presentation

- Soldiers drawn with instanced rendering (`Graphics.RenderMeshInstanced` first). Buildings, wagons and siege engines can be normal GameObjects, since there are few.
- Animation for thousands is a real constraint: skinned GameObjects will not reach the target. The candidate is **vertex animation textures**, which restricts which store or AI-generated characters are usable. Prototype this before buying or generating unit art.
- Selection and picking run against simulation data, not physics colliders.

### 4.6 Multiplayer shape (designed now, built later)

- Clients send commands. The host simulates and sends per-client, fog-filtered updates.
- Replicate **squad** state (anchor, facing, formation, order) plus casualties and health changes by soldier slot. Clients reproduce individual movement locally, so their soldier positions are cosmetic.
- Rough budget for why: 3,000 soldiers × 5 bytes × 10 Hz is about 150 KB/s per client, or 750 KB/s of host upload with five clients. 100 squads × 40 bytes × 10 Hz is about 40 KB/s per client.
- Transport and library are left open (§18.13). Object-per-soldier sync is ruled out. Candidates are Unity Transport or Steam networking with our own replication.
- From Phase 0: commands round-trip through bytes in tests, there is no "local player" concept inside Sim, and every entity has an owner.

## 5. Technical risks

| # | Risk | Severity | Mitigation |
|---|---|---|---|
| R1 | Formation movement looks bad: squads jam, cross through each other, break in chokepoints | High | Phase 1 test maps with a bridge, a gap and crossing squads; debug overlays for slots and paths |
| R2 | Melee is mushy or unreadable, and counters and formations don't matter | High | Fun gate in Phase 2 before any economy work |
| R3 | Rendering and animating 3,000 soldiers, plus asset pipeline mismatch | High | Animation spike in Phase 1, before art spend |
| R4 | Host cost at 3,000: neighbour queries and targeting in dense melee | Medium | Spatial hash, staggered retargeting, performance test run from Phase 1 |
| R5 | Large formations and pathfinding: wide squads don't fit paths that single points do | Medium | Clearance values in the grid; column fallback |
| R6 | Walls and gates change navigation at runtime, and units on walls would add a second navigation layer | Medium | Grid cells update dynamically. Units on walls assumed out of scope (see M9) |
| R7 | Logistics is invisible or annoying: raids don't matter, or one raid snowballs | Medium | Logistics stats in debug tools; playtest criteria in Phase 4 |
| R8 | Multiplayer retrofit finds hidden coupling | High if discovered late | State-view seam, command tests, and a throwaway two-process spike after Phase 3 |
| R9 | Fog of war added late touches AI, targeting, UI and replication | Medium | Targeting and AI go through a visibility query from Phase 2, which returns "visible" until Phase 4 |
| R10 | AI that manages economy, logistics, scouting and flanking is a very large task | Medium | Layered AI (strategy, squad tactics) growing each phase, using only commands and its own view |

## 6. Contradictions, gaps and assumptions

### 6.1 Contradictions and tensions in the GDD

| # | Issue |
|---|---|
| C1 | §4 says passive income keeps a player in the match; it comes from the main building. §6 lets that building be destroyed, with "most of their economy" lost. A player may be unable to ever afford the rebuild. |
| C2 | §6 says main building loss is not elimination; §7 lists main building destruction as a victory condition. It is undefined when that condition triggers. |
| C3 | §4 says passive income cannot sustain a large army; §16's prototype has no outposts or workers. The prototype has no stated way to earn more. |
| C4 | §10 asks for more detail for "nearby" soldiers but forbids zoom changing outcomes. "Nearby" must mean near enemies, not near the camera. |
| C5 | §10 allows visual and simulated population to differ; §8 wants individual combat state. Assumption: 1:1 until profiling says otherwise. |
| C6 | §5 wants no wagon micromanagement but replacement costs Supply and is not free. Is paying automatic, a toggle, or a button? |
| C7 | §2 allows six players; §10's 2,000–3,000 is a total. With no population cap, six players could field far more, or get about 400 each. |

### 6.2 Missing decisions, by when they block

**Before Phase 1–2**

| # | Question | Proposed working assumption (tunable, not a rule) |
|---|---|---|
| M1 | Squad size: fixed per unit type? | Data per unit type, 20–60 |
| M2 | Reference PC and frame-rate floor (§18.12) | Your development PC until you name a minimum spec |
| M3 | Do squads block each other? Can friendlies pass through? | **Decided 2026-12-30:** friendlies pass with slowdown; enemies block |
| M4 | Depleted squads: reinforce, merge only, or nothing? What can merge? | Merge same type only; no reinforcement yet |
| M5 | With no morale, how does a player disengage from a losing melee? | A move order breaks off, taking hits while leaving |

**Before Phase 3**

| # | Question | Proposed working assumption |
|---|---|---|
| M6 | Prototype victory condition | Destroy the enemy main building; rebuilding omitted until Phase 4 |
| M7 | Prototype income and recruitment source (C3) | Higher passive income as a test value; recruit at a barracks |
| M8 | Does construction need workers or only time and Supply? | Time and Supply |

**Before Phase 4–6**

| # | Question |
|---|---|
| M9 | Can soldiers stand on walls? This changes cost significantly. Assumed no. |
| M10 | What is an outpost: a captured zone, a building, or both? How is the first one established if building is only allowed near existing ones? How do "resource zone", "resource node" and "resource building" differ? |
| M11 | Who creates roads? Can wagons go off-road? What happens when a route is blocked? Can players influence the route? |
| M12 | Is outpost stock capped, and can it be raided or captured? |
| M13 | Workers: physical and killable, or a count? How are they bought and capped? |
| M14 | In team games, are Victory Points and zones per team or per player? With "drain every opponent", match length changes with player count. |
| M15 | What happens to an eliminated player's army, buildings and zones? |
| M16 | Population cap (C7) |
| M17 | Multiplayer pause, game speed, disconnect, reconnect and host leaving |
| M18 | Is save/load needed for single player? Not mentioned, and cheaper if planned early. |

### 6.3 Roadmap gap

Fog of war is required (§11) but appears in no milestone in §16. It is scheduled in Phase 4 below.

## 7. Implementation order and dependencies

```
tick + commands + tests
  └─> map data + nav grid ─> squad movement + rendering
                                └─> combat + formations  (FUN GATE)
                                      └─> buildings, supply, recruitment, basic AI, victory  (MVP)
                                            └─> roads ─> logistics;  zones ─> VP;  fog
                                                  └─> scale, siege, procedural maps
                                                        └─> multiplayer
```

The order follows risk: movement and combat are the least certain and everything depends on them. Economy is better understood and waits.

## 8. Roadmap with acceptance criteria

Performance is measured in a player build (not the Editor) on the reference PC (M2). "p95" means 95th percentile over a 60-second battle.

**Phase 0: Foundation**
- Assemblies and test assemblies exist; `RTS.Sim` compiles with engine references off.
- An EditMode test runs 10,000 ticks without opening a scene.
- The same seed and command log give an identical state hash in two runs.
- Every command type survives a serialize/deserialize test.

**Phase 1: Movement and rendering**
- Select, drag-select, group hotkeys, move with facing, change formation; camera pan and zoom.
- 200 soldiers: p95 frame ≤ 16.6 ms, p95 tick ≤ 4 ms.
- On the test map, squads cross a bridge and pass through each other with none stuck after 30 s, in 20 repeated headless runs.
- Spike result recorded: 1,000 and 3,000 animated instances, with frame times.

**Phase 2: Combat (fun gate)**
- Spearmen, one other melee type, archers, and a basic cavalry squad. Cavalry is my addition: the GDD prototype lists only infantry and ranged, but counters can't be judged without it.
- Stances (hold, aggressive, defend area) with a leash: no squad moves beyond it in tests.
- Headless mirror matches win roughly evenly (45–55% over 200 seeds); each intended counter wins at least 70% at equal cost on flat ground.
- Dev tools: spawn, time scale, pause, slot/path/target overlays, tick and frame timing.
- **Gate:** you and at least two other people play 100 vs 100 and want to play again. If not, iterate here.

**Phase 3: MVP skirmish (§16 prototype milestone)**
- Terrain, main buildings, Supply, barracks, recruitment, squad controls, basic AI, one victory condition.
- A full match runs start to finish with no console errors; typical length recorded.
- The AI recruits and attacks, and beats an idle player in 100% of 20 headless matches.
- 200 soldiers within the Phase 1 budgets.
- Then: two-process replication spike (throwaway) to test the seam (R8).

**Phase 4: Core gameplay (§16)**
- Outposts, workers, roads, wagons, destruction and replacement, zone capture, VP, fog, walls/gates/towers, more units.
- Headless tests: destroyed wagon loses its cargo; production continues while delivery is blocked; VP drain matches configured rates.
- 500 soldiers: p95 frame ≤ 16.6 ms, p95 tick ≤ 8 ms.
- Playtest: raiding supply visibly changes at least some match outcomes, and one lost wagon is recoverable.

**Phase 5: Scale and content (§16 large-scale)**
- Siege, procedural maps, terrain effects, better AI, optimization.
- 1,000 soldiers at 60 FPS p95; 2,000 and 3,000 measured and reported, with Jobs/Burst adopted only where profiles point.
- 1,000 generated seeds all pass connectivity and resource-fairness checks.

**Phase 6: Multiplayer**
- Host and join by code, slots, teams, AI in slots, then Steam.
- 2 players, then 6 slots, complete matches with 150 ms latency and 2% packet loss.
- Host upload measured and within a budget set at the start of the phase.
- No client receives data about enemies it cannot see.

No durations are estimated; they depend on your available time.

## 9. Project structure and conventions

```
Assets/
  _Game/
    Scripts/{Sim,AI,Content,Client,App,DevTools}/   one .asmdef each
    Tests/{EditMode,PlayMode}/
    Data/            ScriptableObject definitions
    Art/ Audio/ Prefabs/ Scenes/
  ThirdParty/        store assets, unmodified
docs/
```

- Namespaces mirror assemblies (`RTS.Sim.Combat`). Folders inside `Sim` are by feature (Movement, Combat, Economy, Logistics, Territory).
- `Sim` and `AI`: no `UnityEngine`, no wall-clock time, no unseeded randomness, no mutable statics. Iterate in a stable order.
- No singletons. `RTS.App` creates objects and passes dependencies in. This also matters because domain reload is off.
- No allocations or LINQ inside per-tick or per-frame loops.
- Entities are referred to by typed ID structs (`SquadId`, `SoldierId`).
- Gameplay numbers live in definition data, not in code. Unresolved values are marked as placeholders.
- Every Sim system has EditMode tests named `System_Condition_Result`.
- C# style: PascalCase types and members, `_camelCase` private fields, one public type per file.

## 10. Left to the implementer

Array sizes, grid cell size (start around 1–2 m), steering weights, debug overlay design, and test helpers.
