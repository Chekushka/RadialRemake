# TASKS

Time budget from spec: **≈ 8 h total**. Estimates below are the plan; log actuals in
`Docs/SUBMISSION_NOTES.md`. Priority order = controls & absorption first, everything else after.

## Status Legend
| Symbol | Meaning |
|---|---|
| ✅ | Done, verified |
| 🔶 | Partial — note says what is missing |
| ❌ | Not started |

## 0. Setup (≈ 0.5 h)
| Item | Status | Notes |
|---|---|---|
| Unity 6000.3.31f1 + Android module, URP 3D project | ✅ | `D:\UnityProjects\RadialRemake`, no cloud link |
| Docs: AGENTS.md, CLAUDE.md, TASKS.md, Docs/SPEC.md | ✅ | |
| Folder structure + asmdefs (Runtime / Editor / Tests) | ✅ | |
| Local git + Unity .gitignore, first commit | ✅ | |
| Remove template sample content, create `Game.unity` | ✅ | SampleScene moved (GUID kept) → `_Project/Scenes/Game.unity`, only scene in build; volume profile → `Settings/GameVolumeProfile.asset` |
| Remove unused template packages | ✅ | Removed via Package Manager: visualscripting, multiplayer.center, collab-proxy, ai.navigation, timeline, cinemachine |
| Portrait setup: Android, portrait orientation, Mobile quality tier | ✅ | Active target Android, IL2CPP + ARM64, orientation Portrait, Android → `Mobile` quality tier, app id `com.prototype.radialremake`. Game view 1080×1920 is per-user (UserSettings) — set by hand in Game view |

## 1. Hole control (≈ 1 h) — top priority ✅
| Item | Status | Notes |
|---|---|---|
| `HoleSettings` SO (radii, smoothing, sensitivity) | ✅ | `Configs/Settings/HoleSettings.asset`: visual 0.65, consume 0.55, capture 1.8, sensitivity 1, sharpness 30 — first guess, tune in §2 |
| `HoleInput`: relative drag via `Pointer.current` | ✅ | Verified in Play Mode with queued mouse events: press = no jump, 200×100 px → exact world delta |
| `HoleController`: smoothing, screen clamp, `Center`, world `Velocity` | ✅ | Exponential follow (frame-rate independent), clamp keeps disc on screen. EditMode tests ×4 |
| Hole visual: black disc + spiral, visible reach | ✅ | Done in §6 (rings replaced by the funnel) |

## 2. Debris simulation (≈ 2 h) — top priority 🔶 (hands-on feel pass left)
| Item | Status | Notes |
|---|---|---|
| `Fragment` data + `DebrisSystem` arrays, preallocated | ✅ | Capacity = sum of obstacle fragment counts, computed at load |
| Detach: Attached → Free inside outer radius, inherit obstacle point velocity | ✅ | Point velocity from last frame's obstacle pose (moving + rotating obstacles) |
| Simulate: attraction to CURRENT center, mass, damping, max speed, tumble | ✅ | Swirl force removed (caused endless orbits, see Gotchas). `DebrisSettings.asset`: convex gravity pull (`u^PullExponent`, `InfluenceRadius` 2.6) + anisotropic world-space damping (`Damping` 12 + `TangentialDamping` 16 × pull near rim). No leash, no `HoleGrip`, no `StrayDamping`. dt clamped to 1/30 |
| Consume: Free → Consumed inside inner radius, shrink into center, recycle | ✅ | Swept test at the disc rim; the piece keeps its heading and collapses (ease-in `1 - t²`) inside the disc over `ConsumeDuration` (0.10 s), then Dead (skipped). `ConsumedThisFrame` for score/juice |
| `FragmentRenderer` with `RenderMeshInstanced` | ✅ | One prism mesh + one material for every chip; outline (≤ 8 corners) and colour are instance data, so clipped edge chips add no draw calls. Batches of ≤1023, off-screen chips skipped, chips cast shadows |
| Test wall generated at runtime (grid) for early feel testing | ✅ | Replaced in §3 by sliced `FragmentedObstacle`s (`Obstacles/SlicedWallTop`, `SlicedWallLeft`); `GridWall` deleted. **R** key resets (editor/dev builds) |
| EditMode tests: integration step, state transitions | ✅ | 8 tests in `DebrisSystemTests` (12 total, all green) |
| Feel pass #1 vs reference videos (spec §9 routine) | ✅ | Tuned after hands-on Play Mode passes: `ConsumeRadius` 0.55→0.88, `Attraction` 70→195, `Damping` 2.5→5.0, `MaxSpeed` 25→42, `MassJitter` 0.35→0.28, `ConsumeDuration` 0.22→0.11 s — brisk suction during tight swirls with clean reversal arcs |
| Match debris motion to the candidate reference video (user asked) | 🔶 | Force model unchanged, values fitted to chips tracked in the video, then made more intense with fewer leftovers (user): `Attraction` 1100 (fit: 150), `InfluenceRadius` 2.6 (2.35), `Damping` 12 (13), `TangentialDamping` 16 (14), `CaptureRadius` 1.95 (1.45), low spin / kick / mass jitter, `DetachPop` 0.08, `ConsumeDuration` 0.12 s. Same hole path replayed in Play Mode and compared by frames. Left: hands-on pass by user, new delivery video |
| Absorption rework after reviewer feedback (6/10: debris chases the hole forever) | 🔶 | Replaced leash (`7.5 u`), `HoleGrip` (`0.7`), `StrayDamping` (`20`), `PullBuildUp` and `Sqrt` pull with pure world-space convex gravity (`Attraction` 360, `InfluenceRadius` 2.8, `PullExponent` 2.0) + anisotropic tangential damping (`Damping` 3, `TangentialDamping` 16, `MaxSpeed` 45) + brisk ease-in consume (`ConsumeDuration` 0.10 s). 64/64 EditMode tests green (0 B/frame). Left: hands-on Play Mode feel pass, visual shadow/contrast pass if desired, new video |

## 3. Sliced wall with volume (≈ 1 h) ✅
| Item | Status | Notes |
|---|---|---|
| `WallSlicer` editor tool: X×Y grid, thickness, exact outline | ✅ | **Slice** button on `FragmentedObstacle` inspector. Cells stretched to fill exactly, edge chips cut along the outline, slivers < 35% of a cell join a neighbour. Baked to `Art/Meshes/<Shape>_<size>.asset` (`SlicedShape` + whole mesh). **No bevels** on purpose: beveled chips would draw a groove grid over the intact remainder |
| `FragmentedObstacle`: whole mesh until first capture, then fragments | ✅ | `DebrisSystem.ObstacleBroken` → hide whole mesh; `FragmentRenderer` skips attached pieces of intact obstacles. Verified seamless before and after the swap |
| Inner cut visible: side faces shaded (lighting / darker side color) | ✅ | Obstacles 1.2 u thick (was 0.6; all blocks re-sliced). Sun from upper-right-front (25°, 332°, 1.8; angle measured on the reference shadows) + Trilight ambient (sky 0.62/0.66/0.74, equator 0.42/0.43/0.50, ground 0.42/0.38/0.50): front, lit side and tinted dark bottom read as three tones. Free chips also tumble out of plane (`TumbleRatio`, 0 = flat 2D spin) so thickness shows in flight |
| Camera: front view, perspective with narrow FOV so side faces read | ✅ | Moved to z = -20, FOV 47.9° (same 17.78-unit visible height, stronger perspective on cut faces) |

## 4. Balloon & game loop (≈ 1 h) ✅
| Item | Status | Notes |
|---|---|---|
| Balloon rises at constant speed; camera follows on Y | ✅ | `BalloonController` (rise 2.9 u/s, `Prefabs/Balloon.prefab`: Poly by Google hot-air balloon model, CC-BY, see `Docs/ASSETS.md`). Camera Y = balloon + offset so balloon sits 20% from bottom (`_balloonScreenHeight`) |
| Collision: balloon circle vs Attached + Free fragments outside CaptureRadius | ✅ | `DebrisSystem.OverlapsDangerous` & `NearestDangerous`: Attached + Free stragglers outside `CaptureRadius` (1.95 u) are dangerous; Free chips inside `CaptureRadius` and Consumed chips are safe (spec §7). Tests cover all states |
| `GameSession`: Lost → instant retry (reset, no scene reload); finish → Won | ✅ | Fresh tap after end restarts (finger held from the crash doesn't). Finish = `_finishY` (20) on `GameBootstrap` until §5 `LevelBuilder`. Verified in Play Mode: hole aside → Lost at wall, hole idle → Won. 2 tests |
| Minimal HUD: progress bar, retry feedback | ✅ | `HUD` canvas: top progress bar (anchor-driven fill), TMP message + smooth dimmed `Overlay` backdrop on win/loss. Balloon hides on loss |

## 5. Level content (≈ 1 h) ✅
| Item | Status | Notes |
|---|---|---|
| `BlockDefinition` (prefab + height + difficulty category) + block library SO | ✅ | `BlockDefinition` SOs + `BlockLibrary` in `Configs/Blocks/` (library added in §8) |
| `LevelDefinition` (ordered block list) + `LevelBuilder` | ✅ | `Configs/Levels/Level_01` (start y 4, blocks A→B→C). `LevelBuilder.Build` stacks prefabs under a runtime `Level N` root; finish = top of last block. Retry resets motions in place, no rebuild |
| Block A: sliced wall (the required volumetric obstacle) | ✅ | `Block_Walls` (h 18): full-width wall 8.36×2.64 + two off-centre walls |
| Block B: rotating/moving obstacles (`Rotator` / `Mover`, activation on enter view) | ✅ | Level_01 = `Block_Walls` (18) → `Block_Hearts` (16, `Mover`) → `Block_StarSpin` (18, `Rotator` + 2 `Mover`). Earlier `Block_Spinners` stays in the library. Motion = pure function of time since activation (2 u above top edge) → identical retries |
| Block C: third block (e.g. funnels / shapes) | ✅ | Now `Block_StarSpin` in Level_01; `Block_Funnel` (h 20, in library): non-destructible dark `\ /` funnel + side walls (`SolidObstacle`, kills balloon; 0.77 u clearance on the balloon path), sliced cluster, moving + static bars |
| Level length tuned to 20–30 s | ✅ | Finish y 56, balloon from −5.33 at 2.5 u/s ≈ 24.5 s. 1400 fragments. Play Mode 2026-12-21: bot run wins in 24.7 s; idle run loses in Block_Hearts (y≈33) |
| Shaped obstacles + new blocks (user asked) | ✅ | `ObstacleShape`: circle, ring, diamond, triangle, star, sun, heart, X, hexagon, honeycomb; exact outlines from `ShapeGeometry` (were grid masks with stepped edges until 2026-12-22). 6 new blocks: Easy `Block_Hearts`, `Block_Circles`; Medium `Block_StarSpin` (rotating star + sliding hexes), `Block_RingCross` (sliding ring + counter-rotating X's); Hard `Block_Sun` (rotating sun), `Block_Hive` (honeycomb wall + spinning hexes + sliding hive). Library 12 blocks. **Level_01 now Walls → Hearts → StarSpin** (sliced wall + rotation still covered) |
| Run score across levels (user asked) | ✅ | Score carries across levels; loss shows "Game over / New best" with level score, level best and levels cleared, tap → same level again (spec §8), that level's points dropped. Best is per level (PlayerPrefs, win or loss). Win screen: level score + run total + level best. Pieces eaten after the attempt ends don't count |
| Falling/rolling physics block + finish visuals (user asked) | ✅ | `FallingObstacle` (custom 2D circle physics, zero PhysX/alloc, deterministic retry, collides with `SolidObstacle`s, other balls, and intact fragments of other obstacles so eating a support shelf drops/rolls the balls). `Block_Brackets` (18 u, Medium) added to `BlockLibrary` (13 blocks) and `Level_01` (`Block_Walls` → `Block_Brackets` → `Block_StarSpin`, finish y 58 ≈ 25.3 s). `FinishLine` adds dashed line, "FINISH" label, and 5 coloured bobbing hot-air balloons |

## 6. Feel & polish (≈ 1 h, spend leftover time here) 🔶 (hands-on pass by user left)
| Item | Status | Notes |
|---|---|---|
| Feel pass #2: record spec §9 routine, compare with demo frames | ✅ | Scripted routine (balloon parked, decor off): slow edge drag → fast cross → 3 reversals → hard stop. Sheet: `Docs/References/feel_pass2_sheet.png`. Trail lags the hole, overshoots on reversal and arcs back, converges after stop. Differences in SUBMISSION_NOTES. Hands-on pass still the user's |
| Toggle for decorative effects (spec: motion must read without them) | ✅ | `GameBootstrap._decorativeEffects` (V key in dev builds): spiral spin (`_RadialDecor` global) + consume pulse. Routine above ran with it off |
| Juice: hole pulse on consume, light camera shake, subtle audio (optional) | ✅ | Consume pulse, balloon pop burst, camera shake + hit-stop (feel pass #3). Audio: 7 SFX synthesized by `Tools/generate_sfx.py` (eat — pitch rises with combo, detach crack, obstacle break, combo chime, balloon pop, win arpeggio, burner whoosh), played by `GameAudio`, frequent ones rate-limited |
| Colour + extra effects (user asked) | ✅ | Per-obstacle pastel colour (`DebrisSettings._obstacleColors`, cycled in level order; colour is instance data for pieces); dust takes the obstacle colour. Hole light, streams and rim glow shift to the combo colour. |
| Hole look + reach zone (user asked) | ✅ | `BlackHole.shader`: spiral throat with real depth (shifts with perspective, leans behind fast moves), white-hot rim, thin streams of matter from the edge of the reach. Guide rings removed: the reach is now a funnel dented into the back wall, its lip = `CaptureRadius`. The hole lights cut faces near it. Decor off (V) keeps the hole and the funnel |
| Feel pass #3: score, combo, popups, shake, hit-stop (user asked) | ✅ | `ScoreCounter`: +1 per piece × combo (step 35 pieces, gap 0.6 s, max x5). `ScorePopups`: "+N" summed per 0.15 s, combo-coloured, camera-relative. HUD count-up score + "xN COMBO" punch. `GameFeel`: trauma shake (applied after gameplay reads the camera, so hole/debris unaffected) + hit-stop on 30-piece bursts (45 ms, 0.8 s cooldown) and on loss (140 ms); hole and UI tick on real time. All in `Configs/Settings/FeedbackSettings` (shake strength 0 = off) |
| Fragment reactions | ✅ | Detach: scale pop (visual only, collision radius unchanged) + dust puff. Consume: ease-in spiral into the centre, sinks behind the disc (+Z), sparks swirl in. Obstacle break: small shake. Win: confetti |
| Living balloon | ✅ | **Wind removed 2026-12-22 (user): drift, gusts, streaks, audio loop; balloon rises straight.** Before that: Real wind drift (±0.35 u, collision moves too, pure function of flight time; clearance checked on levels 1–8). `BalloonView` on `Visual`: damped pendulum driven by drift + gusts (basket swings), buoyancy bob, burner flame (pilot + random flares, flare + small lift on combo step, constant on win), fear lean, eyes (white + rim + pupil) track the threat or the hole, blink, widen on fear. No scale tricks |
| Back wall with shadows + font (user asked) | ✅ | `BackWall`: static tiled wall at z = 2 (replaced the sky and clouds), catches the shadows of obstacles, chips and balloons like in the reference; colours still shift with level progress (green → blue → sunset). 1024 shadow map, own 4-tap filter. MSAA 4x for the now exact edges. Font: Fredoka Bold (OFL) SDF with outline + shadow on all texts |

## 7. Performance (≈ 0.5 h) 🔶 (on-device numbers need a phone)
| Item | Status | Notes |
|---|---|---|
| Android build, Profiler during mass absorption | 🔶 | Dev APK builds clean (IL2CPP ARM64, 43 MB, `Builds/Android/RadialRemake-dev.apk`, profiler auto-connect). No device was connected → on-device fps not measured. Editor Play Mode, §9 routine on a 456-chip wall: `Radial.Debris` avg 0.07 ms / max 0.4, `Radial.Collision` 0.02, `Radial.FragmentRender` 0.04 ms per frame. Markers are in `GameBootstrap` for the device capture |
| Zero GC alloc per frame in hot paths | ✅ | EditMode test: 1600 chips, tick + collision + render for 190 frames = 0 bytes. Play Mode: whole `GameBootstrap.Update` = 0 B/call during absorption (remaining per-frame GC in the Profiler is Editor overhead) |
| Burst/Jobs or spatial grid — only if profiling demands | ✅ | **Not needed** (decision): our whole sim ≈ 0.13 ms/frame in Editor Mono; even 10× slower on a budget phone stays ≈ 1–2 ms of a 16.6 ms frame. Brute-force collision 0.02 ms → no grid. Revisit only if the device capture disagrees |

## 8. Bonus: level generator ✅
| Item | Status | Notes |
|---|---|---|
| `DifficultyTemplate` SO ×2 (e.g. Easy→Medium→Easy) | ✅ | `Configs/Templates/EasyMediumEasy`, `MediumHardMedium` |
| `LevelGenerator` seeded by level number; static levels first, then generated | ✅ | `Configs/Levels/LevelProgression`: static `Level_01`, then generated (seed = level number, 3 blocks). Win + tap → next level (world rebuilt, debris arrays resized at load only); loss + tap → same level. HUD shows "Level N"; **N** skips a level in dev builds. Block library = 12 blocks (incl. 6 shape blocks). Generated levels 56–62 u ≈ 24–27 s |
| EditMode test: same seed → same block sequence | ✅ | + slots follow template difficulty, other seeds differ, static levels come first (30 tests total) |

## 9. Delivery
| Item | Status | Notes |
|---|---|---|
| Playthrough video incl. spec §9 routine | ✅ | `Builds/RadialRemake_Playthrough_2026-12-23.mp4` (720×1520, 60 fps, stereo, 93.9 s): user live gameplay, Levels 1–3 with one loss + instant retry (0:00–1:17), then the scripted §9 routine on one wall with decor off (1:17–1:34). Replaces the 2026-12-21 videos, which show the old hole and background |
| Archive project without `Library/` (also skip `Temp/`, `Logs/`, `obj/`, `UserSettings/`) | 🔶 | **Outdated (2026-12-21): rebuild before delivery, and update the video name in `Builds/Хід роботи.txt`.** `Builds/RadialRemake_Submission.zip` created cleanly via `git archive` (no `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, `.git/`, or reference `.mp4`s) |
| `Docs/SUBMISSION_NOTES.md`: changes vs original, AI delegation, time | 🔶 | File created, filled during dev |

## Open Questions
- [ ] Spec asks for **OpenAI Codex (GPT-6.3 Astra)**; development uses Claude. User to decide how to
      phrase it in the submission. Context lives in `AGENTS.md` so Codex can take over at any time.
- [ ] Detach rule: pure radius (every Attached fragment inside outer radius) vs. only "exposed"
      fragments (having a free neighbour). Start with radius; revisit if bites look wrong.
- [x] Chips orbiting the hole forever — root cause: constant tangential swirl force balanced by damping → stable orbit at r = swirl²·A/(m·damping²) (≈1.06 for light chips, > consume 0.55). Swirl removed; pull is purely central. Regression test added.
- [x] Parked stragglers kept tumbling forever — added `SpinDamping` (1/s, default 1): spin halves every ~0.7 s, so flight tumble stays visible and parked pieces come to rest. Test added.
- [x] Idle hole carves a straight column → countered by level design only (user): sliders/rotating bars refill the column. Re-checked 2026-12-21 on Walls → Hearts → StarSpin: idle hole eats a column through the walls, idle run still loses at the moving hearts (y≈33).
- [x] Non-destructible obstacles: dark funnel + side walls in block C, balloon dies on touch, hole can't eat them (user). Debris passes through them (no debris-vs-wall collision).
- [x] Fragment simulation: custom struct-array sim + instanced rendering, no PhysX (user, setup).
- [x] Context files: `AGENTS.md` main, `CLAUDE.md` imports it (user, setup).
- [x] Unity version: 6000.3.31f1 = latest 6.3 LTS at setup time (2026-12-21).

## Agent Setup (max 2)
- **Agent A — main (Opus 5.5):** owns gameplay code (§1–§5), drives the Unity Editor. Default:
  work with this one only.
- **Agent B — optional helper:** use for (a) read-only code review after each section, or
  (b) disjoint work in parallel once §2 is stable: `WallSlicer` editor tool (`Scripts/Editor/`)
  or bonus generator (`Scripts/Runtime/Levels/` + tests). Must not touch Agent A's files and must
  not open the Editor while A has it open.

## Recommended Implementation Order
1. §0 remaining setup → 2. §1 hole → 3. §2 debris on runtime test wall (feel first!) →
4. §3 sliced wall → 5. §4 balloon/loop → 6. §5 blocks/level → 7. §6 feel → 8. §7 perf →
9. §8 bonus (if time) → 10. §9 delivery.
