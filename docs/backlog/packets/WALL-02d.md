# WALL-02d: one deterministic slide step of a box body against half-plane solids (test-only)

- **Serves:** not in the plan: owner approval 2026-12-17 (chat), "Start WALL-02" and "Keep going through WALL-02c without
  stopping". It continues the 2026-12-16 direction recorded in `docs/OWNER_DECISIONS.md` ("2D collision detail study
  (WALL-01), inside the D5 and D10 freeze"). The plan is the owner's design study `docs/claude-rust-2d/Claude-Rust-2D.md`
  on `origin/docs/claude-rust-2d`, section 02 ("WALL-02 · Pure math. Verify point, ray, body, sweep and sliding results
  independently"), section 06 item 4 ("A tangent foot can leave, slide or finish touching") and section 09 ("Movement and
  combat"). The brief that started WALL-02c asked for discs and sliding in one packet; sliding is split out here, stacked
  on `packet/WALL-02c`.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** stacked on `packet/WALL-02c` (itself on `packet/WALL-02b`). **The implementer starts only after
  WALL-02b's implementation has merged** and the coordinator has rebased this branch onto it: the slide is built on
  `first_contact` and `box_clear`, which are stubs on this branch. Every gate call takes `--base packet/WALL-02c` until
  then.
- **D-rules touched:** D1: legacy has no box body and no projection slide (its movement is per-axis); the loose proof is
  an exact reference slide and the named cases (section 8). · D2 n/a · **D5** and **D10**: new Rust work inside both
  freezes, authorized by the owner's 2026-12-17 request above. · D6/D9: none (no wire, no auth, no production path).

## 1. ID and outcome

When this packet lands, still under `#[cfg(test)]` only, `slide_box(map, details, a, b, hx, hy, mask)` moves the box of
half-extents `(hx, hy)` from `a` toward `b`: to the first contact, then along the contact face with the normal
component of the remaining motion removed, against the next contact, at most four contacts. It returns where the box
ends and whether anything blocked the move, or that the box started inside a solid. A free move ends exactly at `b`; a
move into a concave corner stops in it; the end is never inside a solid.

## 2. Dependencies

WALL-02b (`first_contact`, `box_clear`, `BodyContact`, `BodyError`; implementation required before this packet's
implementer starts) and through it WALL-01 and WALL-02a. WALL-02c only as the branch base (no disc slide here). No new
crate dependency. No fixture, capture, map or wire change.

## 3. Relevant legacy paths

- `packages/shared/src/walk.ts:144-155` (`moveDisc`: "x first and then y; a blocked axis loses its velocity") and its
  port `crates/rh-sim/src/systems/terrain/walk.rs:176-200` (`move_disc` calls `sweep(.., false)` for x at `:185`, then
  y at `:191`; `sweep_box`, `:66-122`, stops the box's leading face on the first solid tile face; `s.vx = 0.` at `:187`):
  the live movement resolves walls **per axis, X then Y**; touching is the resting state, and a blocked axis zeroes that
  velocity. There is no slide along a diagonal face, because whole tiles have none.
- The study, section 09: "Preserve the current X-then-Y slide order" when detail is wired into live movement
  (WALL-03C). This packet does **not** wire anything; it pins a projection slide primitive that a later packet may use
  for diagonal faces (see "Decision for the owner" below).
- `crates/rh-sim/src/archetype.rs:155` (`FOOT: Half { x: 10.0, y: 6.0 }`), the caller dimensions.

Checklist: a pure read-only query over immutable data. No tick, RNG draw, inventory, death or same-tick competition.

## 4. New paths

- `crates/rh-sim/src/collision/detail_slide_tests.rs` (the oracle; a two-line placeholder in the stub commit).

## 5. Exclusive write scope

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`: the WALL-02d block appended at the end of
  the file (private helpers allowed there), plus a behaviour-preserving refactor of WALL-02b's private implementation
  into a helper that takes a start and a displacement (section 11, first trap). WALL-01, 02a, 02b and 02c items keep
  their signatures and every one of their tests stays as it is.
- The `stub:` commit (oracle author) appended the WALL-02d type and stub function to `detail.rs` and the module line
  `#[cfg(test)] mod detail_slide_tests;` to `crates/rh-sim/src/collision.rs`.

## 6. Contracts and references

C-NUM (f64, no FMA), C-INPUT (refuse nonfinite input, never panic). C-OBS, C-RNG, C-TICK and C-PARITY untouched.

### The API this packet fixes

```rust
// crates/rh-sim/src/collision/detail.rs, appended after WALL-02c's items, #[cfg(test)] for now
pub(crate) enum Slide {
    /// The box ends at `end`; `blocked` is true when the move met a contact (the first leg was `Entering`).
    Moved { end: Vec2, blocked: bool },
    /// The box at `a` already overlaps a solid's interior: it does not move (recovery is not this function's).
    Penetrating { cell: Option<u32> },
}
pub(crate) fn slide_box(map: &TileMap, details: &DetailSet, a: Vec2, b: Vec2, hx: f64, hy: f64, mask: u8)
    -> Result<Slide, BodyError>;
```

### The slide rule (decided here)

1. **Refusals** are `first_contact`'s: `Err(NonFinite)` for any nonfinite argument (checked first), `Err(Extent)` for a
   half-extent `<= 0`.
2. **The loop.** `p = a`, `d = b - a`, `contacts = 0`. Repeat:
   - If `contacts == 4`, stop at `p` (the cap: four contacts, then the box stays at the fourth contact point).
   - `first_contact(p, p + d)`:
     - `Penetrating { cell }` on the first leg: return `Slide::Penetrating { cell }`.
     - `Free`: the box ends at `p + d`; on the first leg that is exactly `b` (return `b` itself, not a recomputed sum).
     - `Entering { t, feature, .. }`: `contacts += 1`; move to the contact `p = p + t d`; keep the rest
       `d = (1 - t) d`; remove its component along the face's outward unit normal `n`: `d = d - (d . n) n`. If `d` is
       zero, stop at `p`.
   - `blocked` is `contacts > 0`, which is "the first leg was `Entering`".
3. **One face per contact.** At a hull vertex `first_contact` reports one face (the lowest index). The slide removes that
   face's normal component, and the next leg meets the other face at `t = 0` and removes its component too: two
   orthogonal faces stop the box (a concave corner, the map corner), a face and the bevel's diagonal leave the motion
   along the remaining free direction. No contact manifold is needed, so `BodyContact` is unchanged.
4. **The map edge.** An out-of-bounds cell is a whole square (WALL-02b rule 5); whichever of its faces is reported, its
   normal is the map edge's (the tie of WALL-02b rule 5 picks between two faces of the same corner, and the next leg
   meets the other). Nothing here distinguishes the map edge from a wall.
5. **The end is clear.** Whenever the start is clear, `box_clear` is true at the end. In exact arithmetic the contact
   point touches and is clear; in f64 `p + t d` can land an ulp inside, where the next `first_contact` would report
   `Penetrating`. The implementation must keep every point it moves to clear (for example by stepping the contact back
   toward the leg's start until `box_clear` holds, or by placing it on the expanded face line) while staying within
   1e-9 of the exact slide (section 8, test 5).
6. **No gain.** The end is no farther from `a` than `|b - a|` (1e-9).
7. **Huge finite input** terminates (the cap bounds the loop) and never panics; the end is clear.

### Decision for the owner

1. **Projection or X then Y.** The live movement resolves per axis, X then Y, and the study asks to keep that order
   when detail is wired (section 09). This packet's slide is a projection slide (move to the contact, slide along the
   face), which is what a 45° bevel needs to deflect a body instead of stopping it; on whole tiles and a single face both
   give the same end, and they differ at corners and on diagonals. It is a test-only primitive: whether live movement
   adopts it, keeps X then Y, or uses X then Y on whole tiles and the projection on detail is the wiring packet's
   question (WALL-03C), not decided here.
2. **Seams.** One face per contact (rule 3) takes WALL-02b's tie key as it is. Where two collinear whole cells meet (a
   wall row), a box corner arriving exactly at the seam vertex of their hulls enters both at one `t`, and the tie gives
   the lower cell's side face, a seam inside the wall: the slide then stops instead of sliding along the wall (test 4:
   from the south-east the box stops; the mirrored arrival slides). It needs exact alignment (here, half-unit inputs on
   a 45° path); f64 positions in play rarely hit it, and when a later leg hits it rounding decides (test 6 counts 14 of
   54 623 moves as knife-edges and compares only the properties there). Pinned as the rule gives it; a seam-aware
   contact (skipping a face whose far side is a blocking neighbour) would change WALL-02b's contact choice and belongs to
   the wiring packet or a WALL-02b follow-up.

## 7. Behaviour to preserve

- Every frozen test stays green: WALL-01 (19), WALL-02a (11), WALL-02b (10, red until its implementation lands) and
  WALL-02c (9, red until its implementation lands) are untouched: this packet adds items only.
- Survey of existing tests on sliding and movement: `crates/rh-sim/src/systems/terrain/walk.rs` and its tests, the
  `Footprint` tests in `crates/rh-sim/tests/hitbox_geometry.rs`, and the live movement fixtures pin the per-axis sweep.
  None is touched or called differently: the new function is test-only.
- OWNER_DECISIONS search (slide, sliding, movement, collision, WALL): the 2026-12-16 WALL-01 row only. None decides a
  slide response.

## 8. Acceptance checks

`cargo test --locked -p rh-sim --lib detail_slide_tests`: 6 tests.

1. `free_moves_are_unchanged_and_blocked_is_the_first_contact`: three free moves end exactly at `b` (bit for bit) with
   `blocked: false`; sliding along the rail's hull face from touching is free; a start inside the rail's hull is
   `Penetrating { cell: Some(24) }`.
2. `slides_along_a_rail_and_a_bevel_and_stops_in_a_concave_corner`: along the horizontal rail (ends (124, 102)) and the
   vertical rail ((98, 108)); into the NW bevel's diagonal (the last 6 east become 3 east and 3 north, ends (97, 91));
   head-on into the diagonal (stops at (94, 94)); an inexact contact on the 8 x 8 map's NW bevel (t 31/371) that slides
   along the diagonal into the north border (ends (91, 38)); the concave corner between walls 17 and 23 diagonally and
   up the wall (both stop at (106, 102)).
3. `slides_along_the_map_edge_and_stops_in_its_corner`: along the west edge and into the north-west corner, for the
   border wall (`MASK_MOVE`, ends (42, 90) and (42, 38)) and for the outside cells (`TILE_LOW`, (10, 90) and (10, 6)).
4. `one_face_per_contact_stops_a_box_arriving_exactly_at_a_seam`: see "Decision for the owner" (2): the seam tie goes
   to cell 2's east face, the slide stops at (106, 38); the mirrored arrival slides to (116, 38).
5. `nonfinite_and_bad_extents_are_refused_and_huge_input_terminates`: refusals as `first_contact`; four huge targets
   end blocked at a clear point; a start at -1e300 is `Penetrating { cell: None }`.
6. `the_exact_reference_slide_agrees_on_every_move`: an exact reference written in the test file (WALL-02b's expanded
   half-planes for every solid of the 8 x 8 map and every outside cell within two cells, each leg's first contact in
   reduced i128 rationals, the projection off the integer normal in rationals, the four-contact cap). 54 623 moves (four
   box sizes 10 x 6, 6 x 10, 0.5 x 0.5, 15.5 x 3; five masks; diagonals, slopes 1/2 to 3, free endpoints; coordinates
   in eighths). Each is compared on the end (1e-9), `blocked`, and the properties: `blocked` equals "the first
   `first_contact` is `Entering`", a free move ends exactly at `b`, `box_clear` holds at the end, the end is no farther
   than `|b - a|` (1e-9). Knife-edges (a leg after the first entering two faces with different normals at the same
   exact `t`, where f64 rounding of the earlier contact decides the face) are compared on the properties only: 14 of
   54 623, bounded below 1 in 1 000. Coverage floors (measured with the throwaway, then roughly halved): free 11 583,
   blocked 11 611, penetrating 31 429, two contacts 2 750, three 9, the cap reached 70, diagonal faces 306, out of
   bounds 3 321, stopped 2 733.

**On the stub** (no slide: a blocked move stays at `a`; WALL-02b's own stubs underneath): all 6 tests are red, each on
an assertion; the first red is `free_moves_are_unchanged_and_blocked_is_the_first_contact` (WALL-02b's stub reports
the free move (42, 38) -> (182, 186) as entered, through the three-ray sweep's closed rays). **After WALL-02b's
implementation is merged** (the state the implementer starts from), with this packet's stub: tests 2, 3, 4 and 6 are
red (first red: "along the rail: ends at (112, 96) (expected (124, 102))"), tests 1 and 5 are green and pin what must
not move. The oracle author ran all 6 green, with WALL-02b's 10 tests, against a throwaway of the WALL-02b block and
this block (not committed). Mutations: a cap of 2 contacts is red in 6 (80 moves); a cap of 3 is green (the cap's
fourth contact was always at `t` 0 in the sweep: four is a termination backstop, not a tuned number); sweeping each
later leg to a recomputed endpoint `p + d` through `first_contact` is red in 2 and 6 (the inexact-contact case: the
leg is no longer parallel to the diagonal and re-enters it at `t` 0 until the cap). Run time of the module: about 5 s.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_slide_tests.rs`
- `docs/backlog/packets/WALL-02d.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base packet/WALL-02c`
- `scripts/gate.sh --quick --oracle packet/WALL-02d --base packet/WALL-02c`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, a short loop over WALL-02b's primitives plus a displacement-form contact helper (the
throwaway was about 60 lines on top of WALL-02b), no state, tick, RNG, hash, checkpoint or wire. Escalate if the oracle
seems to need any file other than `detail.rs`, or a change to WALL-02b's outcomes.

## 11. Known traps

- **Sweep each later leg along its displacement, not to a recomputed endpoint.** `first_contact(p, p + d)` computes
  `(p + d) - p`, which is not `d`: a slide along a diagonal is then a hair into the face and re-enters it at `t` 0
  until the cap (test 2's inexact contact, test 6). Add a private helper that clips a start and a displacement (the
  WALL-02b code can be refactored into it, with WALL-02b's oracle still green) and use it for every leg after the
  first; the first leg may call `first_contact(a, b)`.
- **Keep every point clear.** `p + t d` can land an ulp inside the hull; check `box_clear` at the contact and step it
  back toward the leg's start (a few ulps) when it fails. Never move to a point that is not clear (test 6 checks the
  end).
- **A free move returns `b` itself** (test 1 compares bits).
- **Stop on a zero remainder** (`d == (0, 0)` after the projection) and at the cap; never loop on `t == 0` entries.
- **Do not change `first_contact`'s outcome or tie rule** (WALL-02b's oracle), and add no variant to `BodyContact`.
- **Huge input.** `(1 - t) d` and the projection stay finite for finite input; NaN must not reach a comparison that
  decides a move (check the remainder with `==`, not `<`).
- **No `const` or `static` item in `detail.rs`** (the content audit). Do not edit the tests or `collision.rs`.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
