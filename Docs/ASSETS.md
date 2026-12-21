# External Assets

Only what can't be made in code. Everything else is procedural (see bottom).
Licence rule: **CC0 / OFL / CC-BY (credit required, listed below) / Unity Asset Store free (Standard EULA)** only — the project is shipped
as an archive to a third party. Record source + licence of every imported asset in the table at the end.

## Needed

| # | Asset | Priority | Requirements | Where to look / search terms |
|---|---|---|---|---|
| 1 | **Hot-air balloon 3D model** | Must (§4) | Low-poly stylized, ≤ 3k tris, 1 material (vertex colours or small atlas), red/white vertical stripes like the original, pivot at envelope centre, FBX or GLB. Readable at ~1.3 world units tall. | poly.pizza → `hot air balloon` (CC0); sketchfab.com → `low poly hot air balloon`, filter *Downloadable* + licence CC0/CC-BY; Unity Asset Store → `low poly hot air balloon` + *Free*. Fallback (≈15 min): build from primitives — sphere envelope + cylinder basket. |
| 2 | **Absorb SFX** | Nice (§6) | Short (<0.15 s) soft pop/tick, mono, will be pitch-randomized per consumed chip; plus a quiet suction/whoosh loop for hole movement. | kenney.nl → *Impact Sounds*, *Interface Sounds* (CC0); freesound.org → `pop`, `bubble pop`, `vacuum suck`, `whoosh` with filter *Creative Commons 0*. |
| 3 | **Fail / finish SFX** | Nice (§6) | Balloon pop on loss, short chime on finish. | freesound.org → `balloon pop`, `success chime` (CC0); kenney.nl *Digital Audio*. |
| 4 | **HUD font** | Nice (§4/§6) | Rounded bold sans for progress % (generate TMP SDF atlas, digits + `%` only). | fonts.google.com → `Nunito` (ExtraBold) or `Montserrat` (Bold), OFL. TMP default LiberationSans is fine until then. |

## Not needed — made in code / editor tools

| Thing | How |
|---|---|
| Hole spiral, rings, pulse | URP unlit shader (polar UV swirl) + LineRenderer rings |
| Sliced wall + fragments with thickness/bevel | `WallSlicer` editor tool, shared meshes |
| Other obstacle shapes (discs, rays, triangles, hexagons) | Extruded 2D polygons generated in editor |
| Background green→yellow gradient | Fullscreen quad / camera-background shader |
| Finish line, side walls | Primitive meshes + URP Lit |
| Particles (balloon pop) | Built-in Particle System, no textures |

Do **not** pull in fracture/destruction packages (RayFire, etc.), tween libraries or VFX packs:
the custom destruction is what's graded, and extra packages count against "no unnecessary complexity".

## Imported assets log

| Asset | Source URL | Licence | Path in project |
|---|---|---|---|
| Sound effects (8 WAV) — **synthesized in-project**, no third-party samples | `Tools/generate_sfx.py` | Own work | `Assets/_Project/Audio/` |
| Fredoka Bold (TTF) by **The Fredoka Project Authors** | https://github.com/googlefonts/Fredoka-One (gh-pages, `fonts/ttf/Fredoka-Bold.ttf`) | SIL OFL 1.1 — licence text shipped next to the font (`OFL.txt`) | `Assets/_Project/Art/Fonts/` (`Fredoka-Bold SDF.asset` used by HUD and score popups) |
| Hot air balloon (OBJ, 423 tris, 3 colours) by **Poly by Google** | https://poly.pizza/m/8azSIUgP0ow | CC-BY 3.0 — credit "Hot air balloon by Poly by Google" in delivery notes | `Assets/_Project/Art/Models/HotAirBalloon/` (used by `Prefabs/Balloon.prefab`) |
