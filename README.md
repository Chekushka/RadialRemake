# RadialRemake

A 3D portrait-mode Unity prototype remaking **RADIAL** (Voodoo, 2018), built with **Unity 6000.3.31f1 (6.3 LTS)** and URP.

A hot-air balloon rises toward the finish line while the player drags a **black hole** ahead of it to tear small volumetric fragments off obstacles and pull them in before the balloon collides.

---

## Key Features

- **Camera-space black hole control (`HoleInput`, `HoleController`)**
  - Unified touch/mouse relative drag via Unity Input System (`Pointer.current`) with frame-rate-independent exponential smoothing and screen clamping.
  - Black hole visual (`BlackHole.shader`): spiral arms streaming into a dark throat with a hot rim that heats up while eating. The back wall dents around the hole, and the lip of the dent is exactly the capture radius.
- **Custom 2D inertia-driven debris simulation (`DebrisSystem`, `FragmentRenderer`)**
  - No PhysX / `Rigidbody` or runtime `GameObject` per fragment: fragments live in preallocated struct arrays and render via batched `Graphics.RenderMeshInstanced` (≤ 1023 instances per draw call).
  - Short-range central attraction to the **current** hole position, strongest at the rim, with per-fragment mass jitter, world-space damping that is stronger sideways near the rim, spin damping, and slight 3D tumble — producing visible inertia, curved arcs on sharp reversals, and clean convergence without endless orbits.
  - Fragments already inside the hole's capture radius (`CaptureRadius`) or in the `Consumed` shrink state are safe for the balloon; stragglers left outside remain dangerous.
- **Volumetric editor slicer (`WallSlicer`, `FragmentedObstacle`)**
  - Editor tool slices rectangular and shaped obstacles (`Circle`, `Ring`, `Diamond`, `Triangle`, `Star`, `Sun`, `Heart`, `Cross`, `Hexagon`, `Honeycomb`) into small 1.2-unit-deep chips whose edges follow the exact outline; all chips share one prism mesh.
  - Intact obstacles render as a seamless union mesh (`Whole`) and swap invisibly to instanced fragments on the first detached chip, revealing the shaded inner cut faces.
- **Falling & rolling physics obstacles (`FallingObstacle`, `Block_Brackets`)**
  - Lightweight deterministic 2D circular rigid-body solver (no PhysX) supporting gravity, bounce, rolling spin, and collisions against `SolidObstacle` ramps, other falling balls, and intact fragments of other obstacles — carving a support bar causes balls to tip, roll, and drop into the gap.
- **Level progression & seeded generator (bonus)**
  - `Level_01` (~22 s): `Block_Walls` → `Block_Brackets` → `Block_StarSpin` → dashed `FinishLine` with label and bobbing multi-colour finish balloons.
  - After static levels, `LevelGenerator` builds deterministic levels from a 13-block library and 2 difficulty templates (`EasyMediumEasy`, `MediumHardMedium`) seeded by level number.
  - Instant in-place retry on loss (same level, no scene reload); score carries across levels while best score is persisted per level.
- **Game feel, audio & visuals**
  - Living balloon (`BalloonView`): straight rise, damped pendulum lean away from threats, burner flares, and eyes tracking threats or the hole.
  - Score + combo multiplier, camera-relative pooled popups (`ScorePopups`), trauma camera shake + hit-stop (`GameFeel`), capped particle bursts (`FeedbackEffects`), a shadow-catching back wall (`BackWall`), and 7 synthesized WAV SFX (`Tools/generate_sfx.py`).
  - Decorative effects toggle (`V` in Editor / dev builds) to inspect raw debris motion per spec §9.

---

## Performance & Verification

- **Zero GC allocations per frame** on the hot path (`DebrisSystem.Tick` + `OverlapsDangerous` + `FragmentRenderer.Render`), locked in by an EditMode regression test (1,600 fragments × 190 frames = 0 bytes).
- **74 passing EditMode tests** (`Assets/_Project/Tests/EditMode/`) covering debris integration, orbit regression, capture safety, hole smoothing/clamping, wall slicing & exact shapes, falling-ball ramp/shelf physics, scoring/feel, and generator determinism.
- Target frame rate explicitly set to **60 fps** for Android (`IL2CPP` + `ARM64`, Mobile URP quality tier).

---

## Architecture

Flat composition-root design with no static singletons and no runtime `FindObjectOfType`:

```text
GameBootstrap (single explicit Update order)
  ├── Input & Hole      : HoleInput → HoleController → HoleView
  ├── World & Physics   : BalloonController → ObstacleMotion (Mover/Rotator) → FallingObstacle
  ├── Debris & Render   : DebrisSystem → FragmentRenderer (Graphics.RenderMeshInstanced)
  ├── Loop & Levels     : GameSession, LevelProgression, LevelBuilder, LevelGenerator, FinishLine
  └── Feel & UI         : GameFeel, ScoreCounter, ScorePopups, FeedbackEffects, GameAudio, BalloonView, BackWall, GameHud
```

All tuning parameters live in ScriptableObjects under `Assets/_Project/Configs/` (`HoleSettings`, `DebrisSettings`, `FeedbackSettings`, `BlockLibrary`, `LevelProgression`).

---

## Running the Project

1. Open in **Unity 6000.3.31f1** (6.3 LTS).
2. Open [`Assets/_Project/Scenes/Game.unity`](Assets/_Project/Scenes/Game.unity).
3. Set the Game view to portrait aspect (e.g. `1080×1920` or `9:19.5`) and press **Play**.
4. Drag anywhere in the Game view with mouse or touch to steer the black hole.

### Dev Shortcuts (Editor / Development Builds)

| Key | Action |
|---|---|
| `R` | Instant retry of the current level |
| `N` | Skip to the next level (static → generated) |
| `V` | Toggle decorative effects (streams, glow, pulses, particles, shake, hit-stop) |

### Running Tests

Open **Window → General → Test Runner → EditMode** and click **Run All** (all 74 tests should pass).

---

## Project Layout

```text
Assets/_Project/
  Art/        Materials, procedural shaders, generated meshes, Fredoka font, balloon model
  Audio/      Synthesized SFX (generated by Tools/generate_sfx.py)
  Configs/    ScriptableObjects (Settings, Blocks, Levels, Templates)
  Prefabs/    Balloon, Hole, 13 reusable level blocks
  Scenes/     Game.unity
  Scripts/    Runtime/ (Radial.Runtime) and Editor/ (WallSlicer, inspectors)
  Tests/      EditMode/ (74 unit & regression tests)
Docs/
  SPEC.md              Task specification & reference notes
  SUBMISSION_NOTES.md  Changes vs original, AI delegation log, time log
  ASSETS.md            External assets & licence log
Tools/
  generate_sfx.py      Deterministic numpy SFX synthesizer
```

---

## Credits

- **Hot air balloon** model by Poly by Google — [CC-BY 3.0](https://poly.pizza/m/8azSIUgP0ow)
- **Fredoka Bold** font by The Fredoka Project Authors — [SIL OFL 1.1](https://github.com/googlefonts/Fredoka-One)
- All sound effects synthesized in-project via [`Tools/generate_sfx.py`](Tools/generate_sfx.py)
