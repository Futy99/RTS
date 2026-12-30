# Progress

The handover between sessions. Keep it short and current: update it when a task or phase finishes, when the
user decides something, and before a context reset. History belongs in git and the plans.

## Where we are (2026-12-30)

| Phase (spec §8) | State |
|---|---|
| 0 Foundation | Done |
| 1 Movement and rendering | Done; the user tried it and said everything seems OK |
| 2 Combat (fun gate) | **Built. The playtest gate is still open.** |
| 3–6 | Not started |

- Branch: `phase-2-combat` (contains Phases 0 and 1). `main` is still the initial commit; nothing merged.
- 76 EditMode tests pass, including mirror matches and counters. Performance is in `performance.md`.
- The user hasn't tried the order preview or the combat yet.
- Playtest build: `Builds/RTS-playtest.zip` (not in git; rebuild after changes).
- No independent code review of Phase 2 yet (self-review only).

## Next step

The fun gate: the user and two others play 100 vs 100. Iterate on what they say (numbers are in
`Assets/_Game/Data/CombatRules.asset`). Don't plan Phase 3 until it passes.

## Decisions

- Architecture proposal approved. Its working assumptions (M1, M3–M5) apply as tunable values.
- M3: friendly squads pass through each other slowly; enemy squads block.
- M2: reference PC is the development machine; weaker setups get tested later.
- Phase 2 plan approved with its proposed calls (squad sizes, swordsmen, move breaks off, flank bonus).

## Calls made while building, for the user to confirm

- "Archers beat spearmen" is tested as archers behind a spear screen beating equal-cost spears, not head-on.
- Squads all decide on the same tick; staggering them favoured one side in mirror fights.
