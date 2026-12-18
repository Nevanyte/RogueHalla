# RogueHalla · Unity 3D implementation brief

**Read-only design study · 16 December 2026**  
Reviewed [`feature/unity-rework` at 28aca146](https://github.com/Nevanyte/RogueHalla/tree/28aca146c85d14140416b8c60f70d3346bcdca92). The comparison branch is [`main` at 349ac091](https://github.com/Nevanyte/RogueHalla/tree/349ac091f3265b74a0fa26483833be2cc455be51). Verify the current marker and identities before implementation.

Build a new fixed-camera 3D client with all presentation assets hand-authored from scratch. Preserve server authority and local walk parity. Start with the encoded terrain regression, a projection test and a small handmade arena. The optional visual checklist is in Asset-register.csv.

All changes, examples and packet labels in this document are proposals for future work. No project files were edited. No game tests or builds were run. The shared diagrams are optional. The numbered examples, units and acceptance rules are given in the text.

## Contents

- [H02 · Codex’s first Unity work orders](#ch-40)
- [A01 · Natural walls and a new 3D world](#ch-01)
- [A05 · Work in parallel, join on evidence](#ch-05)
- [A02 · Why the walls feel so large](#ch-02)
- [A04 · Two places to start](#ch-04)
- [B01 · Store shapes beside the map](#ch-06)
- [B02 · Make every query see the same edge](#ch-07)
- [B03 · How three rays can miss an entire post](#ch-44)
- [B04 · Contact math and numerical rules](#ch-08)
- [B05 · Keep A* and validate the entire route](#ch-09)
- [B07 · What the extra precision can buy](#ch-34)
- [B08 · Compose the world once per revision](#ch-11)
- [C06 · Separate terrain reveal from actor sight](#ch-17)
- [D01 · A compact public map contract](#ch-18)
- [D02 · Keep the join message bounded](#ch-19)
- [D03 · Version the behavior and its data](#ch-20)
- [E01 · A clean Unity project and asset library](#ch-21)
- [E02 · Reproduce the first client discrepancy](#ch-22)
- [E03 · Publish one consistent client frame](#ch-23)
- [E04 · Mirror walking without simulating combat](#ch-24)
- [E05 · The camera that preserves aim](#ch-25)
- [E06 · Combat cues and information boundaries](#ch-26)
- [F01 · Build the scenery from the footprint](#ch-27)
- [F02 · Seven environmental assets to rebuild](#ch-28)
- [F03 · Painted light, readable action](#ch-29)
- [F04 · Five silhouettes with one gameplay scale](#ch-30)
- [F05 · Resolve two important character conflicts](#ch-31)
- [F06 · Scope every asset by its gameplay meaning](#ch-32)
- [G01 · Test the contract before optimizing](#ch-33)
- [G03 · Prove performance in the actual Web player](#ch-36)
- [G04 · Judge the art at gameplay size](#ch-37)
- [G05 · Release matrix and rollback](#ch-38)
- [H03 · Verification during implementation](#ch-41)
- [I01 · What was inspected](#ch-42)
- [I02 · How to verify the findings](#ch-43)
- [I03 · How much standing room do we gain?](#ch-46)

<a id="ch-40"></a>

## H02 · Codex’s first Unity work orders

A new project can begin as soon as the coordinate convention and the shape examples are agreed. Early camera, material and scene work can run on local data. A playable networked room waits for the shared codec.

| Proposed ID | Scope and exit condition |
|---|---|
| WORLD-01 | Pin controls and reproduce the session terrain discrepancy with encoded messages. Establish current timing, content, visibility and projection captures. |
| WORLD-02 | Build clean Unity project, 3D renderer, independent startup, new build script and import allowlist. Implement axis and camera round-trip tests. |
| WORLD-03 | Create handmade Gallows and Warren test pieces, Varr and Moss blockouts, a coffer, temporary wall and an isolated post. Draw a debug overlay. Run clean and grayscale camera captures. |
| WORLD-04 | Integrate the engine-free C# mirror against Rust vectors. Publish revisioned terrain, current walk, fog, remote clips, route previews and confirmed effects together. |
| WORLD-05 | Join WALL-06. Decode valid and invalid geometry, test a browser session with real Rust, apply destruction and gates, then disconnect and recover the same map. |
| WORLD-06 | Produce each region, all heroes, mobs, items, UI, sound, effects and accessibility settings. Audit the new catalogue and asset provenance. |
| WORLD-07 | Re-run browser performance, contrast, controls, failure and recovery matrices. Rehearse rollback and collect signed acceptance evidence. |

### Copy into Codex for the first slice

> Start the fresh 3D presentation with a fixed orthographic camera. Remake all assets by hand, including UI, VFX and audio. No image generation. Use the old client only to recover behavior and contracts. Show Varr approaching a low Gallows rail and Moss rounding a Warren bank. Include clean, grayscale and collision-overlay views from the gameplay camera. Show the same route immediately after the obstruction disappears. Keep only local walk prediction and the server’s confirmed outcomes. Report timing, visibility, visual mismatches and missing data. Keep the current release runnable.

**Pinned sources**  
[client-unity/AGENTS.md L5–22](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/AGENTS.md#L5-L22) · [client-unity/README.md L62–83](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/README.md#L62-L83) · [client-unity/sync-net.sh L1–16](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/sync-net.sh#L1-L16) · [client-unity/UnityProject/ProjectSettings/ProjectVersion.txt L1–2](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/ProjectSettings/ProjectVersion.txt#L1-L2) · [client-unity/UnityProject/Packages/manifest.json L1–9](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Packages/manifest.json#L1-L9)

<a id="ch-01"></a>

## A01 · Natural walls and a new 3D world

**Keep combat on a single Rust ground plane. Rebuild the whole Unity presentation in 3D.** A small library of precise footprints lets the player brush past the sloped side of a rock, walk up to a rail, and stop exactly at a tree trunk. The server remains the authority for each contact.

*Diagram notes · Seed 0 with the two proposed pilot cells marked in orange. The grid remains 160 by 160.*

### The first playable proof

Start with two real locations from the map fixtures. At a Gallows fence, reduce the solid band from 32 to 8 units. At a Warren barrow, cut a triangular corner from a square wall. Add a new isolated post on open ground in a separate test. Confirm walk paths, projectile stops, fog, bot routes and WallBuster against the same outlines.

### What changes and who owns it

| Owner | Deliverable for the next development cycle |
|---|---|
| Claude · Rust | Terrain data, exact contact math, routes, map admission, combat, visibility, bots, authoritative state and wire producer. |
| Codex · Unity | Fresh client presentation, C# wire reader and walk mirror, camera, controls, all hand-built art, UI, audio, Web build and visual checks. |
| Integration | One versioned shape table, one set of Rust vectors, one compatibility change and one go/no-go review before enabling a map. |

**Scope of this report** · Read-only research and design. The geometry, numbers marked proposed, packet IDs and implementation sequence are recommendations. The review changed no project files, branches, protocol values or assets.

**Pinned sources**  
[docs/agent/INTEGRATION_BRANCH L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/agent/INTEGRATION_BRANCH#L1) · [docs/REQUIREMENTS.md L9–29](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/REQUIREMENTS.md#L9-L29) · [crates/rh-sim/src/constants.rs L76–84](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L76-L84) · [crates/rh-sim/src/archetype.rs L153–160](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L160)

<a id="ch-05"></a>

## A05 · Work in parallel, join on evidence

The first milestone is a small playable view that can expose a mismatch in one walk. Use a fixed test arena with the two terrain patterns, an open post test, a gate, ice, a target and a visible reward. Add a real generated seed after the geometry agrees.

| Gate | Claude owns Rust | Codex owns Unity | Evidence to advance |
|---|---|---|---|
| 0 · Baseline | Pin build, map inputs, timing and old behaviors. Write failing geometry examples. | Reproduce the effective-map issue and record controls, camera, browser costs and visible contracts. | Agreed cases, exact revisions and no changes to existing captures. |
| 1 · Independent prototypes | Implement optional shape data and pure queries in test maps. Keep empty-detail paths identical. | Start a clean project with a new camera, new handmade blockouts and a debug view driven by agreed sample records. | Same cells, contacts, conventions and axis signs. |
| 2 · Routes | Solve endpoints, ordered path output, sliding, temporary walls, removals, sight and bots. | Match query vectors in engine-free C#, verify session state changes, picking, correction and remote clipping. | Replayable action traces with every leg safe. |
| 3 · Connected slice | Admit maps, integrate the public schema, hashes, fixtures and frame limits. | Decode the same release, bind fresh terrain and actors, run the Web build against Rust over WSS. | One integration branch carries all codecs. Invalid maps fail before play. |
| 4 · Regions | Test fresh generation, optional added posts, all layouts and performance. | Rebuild all five regions, cast, mobs, hub, interface, effects and audio. | Coverage, privacy, correctness, frame and load gates pass. |
| 5 · Rollout | Stage new rooms only, monitor and drain as needed. | Ship a matched client build with audited assets. | Rehearsed rollback and signed comparison. |

### Ownership rule

Claude owns `crates/` and the Rust oracle. Codex owns `client-unity/` and its mirror. Assign the browser probe and JS checks to the protocol packet owner. One coordinator merges the wire change, regenerates shared fixtures once and handles protected records. Exchange golden vectors before either side interprets the other’s output as final.

**Pinned sources**  
[AGENTS.md L45–88](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/AGENTS.md#L45-L88) · [client-unity/AGENTS.md L5–22](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/AGENTS.md#L5-L22) · [docs/ORDER_OF_OPERATIONS.md L16–29](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/ORDER_OF_OPERATIONS.md#L16-L29)

<a id="ch-02"></a>

## A02 · Why the walls feel so large

The map has two separate constraints. One controls the shape of a single collision cell. The other controls how much space a generated feature must occupy. The new world needs an answer to each.

### What the engine does now

- A normal map has **160 × 160 cells of 32 × 32 world units**, so one side spans 5,120 units. Positions already have sub-tile precision. Whole cells decide whether floor, wall or low cover is present.
- `shape_gate` checks ownership of non-floor zone tiles and rejects a same-zone, eight-connected wall piece under **six tiles**. Strict certification also checks wall/low feature ownership and size, with explicit kind exceptions, plus component size. Some structures require a 3 × 3 block.
- Movement and melee stop at walls and low cover. Sight and ordinary projectile paths stop at walls. A decoration list is cosmetic, can be capped, and cannot carry gameplay collision.

### Where precision is worth buying

| Approach | Consequence | Decision |
|---|---|---|
| Change the art alone | A narrow railing still stops the player at its former 32-unit edge. | Useful only for nonblocking details. |
| Lower the six-tile minimum | Admits some smaller clusters. Every individual cell stays square. Other validators and templates also impose shape rules. | Preserve it for the main layout. |
| Replace the grid with 8-unit cells | Same world becomes 640 × 640, or 409,600 cells. Dense layers and graph slots grow 16×. Many tile-scaled mechanics need review. | Avoid the global migration. |
| Keep the grid and refine a few cells | Existing layout, route graph and simple query paths can survive. Detailed cells need exact contact and coverage checks. | **Recommended.** |
| Full 3D gameplay physics | Requires elevation-aware navigation, targeting, collision, lag compensation, replication and AI. | Defer until traversable levels overlap. |

The 16× figure describes cell count. It makes no claim about frame time or CPU load.

**Pinned sources**  
[crates/rh-sim/src/map.rs L11–49](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L11-L49) · [crates/rh-sim/src/constants.rs L200–202](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L200-L202) · [crates/rh-sim/src/mapgen/tail/mod.rs L177–228](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/tail/mod.rs#L177-L228) · [crates/rh-sim/src/mapgen/certify/features.rs L252–264](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/features.rs#L252-L264) · [crates/rh-sim/src/mapgen/certify/features.rs L369–379](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/features.rs#L369-L379) · [crates/rh-sim/src/mapgen/certify/labels.rs L56–66](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/labels.rs#L56-L66) · [crates/rh-mapdress/src/lib.rs L1–15](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-mapdress/src/lib.rs#L1-L15)

<a id="ch-04"></a>

## A04 · Two places to start

These diagrams use the coordinates and occupancy of styled pin `0:0:94953461`, paired with `generated-0-strict`. In each example the proposed change stays inside the old solid. Units are server world units, with east to the right and south down.

*Diagram notes · North-to-south box stops at the inside face of a thin fence. On the right a ray enters the cut corner at x equals 8.*

### 01 · A fence you can walk up to

At **(8, 4)** in the Gallows, cell 648 belongs to a LOW fence row. Change its solid interval along local Y from [0, 32] to [12, 20]. The old north face stops a 20 × 12 foot box at world Y = 122. The new face stops it at **134**, a gain of 12 units on that side. In I03, seed 4 supplies the vertical case. The rail still blocks crossing and melee. A sight ray passes over it.

### 02 · A bank that turns with the path

At **(67, 6)** in the Warren, cell 1,027 is a high barrow wall with open north, west and northwest neighbors. Keep the local half-plane **x + y ≥ 12** inside the tile. This removes a triangular corner. A horizontal ray at local y = 4 now reaches stone at x = 8. A player’s center stays outside this high cell. Ferns can hang over the cut while the solid root follows the diagonal.

**Then prove a new obstruction.** In a separate, otherwise open test floor cell, add a centered 8 × 8 post. It should stop crossing, allow going around it, and disappear cleanly when an eligible WallBuster opens its owner cell. Admission of added solids is a distinct milestone.

**Pinned sources**  
[crates/rh-sim/src/mapgen/fixtures/map-certify.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-certify.json#L1) · [crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json#L1) · [crates/rh-sim/src/geometry.rs L438–470](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L438-L470) · [crates/rh-sim/src/quests/board/special/wall.rs L123–155](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/special/wall.rs#L123-L155)

<a id="ch-06"></a>

## B01 · Store shapes beside the map

**Design choice** · A short, ordered list identifies the few cells with special geometry. An integer template specifies the solid part of each cell. Rust and Unity share the same named shapes. No triangulated model or art texture participates in gameplay.

### Initial dictionary · proposed

| ID | Admitted on | Solid in cell-local units, both axes 0…32 |
|---|---|---|
| 0 | Omitted only | Use the whole base cell’s current meaning. Refuse an explicit zero. |
| 1 / 2 | LOW, terrain 2, straight FenceRow | Horizontal strip y ∈ [12,20] or vertical strip x ∈ [12,20]. Full length. |
| 3…6 | Plain WALL, eligible exterior corner | NW keeps x + y ≥ 12. Apply quarter turns clockwise for NE, SE and SW about (16,16). |
| 7 | Phase two only, eligible plain FLOOR | A LOW post occupies [12,20] × [12,20]. Reserve the ID and reject it until supported. |

### Representation

Use `cell = row × width + column`, `u32` index and a `u8` template. One solid per cell, no out-of-cell vertices. A template fixes the collision class, geometry, allowed base class and rotation. Compile the four rotations into integer vertices and support planes once. The rule registry owns the versioned table. Any additional shape requires new vectors and admission rules.

1. Preserve `GameMapData`, `rh-map/2` and base `tiles` as the canonical legacy layout. Carry a **separate validated, versioned detail record** with the admitted arena. Persist it in static match identity. A bare export cannot recreate a detailed room.
2. Derive a dense shape-ID byte per cell only for detailed maps, shared by immutable map views. Group nonempty cells for fast broad-phase lookup. A 160² byte plane costs 25 KiB. A 1-bit presence plane costs 3,200 bytes. Profile before keeping both.
3. Start with a maximum of 1,024 rows and a trial budget of 128. Reject malformed input. An empty detail set takes the original code path with no extra allocation.

Never put shape bits in tile bytes. The movement mask accepts every nonzero bit and metadata validators allow only classes 0, 1 and 2.

**Pinned sources**  
[crates/rh-sim/src/map.rs L27–78](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L27-L78) · [crates/rh-sim/src/mapdata/model.rs L271–328](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapdata/model.rs#L271-L328) · [crates/rh-sim/src/mapdata/validate.rs L504–555](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapdata/validate.rs#L504-L555) · [crates/rh-sim/src/constants.rs L200–202](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L200-L202) · [crates/rh-sim/src/content.rs L7–16](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/content.rs#L7-L16)

<a id="ch-07"></a>

## B02 · Make every query see the same edge

Use one effective map per purpose. It should answer point occupancy, footprint clearance, swept clearance, first contact, ray hit and the associated navigation attachment. A boolean query and a detailed hit must agree. Shared primitives keep pathfinding, ice motion and sight from developing different wall outlines.

*Diagram notes · A vertical sweep at x 10.5 covers the post but all sampled X positions miss it. The diagram crops the start and end of the path.*

### Candidate selection

Keep the padded grid traversal for ordinary tiles. For a shape owner the full base square is **replaced** by its polygon. A coarse occupied bit only asks for the next test. Never OR a replacement with its old full square. Additions on floor must set the candidate bit even when the base byte is zero.

For motion, visit every cell intersecting the swept footprint. Use an expanded local window or a grid traversal with a radius-dependent neighbor stencil, stable deduplication and a fixed order. A center line with two offset lines can miss a small solid entirely. For long diagonals avoid scanning the whole segment bounding rectangle. Keep full-cell checks in their previous arithmetic order. Avoid per-query allocation and hashing collections in the hot path.

### Preserve the ordinary case

- `circle_clear` returns early in a floor neighborhood with `nav == 0xff`. Prove the region has no relevant detail or active overlay before using that shortcut. The same applies to zero-radius and same-cell tests.
- `ray_blocked` uses a padded shortcut. `raycast` returns a distance. Include checked and padded variants, start position, same-cell travel, endpoint, exact corner ties and out-of-bounds behavior. On full cells the original corner test blocks if **either** crossed side neighbor blocks.
- Express broad-phase rejection as a conservative superset. Compare all optimized decisions to a slow exhaustive reference before considering caching.

**Pinned sources**  
[crates/rh-sim/src/geometry.rs L16–45](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L16-L45) · [crates/rh-sim/src/geometry.rs L124–218](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L124-L218) · [crates/rh-sim/src/geometry.rs L288–369](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L288-L369) · [crates/rh-sim/src/geometry.rs L441–497](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L441-L497) · [crates/rh-sim/src/map.rs L284–301](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L284-L301)

<a id="ch-44"></a>

## B03 · How three rays can miss an entire post

This is a stress test for the proposed 8 × 8 post. It shows what would happen if only the wall-ray intersections were upgraded and the existing body sweep still sampled three lines. Today’s full-cell algorithm assumes much larger obstacles.

*Diagram notes · Orange intervals indicate missed overlaps for the three-ray check. The black line starts at x 10.5.*

### Try a vertical crossing

The post occupies [12,20] on each axis. Travel from y = −16 to 48 at constant x. The start and end footprints are clear. For the live box, the three traces are at x − 10, x and x + 10. When x = 10.5 those lines are at 0.5, 10.5 and 20.5. All three miss the post. The right half of the moving box still overlaps it.

| Foot | Positions that actually enter the post | Crossings missed by the three traces |
|---|---|---|
| Box, half-width 10 | 2 < x < 30 | (10,12) and (20,22), **4 of 28 units** |
| Disc, radius 12 | 0 < x < 32 | (8,12) and (20,24), **8 of 32 units** |

The fractions describe the width of these specific geometric intervals. Actual player behavior will have a different distribution. Closed rays can also reject tangential body slides, so test false positives and false negatives.

### A check that can fail early

Place the test post in a plain interior tile with two clear surrounding rings. Translate the coordinates into that tile. Compare a direct request, a smoothed leg, an ice sweep and a bot shortcut. Any crossing through the post fails. The rest of the route may legally go around it. The attached contact examples are calculated expectations for an isolated shape on open ground.

**Pinned sources**  
[crates/rh-sim/src/geometry.rs L332–366](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L332-L366) · [crates/rh-sim/src/geometry.rs L463–499](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L463-L499) · [crates/rh-sim/src/pathfind.rs L354–381](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L354-L381) · [crates/rh-sim/src/systems/terrain/walk.rs L56–73](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/terrain/walk.rs#L56-L73)

<a id="ch-08"></a>

## B04 · Contact math and numerical rules

### One bounded family of solids

Compile each convex template to half-planes `n · q ≤ b` with axis normals and optional 45° diagonals. Keep coordinates local to the owner tile. Use binary64 in both implementations and the repository’s deterministic math helpers. Never round a moving actor to a subgrid.

| Query | Exact operation on detailed cells |
|---|---|
| Point ray | Clip the segment parameter [0,1] against all polygon planes. A parallel outside plane rejects. Preserve separate mask and corner semantics. |
| 20 × 12 box | Expand the polygon by the axis-aligned foot box. Include both polygon and box axes. Shift each support by `10·abs(nx) + 6·abs(ny)` for the live foot. Clip the center segment to the expanded hull. Use supplied extents for other boxes. |
| Disc, typically r = 12 | Use the true rounded expansion. Check polygon interior and minimum distance to finite edges and vertices. For first contact combine projected offset-edge intervals with vertex-circle roots, accepting only candidates on the proper feature. |
| Ice and sliding | Retain the current axis order and velocity calculation. On each axis select the earliest forward body contact, clamp at the face, then recompute for the next axis. Dispatch a detail owner before pruning by the old tile face. |

### Exact boundary cases

A stationary, tangent foot is legal. For a body sweep, block entry into the open interior. Let a tangent start leave, or slide along a face. A point ray uses the documented hit convention even when the endpoint touches a solid. Preserve the special first-visible-wall fog rule separately.

Choose contacts deterministically by entry time, owner index and stable feature order. Define root order, parallel cases, signed zeros, endpoint comparisons, initial overlap recovery and tie rules in a shared test file. Reject nonfinite data. Avoid language-dependent fused operations. Validate blocked starts through explicit push-out or recovery rules. Never allow a fallback waypoint to teleport through a solid.

**Trap** · For local y = 4 in a horizontal strip cell, the coarse tile face y = 0 is behind the mover. A positive Y sweep must still stop a live box at y = 6. A collision loop that discards the row first will miss the rail.

**Pinned sources**  
[crates/rh-sim/src/geometry.rs L392–441](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L392-L441) · [crates/rh-sim/src/geometry.rs L553–596](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L553-L596) · [crates/rh-sim/src/systems/terrain/walk.rs L53–177](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/terrain/walk.rs#L53-L177) · [crates/rh-sim/src/archetype.rs L153–159](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L159) · [crates/rh-sim/AGENTS.md L1–21](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/AGENTS.md#L1-L21)

<a id="ch-09"></a>

## B05 · Keep A* and validate the entire route

**The tile graph is still useful.** Replacing a solid by a subset of itself keeps all previously legal floor-center edges safe for the supported feet. That proof does not cover a new goal in the exposed strip, a blocker added on floor, or a graph change after a path is issued.

### Search order for a detailed map

1. Validate coordinates, query class and the actor’s footprint. Try a direct sweep between clear points before treating a coarse owner as impassable. Resolve a genuinely obstructed goal with the same bounded snap order where possible. A blocked origin requires an explicit recovery rule.
2. Connect the exact start and goal to reachable nearby floor centers. For a horizontal rail, a north-side start at local (x,y) can try (16,y) then (16,−16). Mirror for the south side. Rotate the candidate geometry for vertical rails while keeping the actor axis-aligned. Validate every segment and consider legal alternatives in a stable order.
3. Search between **valid attachments** using the existing neighbor order, diagonal checks, octile heuristic, heap ties and reusable buffers. Choose a deterministic reachable combination. Cache the side of the rail, footprint and map revision where needed. Resolve component queries through the same attachments. A negative component means unknown or invalid.
4. Smooth using exact swept clearance. The existing route smoother only tests while `j > i`, then appends `cand[j]`. In a detailed map the last fallback requires verification too. Prove every leg from the actual start through the final goal, including same-tile routes.
5. If an order is unreachable, preserve the previous valid intent as Rust currently does. If that prior route has itself become unsafe, stop or replan safely before moving. Keep acknowledgement and Stop semantics.

### When a tile graph really is insufficient

For the pilot, reject static patterns that form an unattached pocket or a new through-route invisible to the graph. Verify each allowed local pattern in footprint-expanded free space, including combinations at seams. If future designs need such routes, add a small graph of passages only in affected patches. Connect safe intervals along cell faces, use separate nodes for disconnected sides and prove transfer with exact sweeps. Never promise a route based on a tile-center sample alone.

**Pinned sources**  
[crates/rh-sim/src/pathfind.rs L151–215](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L151-L215) · [crates/rh-sim/src/pathfind.rs L250–304](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L250-L304) · [crates/rh-sim/src/pathfind.rs L355–444](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L355-L444) · [crates/rh-sim/src/systems/inputs.rs L177–213](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/inputs.rs#L177-L213) · [crates/rh-sim/src/systems/movement.rs L151–173](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/movement.rs#L151-L173)

<a id="ch-34"></a>

## B07 · What the extra precision can buy

The footprint is the right scale for level design. Small blockers and narrow passages are different promises. A tiny post can block a large character but a tiny gap cannot carry them.

*Diagram notes · Limiting widths for a straight corridor with zero slack. From left to right, northbound box, eastbound box and disc.*

### Clearance rules for level authors

- A character moving north through two straight edges needs a gap at least **20** wide in box mode. Moving east through horizontal edges needs at least **12**. The radius-12 disc needs **24** in either direction. These are tangency limits for straight motion. Turns need additional room.
- For parallel 45° faces the box spans **(20 + 12) / √2 ≈ 22.63** on the normal. A diagonal path still needs swept clearance at both ends. Rotating a model never rotates the foot box.
- Author mandatory corridors with positive clearance for both footprints and a proven connection at each end. A 24-unit passage leaves the disc no lateral slack. Reserve tighter motifs for nonessential approaches and test actual control precision.
- For a broken wall across three or four cells, choose one owner per segment. A contiguous diagonal needs matching endpoints on both sides of each shared boundary. A ragged upper silhouette is free to vary above that exact baseline.

### Keep the cost local

A 128-cell trial touches **0.5%** of a normal map. It is large enough to test several consistent runs and isolated corners. Budget by visible area and gameplay importance as well as count. Place the first cuts where a player actually turns or stops. Measure collision candidates per query in those hot locations. A sparse global average can conceal a dense local fight.

**Second trial** · Replace a single otherwise featureless floor spot with a visible low stump. Confirm that an approaching character stops, the route takes either safe side and a clear alternate remains after gate lock. A leaf or low tuft without an admitted record remains passable.

**Pinned sources**  
[crates/rh-sim/src/archetype.rs L153–160](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L160) · [crates/rh-sim/src/constants.rs L76–84](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L76-L84) · [crates/rh-sim/src/pathfind.rs L258–304](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L258-L304) · [crates/rh-sim/src/mapgen/certify/features.rs L387–464](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/features.rs#L387-L464)

<a id="ch-11"></a>

## B08 · Compose the world once per revision

The map changes during a match. Use one composition routine across live simulation, restore, headless and the client mirror. Select each consumer’s view according to the blocker classes it uses.

| Order | What changes | Required behavior |
|---|---|---|
| 1 | Base admission | Immutable layout, metadata and ordered detail rows. Validate shapes against this input before any overlay. |
| 2 | WallBuster | Remove the eligible owner’s complete collision and detail. Preserve protected cells and the existing index-based removal event. Rebuild both open and locked views. |
| 3 | Gates | Use delivered gate tiles as full WALL when locked. Keep separate historical variants. Exclude gates and gate approaches from detail generation. |
| 4 | Temporary LOW | Apply standing Frost and Cage cells to eligible effective floor. Make a body/melee view. Ordinary sight and ranged queries use the gate view. |
| 5 | Publish | Update all dependent caches and affected route legs at the same simulation boundary. Change a geometry revision only on effective change. |

### Dynamic edge cases

- `with_low`, `without_obstructions` and `closed_gates` reconstruct maps today. Preserve the static detail source and apply removals in the derived index. Handle an opened cell subsequently occupied by a temporary wall. Expiry must leave it open.
- Keep existing cell-based spell selection, caster gap and push-out rules for the pilot. Exclude active detail owners from raw-floor placement. Recheck whether an adjacent spell closes the only attachment or crushes a body. Apply the existing safe-gap or cast-refusal policy when placement cannot be made safe. Do this for Cage as well as Frost.
- A wall field may keep its ID while cells change. WallBuster already clears the overlay before sync. Preserve that guard and track effective membership on every mutation. Use the existing radius-12 route probe and replan with the fighter’s own footprint.
- On change, recheck affected queued paths, slip, displacement destinations and companions. Preserve path generations for in-place replans. Rebuild derived tables on restore. Guard the ordinary walk step against stale or unverified legs.

The source keeps gate variants for history. It does not record a complete terrain timeline for each reveal. Keep the current destruction semantics until a separate rule change is justified.

**Pinned sources**  
[crates/rh-sim/src/collision/terrain.rs L41–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/collision/terrain.rs#L41-L76) · [crates/rh-sim/src/map.rs L151–209](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L151-L209) · [crates/rh-sim/src/barriers.rs L311–372](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/barriers.rs#L311-L372) · [crates/rh-sim/src/systems/abilities/effects.rs L298–378](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/abilities/effects.rs#L298-L378) · [crates/rh-sim/src/quests/board/special/wall.rs L64–107](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/special/wall.rs#L64-L107) · [crates/rh-sim/src/checkpoint.rs L239–245](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/checkpoint.rs#L239-L245) · [crates/rh-sim/src/state.rs L211–299](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/state.rs#L211-L299)

<a id="ch-17"></a>

## C06 · Separate terrain reveal from actor sight

The first face of a wall can be visible while something behind it remains hidden. The authoritative observation, fog painting and attack ray each answer a different question.

| Purpose | Rule for a detailed cell |
|---|---|
| Terrain reveal | Preserve the first-wall-face rule, standing-tile handling, Coliseum special reveal and historical gate variant. Draw the actual occupied portion. |
| Immediate actor or object sight | Evaluate the real segment, including the source and destination parts inside any high-detail cell. Never assume all positions in a shared cell are mutually visible. |
| Remembered sight | The old trail tests the tile center. A split high cell needs point or proven subregion authorization. Until then, prohibit occupied high cells that can contain a legal actor center. Test small objects separately. |
| Targeting, melee and shots | Preserve existing phase-specific checks. Look at the attack masks independently from memory. Seeing an effect does not automatically reveal its caster. |
| Unity | Use delivered membership and authorized cues. Fog softness, occluder fade and camera peek never grant membership, sounds, movement trails or marks. |

### Preserve timing and privacy

`scene_line_blocked` has its own grid traversal, including a destination-tile exemption. `actor_with` and `gameplay_actor_visible` have distinct phase logic. Preserve pre-movement due samples, wards, hunt and bush rules. Keep actor-only knowledge scoped. Do not expose an adjacent chest through a marker.

Update pair caches and tile-memory caches using actual geometry identity, relevant gate variant and effective terrain revision. Recheck cached and uncached outcomes after destruction, a gate transition, restoration and reconnection. Avoid per-tick resets on a static map. Test both directions across the same bevel and two actors on opposite sides of a future high post.

### What the client is allowed to receive

Full public shape data is needed for prediction. No private quest protection flags, reward draws, state hashes, actor identities outside the observation, secret seeds or undisclosed spell owners belong in it. Keep Wall and destroyed-terrain records on their existing public delivery paths.

**Pinned sources**  
[crates/rh-sim/src/vision.rs L156–188](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L156-L188) · [crates/rh-sim/src/vision.rs L241–263](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L241-L263) · [crates/rh-sim/src/vision.rs L346–438](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L346-L438) · [crates/rh-sim/src/vision.rs L482–522](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L482-L522) · [crates/rh-sim/src/vision.rs L641–720](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L641-L720) · [crates/rh-sim/src/observe.rs L640–663](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/observe.rs#L640-L663) · [crates/rh-sim/src/status_runtime/observe.rs L123–147](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/status_runtime/observe.rs#L123-L147) · [crates/rh-policy/src/delivery/collections.rs L829–833](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/delivery/collections.rs#L829-L833)

<a id="ch-18"></a>

## D01 · A compact public map contract

**Proposal for the next incompatible protocol.** Send the approved records once with the static map on Welcome and reconnect. All peers consume the same integer table. There is no need to send mesh vertices, decorations as colliders or a geometry stream every simulation tick.

### Canonical wire format

| Field | Encoding and validation |
|---|---|
| Section | Use ground extension v3, second presence byte. Present bits are `0x01` patience and `0x02` anchors. Reserve `0x04` for detail after anchors, before the mode/context tail. Known mask becomes `0x07` if still free. |
| Empty | Omit the bit and payload. Choose v2/v3 exactly as before based on other fields. An explicitly present empty section is invalid. |
| Count | Little-endian `u16`, 1…min(1,024, w × h). Check arithmetic and available bytes before allocation. |
| Row | Little-endian `u32` cell, then `u8` template ID including orientation. Strictly ascending, unique, in bounds. Unknown IDs or illegal classes, border, gate and invalid combinations fail admission. |
| Example | For cells 648 and 1,027, IDs 1 and 3, the payload is `02 00 88 02 00 00 01 03 04 00 00 03`. This is a proposed payload fragment, excluding the header and hashes. |

### Integration points

Rust `MapPublic`, `MapBlob`, pre-encoded `EncodedMap` and length, read, write, validation, hashing and comparison paths must agree. All peers check public planes, IDs and gate coordinates. The public-section check alone lacks the planes. Rust alone certifies feature owners and protected sites. Keep shape collision active in every ground mode. Keep malformed lengths and total decoding work bounded. Use the existing six-plane limits.

Mirror in `RoguehallaNet/Protocol/MapBlob*.cs`, version and state readers, and the decoder embedded in `rh-server/web/probe.html`. Run JS vector checks against that embedded implementation. Propagate the same public records to bots and route previews. Require content agreement at handshake. An unsupported shape cannot silently fall back to a full square during play.

**Pinned sources**  
[crates/rh-protocol/src/ground.rs L26–45](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/ground.rs#L26-L45) · [crates/rh-protocol/src/map.rs L139–205](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map.rs#L139-L205) · [crates/rh-protocol/src/map/write.rs L22–55](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/write.rs#L22-L55) · [crates/rh-protocol/src/map/read.rs L57–149](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/read.rs#L57-L149) · [crates/rh-protocol/src/map/encoded.rs L27–96](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/encoded.rs#L27-L96) · [crates/rh-server/web/probe.html L619–693](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/web/probe.html#L619-L693) · [client-unity/RoguehallaNet/Protocol/MapBlob.cs L140–159](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Protocol/MapBlob.cs#L140-L159)

<a id="ch-19"></a>

## D02 · Keep the join message bounded

### Proposed cost

| Shape count | Extra bytes on an existing v3 map |
|---|---:|
| 0, absent | 0 |
| 128, starting trial | 642 |
| 512 | 2,562 |
| 1,024, proposed ceiling | 5,122 |

Each nonempty list costs 2 + 5 × count bytes. Add one byte if the map previously used v2. A 32-bit index also works for the codec’s larger tile cap. Keep the existing engine and hosted-world bounds. The proposal adds no static-detail bytes to ordinary movement inputs or per-tick snapshots.

### Check the whole message, in release builds

The server frame maximum is **262,144 bytes**. The map pre-encoder reserves a 60-byte fixed header. A normal room with the current tables and Coliseum also has 262 bytes of archetypes, 43 of vision, 205 of weapons and 476 of HUD data. This works out to 1,046 bytes before the map. With the maximum proposed list, a previous v3 map must fit in **255,976 bytes**, one less for a v2 map.

Those are layout calculations. Compute the actual size from the current tables during admission and joining. The room calls `encode_welcome`, where the full-frame check is a debug assertion. Share the checked calculation from `encode_welcome_into`. Test exactly at the cap, one byte over, and malformed counts, including in C# and JS. Refuse the candidate or use a fully admitted fallback before creating the room. Never send a truncated shape list.

### Preserve the caching advantage

Keep one immutable pre-encoded map per admitted asset. `matches_public_any_dressing` can tolerate cosmetic differences and missing anchors. Compare all gameplay detail records byte-for-byte in that path and in the final room guard after `Sim::try_new`. Test two maps with identical base tiles, different records and warm caches. Recheck reconnect, full state, map switching, and changed ground mode.

Measure actual Welcome and reconnect frame bytes. `wirebench` constructs bare `MapBlob` instances in parts of its workload, so supplement it with the real landmarked room path.

**Pinned sources**  
[crates/rh-protocol/src/lib.rs L281–283](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/lib.rs#L281-L283) · [crates/rh-protocol/src/map/encoded.rs L64–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/encoded.rs#L64-L76) · [crates/rh-protocol/src/map/encoded.rs L200–225](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/encoded.rs#L200-L225) · [crates/rh-protocol/src/encode/welcome.rs L38–106](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/encode/welcome.rs#L38-L106) · [crates/rh-policy/src/delivery/projection.rs L590–709](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/delivery/projection.rs#L590-L709) · [crates/rh-server/src/room.rs L585–595](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/room.rs#L585-L595) · [crates/rh-server/src/room.rs L728–745](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/room.rs#L728-L745) · [crates/rh-server/src/bin/wirebench.rs L497–543](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/bin/wirebench.rs#L497-L543)

<a id="ch-20"></a>

## D03 · Version the behavior and its data

| Identity at the reviewed revision | Proposed treatment |
|---|---|
| `rh-map/2` and legacy hash | Leave legacy capture/export semantics alone. Pair retained base exports with explicit detail records in a versioned bundle. |
| `layer_hash` | Keep the existing dimensions-plus-base-tiles FNV value. It is insufficient to identify effective geometry. |
| Public semantic and context hashes | Fold the presence, count and ordered rows into public semantics. Context continues to bind base, semantics and ground mode. Check exact data for equality. |
| Content hash | Include template geometry, restrictions, masks, tolerances, tie policy and generator rules in the registered content fold. Re-bake the client value from `/info`. Never publish state hashes. |
| Protocol 24 | Coordinate the next available incompatible version, provisionally 25. All three decoders and fixtures land together. No old-client approximation. |
| Checkpoint 39, replay 28 | Propose 40 and 29 if still available. Require format, content and build agreement. Store canonical shapes in the static arena. Rebuild only derived data. Verify old recordings with their original builds. |
| Policy 33, observation 37, vision rules 1 | Review a policy bump for changed public startup geometry. Bump observation when per-view information changes. Bump vision rules for changed high-wall sight meaning and teach all readers. |

### Deterministic serialization

Version numbers above are reservations for discussion. Recheck the integration head before assigning them. Add shapes to `TileMapRepr`, admission, equality and hashing. Avoid serializing derived indexes. Reject invalid duplicates before constructing an object. A separate shape-set identifier for logs may hash canonical records plus the base, schema and revision. It never decides equality alone.

The static digest folds the serialized config and arena. A new empty vector can change existing digests. Preserve the legacy fold explicitly on no-detail arenas and use a tagged, length-delimited detailed identity. Prove against old state vectors. Avoid an unreviewed `skip_serializing_if` exception. If an internal digest change proves necessary, version it with a documented deviation and keep the original baseline runnable.

**Pinned sources**  
[crates/rh-sim/src/statics.rs L78–104](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/statics.rs#L78-L104) · [crates/rh-sim/src/hash.rs L15–35](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/hash.rs#L15-L35) · [crates/rh-sim/src/hash.rs L347–368](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/hash.rs#L347-L368) · [crates/rh-sim/src/checkpoint.rs L28–46](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/checkpoint.rs#L28-L46) · [crates/rh-sim/src/replay.rs L14–24](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/replay.rs#L14-L24) · [crates/rh-sim/src/content/definitions.rs L62–63](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/content/definitions.rs#L62-L63) · [crates/rh-policy/src/lib.rs L76–93](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/lib.rs#L76-L93) · [crates/rh-sim/src/observe.rs L27–34](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/observe.rs#L27-L34) · [crates/rh-protocol/src/vision.rs L14–18](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/vision.rs#L14-L18)

<a id="ch-21"></a>

## E01 · A clean Unity project and asset library

**All presentation assets are new.** Use the existing client as a behavior specification. Start a sibling project such as `client-unity/Unity3D/` on the verified Mac editor baseline, Unity 6000.0.85f2 and URP 17.0.4. Create a new Universal Renderer for 3D, settings, cameras, volumes, input bindings, scenes, prefabs, animation graphs, shaders, UI and audio. Use original, hand-authored source files throughout. Earlier concept studies can guide art direction only.

### Why a scene swap is insufficient

The active pipeline’s only renderer is `Roguehalla2DRenderer`. `Bootstrap` runs after scene load and creates services including a camera and listener. The Web build checks old font assets, streamed audio and specific notices. A second scene would still depend on those project-wide systems and asset imports.

### Keep one networking contract

- Keep `RoguehallaNet` as the engine-free source of truth for protocol, timing and local walking. Audit its public models for art-dependent assumptions. Add one deterministic package or sync target for the new project with drift tests. Never maintain a separate editable codec under Assets.
- Author the presentation from scratch around typed frames. The new browser bridge must carry bounded binary frames and handle reconnect. Use browser WebSockets, IL2CPP and WebGL 2 on the existing single-thread baseline.
- Give each build exactly one entry point, input router, camera, event system and audio listener. Validate content identity at startup. Maintain a separate matched previous client/server build for rollback.

### Enforce the remake in the build

Start with an empty import manifest. Record author, creation method, editable source, hash, license and exported derivatives. Check build dependencies, bundles, Resources, StreamingAssets, fonts, fallback addresses, web templates, music and UI against the new allowlist. Reject old content GUIDs and hashes, repackaged copies and generated imagery. Keep notices for every shipped dependency. Check every shader for errors.

**Pinned sources**  
[client-unity/README.md L62–83](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/README.md#L62-L83) · [client-unity/AGENTS.md L5–22](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/AGENTS.md#L5-L22) · [client-unity/sync-net.sh L1–16](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/sync-net.sh#L1-L16) · [client-unity/UnityProject/ProjectSettings/GraphicsSettings.asset L40](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/ProjectSettings/GraphicsSettings.asset#L40) · [client-unity/UnityProject/Assets/Settings/RoguehallaPipeline.asset L18–21](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Settings/RoguehallaPipeline.asset#L18-L21) · [client-unity/UnityProject/Assets/Scripts/Bootstrap.cs L48–104](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Bootstrap.cs#L48-L104) · [client-unity/UnityProject/Assets/Editor/RhBuild.cs L57–100](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Editor/RhBuild.cs#L57-L100) · [client-unity/UnityProject/Tools/build-web.sh L60–104](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/build-web.sh#L60-L104)

<a id="ch-22"></a>

## E02 · Reproduce the first client discrepancy

**A destroyed wall may still block the local player.** This is a source-level finding with a reproducible test design. It needs a runtime check before attributing a player-visible failure to it.

| Consumer | Current path on the integration branch |
|---|---|
| Collections | Applies cumulative destroyed cells and constructs `TerrainMap`. |
| Walking | `Session` notices a change, then calls `Motion.SetCollisionMap(Map)` for open gates. `Map` still means the original Welcome. The locked variant also starts there. |
| Remote movement | `Remote.Map` is assigned on Welcome. Clip caches can outlive a later opening. |
| World and tactical map | The match loop builds once from `Session.Map`. The world builder has a terrain-update path. The tactical controller already reads `TerrainMap`. |
| Existing test | Supplies the updated map to movement manually, bypassing the session transition that needs testing. |

### First cross-language regression

1. Feed a real encoded Welcome to a fake transport. One full wall divides two floor points with an alternate route. Poll a valid initial state, snapshot and walk. Observe the detour and blocked ray.
2. Through `Session.Poll()`, deliver destruction key 14 followed by the matching snapshot. **Do not call a motion setter in the test.** During that frame check the direct route, local motion, remote clipping, vision, tactical preview, terrain mesh and collider debug view.
3. Repeat locked and unlocked. Introduce a temporary LOW on the opened tile and remove it. Sight should pass over that LOW while movement stops. A duplicate replacement should not rebuild anything.
4. Repeat on a refined fence and bevel when they are implemented. Check dropped or invalid messages, resync and reconnect. A new Welcome with identical base tiles and different shapes must invalidate every dependent view.

The correction can be isolated and verified on the existing client before the first detailed map. Record any change to observable movement as its own packet.

**Pinned sources**  
[client-unity/RoguehallaNet/Net/Collections.cs L461–493](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Collections.cs#L461-L493) · [client-unity/RoguehallaNet/Net/Session.cs L91–92](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L91-L92) · [client-unity/RoguehallaNet/Net/Session.cs L554–580](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L554-L580) · [client-unity/RoguehallaNet/Net/Session.cs L717–725](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L717-L725) · [client-unity/RoguehallaNet/Net/Session.cs L760](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L760) · [client-unity/RoguehallaNet.Tests/DestroyedTerrainTests.cs L48–74](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet.Tests/DestroyedTerrainTests.cs#L48-L74) · [client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs L315](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs#L315) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.Build.cs L20–70](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.Build.cs#L20-L70) · [client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.cs L447–481](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.cs#L447-L481)

<a id="ch-23"></a>

## E03 · Publish one consistent client frame

Make the session adapter the only place that composes gameplay geometry. Publish small immutable frame views for presentation. Keep networking types, Unity objects, pooled effects and mesh buffers on their respective sides of that boundary.

### On Welcome or reconnect

Validate protocol, content, counts, bytes and shape compatibility before activating anything. Start a new match epoch. Cancel old queued work, discard remote history and reset revision-dependent caches. Build the immutable static layer and index. Never render a previous map under a new snapshot. Suspend prediction until the required collision view is available.

### On a delivered State replacement

Build the next cumulative openings, locked gates and public temporary cells. Publish permanent terrain, sight and movement views together before the matching snapshot. Keep a monotonic revision for effective changes plus a dirty-cell list. A replacement can shrink, a field ID can stay constant and an overlay can expire. Compare sorted actual memberships. Reuse unchanged views.

Update local walk, remote clip, fog, world, field markers, tactical map and path tables in that order or atomically. Include one neighbor ring for seams. For a delayed visual rebuild, synchronously replace affected edges with a cheap, accurate material or mesh and hide obsolete geometry. Check epoch and revision before committing queued work. Never lend mutable tile scratch to a deferred mesh builder.

### Each display frame

1. Poll, resolve state and snapshot order, process UI capture, verify launch and membership. Copy needed fields from recycled event records.
2. Sample presentation at `DrawMs`. Update the watched target and camera. Only then project the current cursor. A spectator can switch targets. Suppress gameplay controls while spectating.
3. Read and pace inputs, then flush. Keep attack and cast stamps tied to `RenderMs`. Advance animation and confirmed effects on server time. Draw current members only.

Keep profile, wardrobe, results and tactical planning data separate from simulation authority. One presentation failure must not generate a gameplay input.

**Pinned sources**  
[client-unity/RoguehallaNet/Net/Session.cs L316–375](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L316-L375) · [client-unity/RoguehallaNet/Net/Session.cs L584–629](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L584-L629) · [client-unity/RoguehallaNet/Net/LocalMotion.Walls.cs L88–135](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/LocalMotion.Walls.cs#L88-L135) · [client-unity/RoguehallaNet/Net/Ui/ColiseumGates.cs L32–50](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Ui/ColiseumGates.cs#L32-L50) · [client-unity/RoguehallaNet/Net/RenderClock.cs L44–68](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/RenderClock.cs#L44-L68) · [client-unity/RoguehallaNet/Net/Ui/RouteState.cs L198–235](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Ui/RouteState.cs#L198-L235) · [client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs L300–336](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs#L300-L336) · [client-unity/UnityProject/Assets/Scripts/UI/TacticalMapSurface.cs L178–205](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/UI/TacticalMapSurface.cs#L178-L205)

<a id="ch-24"></a>

## E04 · Mirror walking without simulating combat

Rust remains authoritative for every outcome. Only the local player’s walk is predicted. Unity can turn a character to face a click and start a feedback gesture. The server determines damage, hits, healing, rewards and results.

### C# work that must accompany the Rust change

| Path | New requirement |
|---|---|
| `Pathfinder.Geometry` | Mirror the exact same shape table, masks, sweep, tie policy and no-detail shortcuts. Run in double precision before the float render transform. |
| `Pathfinder.Tables` and path search | Key by stable effective map identity. Validate partial start, goal, every leg and snapping order. Compare ordered waypoints against the Rust oracle. |
| `LocalMotion` | Test an unreachable order mid-walk. Rust keeps a prior route when planning fails. The C# planner can replace it with an empty path. Match the defined outcome and command acknowledgements. |
| Correction and held keys | Revalidate remaining legs after a geometry change or a correction. Clip or cut unsafe smoothing across a thin rail. Preserve the separate radius-12 barrier probe before a footprint-specific replan. |
| `RemoteDraw` | Keep the existing 11-unit visual disc and hold limits. Invalidate cached reach when geometry changes. Stop extrapolation if clipping cannot be proved safe. |

### Input acceptance

Exercise WASD, arrows, opposing keys, diagonals, held right-click, short taps, Stop, AttackMove and blocked destinations. Test the 64-to-8-unit keyboard probes and short 7-to-1 box probes beside a strip, at a corner and on ice. Keep order pacing, retry and acknowledgement behavior. Recheck late packets and gate transitions during a correction.

A snapped goal can be legitimate. A path crossing the closed side of the same rail is a failure even if the final position matches. Save the accepted orders, revision sequence, foot shape, server time, correction magnitude and each leg on failure. Never let rigidbody motion, NavMesh or animation root motion decide the player position.

**Pinned sources**  
[client-unity/RoguehallaNet/Net/Pathfinder.Geometry.cs L145–227](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Pathfinder.Geometry.cs#L145-L227) · [client-unity/RoguehallaNet/Net/Pathfinder.cs L169–280](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Pathfinder.cs#L169-L280) · [client-unity/RoguehallaNet/Net/Pathfinder.Tables.cs L13–31](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Pathfinder.Tables.cs#L13-L31) · [client-unity/RoguehallaNet/Net/LocalMotion.cs L271–291](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/LocalMotion.cs#L271-L291) · [client-unity/RoguehallaNet/Net/LocalMotion.Walk.cs L12–50](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/LocalMotion.Walk.cs#L12-L50) · [client-unity/RoguehallaNet/Net/RemoteDraw.cs L449–525](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/RemoteDraw.cs#L449-L525) · [client-unity/RoguehallaNet/Net/KeyboardSteer.cs L26–51](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/KeyboardSteer.cs#L26-L51) · [client-unity/RoguehallaNet/Net/OrderBudget.cs L51–115](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/OrderBudget.cs#L51-L115) · [crates/rh-sim/src/systems/inputs.rs L192–199](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/inputs.rs#L192-L199)

<a id="ch-25"></a>

## E05 · The camera that preserves aim

The existing client draws a tile one Unity unit wide and 0.78 high. A fixed orthographic camera can reproduce this exactly on a true 3D ground plane.

*Diagram notes · Fixed orthographic camera aimed north, depressed by 51.26 degrees. A square ground tile is 1 by 0.78 in the image. The height of a player chest is about 1.17 world units.*

### Coordinate contract

- World feet **(x / 32, 0, −y / 32)**. East is +X, north is +Z and Y is up. Keep square ground cells. The tilt supplies all foreshortening.
- Face north with zero yaw, depression **asin(0.78) ≈ 51.26°** below horizontal. Start at orthographic size 9. Preserve the current 1.5-unit screen-up framing offset by looking at a ground target 1.5 / 0.78 units north of the follow point.
- For a delivered height h, rise **h × tan(asin(0.78)) / 32** on the Y axis. This projects to h × 0.78 / 32, matching the old `WorldPoint(x,y−h)`. At h = 30 the physical rise is about 1.17 units. Keep shadows and the ground trajectory at zero height.
- Intersect the actual display camera ray with Y = 0. Convert the intersection back to (32X,−32Z). Use it directly for walking and ground casts. Apply `cursorY + chest` exactly once for a directional attack. A roof or billowing sleeve never moves the cursor target.

### Proof to capture on the Mac

At 2560 × 1440 and size 9 a tile spans 80 × 62.4 pixels. A horizontal rail is 15.6 pixels deep. The vertical rail is 20 pixels wide. A 30-unit chest projects 58.5 pixels above the feet. Use the unrounded angle in code.

Round-trip a grid, screen corners, chest points, projectile centers and debug outlines at every zoom and aspect, with smooth follow, long-frame cuts, peek and spectator changes. Test browser scaling, safe areas and the canvas Y convention. Proposed maximum static projection error is 0.5 screen pixel before wire quantization. Confirm the same selected ID and submitted ground coordinates.

**Pinned sources**  
[client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs L16–18](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs#L16-L18) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs L653](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs#L653) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs L22–42](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs#L22-L42) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs L73–77](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs#L73-L77) · [client-unity/UnityProject/Assets/Scripts/Bootstrap.cs L52–64](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Bootstrap.cs#L52-L64) · [client-unity/RoguehallaNet/Net/ChestAim.cs L17–25](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/ChestAim.cs#L17-L25)

<a id="ch-26"></a>

## E06 · Combat cues and information boundaries

### Preserve the way a target is chosen

- Wand uses latest eligible membership, drawn player positions and newest NPC positions. The cursor radius is strictly less than 64 server units. Equal distances favor lower IDs. Respect hidden, untargetable, own companion, quest giver and locked-gate exclusions. Preserve the special Rebirth Egg click.
- R, Shift and Q have separate aim and body-picking behavior. Project the delivered body and feet for the existing scoring logic. Test a tall halo behind a low rail and two overlapping silhouettes. Mesh triangles never choose the winner.
- Preserve UI capture, Escape, held-attack release, potion, interact, slot swap, planning and spectate. Match click behavior with the tactical map open. A route preview is only advice. Revalidate restored waypoints and separate persistent plans from live wall avoidance.

### Animate the evidence the server sends

Start, cancel and land in delivered order. Copy values from recycled messages. Handle stagger during windup and anonymous cast landings. Blaze needs both endpoints. Use negotiated step duration and epoch for display, including 25 ms. A current bow path multiplies by a fixed 50 ms, which can mis-time a 40 Hz animation. Do not propagate that assumption.

### Prevent visual and audio leaks

Build fog from authorized viewer or watched-player feet, including current terrain and gate variant. Key by revision as well as dimensions. A peek camera can inspect terrain without revealing more actors. When membership disappears, suppress meshes, shadows, world UI, local lights, sound emitters, ribbons, stale effects and interaction handles together. A newly reused NPC handle begins with clean state.

Preserve narrowly disclosed exceptions such as a hatching egg through fog and a privately delivered quest seed. Explicitly test both viewers. Keep a terrain reveal mask separate from the membership filter. Add a debug capture showing any authorized actor whose feet fog hides. High quality can soften the mask only within its allowed boundary.

**Pinned sources**  
[client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs L407–446](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs#L407-L446) · [client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs L579–625](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Net/MatchClient.cs#L579-L625) · [client-unity/RoguehallaNet/Net/Ui/TargetPick.cs L30–77](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Ui/TargetPick.cs#L30-L77) · [client-unity/UnityProject/Assets/Scripts/View/ActorPick.cs L15–35](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ActorPick.cs#L15-L35) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs L262–265](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs#L262-L265) · [client-unity/UnityProject/Assets/Scripts/Presentation/ConfirmedWishPresenter.cs L39–98](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Presentation/ConfirmedWishPresenter.cs#L39-L98) · [client-unity/RoguehallaNet/Net/Vision.cs L106–169](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Vision.cs#L106-L169) · [client-unity/UnityProject/Assets/Scripts/View/VisionFog.cs L194–230](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/VisionFog.cs#L194-L230) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs L500–512](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs#L500-L512) · [client-unity/UnityProject/Assets/Scripts/View/ArenaView.QuestEffects.cs L83–86](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/ArenaView.QuestEffects.cs#L83-L86)

<a id="ch-27"></a>

## F01 · Build the scenery from the footprint

A player should predict a stop by looking at the base of an object. Make the collision contour the hard reference for roots, stone foundations, rails, posts and terrain. Let branches, broken tops, moss and draped cloth add the irregularities above that line.

### Terrain construction

1. Decode the public layers. Use terrain, region, dressing and variant data for their declared purposes. Keep the ground plane at Y = 0 along playable contacts. Reference a single global lattice, so material washes and water flow continue across chunk seams.
2. Start with **16 × 16 tile chunks**, 100 on a standard map. Bake visible planar faces, remove shared internal sides, split overlapping edges at exact template vertices and give seam ownership to a deterministic side. Join coplanar faces by material. Keep removable spans addressable.
3. Use a separate pool for standing walls, gates, openings and interactive objects. Dirty only touched chunks and their affected neighbors. Prove no cracks remain when half a run disappears, including across a chunk boundary.
4. Place authored modules against those bases. Vary heights, ink washes, worn edges, roots and canopies with deterministic cosmetic inputs. Never offset the load-bearing contact beyond its footprint. Avoid a GameObject per tile and permanent colliders under foliage.
5. Keep a cheap version of every critical boundary and hazard available before enabling play. Stream enrichments around the camera within a per-frame budget. On a cut or tactical peek, missing detail must still leave an accurate base.

### Dressing is optional

Up to 8,192 public prop records can be delivered. Several may share a tile. Use world positions, original ordinal, variant and tall flags. Respect the separate legacy namespace. Preserve clear routes and foreground visibility. Skip cosmetic records if necessary under pressure. Blocking edges, gates, hazards, loot and actors cannot be dropped by a dressing budget.

**Visual QA** · Capture the same camera twice, clean and with a projected collision overlay. Inspect first contact from both directions and after removal. Fade occluding upper pieces while retaining the base, contact shadow and gameplay cues.

**Pinned sources**  
[crates/rh-mapdress/src/lib.rs L1–17](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-mapdress/src/lib.rs#L1-L17) · [crates/rh-mapdress/src/lib.rs L72–84](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-mapdress/src/lib.rs#L72-L84) · [crates/rh-mapdress/src/lib.rs L733–766](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-mapdress/src/lib.rs#L733-L766) · [crates/rh-protocol/src/map.rs L49–67](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map.rs#L49-L67) · [client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs L84–128](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs#L84-L128) · [client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs L191–192](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/Regions/RegionProps.cs#L191-L192) · [crates/rh-sim/src/mapdata/model.rs L247–267](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapdata/model.rs#L247-L267)

<a id="ch-28"></a>

## F02 · Seven environmental assets to rebuild

These are the art priorities from the earlier concepts. The names are proposed lore. Build every model, drawing, texture and animation again. Use the actual public anchor center, entrance list, footprint and DIR16 front. The drawing dimensions below do not define the reserved site size or a generic centered pivot.

| New asset | Gameplay geometry and visual direction |
|---|---|
| **Gallows · The Last Appeal** | 29 × 29 churchyard blueprint. Preserve front and rear doors, headstones, burial plots and LOW fencing. Cross the lawn with thin, worn rails and repair clasps. Echo Varr’s four marks in the belfry. Keep this landmark’s blockers unchanged during the pilot. |
| **Warren · Lantern Willow** | 29 × 29. Three dry crossings through bog, trunk walls and root stumps. Let roots flare along actual solids. Yellow bracket fungi guide players to the crossings. Place the pilot bevel on an ordinary nearby barrow. |
| **Scorch · Three Mouths** | 22 × 22. Three stepped black basalt tiers and lava outlets. Embers on walkable ground need a different shape and value from impassable lava. Bells hang on the sheltered side. |
| **Rime · The White Vault** | 29 × 29. Frame the three-tile cave mouth and the dry route to the lake. Blue compression bands lead toward ice. Carry Torven’s six-spoke clasp motif into stone. |
| **Sanctum · The Borrowed Sun** | 37 × 37. Open hall, 32 piers, seven-wide nave and luminous healing floor. Cut away foreground capitals to protect the aisle. Reserve the red reveal for Solvi. |
| **Coliseum · The Last Hour** | Modular 18 and 36 layouts. All four gates need explicit open, closing cue, locked and reopened states. Animate against the actual gate transition. |
| **Reward coffer · The Third Share** | Separate from ordinary chest props. Read closed, offered choices, taken, unavailable and disappearance from delivered state. Make the lid and seals recognizable at gameplay zoom. |

Support maps without signatures, missing anchors and training layouts with smaller modular kits driven by the delivered ground. Do not fabricate a signature or close a walkable opening.

**Pinned sources**  
[crates/rh-sim/src/mapgen/landmarks/signature/church.txt L1–6](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/landmarks/signature/church.txt#L1-L6) · [crates/rh-sim/src/mapgen/landmarks/signature/bog.txt L1–6](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/landmarks/signature/bog.txt#L1-L6) · [crates/rh-sim/src/mapgen/landmarks/signature/volcano.txt L1–8](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/landmarks/signature/volcano.txt#L1-L8) · [crates/rh-sim/src/mapgen/landmarks/signature/cave.txt L1–6](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/landmarks/signature/cave.txt#L1-L6) · [crates/rh-sim/src/mapgen/landmarks/signature/hall.txt L1–6](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/landmarks/signature/hall.txt#L1-L6) · [crates/rh-protocol/src/map.rs L124–155](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map.rs#L124-L155) · [crates/rh-sim/src/mapgen/coliseum.rs L79–91](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/coliseum.rs#L79-L91) · [client-unity/RoguehallaNet/Net/Collections.cs L51–106](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Collections.cs#L51-L106)

<a id="ch-29"></a>

## F03 · Painted light, readable action

Art direction for original work. Use cool layered washes, simplified planes, selective dry-brush accents and bright, sparse focal colors. Draw on the brush rhythm of *Fog Hill of Five Elements* and the painted light of *Breath of the Wild*. Keep the silhouettes and world specific to RogueHalla. Avoid continuous dark outlines. Reserve strong ink contrast for a few confirmed impact frames.

*Diagram notes · Suggested environment colors by region, from deep shadow to accent. Use these as starting values and verify contrast in the actual Web build.*

- Scorch · `#1B2432` `#474764` `#94626A` `#F0915B` `#FFE5A0`
- Gallows · `#202532` `#46435E` `#73759D` `#B4BBC9` `#FFCD76`
- Warren · `#092E2D` `#17534C` `#3D8577` `#9BB990` `#E7F265`
- Rime · `#1D354C` `#567D98` `#84C5CD` `#CAE5EC` `#FBF8EB`
- Sanctum · `#155456` `#38A594` `#C99B48` `#F4D67E` `#FFF5D9`

### Authoring approach on Mac

Use Blender for low-poly modeling, weight painting, UVs and in-place clips. Use Krita for hand-painted masks, gradients, brushwork and icons. Archive editable sources, export with fixed scale, axes, root and sockets, and validate a one-tile reference at import. Hand-author every asset. Exclude image generation, borrowed models, old textures and previous concept files from the production pipeline.

Start with an opaque shader using vertex tints, a painted value ramp, a broad key light and baked crevice color. Test a second, cheaper foliage path with vertex-weighted sway and restrained alpha clipping. Add a soft ground contact under actors. Use scene depth and contrast tests before paying for shadows, opaque copies, bloom or extra lights.

### Environmental motion

Vary the weather by zone. Snow drifts through Rime, ash curls above lava, lantern dust hangs in Gallows, spores drift over Warren and pale pollen falls in Sanctum. Add cherry blossoms near selected wind-sheltered trees. Keep low-poly grass and branches moving from the same wind field. Place translucent watercolor rivers, waterfalls and mountain mist where the map supports those readings. A decorative river must never imply an invented crossing or hazard.

Give players reduced motion and flash intensity. Hold hazards, aim, health, cast tells and visibility steady across all settings. Pose each hero against every region in color and grayscale. Adjust sky value, ground detail and silhouette separation before adding effects.

**Pinned sources**  
[client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs L121–188](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs#L121-L188) · [client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs L204–224](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs#L204-L224) · [crates/rh-sim/src/terrain.rs L56–84](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/terrain.rs#L56-L84) · [docs/prompts/UNITY_REWORK_FABLE.md L74–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/prompts/UNITY_REWORK_FABLE.md#L74-L76)

<a id="ch-30"></a>

## F04 · Five silhouettes with one gameplay scale

Select the visual identity by delivered actor kind, faction and mob type. **Fire and Sentenced share the same old HERO key.** The archetype determines the combat overlay. It is an unreliable model selector. Keep the five designs adult, hand-built and recognizable from the rear.

| Hero | Read at distance | Movement, clothing and signature |
|---|---|---|
| **Eldra · Fire** | Swept hair, compact asymmetric cape and visible legs. | Quick forward lean. Fit the short riding cape clear of the hips. Warm vermilion against colder ash. Animate a directional Blaze with unambiguous endpoints. |
| **Varr · Haunted / Sentenced** | Long hooded, downward shape. A single amethyst shoulder. | Bowed head, quiet gray face and pale eyes. Hang cloth over the surviving armor. Keep the four-mark sash and torn hem. Save the spectral pair for a confirmed curse cue. |
| **Moss · Plague** | Compact, nearly triangular, open to the feet. | Layer leaf, pine and blue-green fabric over a little aubergine. Brass repairs, opaque green lenses, ivory beak, three acid caps and covered gloves. Quick owl tilts move hood and mask together. Preserve their anonymity. |
| **Torven · Frost** | Broad, round, densely muscled guardian. Low squared fists. | Long white bun, full white beard layered from jaw to chin, weathered face and frosted brow. Quilted sleeves under bear fur, glacier cracks and a small belt clasp. Let weight settle into a wide stance. |
| **Solvi · Holy** | Tallest presence. Four-ray halo, wide ivory bells and turquoise gown. | Deep brown skin, gold eyes, waist-length ivory curls and a scalloped cape. Warm open blessing at rest. Fingers draw inward and veins turn red only on confirmed lifesteal. |

### Animation proof

Check shoulder clearance, hood turns, cloth weight, knee clearance, beard overlap and ground contact at idle, run, turning, interrupt, impact and death. Give every hero a readable idle in silhouette with effects off. Maintain contact anchors during interpolation. Never distort the hit volume to fit a pose.

**Pinned sources**  
[client-unity/RoguehallaNet/Net/SnapshotBuffer.cs L8–29](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/SnapshotBuffer.cs#L8-L29) · [client-unity/RoguehallaNet/Net/Views.cs L9–50](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Views.cs#L9-L50) · [crates/rh-sim/src/archetype.rs L194–216](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L194-L216) · [crates/rh-sim/src/archetype.rs L275–325](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L275-L325) · [client-unity/UnityProject/Assets/Scripts/Presentation/ShowcaseActorLook.cs L37–64](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/Presentation/ShowcaseActorLook.cs#L37-L64)

<a id="ch-31"></a>

## F05 · Resolve two important character conflicts

### Holy should read slightly taller than Frost

In box mode, the player chest is intentionally **30** for every faction. Projectile height must not disclose an unseen shooter’s faction. The body rectangles are different. These dimensions are from the simulation. They describe projected space in server units.

| Player | Old key | Body width | Body top north of feet | Chest |
|---|---|---:|---:|---:|
| Fire and Haunted | hero | 34 | 65 | 30 |
| Plague | mage | 32 | 53 | 30 |
| Frost | hero-female | 26 | 68 | 30 |
| Holy | mage-female | 28 | 55 | 30 |

At 1440p and orthographic size 9 the two body tops project 132.6 pixels above Frost’s feet and 107.25 above Holy’s. A vertical stretch alone would put much of her visible body outside its hit area. First make her stand upright with her halo, curls and shoulders above Frost’s lowered stance. Give him mass through the fur and gauntlets. Overlay the authoritative body and chest at gameplay zoom. Show a clean version beside it. If the visual promise and hit data disagree, request a separate balance decision with new bounds, combat tests and fixtures. Never scale hit areas implicitly in Unity.

### Hide Solvi’s predatory nature until genuine lifesteal

The Rust routine knows `Kind::Lifesteal`. Public Heal FX currently supply an actor and amount. A potion, light terrain and a genuine lifesteal heal cannot be distinguished by that message alone.

Propose a separately approved, viewer-filtered presentation cue for a visible Holy player on positive HP gained from lifesteal. Start the brief inward hand motion and red subsurface veins together. Return to the blessing pose on expiry, cancellation or loss of visibility. No victim ID, concealed direction or unseen endpoint. With no cue, leave her benevolent.

Pin the edge cases. The proposed trigger excludes zero-gain overheal even when it creates a barrier. Test ordinary healing on the same tick, simultaneous hits, damage over time, missed FX and replay. Keep this feature independent from the terrain rollout.

**Pinned sources**  
[crates/rh-sim/src/archetype.rs L153–160](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L160) · [crates/rh-sim/src/archetype.rs L194–216](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L194-L216) · [crates/rh-sim/src/archetype.rs L275–295](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L275-L295) · [crates/rh-sim/src/systems/signatures.rs L425–459](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/signatures.rs#L425-L459) · [crates/rh-sim/src/systems/heal.rs L42–69](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/heal.rs#L42-L69) · [crates/rh-policy/src/delivery/projection.rs L426–434](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/delivery/projection.rs#L426-L434) · [client-unity/RoguehallaNet/Protocol/WireEvents.cs L39–42](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Protocol/WireEvents.cs#L39-L42)

<a id="ch-32"></a>

## F06 · Scope every asset by its gameplay meaning

The **479 rows in Asset-register.csv** provide a production checklist. Rows name meanings the new client must express. Their count is independent of the eventual file count and production budget. One newly authored rig can support several original meshes. A single hero may need many animations, materials, icons and sound cues.

| Workstream | Required coverage |
|---|---|
| Actors | Five champions, neutral appearance, zombie, dummy, quest giver, merchant. Thirty regional mob types, six per faction including two elites. Author rig families for bipeds, quadrupeds, flyers, wisps and heavy creatures. |
| Equipment | Six gameplay equipment states. Model fresh attachments, hand positions, idles, actions, drops and UI. Verify every supported combination. Keep animation events cosmetic. |
| Environment | Eight terrain codes, geographic surfaces, feature edges, landmark and gate states, 53 named dressing kinds and 34 flagged legacy meanings rebuilt by hand. Check variants and tall occlusion. |
| Gameplay | Nine prop appearances plus reward chests, 16 area families, five Wish codes and their profile differences, two projectile kinds, eight boosts, 11 ordered event and 12 FX kinds. Preserve reserved codes. |
| Progression | 94 card IDs, 25 quests and 25 rewards. `CardDisplayCatalog.Count` and `Snapshot()` cover 80. `Get` reaches 14 more. Include native entries in coverage. |
| Interface | New typography, icons, layout assets, focus, key prompts and loading art. Keep interaction hierarchy and controls. Cover hub, accounts, recovery, lobby, wardrobe, planning, combat HUD, trade, tactical map, rewards, training, spectate, reconnect and results. |
| Sound | New score for five zones and the Coliseum. Five ambience families, interface, movement, interaction and combat cues. Test gesture unlock and crossfades. No offscreen knowledge leaks. |

### Done for each entry

Record new source and runtime paths, artist, license, import settings, dependencies, size, variants, animations, fallback, approved screenshot and tested state. Explicitly link a shared new asset where appropriate. Resolve account-driven cosmetics only from delivered state. A local shop catalogue cannot establish another player’s outfit.

**Pinned sources**  
[crates/rh-sim/src/mob_catalog/mod.rs L221–463](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mob_catalog/mod.rs#L221-L463) · [client-unity/RoguehallaNet/Net/Collections.cs L8–28](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Collections.cs#L8-L28) · [client-unity/RoguehallaNet/Protocol/WireEvents.cs L7–60](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Protocol/WireEvents.cs#L7-L60) · [crates/rh-sim/src/cards/catalog.rs L108–206](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/cards/catalog.rs#L108-L206) · [client-unity/UnityProject/Assets/Scripts/UI/CardDisplayCatalog.cs L97–117](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/UI/CardDisplayCatalog.cs#L97-L117) · [crates/rh-sim/src/quests/board/catalog.rs L8–128](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/catalog.rs#L8-L128) · [crates/rh-mapdress/rules/zones.json L1–58](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-mapdress/rules/zones.json#L1-L58) · [client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs L218–224](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Assets/Scripts/View/Atmosphere/RegionAtmosphereTable.cs#L218-L224)

<a id="ch-33"></a>

## G01 · Test the contract before optimizing

Begin with a mathematical reference independent of production traversal. Enumerate every solid in small worlds. Use rational half-plane intersections and exact squared distances for representable tests. Check disc first contact against a high-precision root solver. Treat the resulting cases as initial expectations to ratify. Rust then exports the authoritative vectors for other languages.

### Regression suite

| Case | Required result |
|---|---|
| Bare map | Existing path order, snap order, observation behavior, replay outputs and empty map bytes match their baselines at the same version and tick rate. |
| Straight rail | Live box touches north at local y = 6, south at 26. A vertical strip stops it at x = 2 or 30. Radius 12 stops at 0 or 32. LOW blocks bodies and melee. Sight passes. |
| NW bevel | At y = 4 a point ray moving east first contacts x = 8. A box with center y = 4 first touches at x = −8. Include neighboring solids in scene tests. |
| Small LOW post | At local x = 10.5 the center and side rays miss. Swept box and disc both hit. At x = 0 a radius-12 disc touches the side tangentially and can slide by. |
| Mutation | A permanent opening, gate transition and overlapping fields in one step yield the same current map in Rust, policy and C#. Expiry never restores a destroyed wall. |
| Privacy | A visible first face never grants all actors in that cell. Keep caster redaction, old gate history and strict seed 67 screening. |
| Failure | Reject any route with an unsafe leg, malformed map, incompatible template or unsupported version. Resume from a valid checkpoint only. |

### Expand the surface area

Exercise all rotations, reflected and reversed paths, same-cell and zero-length moves, map borders, exact corners, almost-parallel rays, tangency plus one representable step either side, narrow lanes, initial overlap and fast movement. Compare cached and uncached results. Run the two tick rates and both foot modes. Verify replay continuation within each configuration.

**Pinned sources**  
[crates/rh-sim/tests/kernel.rs L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/kernel.rs#L1) · [crates/rh-sim/tests/hitbox_geometry.rs L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/hitbox_geometry.rs#L1) · [crates/rh-sim/tests/frost_wall_held_key.rs L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/frost_wall_held_key.rs#L1) · [crates/rh-sim/tests/checkpoint.rs L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/checkpoint.rs#L1) · [crates/rh-sim/tests/frost_wall_replay.rs L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/frost_wall_replay.rs#L1) · [client-unity/RoguehallaNet/Net/LocalMotion.Reconcile.cs L43–58](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/LocalMotion.Reconcile.cs#L43-L58)

<a id="ch-36"></a>

## G03 · Prove performance in the actual Web player

Use the previous Mac goal as a comparison until a new target is chosen. Verify native **2560 × 1440, 144 Hz**, Chrome on the intended Mac, full Ultra settings. Record the exact hardware, browser, OS and rendering path. Keep dynamic resolution off in this test.

### Frame and download gates

- Run at least 60 seconds of a full bot fight in the most expensive region. Target p95 frame time ≤ 6.94 ms and 1% low ≥ 120 FPS. Retain raw frame times and the definition of 1% low. If the display cannot support the test, label uncapped measurements provisional.
- Test all five regions and the arena. Include scene cuts, opening the map, reconnecting, gate movement, wall replacement, a mass spell and simultaneous actors. Separate camera, animation, skinning, draw submission, GPU, fill, GC and networking costs. Previous 4–6 second windows cannot certify the new frontend.
- Use the greater of gzip and Brotli first-load totals against the historical 150 MiB target. Avoid counting sidecars twice. Measure cold time to control, decoded Web heap, shader warming, first-use stalls, transition peak and return-to-hub memory separately.
- Keep the existing .NET poll allocation scenarios and their distinct allowances. Add bytes per dirty chunk, instances uploaded, visible triangles, animation updates, draw calls, overdraw, material switches and maximum actors per viewport.

### Starting art budgets to measure

Try 6–10k triangles per hero at normal camera size, 2–5k per mob and a cheaper distant version. Use few material slots, shared new skeleton families, instanced scenery and pooled FX. These are estimates for the first authoring pass. A transparent waterfall covering half the screen may cost more than a detailed opaque character.

Keep critical contours, silhouettes and tells in memory. Reduce vegetation density, shadows, particle counts, distant animation and post-processing in measured cost order. Fog authorization, cast timing and collision previews must remain equivalent.

**Pinned sources**  
[docs/prompts/UNITY_REWORK_FABLE.md L130–136](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/prompts/UNITY_REWORK_FABLE.md#L130-L136) · [docs/rework/PERF_REPORT.md L9–23](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/rework/PERF_REPORT.md#L9-L23) · [client-unity/UnityProject/Tools/build-size.cjs L3–21](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/build-size.cjs#L3-L21) · [client-unity/UnityProject/Tools/build-size.cjs L59–72](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/build-size.cjs#L59-L72) · [client-unity/UnityProject/Tools/perf-matrix.cjs L1–14](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/perf-matrix.cjs#L1-L14) · [client-unity/RoguehallaNet.Tests/PollAllocationTests.cs L29–49](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet.Tests/PollAllocationTests.cs#L29-L49) · [client-unity/RoguehallaNet.Tests/PollAllocationTests.cs L568–605](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet.Tests/PollAllocationTests.cs#L568-L605)

<a id="ch-37"></a>

## G04 · Judge the art at gameplay size

A beautiful turnaround can still fail during a fight. Capture a clean frame, grayscale frame, object-ID mask, empty ground and an overlay from the same simulation instant. Use real 3D depth, poses, projected hitboxes, camera and lighting. This is a future test protocol. No new artwork was assessed in this research pass.

### A comparison the team can reproduce

1. Use the Web build on a real GPU at 1920 × 1080 and 2560 × 1440. Run High and Ultra plus a reduced-effects safety pass. Include each hero, all mob silhouettes, every surface, transitions, fences, gates, narrow corners and the busiest fight. Test idle, run, action and interrupt from front, back and both sides.
2. Build exact ID masks for visible body, equipment and markers. Exclude the shadow from the body mask. Compute relative luminance in linear RGB using 0.2126 R + 0.7152 G + 0.0722 B. Contrast is (lighter + 0.05) / (darker + 0.05).
3. Compare the outer 2 pixels to the 3–12 pixel ground ring in 16 angular sectors. Aim for 10th-percentile edge contrast ≥ 3:1. Report the minimum, median body ratio and HP, faction markers and telegraphs against 4.5:1. Treat missing measurements as failures.
4. Play recorded movement at full speed in grayscale. Hide names and equipment for a silhouette test. Ask testers to identify the hero, wall class, safe route, active effect and allegiance. Record mistakes, time and worst images.

### Keep the line-free direction

The old outline-free run passed the edge criterion on only **62 of 931** cases. Treat this as a warning about value separation. It cannot predict the new art. Adjust terrain values, large shape mass, light direction and contact grounding. Report remaining misses explicitly. Never switch permanent outlines on automatically. Reserve ink accents for confirmed impacts and make them safe under reduced flash.

**Pinned sources**  
[docs/rework/CONTRAST_GATE.md L7–28](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/rework/CONTRAST_GATE.md#L7-L28) · [docs/rework/CONTRAST_GATE.md L31–59](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/rework/CONTRAST_GATE.md#L31-L59) · [docs/prompts/UNITY_REWORK_FABLE.md L74–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/prompts/UNITY_REWORK_FABLE.md#L74-L76) · [client-unity/UnityProject/Tools/contrast-gate.cjs L1–13](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/contrast-gate.cjs#L1-L13) · [client-unity/UnityProject/Tools/hitbox-proof.cjs L1–11](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/hitbox-proof.cjs#L1-L11) · [client-unity/UnityProject/Tools/public-content-census.cjs L1–10](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/UnityProject/Tools/public-content-census.cjs#L1-L10)

<a id="ch-38"></a>

## G05 · Release matrix and rollback

### Exercise the maps the service will actually admit

- **Historical corpus.** Replay the 200 styled pins with the feature off. Recheck all ordinary samples, generation attempts and prior fixtures. Add targeted seeds 0, 4 and 67 with the proposed restrictions.
- **Live corpus.** Cross the 18 and 36 Coliseums with signature on and off. Start with the existing seeds 1–8 and both server makers. Expand to at least 200 seeds per combination as a proposed comparison. Test the Grand octagon, four L walls, open cross, outer walk, gates and eight inner starts.
- **Service paths.** Explicit map, normal pool, cold pool fallback, board repair, successful retry, exhausted attempts, training, direct arena and headless. Include a refused candidate. Record seed, attempt, layout, enabled rules, actual public geometry identity, board acceptance and final map identity internally.
- **Match paths.** For every supported applicable combination of 25/50 ms and box/disc, run move, combat, ice, quest, gate change, destruction, overlapping walls, disconnect and resume. Use fixed-duration traces and full matched rounds. Compare live, restored and replay execution at the same rate.
- **Reach and fairness.** Compare retries, walk times, route failures, stalled bots, exposed starts, available quests, camp engagement, planning distributions and results. Report denominators and worst cases by zone and seed. Preserve the pool, layout and map constraints. Escalate unexpected differences.

### Three reversible release steps

1. Retain a known matched previous client and server. Introduce the new compatible pair on bare maps first. Verify new 3D artwork against its ground truth with the shape switch off.
2. Enable only certified strips and bevels for newly created test rooms. Keep added posts and partial high obstacles disabled. Record every refusal, correction spike and public-visibility discrepancy.
3. Stop issuing detailed maps on any unsound route, leak, mismatched hash, invalid replay or oversized frame. Pin active rooms to their original binaries until drained. Restore the matched pair if necessary. A reconnect to an existing room must retain its version and geometry.

**Pinned sources**  
[crates/rh-server/src/runtime.rs L167–174](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/runtime.rs#L167-L174) · [crates/rh-server/src/map_pool.rs L176–243](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/map_pool.rs#L176-L243) · [crates/rh-server/tests/coliseum_grand.rs L79–117](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/tests/coliseum_grand.rs#L79-L117) · [crates/rh-server/tests/map_anchor_seeds.rs L17–40](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/tests/map_anchor_seeds.rs#L17-L40) · [crates/rh-sim/src/mapgen/coliseum_grand_tests.rs L1–30](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/coliseum_grand_tests.rs#L1-L30) · [crates/rh-sim/tests/support/signature_pins.rs L1–12](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/support/signature_pins.rs#L1-L12) · [docs/adr/0029-forty-hertz-tick.md L50–67](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/adr/0029-forty-hertz-tick.md#L50-L67)

<a id="ch-41"></a>

## H03 · Verification during implementation

These are **future** checks. This research did not run a project build, a game test, Unity, a benchmark or a fixture regeneration.

### Packet discipline

Consult the current integration marker and migration checkpoint. Read each local AGENTS file. Define the failure first on the packet branch. Run `scripts/gate.sh --oracle-check` where applicable. For C# and JS confirm the red test separately. Iterate with `scripts/gate.sh --quick`. Run the full gate including the database suites and `scripts/gate.sh --oracle packet/<ID>` before handoff.

- Keep `packages/` and historical captures untouched. The coordinator handles shared records. Record intentional differences in `docs/DEVIATIONS.md`. Propose any protected-path change separately. No automatic pushes or deployments.
- For the incompatible protocol packet only, use `cargo run -p rh-protocol --bin protocol-fixtures` once from the coordinated Rust source. Check the new manifest, keep prior recordings available, and use the gate’s `--regen-fixtures` option with the packet oracle.
- Run `bash client-unity/sync-net.sh --check` and `dotnet test client-unity/RoguehallaNet.Tests`. Add checks for the new target. Recheck protocol literals such as the server stamp test and C# experimental scene limits.
- Run `node tools/protocol-js/check-vectors.mjs` and the adjacent map anchor, dressing, patience, Frost Wall and tick-rate checks. Add a detail-specific valid and refusal suite for the actual probe decoder.
- Rebuild the browser test runners for the new project. Run EditMode, IL2CPP, a real WebSocket session, `playable-web.cjs`, `perf-matrix.cjs --gl`, hitbox, contrast, public-content, audio and build-size checks. Test failure on missing content or shader compilation.

### Return evidence

Include branch and commit, packet scope, actual commands, skipped tests, current versus baseline artifacts, fixture changes, perfproof output, screenshots, decisions, deviations, known gaps and reviewer verdict. Explain any changed outcome against the agreed acceptance criteria.

**Pinned sources**  
[scripts/gate.sh L1–20](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L1-L20) · [scripts/gate.sh L311–337](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L311-L337) · [AGENTS.md L73–110](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/AGENTS.md#L73-L110) · [crates/rh-protocol/src/bin/fixtures.rs L1–9](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/bin/fixtures.rs#L1-L9) · [client-unity/RoguehallaNet/Protocol/SceneCandidate.cs L8–18](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Protocol/SceneCandidate.cs#L8-L18) · [crates/rh-server/tests/protocol_18_stamp.rs L175](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/tests/protocol_18_stamp.rs#L175) · [tools/protocol-js/check-vectors.mjs L1–8](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/tools/protocol-js/check-vectors.mjs#L1-L8)

<a id="ch-42"></a>

## I01 · What was inspected

**Integration** · `feature/unity-rework` at `28aca146c85d14140416b8c60f70d3346bcdca92`, merge #104. The repository integration marker points here. The migration checkpoint describes the older integration 88. The current source is protocol 24. **Comparison** · `main` at `349ac091f3265b74a0fa26483833be2cc455be51`, protocol 18.

| Rust crate | Files | Lines | Primary consequence |
|---|---:|---:|---|
| rh-sim | 663 | 275,531 | Authoritative map, bodies, queries, quests and simulation |
| rh-policy | 253 | 148,699 | Observation, delivery and bot behavior |
| rh-server | 150 | 63,172 | Pool selection, join cache, rooms and frame budget |
| rh-headless | 111 | 36,376 | Runner, bot and balance matrices |
| rh-protocol | 88 | 35,077 | Versioned codec and public records |
| rh-parity | 48 | 13,248 | Old behavior and benchmark baselines |
| rh-placement | 33 | 13,786 | Deployment placement, no new movement solver needed |
| rh-persist | 26 | 5,462 | Account and result paths, no map table proposed |
| rh-mapdress | 13 | 4,946 | Cosmetic placement and clear zones |
| rh-load | 12 | 4,125 | Scripted actions and cache identity |
| rh-alloc-count | 1 | 53 | Allocation evidence |
| Other tracked Rust | 5 | 768 | Documentation evidence, parity and tooling |
| **Total** | **1,403** | **601,243** | **21,761,814 bytes** |

All tracked Rust files in both snapshots were read and indexed with blob verification. Of 1,138 on main, 839 matched by path and contents, 299 differed and 265 additional paths appeared on integration. The C# index covers 1,220 files including synchronized copies and evidence. This is whole-tree lexical coverage plus focused manual tracing of affected paths. Unrelated modules received indexing and triage only.

**Pinned sources**  
[docs/agent/INTEGRATION_BRANCH L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/agent/INTEGRATION_BRANCH#L1) · [docs/MIGRATION.md L7–16](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/MIGRATION.md#L7-L16) · [crates/rh-protocol/src/lib.rs L229–235](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/lib.rs#L229-L235) · [docs/adr/0029-forty-hertz-tick.md L1–12](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/adr/0029-forty-hertz-tick.md#L1-L12)

<a id="ch-43"></a>

## I02 · How to verify the findings

Six independent read-only reviews covered collision and movement, map generation and quests, wire and persistence, bots and performance, Unity prediction, and the asset remake. I reconciled these against the pinned source and checked the numerical examples separately.

### Reproduce the map calculations

1. Filter `map-certify.json` to `origin = actual-certifiedMap`. Join each styled pin on `backboneCase` and seed. Confirm 200 accepted cases, 160 × 160, central width 18. Expand each RLE pair as value repeated count times in row-major order for tiles, territory, region, feature and terrain.
2. Exclude the border. A faction edge is a nonfloor cell in region 1–5 with a cardinal floor neighbor. For the empty-neighborhood metric, the entire 3 × 3 must be in bounds and floor. Label eight-connected WALL components per zone separately.
3. Select straight LOW terrain-2 rows with opposite clear flanks and matching collinear owners. Count ordinary Warren walls with a free perpendicular pair and open diagonal. Restrict further to exactly one free corner on a `barrow`. These are filters only.
4. For each unordered spawn-pool pair under 320 units, intersect the closed center segment with each relevant WALL square. Intersect the parameter interval again with each proposed cut. A single tangent point still blocks. The sight CSV keeps the original blocking intervals.

### Read the evidence responsibly

The 71 rows in `Contact-examples.csv` model isolated shapes on clear ground. I checked the contact coordinates with independent convex hulls or nearest-edge distances and sampled 257 positions per relevant path. They are proposed expectations until checked against Rust.

The line indexes contain 1,050 Rust and 218 C# direct-access matches. They are search results with possible false positives and omissions. File counts include test and evidence code. Search categories overlap. Re-run the inventory if the implementation head changes.

The Unity review used `using-unity.md`, `optimize-web.md`, `unity-cli.md`, `unity-pipeline.md` and `references/optimization-areas.md`. For the new Web player compare [memory](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/develop/memory), [player optimization](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/building-distribution/web-optimization/player) and [code stripping](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/building-distribution/distributionsize-codestripping). Benchmark startup against steady play and test stripped builds explicitly.

**Pinned sources**  
[crates/rh-sim/src/mapgen/pipeline/styled_tests.rs L64–105](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/pipeline/styled_tests.rs#L64-L105) · [crates/rh-sim/src/mapgen/fixtures/map-certify.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-certify.json#L1) · [crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json#L1) · [crates/rh-sim/src/mapdata/model.rs L34–78](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapdata/model.rs#L34-L78) · [crates/rh-protocol/src/lib.rs L233](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/lib.rs#L233)

<a id="ch-46"></a>

## I03 · How much standing room do we gain?

I applied a geometric model of the proposed shapes to **all 72,708 initial candidates** across the 200 saved maps. The quantity here is the area in which the center of a stationary 20 × 12 foot box fits. Gates are open and temporary walls are absent. The calculation omits later exclusions and the 128-row budget.

*Diagram notes · The hypothetical gain is 0.78% over the original clear area. Rails account for 94.96% of that gain and bevels for 5.04%.*

### A vertical test for the other approach

Seed 0 only tests horizontal runs. On pin `4:0:bec16d65`, a straight Gallows fence occupies column 75, rows 6–13. Keep the two ends square and refine the six middle cells. At mid-run the west stop moves from x = 2,390 to **2,402**. The east stop moves from 2,442 to **2,430**. The run gains 4,320 square units for foot centers.

| Proposed change | Change in eligible center area, in square server units |
|---|---|
| Horizontal, n consecutive cells between solid ends | +24 × (32n − 20). Each end excludes another 10 along the run. |
| Vertical, n consecutive cells between solid ends | +24 × (32n − 12). The box extends 6 toward each end. |
| One eligible 12-unit bevel | +72. Expanding the wall for the box translates the triangular cut. Its two neighbors and the diagonal are clear. |
| Isolated 8 × 8 LOW post on open floor | −560. The blocked center rectangle is 28 × 20. Posts are excluded from the totals. |

### Independent area check

I divided each base floor cell at the foot offsets. For a separate check, I measured the union of the expanded rectangles. For each cut I verified single coverage and integrated the 45° diagonal with half weights at crossings. `Map-gain.csv` gives per-seed values. Local gains can change bottlenecks. Routes, path length, objectives, sight and the disc foot require their own tests.

**Pinned sources**  
[crates/rh-sim/src/geometry.rs L438–470](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L438-L470) · [crates/rh-sim/src/archetype.rs L153–160](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L160) · [crates/rh-sim/src/mapgen/fixtures/map-certify.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-certify.json#L1) · [crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json L1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json#L1) · [crates/rh-sim/src/mapgen/style_gallows/shape.rs L148–158](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/style_gallows/shape.rs#L148-L158)
