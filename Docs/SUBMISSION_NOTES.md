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
| 2026-12-21 | §6 Feel & polish | | |
| 2026-12-21 | §7 Performance | | |
| 2026-12-21 | §8 Level generator (bonus) | | |

## AI delegation
| Area | AI did | Human decided / reviewed |
|---|---|---|
| Setup | Translated spec, extracted video observations, drafted docs and plan, created project | Unity version, sim approach (custom, no PhysX), AGENTS.md + CLAUDE.md layout, git |
| §1 Hole control | Wrote HoleInput/HoleController/HoleView/GameBootstrap + tests, wired scene via Unity CLI, verified drag in Play Mode | Relative drag model, camera-space hole |
| §2 Debris sim | Wrote DebrisSystem (struct array, detach/integrate/consume), FragmentRenderer (instanced), test walls, tests; scripted swipe check in Play Mode; diagnosed + fixed endless orbit (swirl force), added spin damping | Custom sim over PhysX; force model; reported the orbit bug; asked for spin damping |
| §3 Sliced wall | Wrote WallSlicer editor tool + inspector button, FragmentedObstacle whole→pieces swap, out-of-plane tumble, tests; checked seams in Play Mode captures | No bevels (keeps remainder seamless), tumble to show thickness, camera closer |
| §4 Balloon & loop | Wrote BalloonController, GameSession, GameHud, collision query + tests; built balloon prefab, HUD canvas, wiring via Unity CLI; verified Lost/Won/restart in Play Mode | Started the item; loop rules from spec (instant retry, consumed debris safe) |
| §5 Level content | Wrote BlockDefinition/LevelDefinition/LevelBuilder, Rotator/Mover, SolidObstacle + tests; generated 3 block prefabs and Level_01 via Unity CLI; checked idle run and funnel clearance | Block C = sliced bars + non-destructible dark funnel; counter the idle hole by level design only |
| §6 Feel & polish | Wrote spiral shader, guide ring, consume pulse, balloon pop, decor toggle; scripted the §9 routine in Play Mode and compared frames with the demo | Started the item; hands-on feel pass pending |
| §7 Performance | Zero-alloc regression test, profiler markers, Play Mode measurements, Android dev build | Started the item; device profiling pending (no phone connected) |
| §6 Feel pass #3 | Read game-feel skill + reference sheets, wrote GameFeel/ScoreCounter/ScorePopups/FeedbackEffects/BalloonView/SkyBackdrop + tests, built font asset, particles, eyes and sky via Unity CLI, checked with an automated hole sweep in Play Mode | Asked for it; chose parallax sky, +1 × combo scoring, Fredoka font, shake + hit-stop |
| §6 Feel pass #4 | Wind drift + pendulum balloon with burner, clearance check, numpy SFX synth + `GameAudio`, colour batches in `FragmentRenderer`, Glow shader, trail/aura/wind streaks, Play Mode check | Asked for a realistic balloon (keep the eyes, drop the combo squash), generated sound, colour per obstacle, all four extra effects |
| §5 Shapes + run score | Shape masks + union mesh in the slicer, 6 shape blocks + Level_01 update via Unity CLI, run score with best, previews of every block, tests | Asked for interesting shapes and total score; chose all shapes, score as a run ending on loss, Level_01 update |
| §8 Generator | Wrote BlockLibrary, DifficultyTemplate, LevelProgression, LevelGenerator, level rebuild on win, HUD level label, tests; generated 3 more blocks and configs via Unity CLI; checked levels 1–6 in Play Mode | Started the bonus item |
| Spec audit | Ran an independent read-only audit agent (spec vs code/assets/docs); fixed loss → same level, removed dead `HoleController.Velocity`, refreshed stale AGENTS/TASKS facts | Asked for the audit and the fixes |
| Volume pass | Re-sliced all 12 blocks at 1.2 u thickness via WallSlicer, removed old meshes, compared 4 lighting variants in Play Mode captures, applied the chosen one | Asked for more volume (spec §4); chose thicker obstacles + face lighting over stronger tumble / outline bevel |
| Polish + physics block | Safe `Free` fragments inside `CaptureRadius` (+ tests), HUD `Overlay` dim on win/lose, `FinishLine` (dashed line + label + 5 coloured bobbing balloons), `FallingObstacle` custom 2D solver + `Block_Brackets` prefab/config in library & `Level_01`, verified in EditMode tests (53 green) and Play Mode captures | Asked for safe captured pieces, finish marker with balloons, dimmed end screen; approved custom 2D brackets-with-balls block & `CaptureRadius` safety boundary |
| Playthrough video (§9) | Recorded 60 fps 720×1520 H.264 playthrough (`Builds/RadialRemake_Playthrough.mp4`, 45 s) via `Time.captureFramerate = 60` piped to `ffmpeg`: §9 routine with decor off, loss + instant retry, full Level 1 (all 3 blocks + finish), Level 2 preview; verified frames via contact sheets | Requested playthrough video covering all spec requirements |
| Shadow wall, exact shapes, new hole | Measured wall distance, sun angle and shadow softness on the reference frames; wrote `ShapeGeometry`, outline-aware `WallSlicer`, instanced prism chips, `Obstacle` / `BackWall` / `BlackHole` shaders; re-sliced all 13 blocks; compared captures with the reference and checked that the switch to pieces changes no pixel | Asked to drop the sky for a wall with shadows like in the reference, to replace shapes built from boxes with clean ones, and to make the hole more interesting and its reach rings meaningful |

## Changes after comparing with the original
- Removed the tangential swirl force: it made pieces orbit the hole forever; the original pulls them straight in.
- Feel pass #2 (scripted §9 routine, decor off): debris trail lags the hole after a fast cross, overshoots on
  each reversal and arcs back, converges in ~0.3 s after a hard stop — matches the demo's behaviour.
  Our cloud spreads a bit wider than the demo's on reversals (lighter damping); kept for readable inertia.
- Feel pass #3 (user asked for much more juice): score + combo + floating "+N", camera shake and short
  hit-stops, detach pop, consume spiral that sinks into the hole, sparks/dust/confetti, a balloon with eyes
  that reacts to danger, and a 3D parallax sky (clouds, crystals) using the depth the original's 2D look lacks.
  Shake is applied after gameplay reads the camera, so the camera-space hole and debris are unaffected.
- Balloon drifts with the wind (±0.35 u, real collision, deterministic so retries are identical) and swings
  like a pendulum; the original's balloon flies dead straight. Clearance re-checked on levels 1–8.
- Obstacles are coloured per wall (original: all white); sound is synthesized (original has music + SFX).
- Obstacle shapes (hearts, stars, sun, rings, X's, hexagons, honeycomb) are voxel masks on the chip grid, so
  their edges are stepped like the pieces they break into. Score carries across levels; a loss replays the same level (spec §8) and drops only that level's points.
- Captured fragments inside the hole's `CaptureRadius` are safe for the balloon while stragglers left outside remain dangerous, preventing unfair hits during close saves.
- Added a lightweight custom 2D `FallingObstacle` solver (`Block_Brackets`: V-ramps + destructible support bridge + upper shelf with compact rolling balls) matching the reference's brackets-with-balls mechanic without PhysX overhead.
- Added a clear dashed `FinishLine` with `"FINISH"` text and 5 gently bobbing coloured hot-air balloons, plus a smooth darkened backdrop behind win/loss HUD screens.
- Hands-on feel pass (user): iterated live in Play Mode to the final sweet spot — `ConsumeRadius` (`0.55 → 0.88`), `Attraction` (`70 → 195`), `Damping` (`2.5 → 5.0`), `MaxSpeed` (`25 → 42`), `MassJitter` (`0.35 → 0.28`), and `ConsumeDuration` (`0.22 → 0.11 s`) — brisk suction during tight hole swirls with crisp, readable inertia arcs on reversals.
- Absorption rework after reviewer feedback: the pull reached 6 u (almost the whole screen), so a circling hole dragged
  debris along without ever eating it (up to 286 of 1032 pieces after 3 s in a test). Now the pull is short and peaks at the
  rim, drag near the rim follows the hole, pieces out of reach stop, consumption is swept and starts at the visible rim,
  and the scripted spiral is gone: pieces keep their own heading inside the disc. AI analysed the reference video,
  swept parameters in a Python port and wrote code + tests; the user chose to start with the physics.
- Calmed the background so debris reads first: clouds fade into the sky, pink floating crystals removed (they looked like
  wall chips).
- Removed wind entirely (sideways balloon drift, gusts, streaks, ambient loop): the balloon now rises dead straight like in
  the original, and nothing competes with the debris.
- New hole look (still the original's white spiral, now with depth): arms stream inward and sink into a dark throat, hot rim,
  violet corona; spin and heat follow the amount being eaten. Score popups slightly smaller and translucent.
- Hands-on feedback (user): too many pieces stayed behind when the hole was snatched away (about a quarter at 40 u/s). Freshly
  torn pieces now get a 0.7 s "leash" with a 5 u pull reach, then drop back to the short reach, so they are eaten without
  bringing the endless chase back. Hole trail removed.
- Hands-on feedback (user): debris got eaten too fast to see its path. The pull now builds up over 0.25 s after the tear and
  is weaker overall, so a piece visibly comes loose, arcs and streams in (0.08 s -> about 0.2-0.3 s of flight), while the
  leash still collects it after a fast snatch.
- Final absorption values set by the user in Play Mode: `Attraction` 450, `PullBuildUp` 0.1 s, `LeashRadius` 7.5,
  `LeashDuration` 0.75 s (0.15 s from tear to rim). AI only trimmed `InfluenceRadius` 2.5 -> 2.3, because a test showed
  1-3% of the pieces orbiting a tightly circling hole forever with those values.
- Second absorption pass after comparing frame-by-frame with the reference candidate demo: removed the `7.5 u` leash,
  `HoleGrip` (killed reversal overshoot down to 1 frame), `StrayDamping = 20` (froze stragglers in mid-air), and `PullBuildUp`.
  Replaced with a convex quadratic pull (`PullExponent = 2`, `InfluenceRadius = 2.8`, `Attraction = 360`), world-space
  anisotropic damping (`Damping = 3`, `TangentialDamping = 16` scaled by pull to kill orbits without finger-velocity drag),
  `MaxSpeed = 45`, and a crisp ease-in consume (`ConsumeDuration = 0.10 s`).
- Third absorption pass, measured on the reference candidate demo: AI tracked the hole and single chips frame by frame and fitted
  our force model to them (1-2.5 px error at 720 px width). The model stayed, the values changed: pull ~3x weaker (`420 -> 150`), damping ~4x
  stronger (`3 -> 13`), `CaptureRadius` `1.8 -> 1.45`, almost no spin or random kick. Walls now peel off in rows, stream into the
  hole and leave a parked trail after a fast flick. Colours, spiral hole, sky, score and effects stay ours.
  Two tests that pinned the old feel were relaxed: the "swipe eats 85% of what it tears" check runs at 12 u/s (was 25),
  and an out-of-reach piece may brake faster.
- Hands-on feedback (user): too many leftovers. A sweep over ~200 value sets picked `Attraction` 150 -> 260 and `CaptureRadius`
  1.45 -> 1.35: about half the leftovers on normal gestures, rows still readable, pieces fly faster than in the reference.
  Very fast flicks (40 u/s) still leave about as much as before.
- Hands-on feedback (user): still too many, the hole must eat more intensely. A wider search picked `Attraction` 1100, `InfluenceRadius` 2.6,
  `CaptureRadius` 1.95, `Damping` 12. The same 9 s gesture in game now leaves 2 pieces (43, then 20 before) and tears 673 (588, 564).
  Heavy damping keeps the layered peel-off and flight stays above 0.12 s, but pieces now move clearly faster than in the reference.
- Sky and clouds replaced by a static wall 2 u behind the field (user): every obstacle, flying chip and balloon drops a shadow on it, as in
  the reference. Biggest gain in depth so far.
- Shapes are exact now (user): triangles, circles, stars, hearts were grid masks with stepped edges. The grid still cuts them into small chips,
  but edge chips follow the outline, so the silhouette stays clean while the obstacle is being eaten.
- The two thin guide circles of the original are gone (user found them unclear). The hole dents the wall instead: whatever is inside the funnel
  gets torn off, its lip is exactly the capture radius. The white spiral of the original stays, now inside a throat with real depth.
- Slightly faster pace (user): balloon rise speed 2.5 -> 2.9 u/s; Level 1 now takes about 22 s (was about 25 s), still within the 20-30 s of the spec.
- New delivery video: the user played Levels 1-3 live; AI wrote a temporary recorder (outside the project) and a scripted §9 routine
  (slow edge drag, fast cross, reversals, hard stop; decor off, balloon parked), and joined both into one file.
- Final feel pass (user, Play Mode): `Attraction` 1100 -> 900, `Damping` 12 -> 11, `TangentialDamping` 16 -> 15, `CaptureRadius` 1.95 -> 1.7,
  visible hole 0.65 -> 0.7. Two guard tests were relaxed to match, with the user's OK: overshoot after a reversal 0.5 -> 0.35 u,
  shortest flight from tear to rim 0.12 -> 0.11 s.

## Credits
- "Hot air balloon" by Poly by Google, CC-BY 3.0 (https://poly.pizza/m/8azSIUgP0ow).
- Fredoka font by The Fredoka Project Authors, SIL OFL 1.1 (https://github.com/googlefonts/Fredoka-One).
