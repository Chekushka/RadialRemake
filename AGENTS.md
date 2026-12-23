# RadialRemake — AI Context File

> **For AI assistants (Claude Code / Codex):** read this file + `TASKS.md` before any work.
> Full task spec: `Docs/SPEC.md`. Update `TASKS.md` as work progresses; log AI usage and time in
> `Docs/SUBMISSION_NOTES.md`. If this file disagrees with the code, flag it — don't silently trust either.

## What This Project Is

Test task for a Unity Developer position: a short 3D portrait-mode prototype remaking **RADIAL**
(Voodoo, 2018). A balloon rises to the finish; the player drags a **black hole** ahead of it, which
tears small fragments off obstacles and sucks them in. **Grading weight: feel of hole control +
absorption, closeness to the original, clean/simple code, mobile performance.** Time budget ≈ 8 h.

Scope: one level (20–30 s) of 3 blocks, ≥1 block with moving/rotating obstacles, one sliced wall with
visible thickness, instant retry. Bonus: seeded level generator (2 templates).

## Tech Stack

| Tool | Use |
|---|---|
| Unity **6000.3.31f1** (6.3 LTS) | Required by spec. Do not upgrade. |
| URP (3D template, Mobile quality tier) | Rendering; own small shaders (`Art/Shaders`), one sun with a 1024 shadow map. |
| Input System (`Pointer.current`) | One code path for touch + mouse. No legacy `Input`. |
| `Graphics.RenderMeshInstanced` | Draws all chips of the level with one shared prism mesh and one material; each chip's outline is instance data. |
| ScriptableObjects | Tuning settings, block library, levels, generator templates. |
| Packages (manifest) | URP 17.3, Input System 1.20, uGUI 2.0 (incl. TMP), Test Framework 1.6, Pipeline 1.2 (Unity CLI bridge), IDE packages. Template extras + Cinemachine removed — camera follow is one line. |
| uGUI + TextMeshPro | Minimal HUD (progress, retry). No `OnGUI`. |
| Unity Test Framework (EditMode) | Pure-math tests: debris integration, generator determinism. |

**Explicitly NOT used (and why):**
- **No PhysX / Rigidbody per fragment** — custom 2D simulation over struct arrays (decided with user).
  Cheaper on budget phones, full control of feel.
- **No GameObject per fragment** at runtime — fragments are data + instanced draws.
- **No DI framework, no UniTask, no Burst/Jobs (yet)** — overkill for 8 h; Burst only if profiling
  on device demands it (record the decision in TASKS).
- No Z movement anywhere in gameplay. Z only for geometry thickness / render order / visuals
  (the back wall sits at z = 2).

## Core Model (how the game works)

```
Camera ── follows balloon on Y (world scrolls past)
Hole   ── lives in CAMERA space: worldPos = cameraOrigin + screenOffset (dragged by finger delta)
Balloon── moves up at constant speed, fixed screen position (~bottom 20%)
Obstacles ── own N fragments; fragment state machine:
   Attached ──(inside OUTER radius)──► Free ──(inside INNER radius)──► Consumed ──► recycled
   Attached: pose = obstacle.localToWorld * localPose   (moves/rotates with obstacle; dangerous)
   Free:     own velocity + angular velocity, simulated (dangerous to balloon)
   Consumed: keeps its own heading relative to the hole, shrinks inside the disc (SAFE for balloon even while visible)
```

Debris force model (per Free fragment, per frame, XY only):
```
d    = holeCenter - pos                                     // CURRENT hole center, never a stored path
pull = InverseLerp(InfluenceRadius, ConsumeRadius, |d|)^PullExponent  // convex: gentle peel-off at edge, sharp slurp at rim
a    = Attraction * pull * dir(d) / mass                    // purely central — no tangential force
// Anisotropic world-space damping (no HoleGrip, no leash):
v_rad = dot(vel, dir(d)) * dir(d) ; v_tan = vel - v_rad
vel   = v_rad * exp(-Damping*dt) + v_tan * exp(-(Damping + TangentialDamping * pull)*dt) ; clamp |vel| to MaxSpeed
pos  += vel*dt ; rot += angVel*dt
```
Consume test is swept in the hole's frame (a fast hole can jump over a piece between frames).
Initial velocity on detach = obstacle point velocity (+ small random kick). Inertia must be visible:
after a sharp hole reversal debris keeps flying briefly, then arcs back or parks if the hole is gone. **Never** lerp debris to the finger.

## Architecture

Plain MonoBehaviours + plain C# classes, one composition root. Keep it flat and readable.

| Piece | Kind | Role |
|---|---|---|
| `GameBootstrap` | MonoBehaviour | Composition root in `Game.unity`: creates/wires systems, owns the update order. |
| `GameSession` | C# class | State: Playing / Lost / Won; restart = reset systems, **no scene reload**. |
| `HoleInput` | C# class | Pointer delta → target offset (relative drag, not absolute teleport). |
| `HoleController` | MonoBehaviour | Moves hole toward target (tunable smoothing), clamps to screen, exposes `Center`. |
| `DebrisSystem` | C# class | Owns all fragment data arrays; detach / simulate / consume. The heart of the game. |
| `FragmentRenderer` | C# class | Fills instance arrays (matrix, up to 8 outline corners, colour) for on-screen chips, calls `RenderMeshInstanced`. |
| `FragmentedObstacle` | MonoBehaviour | Authored obstacle: `Whole` child mesh + baked `SlicedShape` (SO: chips and their convex parts, shared by all obstacles of that shape and size). Shows the whole mesh until `DebrisSystem.ObstacleBroken`. |
| `ObstacleMotion` (`Rotator`, `Mover`) | MonoBehaviour | Deterministic motion (pose = f(time since activation)); activates 2 u before entering view; ticked by `GameBootstrap`. |
| `FallingObstacle` | MonoBehaviour | Lightweight 2D circular body (gravity, bounce, rolling spin, no PhysX) for falling/rolling destructible balls; collides with solids, other balls, and intact fragments of other obstacles. Ticked by `GameBootstrap` before `DebrisSystem`. |
| `FinishLine` | MonoBehaviour | Dashed line, "FINISH" label, and 5 gently bobbing differently coloured hot-air balloons positioned at `_finishY`. |
| `SolidObstacle` | MonoBehaviour | Non-destructible dark box (scaled cube); balloon circle-vs-box → lose, also provides circle-vs-box contact for `FallingObstacle`. Hole and debris ignore it. |
| `BalloonController` | MonoBehaviour | Constant straight rise, collision radius, pop. `GameBootstrap` checks `DebrisSystem.OverlapsDangerous` → `GameSession.Lose()`. (Not `Balloon`: clashes with namespace `Radial.Balloon`.) |
| `GameHud` | MonoBehaviour | Progress bar, count-up score, combo label, end message; subscribes to `GameSession` events. |
| `GameFeel` | C# class | Only owner of camera shake (trauma) and hit-stop (`Time.timeScale`); ticks on real time. |
| `ScoreCounter` / `ScorePopups` | C# class / MonoBehaviour | +1 per eaten piece × combo multiplier; pooled world-space "+N" texts summed per short window. |
| `FeedbackEffects` | MonoBehaviour | Sparks / dust / confetti via `ParticleSystem.Emit(EmitParams)`, capped per frame. |
| `GameAudio` | MonoBehaviour | Round-robin one-shot voices; frequent SFX rate-limited, eat pitch rises with combo. Clips synthesized by `Tools/generate_sfx.py`. |
| `BalloonView` | MonoBehaviour | Visual-only life on the balloon's `Visual` child: bob, fear lean from nearest dangerous piece, eyes, cheer. |
| `HoleView` | MonoBehaviour | Drives `BlackHole.shader` (throat with depth, hot rim, matter streaming in from the edge of the reach) and publishes `_RadialHole` / `_RadialGlow` globals: the wall caves in and obstacles heat up around the hole. |
| `BackWall` | MonoBehaviour | Static tiled wall at z = 2, the only shadow receiver. Colours follow level progress. `BackWall.shader` bends it into a funnel whose lip is exactly `CaptureRadius` — this replaces the old guide rings. |
| `LevelBuilder` | static class | Instantiates block prefabs from a `LevelDefinition` stacked along Y (prefab pivot = block bottom centre); returns finish Y. |
| `LevelProgression` | ScriptableObject | Level N → blocks: static `LevelDefinition`s first, then `LevelGenerator` (seed = N). |
| `LevelGenerator` (bonus) | static class | Seeded: template → difficulty slots → random block of that category from `BlockLibrary`; repeats templates to the block count. |
| `WallSlicer` | Editor tool | **Slice** button on `FragmentedObstacle`: takes the exact shape from `ShapeGeometry` (convex polygons per `ObstacleShape`), cuts it with an X×Y grid, joins slivers to a neighbour, bakes a `SlicedShape` + whole mesh into `Art/Meshes` (one asset per shape and size, rewritten in place). Obstacles are 1.2 u thick (solids too). |

**Update order** (single `Update` in `GameBootstrap`, explicit, no per-object `Update` chains):
input → hole → obstacle motion → debris (detach, simulate, consume) → balloon collision → feedback
(score, popups, balloon view, shake/hit-stop) → render → wall. World systems use scaled `dt` (hit-stop);
hole, HUD and popups use real time so control never stalls.

**Rules:**
- Level change (win → next) destroys the `Level N` root and rebuilds; `DebrisSystem` is recreated with that
  level's exact capacity, `FragmentRenderer` is refilled. Score is a run: it carries across levels (`ScoreCounter.StartLevel`), best score is **per level** (PlayerPrefs `Radial.BestScore.L<n>`, updated on win and loss); after a loss the next tap replays the **same level** (same blocks/seed, spec §8) as an instant in-place restart, dropping that level's points (`ScoreCounter.RewindLevel`).
- Systems talk via direct references set in `GameBootstrap` + C# events on `GameSession`
  (`Lost`, `Won`, `Restarted`). No static singletons, no `FindObjectOfType` at runtime.
- Tuning values live in ScriptableObjects (`HoleSettings`, `DebrisSettings`), never hard-coded.
  Tune in Play Mode — SO changes persist.
- No allocations per frame in hot paths (debris loop, renderer, collision). Preallocate.
- Spatial queries: start with brute force per obstacle AABB; add a uniform grid only if profiling says so.

## Folder Map

```
Assets/
  _Project/
    Art/            Materials/, Meshes/ (generated fragment meshes), Models/
    Configs/        SO instances: Settings/, Blocks/, Levels/, Templates/
    Prefabs/        Hole, Balloon, Obstacles/, Blocks/
    Scenes/         Game.unity (only gameplay scene)
    Scripts/
      Runtime/      Radial.Runtime.asmdef
        Core/  Hole/  Debris/  Obstacles/  Balloon/  Levels/  UI/  Feel/  Background/
      Editor/       Radial.Editor.asmdef (WallSlicer, inspectors)
    Tests/
      EditMode/     Radial.Tests.EditMode.asmdef
  Settings/         URP assets from the template — keep, don't move
Tools/
  generate_sfx.py   Synthesizes Assets/_Project/Audio/*.wav (numpy, fixed seed): python Tools/generate_sfx.py
Docs/
  SPEC.md           Full translated task spec + our video observations
  SUBMISSION_NOTES.md  Running log: time, AI delegation, changes vs original (needed for delivery)
  ASSETS.md         External assets to find (with search terms) + licence log of imported ones
  References/       Demo videos (git-ignored) + contact sheets (committed)
```
`Assets/InputSystem_Actions.inputactions` — template project-wide actions asset; unused (we read `Pointer.current`), kept to avoid settings warnings.

## Key Data Types

```
struct Fragment            // one element of DebrisSystem arrays (SoA ok if profiling asks)
  Vector2 Position, Velocity; float Rotation, AngularVelocity; float Scale, Mass, Radius;
  Vector2 TumbleAxis; float TumbleAngle;   // out-of-plane tumble, visual only (shows chip thickness)
  Vector2 LocalPosition; float LocalRotation;  // pose relative to the obstacle while Attached
  float ConsumeProgress;  // 0..1 shrink progress while Consumed
  float Age;              // seconds since detach
  // Consumed: LocalPosition and Velocity are relative to the hole
  short ObstacleIndex;
  FragmentState State;    // Attached / Free / Consumed / Dead
```
- `Consumed` fragments are excluded from balloon collision — spec requirement.
- Attached fragment world pose is derived, not stored, while Attached (obstacles move/rotate).
- Fragment count per level is bounded at load → preallocate arrays, never grow during play.

## Coding Conventions

- C# style: follow the `unity-dev` skill. Namespace `Radial.*` matching folder.
- `[SerializeField] private` fields, no public mutable fields. `sealed` by default.
- Comments only for non-obvious *why*. Known shortcuts: `// shortcut: <limit>, <when to upgrade>`.
- All files, code, comments, commit messages: **English**.
- Every non-trivial pure logic piece (force integration, state transitions, generator) gets an
  EditMode test.

## Working Rules (from the user)

- User writes in Ukrainian; the assistant translates to English, **thinks and works in English**,
  answers the user in Ukrainian. Everything written to disk is English.
- User controls session size and context; there is no "one task per session" rule — do as many
  TASKS items as the user says.
- Max **2 agents** at a time (see "Agent Setup" in `TASKS.md`). Never two agents editing the same
  files; only one agent drives the Unity Editor.
- When you spot an inaccuracy, missing requirement or bug — fix it right away and list it in the
  final report of the turn. Important / design decisions → ask the user (multiple-choice question
  tool), don't guess.
- **Keep output short** — context is limited. Turn-end report: ≤ ~10 lines — what changed, test
  result, decisions/risks the user must know. No restating code, no per-file tours, no repeating
  what TASKS.md already says. Mid-task status lines: one sentence. Pipe tool output through filters
  (test/console summaries, `head`) instead of dumping it.
- Commit after each completed TASKS item. Remote: private `origin` on GitHub (Chekushka/RadialRemake); push only when the user asks.
- Log in `Docs/SUBMISSION_NOTES.md`: time spent per item, what AI did vs what the user decided.

## Verification

- Editor: `D:\Unity\Editor\6000.3.31f1\Editor\Unity.exe` (Android module installed). Headless
  import/compile check: `Unity.exe -batchmode -quit -projectPath <proj> -logFile Logs/batch.log`,
  then grep the log for `error CS`. Don't run it while the Editor has the project open.
- Unity CLI (`unity`, v1.4+) drives the Editor: open project, run tests, capture screenshots —
  use the `unity-cli` skill for exact commands.
- Feel check = the spec's §9 routine on the sliced wall (slow edge drag, fast cross, several
  reversals, hard stop), compared against `Docs/References` contact sheets / videos.
- Perf check: Android build, Profiler, mass-absorption moment, target 60 fps on a budget device.

## What's Running Right Now

§0–§8 done (hands-on feel pass + on-device profiling pending): `GameBootstrap` loads level N from
`LevelProgression` (static `Level_01`, then generated from a 13-block library × 2 templates), then runs balloon →
camera → hole → obstacle motion → falling obstacles → debris → collision (fragments outside capture radius + solids) → feedback → render → wall/finish/HUD.
Feel pass #3 added score/combo/popups, shake + hit-stop, particles, living balloon with eyes, Fredoka font; then realistic balloon (pendulum + burner), synthesized SFX, per-obstacle colours; then safe captured fragments (inside `CaptureRadius`), dashed `FinishLine` with coloured balloons, dimmed Win/Lose HUD overlay, and `Block_Brackets` (falling/rolling destructible balls); then exact shapes (clean triangles, circles, …), a back wall that catches shadows, and a new hole whose reach is a funnel in that wall. Level_01 = walls → brackets → spinning star. Win → tap → next level (score carries); loss → game over (level score + level best) → tap → same level again. Hot path 0 B/frame. Dev keys: R retry,
N next level, V decor toggle (also turns off shake, hit-stop and particles). Next: §9 delivery (video, archive, notes). See `TASKS.md`.

## Gotchas

- **Never add a constant tangential (swirl) force to debris.** Balanced by damping it creates stable
  orbits outside the consume radius (fragments circle forever). Vortex look belongs to the hole visual.

- **Keep `InfluenceRadius` moderate (≤ ~1.6× `CaptureRadius`) and convex (`PullExponent` ≥ 1.5).** A wide/flat pull (or long leash) drags debris across the screen and lets pieces orbit a circling hole; tangential damping near the rim kills orbits in world space without needing `HoleGrip` or `StrayDamping`. Guarded by `Tick_CirclingHoleDoesNotDragDebrisAlong` and `Integrate_KeepsMomentumRightAfterHoleReversal`, which run on the shipped settings assets.
- Debris flight must stay followable by eye (≥ 0.11 s from tear to rim; currently 0.117 s): the convex falloff keeps outer peel-off gentle while still giving a crisp vacuum spike near the rim. Guarded by `Tick_PieceFlightIsSlowEnoughToFollowByEye`.
- **Pull and damping work as a pair** (`Attraction` 900 / `Damping` 11, `CaptureRadius` 1.7 — final values set by the user). A fit to chips tracked
  in the candidate reference video gave 150 / 13 / 1.45, but the user found it too weak with too many leftovers: intensity wins over an exact match. Heavy damping makes
  pieces peel off in rows, stream in, and park where the hole leaves them. Lowering `Damping` turns that into a scatter; lowering `Attraction` brings leftovers back.
  Keep spin, kick and mass jitter low for the same reason: the rows must stay readable.
- `ConsumeRadius` = `VisualRadius`: larger makes pieces vanish outside the disc.

- New URP shaders show **cyan** in the Editor on first use while variants compile async — not a bug;
  capture again.

- Android defaults to **30 fps** — set `Application.targetFrameRate = 60` in `GameBootstrap`.

- Camera: perspective, at (0, 0, -20), no rotation, FOV 47.9° → visible plane z=0 is ≈ 8.4 × 17.8 units
  at 9:19.5. `HoleController` assumes this (no camera rotation). Template Global Volume adds a vignette.
- Camera shake (offset + tiny roll) is written at the end of `TickFeedback` and undone by `FollowBalloon`
  next frame. Anything gameplay that reads the camera must run before that, or it shakes too.
- Hole is in **camera space**; its world motion includes camera scroll. Debris pulls toward the current
  world `Center`; detach velocity = obstacle point velocity; free motion runs purely in world space (no `HoleGrip`); input is a screen offset.
- Wall must look seamless before first capture → draw the whole mesh, swap to fragments on first
  detach. Whole renderer and `FragmentRenderer` must share shader, colour and shadow settings (both cast,
  neither receives) or the swap pops. Don't bevel chips: bevels draw a groove grid on the intact remainder.
- `RenderMeshInstanced`: material needs *Enable GPU Instancing*; `FragmentRenderer` splits draws into
  ≤1023-instance calls. Its prism mesh holds corner *indices*, not positions: it only makes sense with `Chip.mat` (`_CHIPS`).
- Obstacles may move in XY and rotate around Z only — `DebrisSystem` reads `eulerAngles.z` and ignores scale.
- `Graphics.RenderMeshInstanced` draws are not visible in Scene/Game view outside Play Mode; the
  `Whole` mesh shows the intact obstacle when editing. Re-slice via the **Slice** button after resizing, and
  re-slice every block prefab after changing `WallSlicer` or `ShapeGeometry`.
- A chip part is convex with at most 8 corners (`ChipOutline`). Concave shapes are several parts per chip; new shapes go into
  `ShapeGeometry` as convex polygons that share whole edges.
- Only the back wall receives shadows, so the obstacle shader has no shadow bias. Turning on `receiveShadows` for obstacles gives acne.
  Camera clip planes are 15–40 and shadow distance is 26 to spend the 1024 map on the visible 22 u; content closer than z = -5 is clipped.
- The funnel is measured in the hole's plane (z = 0), not on the wall, so its lip matches `CaptureRadius` on screen everywhere.
