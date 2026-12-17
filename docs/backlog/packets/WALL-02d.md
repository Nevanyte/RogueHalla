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

- The implementer may change only `crates/rh-sim/src/collision/detail.rs`, and inside it only the WALL-02d block
  appended at the end of the file (private helpers allowed there; earlier items may be called, not changed).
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

The live movement resolves per axis, X then Y, and the study asks to keep that order when detail is wired (section 09).
This packet's slide is a projection slide (move to the contact, slide along the face), which is what a 45° bevel needs to
deflect a body instead of stopping it; on whole tiles and a single face both give the same end, and they differ at
corners and on diagonals. It is a test-only primitive: whether live movement adopts it, keeps X then Y, or uses X then Y
on whole tiles and the projection on detail is the wiring packet's question (WALL-03C), not decided here.

## 7. Behaviour to preserve

- Every frozen test stays green: WALL-01 (19), WALL-02a (11), WALL-02b (10, red until its implementation lands) and
  WALL-02c (9, red until its implementation lands) are untouched: this packet adds items only.
- Survey of existing tests on sliding and movement: `crates/rh-sim/src/systems/terrain/walk.rs` and its tests, the
  `Footprint` tests in `crates/rh-sim/tests/hitbox_geometry.rs`, and the live movement fixtures pin the per-axis sweep.
  None is touched or called differently: the new function is test-only.
- OWNER_DECISIONS search (slide, sliding, movement, collision, WALL): the 2026-12-16 WALL-01 row only. None decides a
  slide response.

## 8. Acceptance checks

Filled in by the oracle commit.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_slide_tests.rs`
- `docs/backlog/packets/WALL-02d.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base packet/WALL-02c`
- `scripts/gate.sh --quick --oracle packet/WALL-02d --base packet/WALL-02c`

## 10. Risk and suggested model tier

`implementer-sonnet`: one file, a short loop over WALL-02b's primitives, no state, tick, RNG, hash, checkpoint or wire.

## 11. Known traps

Filled in by the oracle commit.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
