# Art review and implementation notes

## Basis for selection

The current [signature table](https://github.com/Nevanyte/RogueHalla/blob/main/crates/rh-sim/src/mapgen/landmarks/signature/spec.rs) defines five regional sites. The five text plans in the same directory supply the source marks. The sketches in the field guide are built from these marks. Red dots denote the pinned camp locations in the church, cave and hall drawings. The volcano uses the current 22 × 22 drawing. Only the outlets are fixed here. The displayed external lava paths and the Rime’s shore are examples.

[The arena layout](https://github.com/Nevanyte/RogueHalla/blob/main/crates/rh-sim/src/mapgen/coliseum.rs) and [the game design document](https://github.com/Nevanyte/RogueHalla/blob/main/docs/GAME_DESIGN.md) inform the four gates, the road and the patience motif. The initial study uses one pillar arrangement. [The chest transaction](https://github.com/Nevanyte/RogueHalla/blob/main/crates/rh-sim/src/reward_chests/mod.rs) has three option slots. The animated cards are placeholders for the choices a run supplies. The model does not award items or create gameplay events.

The regional colors draw from [the palette notes](https://github.com/Nevanyte/RogueHalla/blob/main/docs/art/PALETTE.md), [the visual direction](https://github.com/Nevanyte/RogueHalla/blob/main/docs/VISUAL_DIRECTION.md), the earlier hero studies and the requested softer finish. The source archive contains the five stripped grid drawings, the derived Coliseum plan and a record of source blob IDs in patterns/sources.json.

## Visual direction

Use warm light against cool ink-colored shadow planes. Break broad forms with dry strokes and small losses of pigment. Reserve the brightest marks for landmarks a player needs to read, such as the Rime’s mouth or a gate seal. The hand-shaped meshes carry color through their vertices. Foliage and ribbon edges are cut geometry. There are no heavy silhouette contours. The paper grain is a tiny four-channel field built from the same deterministic formula in the viewer and Unity material.

The hero studies and inert architectural shapes are separate. Solvi’s sunwheel and welcoming entrance suggest benevolence. Her predatory nature enters the local tale through the direction of the light. No visible corruption effects play at rest.

## What changed after inspection

- The outlying bell and Eldra’s head aligned in the first side view. Shifting her to the leeward side freed her silhouette. Pale ash also separates her red mantle from the Scorch when hue is removed.
- The first version of the coffer clearing ended too close to Eldra’s boots. Extending it and adding worn slabs gave her a proper place to stand.
- The Gallows had a plain rear wall when its roof lifted. Six inner windows, candles and a torn memorial now continue the design of its outer wall. The four marks echo Varr’s sash.
- A thin dark jade runner across three steps separates Solvi’s halo from ivory stone. Its center stays plain.
- Roof and canopy controls raise the viewing angle for the cutaway. Pause and reduced-motion settings skip the animated transition. A scrollable field note provides each plan on small screens.

## 50° review

Readability.jpg uses the same 6.26-unit vertical crop and orthographic angle across the five regions. The side-by-side poses on the bottom row use framing fitted to each object. These are controlled art checks. Gameplay zoom, crowding and the actual HUD still need testing in a match.

The table records a local grayscale check. Each hero was rendered at 680 × 512 with and without the environment to isolate the silhouette. For opaque pixels within two samples of the outer contour, the measurement is the median absolute difference between the frame containing the hero and the same background with the hero hidden. Values are display levels from 0 to 255. This measurement supports visual comparison of the same shot.

| Hero | Original crop | Final crop | Observation |
|---|---:|---:|---|
| Moss | 114 | 114 | The dark triangular rain layer stands out on pale causeway stones. |
| Eldra | 42 | 91 | A bright drift of ash sits between the bell post and the lava. |
| Varr | 112 | 112 | The hood and hanging mantle separate from the lavender paving. |
| Torven | 169 | 169 | Broad dark shoulders hold their shape against the snow. |
| Solvi | 66 | 77 | Her halo now crosses jade. Her ivory sleeves remain the subtlest edge. |

readability.py in the source archive reproduces the final measurements. The two discarded model versions are omitted. The grayscale check covers the shown placements. It cannot establish legibility against all terrain or effects.

## Review scores

These are visual judgments of the studies and gallery. The reference set includes the seven full views, 50° views, close hero placements, alternate poses, and the compact controls.

| Criterion | Draft → final, out of 5 | Evidence |
|---|---|---|
| Palette | 4 → 4 | Regional colors remain distinct. The new ash and runner increase local separation. |
| Style consistency | 4 → 4 | The same painted shadows and soft light hold across cloth, stone, trees and water. The hero meshes have finer detail than the grounds. |
| Lighting and depth | 3 → 4 | Baked contact shade, cool half-light and warm rim accents describe the forms. The static light does not move with time of day. |
| Silhouette | 3 → 4 | Tree, crater, spire, peaks, sunwheel, ring and chest are distinct. Cover removal exposes routes. Smaller faces still recede at distance. |
| Interface | 3 → 4 | The same controls work in mobile and desktop layouts. Very small phones use reduced captions and scrollable notes. |
| State changes | 3 → 4 | Both gate leaves move, and the three cards rise separately. No combat or reward-resolution logic is included. |

## Verification and limits

- All seven GLBs were checked for finite values, valid indices, unit normals, vertex color, UV tags, nondegenerate triangles, expected counts and animation endpoints. The plans were checked independently of the meshes.
- A fresh extraction rebuilt the seven GLB files, catalog, web bundle, paper data and material references byte for byte. It also recreated all 14 Blender and FBX files and passed the reimport checks.
- Blender 4.3.2 opened all seven native files and reimported all seven FBX files. Color and UV errors rounded to zero at six decimal places. Both formats preserved the eight moving doors and the four moving chest components.
- Chromium tests exercised mobile layouts, touch rotation, pinch zoom, two-finger pan, desktop navigation, grayscale, animated transitions, motion pause, individual downloads, no-WebGL stills and the offline page. Browser emulation used software rendering. No physical handset frame-rate claim is made.
- Unity material references, texture metadata and source tags were checked. No Unity Editor was installed. The shader, imports, real match performance, occlusion rules and player-camera integration remain unverified in Unity. The project, host and simulation were left untouched.
- The scope follows the Unity craft references craft-game-floors.md, art-direction.md and visual-scorecard.md, plus [Application.runInBackground for Unity 6](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/application/runinbackground.md). No Editor play state or runtime setting was changed.

