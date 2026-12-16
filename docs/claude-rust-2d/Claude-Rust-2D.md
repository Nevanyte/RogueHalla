# RogueHalla • Claude’s Rust 2D implementation plan

**16 December 2026 · Read-only design · [integration revision 28aca146](https://github.com/Nevanyte/RogueHalla/tree/28aca146c85d14140416b8c60f70d3346bcdca92)**

Use this plan for the Rust work. All implementation and runtime checks remain pending. The attached data is optional. The scope, first packet, shape contract and critical tests are fully specified below.

## Guide

- [01 · RogueHalla | Rust stays 2D](#p1)
- [02 · Execution order and ownership](#p2)
- [03 · WALL-01 • First packet, part 1](#p3)
- [04 · WALL-01 • First packet, part 2](#p4)
- [05 · WALL-02 • Define the shape vocabulary](#p5)
- [06 · WALL-02 • Continuous collision](#p6)
- [07 · WALL-03A • Map and save identity](#p7)
- [08 · WALL-03B • Route through real clearances](#p8)
- [09 · WALL-03C • Changes during play](#p9)
- [10 · WALL-04 • Generate and certify](#p10)
- [11 · WALL-05 • Visibility and bot behavior](#p11)
- [12 · WALL-06 • A small public contract](#p12)
- [13 · WALL-06 • Handoff to Codex](#p13)
- [14 · Acceptance • Concrete geometry cases](#p14)
- [15 · WALL-07 • Evidence and performance](#p15)
- [16 · Release, rollback and return format](#p16)

<a id="p1"></a>

## 01 · RogueHalla | Rust stays 2D

> Give Claude this file. Keep all gameplay on the existing X/Y plane. Unity will render a new 3D world from the public state. A mesh, animation, camera or renderer setting must never decide where a player can stand.

### The change players should feel

Walk close to a thin rail. Round the exposed corner of an earthen bank. Stop at the visible base of a small post and find a safe route around it. Remove an eligible segment and walk through the opening on the correct tick. Combat, bots, replay and local prediction must agree about each edge.

### What Claude owns

- Keep `Vec2`, world scale, inputs, tick phases, RNG order, server authority and the current ground graph. Add a bounded table of precise 2D shapes on selected cells. Keep the fast path for unchanged maps.
- Extend the geometry queries, routes, map certificate, policy inputs, save identity and Rust encoder. Release only after the compatible client and browser probe consume the same records. Keep the feature disabled in ordinary rooms throughout development.
- Leave Unity, art, C# implementation, assets and hosting to their owners. Codex will build the new client. Supply it with the shape dictionary, exact inputs and expected outcomes. Client-side prediction stays limited to local walking.

### Why this is the smallest useful overhaul

The map is 160 × 160 at 32 units per cell. Moving the whole world to 8-unit cells increases dense storage and graph slots from 25,600 to 409,600. The existing position coordinates already support precise movement. Change how the engine tests shapes at boundaries.

A separate six-tile minimum affects generated WALL pieces. Preserve that rule for major features. Treat a new small obstacle on floor as a separately certified addition in a later phase.

### Read this in order

Pages 2–4 cover the work sequence and a complete first packet. Pages 5–13 specify the implementation. Pages 14–16 cover proofs, rollout and handoff. The packet labels, template IDs and limits are proposals. This is a read-only study. No game tests or builds have run. Start work only when the owner requests implementation.

### Backend boundary

Keep combat on a single plane. No Z coordinate, mesh queries, 3D physics library, heightfield, stacked navigation or elevation-aware networking. Retain existing scalar offsets and attack semantics. Height in the artwork does not change gameplay.

**Source references**  
[docs/agent/INTEGRATION_BRANCH L1–1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/agent/INTEGRATION_BRANCH#L1) · [crates/rh-sim/src/constants.rs L76–84](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L76-L84) · [crates/rh-sim/src/mapgen/tail/mod.rs L177–228](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/tail/mod.rs#L177-L228) · [crates/rh-sim/src/mapgen/certify/rules.rs L17–26](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/rules.rs#L17-L26) · [docs/REQUIREMENTS.md L9–29](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/REQUIREMENTS.md#L9-L29)

<a id="p2"></a>

## 02 · Execution order and ownership

> Begin with one assertion about an 8-unit rail. Do not change a live room, generator, protocol or saved match to make that assertion pass.

### Before dispatch

I verified GitHub branch `feature/unity-rework` at `28aca146c85d14140416b8c60f70d3346bcdca92`. The integration marker agrees. The MIGRATION opening still describes integration 88. Resolve the marker again and check the diff against this revision before using line references. Do not reset existing work.

Read `CLAUDE.md`, `AGENTS.md`, the local crate instructions, agent process and lane rules, migration checkpoint, order of operations, contracts, requirements, accepted ADRs and deviations. Record the owner’s scope, applicable phase and any D1/D5/D6/D9/D10 conflicts. The earlier Rust freeze needs this change recorded explicitly before implementation. ADR 0029 covers the live 25 ms step and legacy 50 ms step.

### Seven milestones and their decision points

1. **WALL-01 · Geometry vocabulary.** A test-only table admits the strip and rejects malformed records. No public entry point. The standalone packet on pages 3–4 is ready to adapt.
2. **WALL-02 · Pure math.** Verify point, ray, body, sweep and sliding results independently. Give Codex numerical vectors now, before wire work.
3. **WALL-03 · Simulation.** Split into static identity and map views, safe paths, overlays and combat. Serialize these changes where scopes overlap. No externally admitted detailed map until all consumers work.
4. **WALL-04 · Generation.** Use test-only candidate selection and joint certification. Keep the pilot off. Map generation and policy can be developed separately after the query API stabilizes.
5. **WALL-05 · Policy.** Prove sight, memory, route caches, planning and headless execution. Finish the integrated certificate using these real consumers.
6. **WALL-06 · Contract.** Coordinate one compatible change with Codex’s WORLD-05. Include the browser probe. Fail closed on a missing reader.
7. **WALL-07 · Evaluation.** Profile and playtest reductions in opt-in rooms. Reserve additive posts for a distinct go/no-go decision.

### Scheduling

Treat milestones as groups, splitting each into small oracle-backed packets. Retain one writer per file, especially content and observation. The Rust and Unity owners can work independently against agreed test data. Keep production activation separate from codec acceptance.

**Source references**  
[CLAUDE.md L7–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/CLAUDE.md#L7-L76) · [docs/MIGRATION.md L7–16](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/MIGRATION.md#L7-L16) · [docs/ORDER_OF_OPERATIONS.md L16–29](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/ORDER_OF_OPERATIONS.md#L16-L29) · [docs/adr/0029-forty-hertz-tick.md L1–13](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/adr/0029-forty-hertz-tick.md#L1-L13) · [scripts/gate.sh L1–20](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L1-L20)

<a id="p3"></a>

## 03 · WALL-01 • First packet, part 1

### ID and outcome

`WALL-01` is a proposed packet for the owner’s fine-grained 2D collision request. Define the typed, bounded detail list and a point-occupancy query under test compilation only. Demonstrate that a declared horizontal LOW rail releases its shoulders while its center still blocks movement. An empty list must preserve the full base tile. No production behavior changes in this packet.

### Dependencies

Reconfirm packet ID availability, branch, local rules and phase with the coordinator. Read `crates/rh-sim/src/map.rs` and its sibling `geometry.rs`. The packet needs no new dependency, global fixture change, Unity build or map regeneration. Use the repository’s normal Rust test toolchain.

### Relevant legacy paths

Under `packages/shared/src/` read `map.ts:13–18` for classes and masks, `map.ts:281–295` for solid and coordinate queries, `geometry.ts:39–147` for rays and sweeps and `pathfind.ts:158–235` for snap and route order. These are the source of the bare behavior. Partial cells are an intentional extension. Keep the legacy tree frozen.

### New paths

Relative to `crates/rh-sim/src/`, propose `collision/detail.rs` and `collision/detail_tests.rs`. Register both privately in the existing `collision.rs` with test compilation. The packet brief goes in `docs/backlog/packets/WALL-01.md` through the coordinator’s normal process.

### Exclusive write scope

- The oracle author adds minimal compiling signatures and module wiring in a `stub:` commit. Its point query delegates to the existing full-cell behavior. Ensure the stub is lint-clean and exercises its inputs.
- In a separate oracle commit, add the brief and the frozen `detail_tests.rs` only. This filename follows the gate’s in-crate test rule. No editable implementation source goes in that commit.
- The implementer may change only `collision/detail.rs`. Keep the module gates, tests, canonical maps, shared files and protected captures untouched. Later promotion of the module is a separate packet.

Use the private sibling module pattern already exercised by `collision_tests.rs`. Use `super::detail` in the test and expose only what it needs to the parent. The first packet must keep the existing collision tests and their fixtures untouched.

**Source references**  
[packages/shared/src/map.ts L13–18](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/packages/shared/src/map.ts#L13-L18) · [packages/shared/src/geometry.ts L39–147](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/packages/shared/src/geometry.ts#L39-L147) · [packages/shared/src/pathfind.ts L158–235](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/packages/shared/src/pathfind.ts#L158-L235) · [crates/rh-sim/src/collision.rs L1–57](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/collision.rs#L1-L57) · [crates/rh-sim/src/collision_tests.rs L24–36](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/collision_tests.rs#L24-L36) · [scripts/gate.sh L322–337](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L322-L337)

<a id="p4"></a>

## 04 · WALL-01 • First packet, part 2

### Contracts and references

Observe C-NUM, C-INPUT, C-OBS, C-RNG, C-TICK, C-PARITY and ADR 0007. Create an in-memory 7 × 7 map with a WALL perimeter, FLOOR interior and LOW center at (3,3), cell 24, origin (96,96). Provide terrain code 2 to the test constructor. Do not bypass production layer validation. Test only structural eligibility here.

### Behaviour to preserve

The fixture’s only row is (24,1). Its strip spans local y = 12…20. Without this row the entire center cell blocks movement and melee. LOW passes sight in both versions. Preserve the original tile bytes and every cell outside this owner.

### Acceptance checks

- **First red assertion.** At world (112,100), movement must be clear with the strip. A whole-cell stub reports blocked. Test the same point without detail first to establish the control. Require an assertion failure, not a missing symbol.
- At (112,112), movement and melee block while sight passes. Both y = 108 and 116 touch the closed shape in the point query. A body’s tangency rules belong to WALL-02.
- Reject unknown or zero IDs, wrong class or terrain, out-of-range and perimeter indices, duplicates, descending order and excessive row counts. Ensure untrusted input cannot panic. Keep post ID 7 out of production.

### Validation commands

Oracle author runs `scripts/gate.sh --oracle-check` on `packet/WALL-01` and reads the actual failure. Implementer runs `cargo test --locked -p rh-sim --lib detail_tests`, `scripts/gate.sh --quick` and `scripts/gate.sh --quick --oracle packet/WALL-01`. The named test module is created by this packet. Follow the coordinator’s full-gate rules on page 16.

### Risk and suggested model tier

Use the repository’s single-area route for this isolated test module. Escalate state, determinism, cross-crate, protocol and shared identity work under CLAUDE.md. Confirm the working branch has no competing owner.

### Known traps

A test-only seam must exercise the same code promoted later. A fake always-green test or a second permanent solver defeats the purpose. Keep the red log and the implementation diff. No admitted maps yet.

**Source references**  
[docs/backlog/README.md L135–147](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/docs/backlog/README.md#L135-L147) · [crates/rh-sim/AGENTS.md L1–27](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/AGENTS.md#L1-L27) · [scripts/gate.sh L382–419](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L382-L419) · [crates/rh-sim/src/map.rs L108–153](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L108-L153)

<a id="p5"></a>

## 05 · WALL-02 • Define the shape vocabulary

> Use integer geometry for the template library and f64 for moving positions. Each detailed cell owns one convex solid. Absent rows retain the original tile semantics.

### Proposed dictionary version 1

Coordinates are local to a closed 32 × 32 square, x east and y south. Clip each inequality to that square. Cell index is row × width + column. Rotate clockwise by (x,y) → (32−y,x). Rotating a shape never rotates an actor’s foot box.

- **1 · Horizontal LOW rail.** Terrain 2, straight FenceRow. Keep 12 ≤ y ≤ 20. Keep the full length in x.
- **2 · Vertical LOW rail.** Same class and terrain. Keep 12 ≤ x ≤ 20.
- **3, 4, 5, 6 · WALL bevels.** Ordinary terrain 0, one exposed exterior corner on a Warren barrow. NW keeps x + y ≥ 12. NE keeps (32−x) + y ≥ 12. SE keeps (32−x) + (32−y) ≥ 12. SW keeps x + (32−y) ≥ 12.
- **7 · Experimental LOW post.** Keep [12,20] on both axes, on plain FLOOR. Exercise in tests only. All pilot room admission and public decoders reject it. ID 0 is illegal on a record.

### API responsibilities

Build a private, validated detail table. Require sorted, unique indices and bounded count. Separate structural checks, checks against public tile planes and generator-only checks using owner metadata. Raw rows are untrusted until all applicable checks pass.

Expose mask-aware point and footprint clearance, first ray hit, earliest body contact, clear segment and local graph attachment through the existing Rust entry points. A contact needs t in [0,1], owner index, feature order and a 2D normal. Distinguish touching, initial penetration and no contact.

Use `MASK_MOVE = 0xff`, `MASK_MELEE = 3` and `MASK_SIGHT = 1`. Do not pack shape flags into tile bytes. A replacement supersedes its full base square. An addition on FLOOR participates in candidate discovery even though its original byte is zero.

### Pin a small API contract before writing callers

Suggested roles are `DetailSet::checked` for structural admission, `shape_at(cell)` for lookup, `point_blocked` for point masks and `first_contact` for a swept body. Derive boolean results from the same rules. Keep existing callers stable through thin adapters. A query for raw authored tiles must stay distinguishable from a physical query. Do not add a parallel public movement API.

**Source references**  
[crates/rh-sim/src/constants.rs L200–202](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/constants.rs#L200-L202) · [crates/rh-sim/src/map.rs L11–49](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L11-L49) · [crates/rh-sim/src/mapdata/validate.rs L504–555](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapdata/validate.rs#L504-L555) · [crates/rh-sim/src/archetype.rs L153–160](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/archetype.rs#L153-L160) · [crates/rh-sim/src/mapgen/style_gallows/shape.rs L148–158](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/style_gallows/shape.rs#L148-L158)

<a id="p6"></a>

## 06 · WALL-02 • Continuous collision

> The current three-ray shortcut relies on tile size. A small post can fit entirely between the rays. Test the entire swept footprint wherever detail can matter.

### Reference before optimization

Begin with an exhaustive reference over all solids of a tiny map, independent of production traversal. Compare with rational segment clipping for integral polygons and high-precision roots for rounded contacts. Sampling alone misses a short overlap. Compare both the boolean and first point of contact.

1. **Point and ray.** Clip the local segment against each half-plane. A parallel outside plane rejects it. For a selected detailed solid, closed contact blocks point rays. Include start and end cells, zero-length segments, shared corners and exact grid-line travel. Keep legacy full-cell DDA decisions where no detail intervenes.
2. **Box.** Expand the convex solid by the reflected axis-aligned foot box. Include the two box axes and all polygon edge normals. For plane n·p ≤ b shift the bound by hx |nx| + hy |ny|. Use the caller’s dimensions, ordinarily 10 and 6. Clip the moving center against this expanded hull.
3. **Disc.** A circular expansion has rounded corners. Test interior and minimum distance to finite edges. For entry use offset-edge roots on the segment and vertex-circle roots in the appropriate vertex region. Half-planes alone overblock the rounded portion.
4. **Body boundaries.** A tangent foot can leave, slide or finish touching. Require an interval inside the expanded interior to block motion. For an entering move from contact, t = 0. Detect an initially penetrating body separately and invoke the proper recovery rule. Never treat it as a free passage.

### Optimized traversal

Keep the bare branch. Enumerate every cell meeting the moving shape’s bounding corridor using a conservative grid walk with a footprint-sized neighbor stencil. Include companions on tied cell crossings. Deduplicate in deterministic order without per-query heap allocation. Stop only when all remaining entry lower bounds are later than the best hit.

Reject nonfinite coordinates before conversion. Compare candidates by entry t, cell index and fixed feature index. Pin arithmetic order, signed zero, parallel handling and root selection in vectors. Use `crate::math` and avoid FMA, iteration in hash order and a blanket epsilon.

### Shortcuts to invalidate

A fully connected navigation byte can currently enable a disc-clear fast path. Prove the relevant neighborhood contains no active detail before using it. Check both checked and padded ray paths. The first broad-phase cell touched is not necessarily the first detailed hit.

**Source references**  
[crates/rh-sim/src/geometry.rs L16–45](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L16-L45) · [crates/rh-sim/src/geometry.rs L288–369](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L288-L369) · [crates/rh-sim/src/geometry.rs L390–497](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L390-L497) · [crates/rh-sim/src/geometry.rs L553–596](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L553-L596) · [crates/rh-sim/AGENTS.md L7–20](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/AGENTS.md#L7-L20)

<a id="p7"></a>

## 07 · WALL-03A • Map and save identity

> Once a detailed map can enter a simulation, its geometry must survive a save, restore or replay. Keep the public constructor unavailable to rooms until admission and compatibility are complete.

### Authoritative data and derived views

1. Keep the existing `GameMapData` and `rh-map/2` export as the legacy source. Pair it with a separately versioned list of (cell u32, template u8) records in the admitted arena. A bare export cannot reconstruct a detailed match. Fail explicitly if the caller expects detail and it is missing.
2. Promote the tested table into `TileMap` or an equally strict immutable backing held by every map view. Admit layers against original tiles first. Validate the records against that source. Update `TileMapRepr`, deserialization, equality and hashing together. Keep the legacy constructor valid.
3. For a detailed map, try a shared dense byte lookup of 25 KiB on the normal grid. Give only effective views their necessary overrides. Rebuild components, navigation and padded masks from effective classes where necessary. Keep static records intact when a wall is destroyed. Preserve the unchanged-map allocation profile.
4. Reconstruct the derived index, open/locked views, visibility and planner caches from canonical data on restore. Never serialize scratch, cache keys or pointer identity. A monotonically increasing local revision is for invalidation only. Any revision that influences outcomes must be reproducible after restore.

### Coordinated identity change

The static digest serializes the config and arena. A new empty collection can change hashes. Capture current no-detail hashes first. Keep the old fold when absent and use an unambiguous tagged length and ordered row encoding when present. Test the omission contract with layout checks. Do not broadly exempt fields from hash validation.

Reviewed internal versions are checkpoint 39 and replay 28. Recheck before assigning successors. Update content identity for geometry and rules, documenting any intentional differences. Compare two identical base maps with different rows. Require different detailed identities, stable within-version replay and clean refusal of malformed checkpoints. Keep old builds and recordings paired.

### Exit proof

Save and resume before and after gate lock, permanent destruction and expiry. Verify the next commands produce matching positions, hashes and public frames. An input disabled for multiplayer must also stay out of persisted production arenas.

**Source references**  
[crates/rh-sim/src/map.rs L24–90](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L24-L90) · [crates/rh-sim/src/map.rs L135–210](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L135-L210) · [crates/rh-sim/src/statics.rs L78–104](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/statics.rs#L78-L104) · [crates/rh-sim/src/hash.rs L15–35](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/hash.rs#L15-L35) · [crates/rh-sim/src/checkpoint.rs L28–46](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/checkpoint.rs#L28-L46) · [crates/rh-sim/src/replay.rs L14–24](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/replay.rs#L14-L24) · [crates/rh-sim/src/collision/terrain.rs L36–76](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/collision/terrain.rs#L36-L76)

<a id="p8"></a>

## 08 · WALL-03B • Route through real clearances

> Keep A* for long routes. A coarse owner can contain multiple valid positions that cannot reach each other directly. Reaching the same tile is insufficient.

### Replace the assumptions in find_path_into

1. Validate the actual start and destination with the right footprint. Try direct travel when both are clear. The current planner checks `is_floor` and can snap a valid point on a rail shoulder. Only snap genuinely blocked destinations. Keep existing ring order where possible.
2. For a partial start or goal, try a bounded list of local connectors. For a horizontal rail, route the north shoulder via (16,y) to (16,−16), the south shoulder via (16,y) to (16,48). For a vertical rail use (x,16) and the appropriate adjacent center. Validate all legs with the actual box or disc. Include legal alternatives deterministically.
3. Find the reachable pair of attachments using valid nonnegative components. Two −1 values never establish connectivity. Preserve neighbor order, diagonal corner rules, octile costs, heap ties and reusable buffers. Include connection length in comparisons and use an explicit stable tiebreak. Bound total searches within the caller’s budget.
4. Keep ordered waypoints. Replace unchecked fallback paths on detailed maps. The existing string pull only tests while `j > i` and can append the last candidate without testing it. Sweep from actual feet through every leg, including the final approach. Keep the previous valid intent on a failed order. If the old leg is unsafe, stop or replan first.

### When the original graph is enough

A shrink cannot invalidate a previously safe edge if the world is otherwise unchanged. It can expose new pockets or shortcuts. Certify the local free regions expanded for each foot and their connections to existing floor centers. Reject unattached regions or newly required through-routes the graph cannot represent. Check neighboring shapes together and both gate states.

For additions remove the occupied center from the derived graph. If the design eventually needs diagonal walls with traversable sides inside one cell, add a small local graph for those patches, with a node per connected opening. Defer this cost until the pilot demonstrates a need.

### Exit proof

Run the sealed rail and post cases on page 14. Include diagonal contact, almost tangent paths, inaccessible goals, repeated orders, a correction during slip and a route interrupted by a same-tick field. Every accepted leg must clear.

**Source references**  
[crates/rh-sim/src/pathfind.rs L151–215](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L151-L215) · [crates/rh-sim/src/pathfind.rs L250–304](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L250-L304) · [crates/rh-sim/src/pathfind.rs L355–444](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/pathfind.rs#L355-L444) · [crates/rh-sim/src/systems/inputs.rs L177–213](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/inputs.rs#L177-L213) · [crates/rh-sim/src/systems/movement.rs L151–173](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/movement.rs#L151-L173)

<a id="p9"></a>

## 09 · WALL-03C • Changes during play

> Compose collision from one authoritative source. A change must reach every affected query at the existing simulation boundary. Never reorder the tick to simplify invalidation.

### Which map each consumer uses

- **Permanent terrain.** Apply cumulative WallBuster removals to the immutable base. A removal opens the entire eligible owner, including its detailed solid. Respect the current range, protected-site and eligibility rules. Keep removal indices sorted and unique.
- **Gates.** Derive open and locked variants. Locked gates remain full WALL. Exclude gate tiles and approaches from selection. Preserve the variant used by historical reveals. No new timeline of past destruction is proposed.
- **Temporary blockers.** Apply standing Frost and Cage cells to eligible effective floor for movement and melee. Sight and ordinary projectile paths use the permanent terrain and relevant gate variant. Do not accidentally fill a partially clear rail owner with a spell. A destroyed cell can later receive a temporary LOW.

### Mutation hazards

`with_low`, `without_obstructions` and `closed_gates` rebuild from tile bytes. Ensure all preserve the detail source and apply the correct active subset. `barriers::sync` compares field IDs. WallBuster explicitly drops the overlay before sync today. Preserve this protection and invalidate on actual cell membership changes, including partial cuts with the same field ID.

For a geometry change, validate active routes, landing points, slip, pushed actors, companion targets and cache entries. A newly adjacent wall can leave exactly 12 units between the rail and a parallel face. Test the live foot and the larger disc, exit route and caster gap. Follow existing placement refusal or safe-gap behavior when a cast would trap someone.

### Movement and combat

Preserve the current X-then-Y slide order. At local y = 4 heading south toward a horizontal strip, the old tile face is already behind the player. The box must still stop at y = 6. Evaluate the detail before pruning the old face. Test held directions and high-speed displacement.

Audit AttackMove, chase timers, mob spacing, summons, melee rewind, projectile terrain clipping and tied contacts. Preserve Blink’s separate landing, ring and locked-side checks. An authorized teleport need not traverse a walkable path. Keep the existing 2D body offsets and projectile chest scalar. Do not introduce a height axis.

**Source references**  
[crates/rh-sim/src/map.rs L151–209](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/map.rs#L151-L209) · [crates/rh-sim/src/barriers.rs L311–372](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/barriers.rs#L311-L372) · [crates/rh-sim/src/quests/board/special/wall.rs L64–107](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/special/wall.rs#L64-L107) · [crates/rh-sim/src/systems/terrain/walk.rs L53–177](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/terrain/walk.rs#L53-L177) · [crates/rh-sim/src/abilities/blink.rs L150–196](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/abilities/blink.rs#L150-L196) · [crates/rh-sim/src/systems/projectiles.rs L208–244](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/projectiles.rs#L208-L244) · [crates/rh-sim/src/systems/melee.rs L114–152](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/systems/melee.rs#L114-L152)

<a id="p10"></a>

## 10 · WALL-04 • Generate and certify

> Begin with reductions on existing Gallows fences and Warren barrows. Add small, independent LOW posts only after the reduction pilot passes. Each map needs a certificate for the geometry actually served.

### Selection and admission

1. Identify candidates while the generator still has ownership, terrain, landmark frames and protected regions. Decide from public layout inputs only. Run a stable ranking with a separate deterministic domain and explicit tie order. Consume no extra gameplay or existing layout RNG draws. Preserve joined runs. Start with a proposed budget of 128 changed cells.
2. For a rail require the right FenceRow orientation, same-owner collinear neighbors and clear floor on both flanks. Preserve full ends, turns, jogs and openings. For a bevel require plain Barrow terrain, exactly one outer corner with two perpendicular floor neighbors and an open diagonal. Check the full configuration around each end.
3. Exclude borders, roads, gates, the Coliseum, signature footprints and aprons, pads, hazards, bush boundaries, camp halos and mandatory interactions. Reserve all potential protected sites by a public rule. Neither quest secrets nor a private repair hash may select a public row.
4. Revalidate after repair and before dressing. Run effective certification on every path even if the old strict call is conditional. Keep anchors available for dressing before conversion into an arena. Include `StyledMaker`, pool, supplied map, training, board retries, `ensure`, direct and headless construction. Refuse unsafe attempts within the bounded retry policy. Fallback must be an explicitly admitted bare map.

### Required checks

Keep current coarse feature and component checks. Prove one open component and the intended locked separation. Recheck routes for both feet. Preserve the 24–32 spawn pool over at least four zones, protected pads, spawns under ten tiles screened from sight, certified walk ratio ≤ 1.20 and at most eight counted hazard cells per path. Keep the existing counting rules at each phase.

Preserve all five quest regions and The Warden’s two firing positions across LOW. Check pickups, traders, camps, rewards, openings, Hall bays and planning estimates. Verify the final board without blindly reapplying pre-board camp count rules. Test public equality under changed private deals. Recheck after final Sim construction.

**Source references**  
[crates/rh-sim/src/mapgen/pipeline/mod.rs L705–748](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/pipeline/mod.rs#L705-L748) · [crates/rh-sim/src/mapgen/certify/rules.rs L20–31](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/rules.rs#L20-L31) · [crates/rh-sim/src/mapgen/certify/mod.rs L874–944](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/mod.rs#L874-L944) · [crates/rh-sim/src/quests/board/map_admission.rs L17–52](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/map_admission.rs#L17-L52) · [crates/rh-sim/src/quests/board/map_admission.rs L135–208](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/quests/board/map_admission.rs#L135-L208) · [crates/rh-server/src/map_pool.rs L93–171](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/map_pool.rs#L93-L171)

<a id="p11"></a>

## 11 · WALL-05 • Visibility and bot behavior

> A visible wall face grants terrain knowledge. Revealing an actor, revealing a remembered position and authorizing an attack are separate decisions.

### Sight and information

Trace `vision.rs` in addition to `geometry.rs`. Preserve the first-face reveal rule, standing tile and historical gate behavior. `scene_line_blocked` has a destination exemption. Validate actual high-solid intersections on the ray for current actor visibility, including source and destination portions. Retain existing phase, bush, ward and reveal timing.

The initial 12-unit bevel cannot contain a valid center for the supported box or disc inside the WALL owner. The box extends 10 + 6 across the corner and the largest available perpendicular distance is 12/√2 for the disc. This simplifies actor memory. Test small objects separately. Defer high obstacles with traversable interiors until point or subregion memory replaces unsafe tile-center assumptions.

Cache identity needs effective geometry, correct gate variant and footprint where relevant. Test the same query with and without warm caches after removal, partial barrier change, restore and reconnect. Do not let an occlusion change emit a concealed player ID, private offer or hidden origin.

### Bot tests with opposite answers

In a tiny arena place a LOW post at [76,84] on both axes. For y = 48…112, a radius-12 disc clears at x = 63 and hits at 65. A box clears at 65 and hits at 67. Each pair shares the existing rounded 8-unit endpoint bucket. Verify both orders, stale budgets and negative answers.

- Start with exact normalized endpoint bits on detailed maps. Preserve the radius-12 probe where conservative planning is intentional. Validate the actual foot before committing a move. Treat a budget miss as unknown.
- Audit bot map copies, gate rebuilding, click legality and Raid waypoint skipping under 24 units. A ground cast can aim at a solid. A standing location needs clearance. Validate every shortcut.
- Exercise supported Human, Brain and Raid paths and their fallbacks using existing activation rules. Preserve seat observations and `validate` plus `Sim::submit`. Log searches, expansions, stalls, cache hits and failed interactions by seat and room. Do not multiply the search allowance per attachment.

**Source references**  
[crates/rh-sim/src/vision.rs L156–188](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L156-L188) · [crates/rh-sim/src/vision.rs L241–263](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L241-L263) · [crates/rh-sim/src/vision.rs L346–438](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L346-L438) · [crates/rh-sim/src/vision.rs L482–522](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/vision.rs#L482-L522) · [crates/rh-policy/src/bots/paths.rs L101–188](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/bots/paths.rs#L101-L188) · [crates/rh-policy/src/bots/temporal_percept/brain/room_paths.rs L15–47](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/bots/temporal_percept/brain/room_paths.rs#L15-L47) · [crates/rh-policy/src/bots/raid/exec/travel.rs L10–72](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-policy/src/bots/raid/exec/travel.rs#L10-L72) · [crates/rh-server/src/room/bots.rs L249–287](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/room/bots.rs#L249-L287)

<a id="p12"></a>

## 12 · WALL-06 • A small public contract

> Static shapes travel once in the authenticated match setup and again on reconnect. Ordinary snapshots and movement orders keep their existing dimensionality. All three readers must agree before a detailed map is admitted.

### Proposed layout, pending version review

- Confirm protocol 24 and the next available incompatible version. Keep ground extension v3 and use presence byte two, bit `0x04` if still available, after the patience and anchor sections. Known bits would become `0x07`. No rows means no added bit or payload. Preserve the old v2/v3 selection in that case.
- Encode a little-endian u16 count, then ascending rows of little-endian u32 cell and u8 template. Enforce 1…min(1,024, width × height). Check byte arithmetic and remaining bytes before allocating. Reject a present empty section, duplicates, unknown or reserved shapes, wrong class, missing required terrain, perimeter indices, gates and invalid combinations.
- Example payload for cell 648 with template 1 and 1,027 with template 3, excluding header and hashes, is `02 00 88 02 00 00 01 03 04 00 00 03`. A 128-row trial adds 642 bytes to existing v3. The ceiling adds 5,122. Add one byte for a transition from v2.

### Contract integration

Coordinate `MapPublic`, `MapBlob`, `EncodedMap`, length calculation, read/write, public checks, semantic hash and context fold. `check_public` alone lacks tile planes. Add a validation step with actual planes in all readers. Only the server can enforce private ownership and reservation metadata. Enforce physical detail in every ground mode, including Off.

Keep layer_hash as the legacy dimensions and tile fold. Compare actual rows on gameplay equality, including `matches_public_any_dressing` and the post-construction guard. Update content and applicable policy, observation and vision versions. Keep state hashes private.

### Frame bound

The maximum full frame is 262,144 bytes. Compute actual Welcome size with all tables and the encoded map in release builds. Reuse checked logic from `encode_welcome_into` where the other path has only a debug assertion. Test exactly at cap and one byte beyond. Refuse or select a different admitted arena before play. Never truncate a gameplay list.

### Protocol gate

Decode valid and malformed examples from identical bytes in Rust, C# and JS. Test anchor and patience combinations, truncation at every boundary, mode changes, fresh join, reconnect and a warm cache holding the wrong detail table. Empty detail keeps the old map section. A new protocol or content stamp still changes the surrounding handshake.

**Source references**  
[crates/rh-protocol/src/ground.rs L26–45](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/ground.rs#L26-L45) · [crates/rh-protocol/src/map/write.rs L163–229](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/write.rs#L163-L229) · [crates/rh-protocol/src/map/read.rs L57–149](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/read.rs#L57-L149) · [crates/rh-protocol/src/map/encoded.rs L200–225](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/map/encoded.rs#L200-L225) · [crates/rh-protocol/src/encode/welcome.rs L38–106](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/encode/welcome.rs#L38-L106) · [crates/rh-protocol/src/lib.rs L281–283](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/lib.rs#L281-L283) · [crates/rh-server/src/room.rs L728–745](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/room.rs#L728-L745)

<a id="p13"></a>

## 13 · WALL-06 • Handoff to Codex

> Claude supplies the Rust authority and test artifacts. Codex owns the engine-free C# mirror and every part of the new Unity presentation. Neither lane should improvise the other’s answers.

### Deliver in two rounds

1. **After WALL-02.** Provide the dictionary, axis and rotation convention, shape vertices, masks and queries with full-precision input and output, ordered owners and reasons for refusal. Include tangents, zero length, seam ties, start in contact and very short crossings. Use exact f64 bit patterns for disputed cases. Label calculated examples separately from Rust-produced vectors.
2. **At WALL-06.** Provide valid and malformed Welcome messages, reliable state changes, snapshot order, tick length and matched build identities. Include ordered waypoints, accepted and rejected inputs, actor footprint, gate variant, destruction, fields, map epoch and expected visible results. Include an empty-detail regression and a second Welcome with identical base tiles but different detail.

### First integration test to request

The existing C# session notices a change to `TerrainMap` but can pass the original `Map` to local motion. The locked map also starts from the Welcome, and remote clipping receives the map on Welcome. This is a source finding. Reproduce by driving real encoded frames through `Session.Poll()` without setting the collision map manually.

Close a route, destroy the owner with state collection key 14 and deliver the matching snapshot. Require the opening to be present in local walking, remote clipping, tactical path, world, fog and debug geometry. Add a temporary LOW, then expire it. Repeat locked, unlocked, duplicate, resync and reconnect.

### Shared boundary

Only Rust X/Y and public shape semantics cross the interface. Codex can map these to Unity (x/32, 0, −y/32), project ground clicks and draw a raised projectile from the existing scalar. Mesh height, animation, occlusion and cosmetics carry no server authority. A change in camera, visual scale or asset quality must leave the same recorded orders and server outcomes unchanged.

Land Rust, C# and the browser probe on one compatible integration branch. Assign the probe and JS checks to one owner. Keep old client/server builds paired for rollback. No Unity asset work belongs in the Rust packet.

**Source references**  
[client-unity/RoguehallaNet/Net/Session.cs L91–92](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L91-L92) · [client-unity/RoguehallaNet/Net/Session.cs L554–580](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L554-L580) · [client-unity/RoguehallaNet/Net/Session.cs L717–725](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L717-L725) · [client-unity/RoguehallaNet/Net/Session.cs L760–760](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Session.cs#L760) · [client-unity/RoguehallaNet/Net/Collections.cs L461–493](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet/Net/Collections.cs#L461-L493) · [client-unity/RoguehallaNet.Tests/DestroyedTerrainTests.cs L48–74](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/client-unity/RoguehallaNet.Tests/DestroyedTerrainTests.cs#L48-L74) · [crates/rh-server/web/probe.html L619–693](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/web/probe.html#L619-L693)

<a id="p14"></a>

## 14 · Acceptance • Concrete geometry cases

> These are proposed numerical expectations. Put them in tests before relying on the optimized code. They can reveal disagreements even when both paths reach the same goal.

### Saved maps

- **Seed 0 · Gallows, (8,4), index 648.** Change the horizontal LOW to [12,20]. A box approaching through the middle from the north stops at world y = 134 in place of 122. Melee still blocks. Ordinary sight passes.
- **Seed 4 · vertical counterpart.** At column 75, keep rows 6 and 13 square and thin the six intervening cells. Mid-run west stop moves 2,390 → 2,402. East stop moves 2,442 → 2,430. Keep the box axes unchanged.
- **Seed 0 · Warren, (67,6), index 1,027.** With a NW cut at local y = 4 the eastbound ray hits x = 8, box center x = −8 and disc center x = −√80. A ray from (−14,22) to (22,−14) clears the cut. A box moving along it collides.
- **Seed 67 · guardhouse, (56,137).** (1936,4560) to (1744,4368) touches (1792,4416) at t = 3/4. Preserve this sight block. Even a four-unit cut would expose the pair. Exclude the landmark.

### Isolated tests

All coordinates below are local to the center owner (3,3) of a 7 × 7 map, offset (96,96). Use a full WALL perimeter. Other interior cells are FLOOR unless specified.

- **Sealed rail.** Fill interior row 3 with LOW. Replace the center tile by a horizontal rail. Box centers (16,4) and (16,28) are legal. Direct travel is blocked and no route exists. Remove the center owner and the segment clears.
- **Post.** Cross [12,20]² vertically from y = −16 to 48 at x = 10.5. All three common box traces miss, yet a box first touches at y = 6. A disc at x = 0 may slide past. Use the same-cell box route (1,16) to (31,16) to prove a detour via (1,0) and (31,0). Other safe path sequences are acceptable until Rust pins route order.

### Companion data

`Geometry-cases.json` uses absolute server coordinates, with the same owner offset already applied. Never add it twice. It supplies unit-test maps, nine point checks, invalid inputs, 71 segments, six routes, six mutation states and proposed payload fragments. A supplied route shows existence. Compare exact waypoint order only after the Rust implementation fixes its deterministic tie policy.

**Source references**  
[crates/rh-sim/src/mapgen/fixtures/map-certify.json L1–1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-certify.json#L1) · [crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json L1–1](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/fixtures/map-styled-pipeline.json#L1) · [crates/rh-sim/src/geometry.rs L441–497](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/geometry.rs#L441-L497) · [crates/rh-sim/src/mapgen/certify/mod.rs L874–898](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/src/mapgen/certify/mod.rs#L874-L898)

<a id="p15"></a>

## 15 · WALL-07 • Evidence and performance

> A faster run that changes a legal route, hides a failure or exposes a player has failed. Compare the bare baseline and detail-enabled workloads independently.

### What the existing research establishes

The 200 saved 18 × 18 Coliseum layouts contain 5,120,000 cells. The first pass found 47,936 same-owner straight fence cells and 24,772 single-corner barrow candidates. Applying every candidate analytically adds about 0.78% to the static area where the 20 × 12 box fits. Rails account for 94.96% of the gain. This model includes protected sites and over-budget candidates. Actual routes and CPU time require runtime tests.

The 18 close spawn pairs would lose 9 sight blocks if all eligible high corners were cut by 12. All 37 original blocking cells belong to landmarks. These cases do not establish the safety of barrow cuts. Test the positive Warren case independently.

### Proposed comparison matrix

1. Replay all legacy pins with detail disabled. For new generation cross 18/36 layouts, signature off/on and applicable makers. Start with seeds 1…8, then at least 200 per configuration. Report admission, retries, fallback and worst cases. Include repair, custom maps, headless, training, warm and cold pools.
2. Exercise both 25 and 50 ms, box and disc where supported. Compare live, restore and replay within each configuration. Validate inputs, status, disclosure, ordered routes and failures tick by tick. Keep the original parity captures unchanged.
3. At matched seeds and simulated duration compare 0, 128 and 1,024 records. If real maps cannot admit 1,024, use a labeled synthetic stress case. Include crowded edges, unreachable targets, fast ice, long diagonals, field churn and active bot fights.

### Evidence to collect

Report machine, build flags, raw sample counts, baseline SHA, instructions, allocation blocks and bytes, candidates per query, A* expansions, per-room RSS, cold join time, Welcome bytes, p50/p95/p99/max ticks and overruns. Preserve existing Linux perfproof limits, including 1.03× instructions and zero additional blocks on covered workloads, along with fingerprints or a documented narrow exception. No repeatable new deadline misses at matched load. The 25 ms tick is the whole room budget.

**Source references**  
[tools/perfproof/perfproof.py L110–124](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/tools/perfproof/perfproof.py#L110-L124) · [CONTRIBUTING.md L30–48](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/CONTRIBUTING.md#L30-L48) · [crates/rh-sim/tests/frost_wall_no_alloc.rs L121–152](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-sim/tests/frost_wall_no_alloc.rs#L121-L152) · [crates/rh-server/src/runtime.rs L112–121](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/src/runtime.rs#L112-L121) · [crates/rh-server/tests/coliseum_grand.rs L79–117](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/tests/coliseum_grand.rs#L79-L117) · [crates/rh-server/tests/map_anchor_seeds.rs L17–40](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-server/tests/map_anchor_seeds.rs#L17-L40)

<a id="p16"></a>

## 16 · Release, rollback and return format

> Treat the detailed map as a match creation choice, frozen for that room. If a client cannot read its shape set, refuse the join cleanly. Never reinterpret a running room with a different map.

### Verification during implementation

Run checks from the repository root and reconcile with current scripts. These are future commands. Preserve each failing assertion before implementing. Keep the oracle files frozen and run the quick and oracle gates for each packet.

- **Geometry.** `cargo test --locked -p rh-sim --test hitbox_geometry`. Add focused targets for the detailed cases. Re-run hash coverage, checkpoint, replay, map guarantees, Frost Wall, allocation and observation suites.
- **Wire only.** In the coordinated incompatible packet regenerate once with `cargo run -p rh-protocol --bin protocol-fixtures`. Use the permitted `--regen-fixtures` gate option. Run `node tools/protocol-js/check-vectors.mjs` plus the actual embedded decoder checks. Codex runs `bash client-unity/sync-net.sh --check` and `dotnet test client-unity/RoguehallaNet.Tests`.
- **Integration.** Coordinator runs the required merged-tree gate, including `scripts/gate.sh --coordinator --keep-going` with the repository’s test database setup. Record skips. An oracle preflight pass alone says the test is correctly red. It says nothing about the implemented result.

### Rollout after approval

1. Validate the matched pair with detail disabled. Enable LOW strips first in newly created test rooms. Check correction and stalling rates. Add certified barrow bevels after sight and attack checks.
2. A post adds a new blocker. Require plain feature-free floor, two clear surrounding rings, no protected area, alternate passage under both gate states, removal and expiry coverage, and a separate activation decision. Defer free-form and walkable high shapes.
3. On a crossed wall, secret leak, oversized frame, replay divergence or persistent regression, stop creating new detailed rooms. Keep existing rooms on their matched binaries until drained. Revert the complete client/server pair if necessary.

### Report to the owner

Return the standard AGENTS handoff with packet ID, branch and SHA, scope, oracle and gate results, skipped checks, deviations, shared-record proposals, evidence, unresolved risks and reviewer verdict. Include a minimal reproducer for every mismatch and the exact vectors due to Codex. No push, hosting change or deployment is requested by this study.

**Source references**  
[AGENTS.md L73–110](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/AGENTS.md#L73-L110) · [CLAUDE.md L55–77](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/CLAUDE.md#L55-L77) · [scripts/gate.sh L1–20](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L1-L20) · [scripts/gate.sh L305–320](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/scripts/gate.sh#L305-L320) · [crates/rh-protocol/src/bin/fixtures.rs L1–9](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/crates/rh-protocol/src/bin/fixtures.rs#L1-L9) · [tools/protocol-js/check-vectors.mjs L1–8](https://github.com/Nevanyte/RogueHalla/blob/28aca146c85d14140416b8c60f70d3346bcdca92/tools/protocol-js/check-vectors.mjs#L1-L8)
