# Submission Notes

Running log for the delivery message (spec §11): what changed after comparing with the original,
what was delegated to AI, how much time was spent. Keep entries short; fill as you go.

## Time log
| Date | Item | Time | Notes |
|---|---|---|---|
| 2026-12-21 | Setup: spec analysis, project, docs, structure | | |
| 2026-12-21 | §2 Debris sim | Wrote DebrisSystem (struct array, detach/integrate/consume), FragmentRenderer (instanced), GridWall test wall, 8 tests; scripted swipe check in Play Mode | Custom sim over PhysX; force model (pull + falloff + damping + mass jitter) |
| §1 Hole control | | |

## AI delegation
| Area | AI did | Human decided / reviewed |
|---|---|---|
| §2 Debris sim | Wrote DebrisSystem (struct array, detach/integrate/consume), FragmentRenderer (instanced), GridWall test wall, 8 tests; scripted swipe check in Play Mode | Custom sim over PhysX; force model (pull + falloff + damping + mass jitter) |
| §1 Hole control | Wrote HoleInput/HoleController/HoleView/GameBootstrap + tests, wired scene via Unity CLI, verified drag in Play Mode | Relative drag model, camera-space hole |
| Setup | Translated spec, extracted video observations, drafted docs and plan, created project | Unity version, sim approach (custom, no PhysX), AGENTS.md + CLAUDE.md layout, git |

## Changes after comparing with the original
- (fill during feel passes)
