# Production plan • from studies to the Unity client

The archive contains the hand-built studies and their authoring files. Production starts with fresh meshes, paintings, animation, effects and UI. Keep the old game available as a behavior reference. Treat the construction budget, test levels and technical sequencing below as proposals until measured. The [art decisions](README.md) govern the look.

## First playable camera study

Make two short pieces of terrain in a separate 3D presentation workspace. They can be reviewed offline before networking is ready.

1. **Varr in the Gallows.** Build a repaired low graveyard rail and an isolated post. Show the feet approaching both sides. The base should predict the stop. The hood must read against the churchyard. Turn off the curse effect to check the silhouette.
2. **Moss in the Warren.** Fit a moss-covered bank to a beveled footprint. Show Moss rounding it, changing direction and pausing for an owl-like glance. Keep the dry route readable. Show the poncho opening, belt and hem from the game camera.
3. **A change of state.** Place a reward coffer and a removable span. Record the same approach before and after removal. Demonstrate the lid and three choice slots. Label every offline demonstration. Use confirmed public state once connected.

Use the same framing and pose for a color view, linear-luminance grayscale, filled silhouette and ground-contact overlay. Also record an uncut motion pass at gameplay speed. Include a rear view and a close crop with the camera angle unchanged. Save the first pass, note the largest visible problem, revise it and repeat the same capture. Show the differences alongside triangle and material counts, import warnings and source paths.

## Build and paint

- **Blender.** Start at the feet with the origin on the ground. For architecture choose the actual contact edge, ground anchor and entrance orientation. Lay out broad masses before small detailing. Keep continuous surfaces across joints. Pin cloth at straps and closures. Check stride, raised arms, gauntlet clearance, mask rotation and hair against collars. Author sockets, weights and in-place clips. Preserve editable sources outside the game import tree.
- **Krita.** Create layered .kra or .ora masters. Separate the large value wash, local color variation, dry edge paint, special masks and rare highlights. Reference the [cast palette](../Review/Cast/RogueHalla.gpl), [environment palette](../Review/World/Palette.gpl) and [pigment comparisons](../Review/Cast/Pigments.csv). Check whites against snow and ivory stone, dark cloth against slate and green layers against bog vegetation. Preserve working color profiles and export masks as data.
- **Unity.** Confirm the local baseline. The reviewed branch used Unity 6000.0.85f2 and URP 17.0.4. Use a clean sibling project such as `client-unity/Unity3D`, a 3D Universal Renderer and one camera. Rebuild the presentation, input wiring and UI. Retain the shared network contract. Place all shipped derivatives under an explicit import list. Record creator, source method, version, hash, license, dependencies, states and an approved capture.
- **One light treatment.** Use warm key light, cool shadow color, soft painted bands, restrained highlights and small contact shadows. The character and the ground should seem lit by the same sky. Keep foliage sway cheap with vertex weights. Prefer opaque shapes, cut silhouettes and common materials. Profile transparent mist and water separately.

## Projection and authority

![Camera and ground diagram](Planning/figures/camera.svg)

| Parameter | Starting contract |
| --- | --- |
| Simulation | Rust stays authoritative and 2D. The grid remains 32 server units per tile. |
| Unity ground | For a server foot (x, y), place it at (x / 32, 0, −y / 32). Unity Y is height. North is +Z. |
| Fixed camera | Orthographic size 9, north-facing, pitch down asin(0.78) ≈ 51.26°, and target 1.5 / 0.78 units north of the follow point. Keep the ground square. |
| Delivered height h | Visual rise is h × tan(asin(0.78)) / 32. At 2560 × 1440 a tile spans 80 × 62.4 px. A 30-unit chest projects 58.5 px above the ground. |
| Aim | Intersect the camera ray with the ground. Round-trip the viewport and chest samples. Preserve the existing one-time directional offset. |
| Boundaries | Align art to public terrain and allowed footprints. Keep upper occluders separate from the readable base. Ground shadows, roots and swirling effects cannot decide collisions. |

The older concept arena used a 50° camera. Use the projection above for the integration proof. Keep Solvi’s height advantage visual. In particular, her halo cannot silently increase a hit region. A hidden actor or unavailable effect must stay hidden. Render local walking through the shared prediction path and show combat results only from the server.

Claude owns the [Rust 2D handoff](https://github.com/Nevanyte/RogueHalla/tree/5567996b0d0707246034f8093e06daf234d9c207/docs/claude-rust-2d). The Unity side can use [geometry examples](Planning/Geometry-cases.json) in labeled test scenes. These are planning inputs. Wait for agreed data and Rust-generated vectors before live integration. No wire changes or gameplay systems are included in the asset collection.

## Expand in reviewable stages

| Stage | Work | Evidence to keep |
| --- | --- | --- |
| 1 • Camera and materials | Test the two scenes above, removal, an ordinary prop and the special coffer. | Matching captures, projection measurements, contact checks and material costs. |
| 2 • Cast | Remake all five heroes. Check the six equipment states and all supported combinations. Start with idle, run, turning, action, interrupt, hit and death. | All five heroes in all five regions, clean and grayscale, at game size. Test four directions without labels. Record pose intersections and visibility errors. |
| 3 • World | Build modular versions of the five landmarks, both Coliseum scales, entrances, gates and the smaller wall pieces. Handle training maps and maps without a signature. Cover eight terrain codes, 53 dressing kinds and 34 older meanings. | Dry routes, height cutaways, chunk seams, barriers removed across a seam, safe and dangerous surfaces, wind, water and each regional weather state. |
| 4 • Living actors and items | Cover 30 regional mobs, neutral and special actors, trade and quest interactions, weapons, drops, chests and props. | Silhouette families for bipeds, heavy creatures, flyers, wisps and quadrupeds. Check elite visibility and equipped poses in a crowd. |
| 5 • Combat and interface | Author new effects, statuses, telegraphs, icons, HUD, map, hub, onboarding, accounts, reconnect and results. Cover the 94 card IDs, 25 quests and 25 rewards. | A busy encounter at game zoom, a reward selection, obscured units, input focus, grayscale and reduced-effects captures. Only approved impact moments get strong ink accents. |
| 6 • Integration | Connect verified public data, rejoin, gates and removal. Profile the actual Mac and browser build in all regions and the arena. | Raw timings, memory, load size, performance traces, error cases and a tested fallback to the current release. |

The [asset register](Planning/Asset-register.csv) has 479 semantic entries, including nonvisual dependencies. It counts the meanings the client must express. One rig can serve several meshes and one hero can require many files. The current request covers visuals. Track sound separately.

## Art review questions

Use matched renders of the actual meshes for visual reasoning. Ask one question at a time so that a useful change can be isolated.

- Can a player identify each silhouette without color, name, weapon or particles? Which two could be confused?
- Can a player point to where movement will stop, which path stays dry and which side of a gate is open?
- Where does cloth appear glued to armor, float without support or interfere with a stride? Which fastener takes the weight?
- Does the local sky and reflected ground color hold the hero in the scene? Does a bright patch compete with a face, hand or combat tell?
- At reduced motion, can the player still read the hazard and the response? Can Solvi be mistaken for being in lifesteal during an ordinary heal?

Use 6–10k triangles per normal gameplay hero and 2–5k per typical mob as starting budgets. The detailed studies exceed these budgets. Measure visible triangles, draw calls, animation cost, overdraw, memory and load time in the actual client. A still image cannot establish frame rate. See G03 and G04 of the [Unity brief](Planning/Codex-Unity.md) for the proposed quantitative tests.

## Planning files

- [Unity implementation brief](Planning/Codex-Unity.md) and [illustrated plan](Planning/RogueHalla-Plan.pdf) record the earlier code study at [28aca146](https://github.com/Nevanyte/RogueHalla/tree/28aca146c85d14140416b8c60f70d3346bcdca92). Check current code before using proposed values.
- [Work orders](Planning/Work-orders.csv) separate the WORLD tasks from the WALL tasks. [Acceptance checks](Planning/Acceptance.csv) list scenarios and pending evidence.
- [Asset register](Planning/Asset-register.csv) links each entry to its original identity or source. Keep the historical baseline and record production progress separately.
