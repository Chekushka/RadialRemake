# Submission Notes

Running log for the delivery message (spec §11): what changed after comparing with the original,
what was delegated to AI, how much time was spent. Keep entries short; fill as you go.

## Time log
| Date | Item | Time | Notes |
|---|---|---|---|
| 2026-12-21 | Setup: spec analysis, project, docs, structure | | |
| 2026-12-21 | §1 Hole control | | |
| 2026-12-21 | §2 Debris simulation (+ orbit fix, spin damping) | | |
| 2026-12-21 | §3 Sliced wall | | |
| 2026-12-21 | §4 Balloon & game loop | | |
| 2026-12-21 | §5 Level content | | |

## AI delegation
| Area | AI did | Human decided / reviewed |
|---|---|---|
| Setup | Translated spec, extracted video observations, drafted docs and plan, created project | Unity version, sim approach (custom, no PhysX), AGENTS.md + CLAUDE.md layout, git |
| §1 Hole control | Wrote HoleInput/HoleController/HoleView/GameBootstrap + tests, wired scene via Unity CLI, verified drag in Play Mode | Relative drag model, camera-space hole |
| §2 Debris sim | Wrote DebrisSystem (struct array, detach/integrate/consume), FragmentRenderer (instanced), test walls, tests; scripted swipe check in Play Mode; diagnosed + fixed endless orbit (swirl force), added spin damping | Custom sim over PhysX; force model; reported the orbit bug; asked for spin damping |
| §3 Sliced wall | Wrote WallSlicer editor tool + inspector button, FragmentedObstacle whole→pieces swap, out-of-plane tumble, tests; checked seams in Play Mode captures | No bevels (keeps remainder seamless), tumble to show thickness, camera closer |
| §4 Balloon & loop | Wrote BalloonController, GameSession, GameHud, collision query + tests; built balloon prefab, HUD canvas, wiring via Unity CLI; verified Lost/Won/restart in Play Mode | Started the item; loop rules from spec (instant retry, consumed debris safe) |
| §5 Level content | Wrote BlockDefinition/LevelDefinition/LevelBuilder, Rotator/Mover, SolidObstacle + tests; generated 3 block prefabs and Level_01 via Unity CLI; checked idle run and funnel clearance | Block C = sliced bars + non-destructible dark funnel; counter the idle hole by level design only |

## Changes after comparing with the original
- Removed the tangential swirl force: it made pieces orbit the hole forever; the original pulls them straight in.
- (fill during feel passes)

## Credits
- "Hot air balloon" by Poly by Google, CC-BY 3.0 (https://poly.pizza/m/8azSIUgP0ow).
