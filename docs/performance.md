# Performance

## Reference PC (development machine)

| Part | Spec |
|---|---|
| CPU | AMD Ryzen 5 7600X |
| GPU | AMD Radeon RX 7800 XT, 16 GB |
| RAM | 32 GB |
| Display | 2560 × 1440 |

This machine is well above a likely minimum spec. A pass here does not show the game runs on weaker PCs, so
results should keep large headroom, and a weaker setup must be tested before Early Access.

Measure in a player build, not the Editor. Builds are capped at 120 FPS too; add `-uncapped` to measure frame
times without the cap. CPU and GPU times stay meaningful either way.

## Phase 1 results (2026-12-30)

Windows player build, 2560 × 1440 fullscreen, VSync and frame limit off, on the reference PC. Capsule
soldiers, movement only (no combat). Game runs: 60 s after a 3 s warm-up, both armies ordered across the map
every 12 s.

| Soldiers | Frame p95 | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|
| 200 | 1.1 ms | 0.4 ms | 1.0 ms | 0.33 ms | 6 ms |
| 960 | 8.4 ms | 1.7 ms | 1.2 ms | 2.4 ms | 25 ms |
| 2,960 | 8.4 ms | 4.4 ms | 2.1 ms | 6.9 ms | 113 ms |

- **Phase 1 target (200 soldiers: frame ≤ 16.6 ms, tick ≤ 4 ms): met.**
- Some frames are paced at about 8.3 ms (120 per second) although the game sets no limit, which is what the
  frame p95 at 960 and 2,960 shows. The cause is not known; CPU and GPU times are the better measure.
- **Hitch when many squads are ordered at once:** every path is found in the same tick, up to 113 ms at
  2,960 soldiers. Spread pathfinding over several ticks before the large-scale milestone.

### Vertex animation spike (`Assets/_Spike/VertexAnimation`)

Generated 384-triangle soldiers with a 32-frame walk cycle read from textures, drawn with shadows.

| Instances | Frame p95 | CPU p95 | GPU p95 |
|---|---|---|---|
| 1,000 | 1.15 ms | 0.40 ms | 0.86 ms |
| 3,000 | 1.19 ms | 0.50 ms | 1.04 ms |

What it means for character art: vertex animation is a workable route to thousands of animated soldiers.
Look for low-poly rigged humanoids (hundreds of triangles, up to about 1,500) whose clips can be baked to
textures. Baked soldiers have no runtime bone effects (IK, ragdoll, bone attachments).

Not shown by the spike: baking from a real skinned model, textured materials, switching between clips, or
cost on a weaker GPU.

## Phase 2 results (2026-12-30)

Windows player build, 1920 × 1080 windowed, combat on, both armies ordered across the map every 12 s, 60 s run.
Not directly comparable with the Phase 1 table, which was at 2560 × 1440 and without combat.

| Soldiers | Frame p95 | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|
| 208 | 1.1 ms | 0.6 ms | 0.6 ms | 0.29 ms | 4.5 ms |
| 960 | 1.2 ms | 0.8 ms | 0.8 ms | 1.8 ms | 11 ms |

**Phase 2 target (200 soldiers: frame ≤ 16.6 ms, tick ≤ 4 ms): met.**

## Phase 3 results (2026-12-30)

Same method as Phase 2, on the skirmish map with both main buildings. `-army N` adds to the 80-soldier opening.

| Soldiers | Frame p95 | Frame max | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|---|
| 280 | 1.1 ms | 15 ms | 0.7 ms | 0.6 ms | 0.59 ms | 8.2 ms |
| 1080 | 1.3 ms | 27 ms | 0.9 ms | 0.9 ms | 2.3 ms | 26 ms |

**Phase 1 budgets at 200+ soldiers (frame p95 ≤ 16.6 ms, tick p95 ≤ 4 ms): met.** The tick maximum comes from
all squads planning on the same tick; keeping a path while its goal hasn't moved removed most of it.

## Phase 4 step 1 results (2026-12-30)

Same method as Phase 2, with builders, outposts and depots in the game. `-army N` adds to the 84-soldier opening.
Frame times sit at the 8.3 ms pacing noted above.

| Soldiers | Frame p95 | Frame max | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|---|
| 244 | 8.3 ms | 9 ms | 1.2 ms | 0.9 ms | 0.55 ms | 7.7 ms |
| 1044 | 8.3 ms | 32 ms | 2.7 ms | 1.2 ms | 2.4 ms | 30 ms |

**Budgets at 200+ soldiers (frame p95 ≤ 16.6 ms, tick p95 ≤ 4 ms): met.**

Match length, ten headless matches between two computer players: 4.2–8.8 min. On the same map without resource
sites: 2.4–3.1 min. Player 0 (south) won 9 of 10 with sites and 8 of 10 without.

## Phase 4 step 2 results (2026-12-30)

Same method as Phase 2, with roads and wagons in the game.

| Soldiers | Frame p95 | Frame max | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|---|
| 244 | 8.3 ms | 11 ms | 1.3 ms | 1.0 ms | 0.54 ms | 8.7 ms |
| 1044 | 8.4 ms | 31 ms | 3.0 ms | 1.3 ms | 2.4 ms | 30 ms |

**Budgets at 200+ soldiers (frame p95 ≤ 16.6 ms, tick p95 ≤ 4 ms): met.**

## Phase 4 step 3 results (2026-12-31)

Same method as Phase 2, with zones and Victory Points.

| Soldiers | Frame p95 | Frame max | CPU p95 | GPU p95 | Tick p95 | Tick max |
|---|---|---|---|---|---|---|
| 244 | 8.3 ms | 9 ms | 1.2 ms | 0.8 ms | 0.51 ms | 5.0 ms |
| 1044 | 8.3 ms | 22 ms | 2.4 ms | 1.1 ms | 1.8 ms | 21 ms |

**Budgets at 200+ soldiers (frame p95 ≤ 16.6 ms, tick p95 ≤ 4 ms): met.**
