# RADIAL Remake — Test Task Spec (English translation)

Source: `Test Unity Developer.zip` → `index.html` (Ukrainian). Translated and condensed; nothing omitted
that affects scope or grading. Reference videos: `Docs/References/` (videos are git-ignored, contact
sheets are committed).

## 1. Task

- RADIAL was released by Voodoo (App Store, 3 Aug 2018); original built on Cocos2d-x. The studio is
  preparing a full Unity remake.
- What they care about most: **how pleasant it is to move the black hole and watch it absorb obstacles.**
- Build a short **3D prototype for a portrait (vertical) screen**.
- Estimated effort: **~8 hours — do not spend more.** Priority: **controls and absorption.**

## 2. How absorption works

- A hot-air **balloon rises toward the finish**. The player steers the **black hole ahead of the
  balloon**, clearing its path. **Touching obstacle remains ends the attempt.**
- Before destruction starts, a wall must look **solid, with no visible seams** between fragments.
  Drag the hole along the wall edge: **small pieces break off, the rest keeps its shape.**
- **Two zones:**
  - **Outer zone** — fragments detach and start being pulled toward the center.
  - **Inner zone** — the hole finally consumes them.
- **Each piece has its own velocity.** After a sharp turn of the hole, a piece keeps flying in its
  previous direction for a moment, then **arcs** toward the center. Balance **mass, attraction and
  damping** so this motion is visible.

## 3. Controls and inertia

- Study the two Fever Mode demo videos: how the hole runs along an obstacle edge, how it turns
  sharply, what happens when it grabs many fragments at once.
- **One fast swipe should feel good at clearing the balloon's path.** Some pieces may lag behind —
  fun to pick them up on the way back. **Bad sign:** having to return for a whole strip of debris, or
  debris following the hole as one group across the whole field.

## 4. Visuals

- Original was 2D. Remake keeps controls and object behaviour **in a plane**, but 3D models add volume.
- **Camera looks at the field from the front.** Objects and debris move in the **XY plane, no Z
  movement.** Show volume through geometry, bevels, lighting, face shading.
- Example: in the editor, prepare a wall **sliced along X and Y, each fragment keeping thickness**.
  When the hole runs along the wall edge the player sees the thickness of individual pieces and the
  **inner cut surface** where the hole passed.
- **Budget phones performance matters.** Simulation / optimization / rendering approach is up to us.
- **One such obstacle is enough** in the main level. Controls and absorption stay the priority.

## 5. Prototype scope

- **One level, 20–30 seconds, made of three separate blocks.**
- **At least one block has moving or rotating obstacles.**
- **After a loss, allow an immediate retry.**
- Bonus (only if core mechanic is solid): level generator (see §8).

## 6. Tech conditions — Unity and AI

- Use **latest Unity 6.3 LTS (6000.3.x)**. → project uses **6000.3.31f1**.
- Spec says: use **OpenAI Codex**, recommended **GPT-6.3 Astra**, reasoning **Medium**.
  (Project decision: developed with Claude; context kept in `AGENTS.md` so Codex can be used too.
  Be honest about the tooling in the submission notes.)
- AI is a tool; the candidate is expected to own architecture, review and verify generated code.
- **Graded on: code structure, appropriateness of patterns, performance, absence of unnecessary
  complexity.**

## 7. Destruction and performance (their own approach, as a hint)

- They slice the model into fragments **in the Unity Editor**. Show the **whole model until first
  capture**, then **switch to individual pieces**. **Identical fragments share one mesh.**
- **Check how debris reacts to hole movement.** During a turn the attraction force points to the
  **current** hole center. Debris must change direction **gradually, respecting its own velocity.**
  **Avoid hard binding to finger movement and flying along predefined trajectories.**
- Implementation is our choice. **Mass absorption must stay smooth.**
- **Debris already finally captured by the hole is safe for the balloon, even if still visible.**

## 8. Level structure (theirs)

- **Obstacle → Block → Level.**
  - Obstacle: can break into fragments.
  - Block: groups obstacles, their placement, motion and **activation conditions** (e.g. two brackets
    with balls inside = one block).
  - Level: a sequence of blocks.
- One **block library** shared by two level types. Blocks, templates and combinations will be
  **created with AI**, so they must be **easy to change in configuration**.
  - **Static levels:** author picks specific blocks in a fixed order (introduce mechanics on time).
  - **Generated levels:** when static levels run out, generator picks a **difficulty template**
    (e.g. Easy → Medium → Easy), fills each slot with a random block of that category; if the level
    is longer, picks the next template and continues to the required length.
- **Bonus (optional):** simplified generator on the same blocks. **Two templates** and selection by
  **level number (seed)** are enough. After finish → next level; after loss → **same combination**
  again. For the main task **one static level is enough.**

## 9. Before finishing (self-check, must be in the playthrough video)

- On one wall: **slowly drag along the edge**, then **quickly cross it**, **change direction several
  times**, **stop sharply**. Debris motion must explain what is happening **even with decorative
  effects turned off.**
- Compare the recording with the demo: **where is the debris when the hole is already moving the
  opposite way?**
- **Do you want to keep playing?**
- Spare time → controls and absorption. Extra screens and menus can wait.

## 10. Grading

- Biggest weight: **quality of the core mechanic** and **how close the gameplay is to the original.**
  Ticking formal boxes does not guarantee a positive result. They look at whether you **notice
  differences** and **iterate on your own** to make it pleasant.

## 11. Delivery

- Send (via Djinni) a link to the **Unity project archive without `Library/`** + a **short playthrough
  video**.
- Briefly describe: **what you changed after comparing with the original, what you delegated to AI,
  how much time you spent.** → keep `Docs/SUBMISSION_NOTES.md` up to date during development.

## 12. References

- Fever Mode demos: `Docs/References/radial-bonus.mp4` (13.8 s), `iteration-2.mp4` (29.6 s),
  800×1200 @ 60 fps. Contact sheets: `Docs/References/*.png`.
- Original walkthrough: https://www.youtube.com/watch?v=P8Q4axuujh4 — first 35 s, then a few levels.
  - 0:04–0:10 fragment wall: hole cuts a narrow passage; crisp border between absorbed and intact.
  - 0:22–0:27 brackets with balls: where does a ball roll if the hole removes part of the support?
  - 0:28–0:33 moving walls: triangles from both sides; passage width changes; when to clear them.
- Note to "pay attention to particle size relative to the hole, and how smoothly they trail it on
  sharp direction changes."

## 13. Observations from the demo videos (made by us)

- **Balloon is fixed on screen** near the bottom (~80% screen height); the world **scrolls down**
  (obstacles come from the top). Hole is free anywhere on screen, usually 1–2 hole-diameters above
  the balloon.
- **Hole visual:** black disc with white spiral, ~1/8 of screen width in diameter. Thin red ring pulses
  in Fever Mode (not needed).
- **Two thin concentric circles** drawn around the hole: outer ≈ **2.5–3× hole radius** (capture /
  detach zone), inner ≈ 1.6–2× (visual guide). Capture radius is clearly much larger than the hole.
- **Fragment size:** small squares ≈ **1/8–1/6 of the hole diameter**. Large white shapes (discs, star
  rays, hexagons, triangles) also break into many small square chips at the capture boundary.
- Detached chips **tumble (rotate)** while flying, stream into the hole in **curved arcs**, and form a
  **trailing tail** behind the hole after quick moves; on reversal they overshoot, then curve back.
- Intact parts keep a clean silhouette; the bite is roughly the capture circle.
- Dark grey walls/funnels (V-shapes, side walls) appear **non-destructible** — guide the balloon.
- Score popups (+1/+5), % progress bar at top, green→yellow vertical gradient background — decorative.
