# WALL-02f-fix: a chained slide along a general face ends clear and keeps moving (test-only Rust)

- **Serves:** not in the plan: owner approval 2026-12-18 (chat), "Please make sure the new rust engine works on much
  finer details." (inside the D5 and D10 freeze, as WALL-02e and WALL-02f). Fixes a defect the Opus integration review
  of WALL-02e/02f demonstrated and the WALL-02f oracles miss because every sweep input is on the 1/8 grid.
- **Implementer tier:** implementer-sonnet (one file, test-only geometry; section 10)
- **Reviewer:** reviewer
- **Integration base:** `coord/WALL-01` @ 6339a95bb (holds WALL-02e and WALL-02f). `docs/agent/INTEGRATION_BRANCH` names
  `feature/unity-rework`, which does not hold this line: every gate call takes `--base coord/WALL-01`.
- **D-rules touched:** D1: legacy has no partial cell; the proof is an exact rational reference (section 8). · D2 n/a ·
  **D5** and **D10**: test-only Rust, authorized by the request above. · D6/D9: none.

## 1. ID and outcome

`slide_box` (test-only, `crates/rh-sim/src/collision/detail.rs`) ends every move clear, so the next tick never starts
`Penetrating`, and a move along a face advances as the exact slide does, on chained ticks with real-valued speeds and
angles, along any single cut (1:31, 3:7, 1:2, 64:63 and mirrors), the 45 degree and flat controls, at small world
coordinates (cell 24 of a 7 x 7 map) and large (cell (150,150) of a 160 x 160 map, world about 4800).

## 2. Dependencies

WALL-02e and WALL-02f (merged on `coord/WALL-01`). No new dependency, fixture, capture or wire change.

## 3. Relevant legacy paths

None: legacy has no partial cell (`packages/shared/src/walk.ts:144-155` moves a disc X then Y). The slide is the
test-only projection primitive of WALL-02d (`docs/backlog/packets/WALL-02d.md`, section 6). No tick, RNG draw,
inventory or death is involved; a pure query. Defect sites (today's `detail.rs`):

- `slide_box`, `BodyContact::Free` arm (about :1021 in the review, `let end = if contacts == 0 { b } ...`): returns `b`
  unchecked when the first leg is `Free`. Along a general face the f64 rounding of `N.b` (about 1e-12) exceeds the
  margin `clear_toward` leaves, so `b` is often a hair inside the box hull; the next tick's `slide_box` is
  `Penetrating`, stuck for good.
- `contact_along`, the `parallel` test (`general && |den| <= 1e-12 * |N| * (|dx| + |dy|)`): turns a near-parallel
  first leg that presses in by rounding into `Free`, which makes the defect about 20 times more frequent.
- `clear_toward` (backs off along `d` from `p`).

OWNER_DECISIONS search (slide, seam, collision, WALL, fine): only the 2026-12-16/17 rows; the three open WALL-02
decisions are untouched. Review probe: foot (hx 10, hy 6) on a single cut in cell 24, chained ticks, speeds 2.3 to
11.3, 400 angles: about 0.3 % of ticks end not clear (1:31: 145 of 41 314; 3:7: 115/93; 1:2: 105/72; 64:63: 37/10).

## 4. New paths

`crates/rh-sim/src/collision/detail_fine_chain_tests.rs` (the oracle; a one-line placeholder in the `stub:` commit,
with its `mod` line in `collision.rs`).

## 5. Exclusive write scope

`crates/rh-sim/src/collision/detail.rs`, the slide block only: the `Free` arm of `slide_box`, `clear_toward`,
`contact_along`'s parallel test (and the `general` test shared with `slide_box`'s re-projection, see section 11), plus
two stale comments: the doc comment of `first_disc_contact` (about :803) names the part in its tie key
`(t, cell, part, feature index)`; the comment above the parallel test (about :1021) says where it applies, and it applies
to first legs too. Nothing else; no existing test or `collision.rs` edit.

## 6. Contracts and references

C-NUM (f64, no FMA, `crate::math::sqrt`), C-INPUT (never panic on finite input). No `const`/`static` in `detail.rs`.
Public items keep their signatures; a private parameter on `contact_along` is allowed. `first_contact` keeps its
results on every existing input (81 `collision::detail` tests).

## 7. Behaviour to preserve (existing tests that pin the slide)

- `detail_slide_tests.rs` (WALL-02d, 6): free moves unchanged and `blocked` equals the first contact
  (`free_moves_are_unchanged_and_blocked_is_the_first_contact`: a free end is exactly `b`), rail/bevel/concave slides,
  the map-edge slide, the seam stop, refusals and huge input, the exact reference sweep (1e-9).
- `detail_fine_slide_tests.rs` (WALL-02f, 5): the 1:31 case (a free move along the slope ends exactly at `q`), L
  corners, seam cases, templates bit for bit, the exact sweep (property: a free end is `b`, the end is `box_clear`).
- `detail_box_tests.rs`, `detail_fine_tests.rs`: `first_contact`/`box_clear` results, which the parallel test feeds.
  All 81 stay green and unchanged. **No conflict**: a free end differs from `b` only when `b` is not clear, which
  grid-aligned inputs never produce. The 45 degree change in section 11 keeps the bevel template bit for bit (verified).

## 8. Acceptance checks

Two tests in the new file; seeded (`Pick`), deterministic, 0.02 s in debug. Cuts through the cell centre,
`n . p <= 16 (nx + ny)`: (1,-31), (-1,-31), (3,-7), (-3,-7), (1,-2), (64,-63), (-64,-63), the 45 degree control
(1,-1) and the flat control (0,-1); foot 10 x 6. Per cut, chains of 12 ticks from a clear off-grid start (gap 0.02 to 3
from the hull face). Tick 0 uses one of 400 angles; later ticks carry the previous slid displacement, or run along the
exact face direction (sign flipped at the lateral window), or (a third of chains) sometimes a random angle; speeds
2.3 to 11.3, real-valued; each tick starts at the previous end. Per tick:

1. `slide_box` returns `Moved` (never `Penetrating`) and `end` passes `box_clear`.
2. `end` is within 1e-9 of the exact slide: with one face and the box kept off the cell's corners (the corner that
   meets the face stays at local x 2..30; a target far from the face runs along it instead, as the map's border is not in
   the reference), the exact slide from a clear start is `b` if exactly `N.b >= bound`, else `b + (bound - N.b)/|N|^2 * N`,
   `bound = c + hx|nx| + hy|ny|`, computed in checked i128 on the exact value of every f64 (coordinates scaled by 2^52).
   There are no knife-edges by construction (one plane, no corner), so none are excused; ticks outside the window are
   skipped (0 to 1 % of chains).
3. Test 1: 7 x 7 map, cell 24, 400 chains per cut. Test 2: 160 x 160, cell 150 x 160 + 150, origin 4800, 300 chains.
4. Floors (measured on the throwaway, halved): test 1: ticks 16 000 (32 885), free first legs 15 000 (29 951), free
   first leg with `b` not clear 430 (871), blocked ticks 1 900 (3 801); test 2: 12 000 (24 588), 11 000 (22 339), 330
   (677), 1 400 (2 926). Each cut at least a quarter of its chain ticks.

### Results

- Today's code: both tests red on assertions (the end is not clear): 470 and 619 chains of 3 600 and 2 700 break (test 2
  and test 1 respectively come from the unordered pair; roughly 13 to 23 % of chains hit at least one stuck tick; 1:31
  is the worst). The 81 existing tests stay green.
- The reviewer's smallest fix alone (`end = b` only when `box_clear(b)`, else `clear_toward(.., 1.0)`): no tick ends not
  clear, but the progress clause stays red: `clear_toward` backs off along `d` from a start parked on the face, so a
  move along the face keeps a fraction of its length or none (ends at `p`).
- Throwaway that turns all 83 green (81 + these 2), about 41 s for `collision::detail` in debug: see section 11.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/collision/detail_fine_chain_tests.rs`
- `docs/backlog/packets/WALL-02f-fix.md`

## 9. Validation commands

- `cargo test --locked -p rh-sim --lib collision::detail`
- `scripts/gate.sh --quick --base coord/WALL-01`
- `scripts/gate.sh --quick --oracle packet/WALL-02f-fix --base coord/WALL-01`

## 10. Risk and suggested model tier

`implementer-sonnet`: about 15 lines in one test-only file. Risk: numerical, under 81 frozen tests and an exact
reference. Escalate to `implementer-opus` if a frozen result must change.

## 11. Known traps

The throwaway needed three changes together; fewer leaves the oracle red:

1. **Free arm.** When `contacts == 0` and `box_clear(b)` is false, do not return `b`.
2. **Do not back off along `d` (`clear_toward(.., 1.0)`) for that case.** It parks on the face and loses the move
   (progress red). Instead redo the first leg strictly: `contact_along` with the parallel tolerance off (the throwaway
   added a private `strict: bool`, false from `first_contact` and from later legs, true for this redo). The strict leg is
   `Entering` at a tiny `t`, and the ordinary projection and clearing run from there. `first_contact`'s public result
   must not change (it feeds the box and fine tests).
3. **The 45 degree faces have the same residual.** `general` (parallel tolerance and the second projection in
   `slide_box`) excludes `|nx| == |ny|`; off the grid, a 45 degree face leaves a rounding residual into the face, the
   next leg enters at a spurious `t`, and the slide stops short (3 of 6 300 chains in the oracle, ends of 1.5 to 3.5
   units short). The throwaway used `nx != 0 && ny != 0` in both places (axis faces project exactly); all 81 existing
   tests, the bevel template bit for bit included, stay green.
- A fix that returns the start when `b` is not clear fails the progress clause (check 2); one that only checks the
  end passes check 1 and fails check 2.
- Do not edit the tests or `collision.rs`. Keep the sweep's property "a free end is exactly `b`" true: it holds as `b`
  is returned whenever it is clear.

## Notes from previous attempts
<!-- Coordinator appends on escalation: tier, branch, the gate's failure block. Nothing else. -->
