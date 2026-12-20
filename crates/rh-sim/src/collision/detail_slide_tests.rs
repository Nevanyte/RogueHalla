//! WALL-02d oracle: one deterministic slide step of a box body against per-cell detail shapes
//! (docs/backlog/packets/WALL-02d.md).
//!
//! References, each independent of the production code:
//! - an exact reference slide in this file: every solid of a tiny map and every out-of-bounds cell around it expanded by
//!   the box as integer half-planes (WALL-02b's rule), the first contact of each leg found in exact rational
//!   arithmetic, the remaining motion projected off the contact face's normal in rationals, at most four contacts;
//! - the primitives the slide is built on, WALL-02b's `first_contact` and `box_clear` (pinned by their own oracle): a
//!   free move is unchanged, `blocked` is "the first leg is entered", a penetrating start does not move, and the end is
//!   always clear;
//! - hand-derived named cases: sliding along a rail, into a bevel's diagonal, into a concave corner (stops), along the
//!   map edge and into the map corner (stops).
//!
//! Maps are built as in WALL-01, 02a, 02b and 02c. No `const` here (the content audit).
use super::detail::{
    box_clear, first_contact, slide_box, BodyContact, BodyError, DetailSet, Slide,
};
use crate::{
    map::{MASK_MELEE, MASK_MOVE, MASK_SIGHT, TILE_FLOOR, TILE_LOW, TILE_WALL},
    TileMap, Vec2,
};
use std::cmp::Ordering;

// ---------------------------------------------------------------------------------------------------------------------
// Fixtures

/// A `w` x `w` admitted map: WALL border, FLOOR inside, then `cells` overridden as (index, tile class, terrain code).
fn admitted(w: u32, cells: &[(u32, u8, u8)]) -> TileMap {
    let n = (w * w) as usize;
    let mut tiles = vec![TILE_FLOOR; n];
    let mut terrain = vec![0u8; n];
    for (i, tile) in tiles.iter_mut().enumerate() {
        let (x, y) = (i as u32 % w, i as u32 / w);
        if x == 0 || y == 0 || x == w - 1 || y == w - 1 {
            *tile = TILE_WALL;
        }
    }
    for &(i, class, code) in cells {
        tiles[i as usize] = class;
        terrain[i as usize] = code;
    }
    let map = TileMap::new(w, w, tiles)
        .expect("fixture shape")
        .source_terrain_fixture(terrain);
    let refusal = map
        .layers()
        .expect("fixture layers")
        .validate_for_tiles(&map.tiles)
        .expect_err("the fixture's empty coliseum has its centre on the border wall");
    assert_eq!(
        (refusal.path.as_str(), refusal.reason),
        ("coliseum.centre", "gameplay destination must be floor"),
        "the fixture's tiles and terrain pass every per-cell admission rule"
    );
    map
}

/// 7 x 7, owner cell 24 = (3,3), world origin (96,96), LOW with fence terrain (`rail_*`).
fn rail_map() -> TileMap {
    admitted(7, &[(24, TILE_LOW, 2)])
}

/// 7 x 7, owner cell 24 an interior WALL with terrain 0 (`bank_*`).
fn bevel_map() -> TileMap {
    admitted(7, &[(24, TILE_WALL, 0)])
}

/// 7 x 7, every interior cell FLOOR.
fn floor_map() -> TileMap {
    admitted(7, &[])
}

/// 7 x 7, cells 17 = (3,2) and 23 = (2,3) interior WALLs: the two orthogonal neighbours of corner (96,96).
fn corner_map() -> TileMap {
    admitted(7, &[(17, TILE_WALL, 0), (23, TILE_WALL, 0)])
}

/// 8 x 8 with every template, whole WALL and whole LOW cells (the WALL-02a, 02b and 02c sweep map).
fn mixed_map() -> TileMap {
    let mut cells = vec![];
    for &(x, y, class, code) in &[
        (2u32, 2u32, TILE_WALL, 0u8),
        (3, 2, TILE_WALL, 0),
        (4, 2, TILE_WALL, 0),
        (6, 2, TILE_LOW, 2),
        (2, 3, TILE_LOW, 2),
        (4, 3, TILE_LOW, 2),
        (2, 4, TILE_WALL, 0),
        (3, 4, TILE_LOW, 2),
        (4, 4, TILE_WALL, 0),
        (1, 5, TILE_LOW, 2),
        (2, 5, TILE_LOW, 2),
        (4, 5, TILE_WALL, 0),
        (5, 5, TILE_WALL, 0),
    ] {
        cells.push((y * 8 + x, class, code));
    }
    admitted(8, &cells)
}

fn mixed_rows() -> Vec<(u32, u8)> {
    vec![
        (18, 3),
        (20, 4),
        (26, 2),
        (27, 7),
        (28, 2),
        (34, 6),
        (35, 1),
        (36, 5),
        (41, 1),
        (42, 1),
        (45, 3),
    ]
}

fn set(map: &TileMap, rows: &[(u32, u8)]) -> DetailSet {
    DetailSet::checked_experimental(map, rows).expect("rows admitted")
}

fn v(x: f64, y: f64) -> Vec2 {
    Vec2::new(x, y)
}

/// The caller's foot box (`archetype::FOOT`).
fn foot() -> (f64, f64) {
    (10.0, 6.0)
}

fn slide(map: &TileMap, rows: &[(u32, u8)], a: Vec2, b: Vec2, mask: u8) -> Slide {
    let (hx, hy) = foot();
    slide_box(map, &set(map, rows), a, b, hx, hy, mask).expect("finite input")
}

/// Asserts a move that ends at `end` (each coordinate within 1e-9) with the `blocked` flag.
#[track_caller]
fn assert_moved(what: &str, got: Slide, end: Vec2, blocked: bool) {
    match got {
        Slide::Moved { end: e, blocked: b } => {
            assert!(
                (e.x - end.x).abs() <= 1e-9 && (e.y - end.y).abs() <= 1e-9,
                "{what}: ends at {e:?} (expected {end:?}); {got:?}"
            );
            assert_eq!(b, blocked, "{what}: blocked; {got:?}");
        }
        _ => panic!("{what}: expected a move to {end:?} (blocked {blocked}), got {got:?}"),
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The exact reference: rationals, every solid, WALL-02b's expanded half-planes, projection off the contact normal

/// The faces of a solid as integer half-planes `nx * x + ny * y <= c` in local cell coordinates, WALL-02a's order.
fn reference_planes(template: Option<u8>) -> Vec<(i64, i64, i64)> {
    let mut p = vec![(-1, 0, 0), (0, -1, 0), (1, 0, 32), (0, 1, 32)];
    match template {
        None => {}
        Some(1) => p.extend([(0, -1, -12), (0, 1, 20)]),
        Some(2) => p.extend([(-1, 0, -12), (1, 0, 20)]),
        Some(3) => p.push((-1, -1, -12)),
        Some(4) => p.push((1, -1, 20)),
        Some(5) => p.push((1, 1, 52)),
        Some(6) => p.push((-1, 1, 20)),
        Some(7) => p.extend([(-1, 0, -12), (0, -1, -12), (1, 0, 20), (0, 1, 20)]),
        Some(id) => panic!("no template {id}"),
    }
    p
}

fn gcd(mut a: i128, mut b: i128) -> i128 {
    a = a.abs();
    b = b.abs();
    while b != 0 {
        (a, b) = (b, a % b);
    }
    a
}

/// An exact rational, reduced, with a positive denominator.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
struct Q(i128, i128);

impl Q {
    fn new(num: i128, den: i128) -> Self {
        assert!(den != 0);
        let g = gcd(num, den).max(1);
        let s = if den < 0 { -1 } else { 1 };
        Q(s * num / g, s * den / g)
    }
    fn int(x: i128) -> Self {
        Q(x, 1)
    }
    fn eighths(x: f64) -> Self {
        let d = x * 8.0;
        assert!(
            d == d.trunc() && d.abs() < 1e7,
            "{x} is not a small multiple of 1/8"
        );
        Q::new(d as i128, 8)
    }
    fn add(self, o: Q) -> Q {
        Q::new(self.0 * o.1 + o.0 * self.1, self.1 * o.1)
    }
    fn sub(self, o: Q) -> Q {
        Q::new(self.0 * o.1 - o.0 * self.1, self.1 * o.1)
    }
    fn mul(self, o: Q) -> Q {
        Q::new(self.0 * o.0, self.1 * o.1)
    }
    fn div(self, o: Q) -> Q {
        Q::new(self.0 * o.1, self.1 * o.0)
    }
    fn cmp(self, o: Q) -> Ordering {
        (self.0 * o.1).cmp(&(o.0 * self.1))
    }
    fn sign(self) -> Ordering {
        self.0.cmp(&0)
    }
    fn f64(self) -> f64 {
        self.0 as f64 / self.1 as f64
    }
}

/// One leg's exact first contact: penetrating (least cell), entering (t, cell, the face's integer normal, and whether
/// another solid's face with a different normal was entered at the same t) or free.
enum RefLeg {
    Free,
    Entering(Q, Option<u32>, (i128, i128), bool),
    Penetrating(Option<u32>),
}

/// A candidate entry: t, owner cell, face index and its integer normal.
type RefEntry = (Q, Option<u32>, u8, (i128, i128));

/// Every in-map solid blocking `mask` and every out-of-bounds cell within two cells of the map, WALL-02b's rule.
fn reference_leg(
    map: &TileMap,
    rows: &[(u32, u8)],
    p: (Q, Q),
    d: (Q, Q),
    h: (Q, Q),
    mask: u8,
) -> RefLeg {
    let mut pen: Option<Option<u32>> = None;
    let mut best: Option<RefEntry> = None;
    let mut tied_normals = false;
    for cy in -2..=i64::from(map.h) + 1 {
        for cx in -2..=i64::from(map.w) + 1 {
            let (cell, template) = match map.tile(cx, cy) {
                None => (None, None),
                Some(tile) => {
                    let index = (cy as u32) * map.w + cx as u32;
                    let template = rows.iter().find(|&&(c, _)| c == index).map(|&(_, id)| id);
                    let class = match template {
                        Some(1 | 2 | 7) => TILE_LOW,
                        Some(_) => TILE_WALL,
                        None => tile,
                    };
                    if class & mask == 0 {
                        continue;
                    }
                    (Some(index), template)
                }
            };
            let o = (Q::int(i128::from(cx) * 32), Q::int(i128::from(cy) * 32));
            let mut inside = true;
            let mut excluded = false;
            let mut lo: Option<(Q, usize)> = None;
            let mut hi: Option<Q> = None;
            let planes = reference_planes(template);
            for (i, &(nx, ny, c)) in planes.iter().enumerate() {
                let (nx, ny) = (i128::from(nx), i128::from(ny));
                let bound = Q::int(i128::from(c))
                    .add(h.0.mul(Q::int(nx.abs())))
                    .add(h.1.mul(Q::int(ny.abs())));
                let local = (p.0.sub(o.0), p.1.sub(o.1));
                let num = bound.sub(Q::int(nx).mul(local.0).add(Q::int(ny).mul(local.1)));
                let den = Q::int(nx).mul(d.0).add(Q::int(ny).mul(d.1));
                if num.sign() != Ordering::Greater {
                    inside = false;
                }
                match den.sign() {
                    Ordering::Equal => {
                        if num.sign() != Ordering::Greater {
                            excluded = true;
                        }
                    }
                    Ordering::Less => {
                        let t = num.div(den);
                        if lo.is_none_or(|(m, _)| t.cmp(m) == Ordering::Greater) {
                            lo = Some((t, i));
                        }
                    }
                    Ordering::Greater => {
                        let t = num.div(den);
                        if hi.is_none_or(|m| t.cmp(m) == Ordering::Less) {
                            hi = Some(t);
                        }
                    }
                }
            }
            if inside {
                if pen.is_none_or(|q| cell < q) {
                    pen = Some(cell);
                }
                continue;
            }
            if excluded {
                continue;
            }
            let Some((t, i)) = lo else { continue };
            let below_hi = hi.is_none_or(|m| t.cmp(m) == Ordering::Less);
            if t.sign() != Ordering::Less && t.cmp(Q::int(1)) == Ordering::Less && below_hi {
                let n = (i128::from(planes[i].0), i128::from(planes[i].1));
                let cand = (t, cell, i as u8, n);
                best = match best {
                    None => Some(cand),
                    Some(b) => match t.cmp(b.0) {
                        Ordering::Less => {
                            tied_normals = false;
                            Some(cand)
                        }
                        Ordering::Greater => Some(b),
                        Ordering::Equal => {
                            tied_normals |= cand.3 != b.3;
                            if (cell, cand.2) < (b.1, b.2) {
                                Some(cand)
                            } else {
                                Some(b)
                            }
                        }
                    },
                };
            }
        }
    }
    if let Some(cell) = pen {
        return RefLeg::Penetrating(cell);
    }
    match best {
        None => RefLeg::Free,
        Some((t, cell, _, n)) => RefLeg::Entering(t, cell, n, tied_normals),
    }
}

/// What the reference slide reports, with counts for the coverage floors.
#[derive(Debug)]
enum RefSlide {
    /// End, blocked, and whether a leg after the first was a knife-edge (below).
    Moved((Q, Q), bool, bool),
    Penetrating(Option<u32>),
}

#[derive(Default, Debug)]
struct Seen {
    free: usize,
    blocked: usize,
    penetrating: usize,
    /// Moves with 1, 2, 3 and 4 contacts.
    contacts: [usize; 5],
    /// Moves that met a diagonal face.
    diagonal: usize,
    /// Moves that met an out-of-bounds cell.
    out_of_bounds: usize,
    /// Moves whose remaining motion was projected to zero (stopped in a corner or head-on).
    stopped: usize,
    /// Moves that ran out of contacts with motion left.
    capped: usize,
    /// Moves where a leg after the first entered two solids' faces with different normals at the same exact t (a box
    /// corner arriving exactly at a hull vertex or a seam): f64 rounding of the earlier contact point decides which face
    /// production meets first, so only the properties are compared there.
    knife_edge: usize,
}

/// The slide (brief section 6): at most four contacts; each moves to the contact point, keeps `1 - t` of the remaining
/// motion and removes its component along the contact face's normal; a free leg finishes the move.
fn reference(
    map: &TileMap,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut Seen,
) -> RefSlide {
    let h = (Q::eighths(h.0), Q::eighths(h.1));
    let mut p = (Q::eighths(a.x), Q::eighths(a.y));
    let mut d = (Q::eighths(b.x).sub(p.0), Q::eighths(b.y).sub(p.1));
    let mut n_contacts = 0usize;
    let (mut diagonal, mut outside, mut knife_edge) = (false, false, false);
    loop {
        if n_contacts == 4 {
            seen.capped += 1;
            break;
        }
        match reference_leg(map, rows, p, d, h, mask) {
            RefLeg::Penetrating(cell) => {
                assert_eq!(n_contacts, 0, "reference: a leg started inside a solid");
                seen.penetrating += 1;
                return RefSlide::Penetrating(cell);
            }
            RefLeg::Free => {
                p = (p.0.add(d.0), p.1.add(d.1));
                break;
            }
            RefLeg::Entering(t, cell, (nx, ny), tied) => {
                knife_edge |= tied && n_contacts > 0;
                n_contacts += 1;
                diagonal |= nx != 0 && ny != 0;
                outside |= cell.is_none();
                p = (p.0.add(t.mul(d.0)), p.1.add(t.mul(d.1)));
                let rest = Q::int(1).sub(t);
                d = (d.0.mul(rest), d.1.mul(rest));
                let (nx, ny) = (Q::int(nx), Q::int(ny));
                let along = d.0.mul(nx).add(d.1.mul(ny)).div(nx.mul(nx).add(ny.mul(ny)));
                d = (d.0.sub(along.mul(nx)), d.1.sub(along.mul(ny)));
                if d.0.sign() == Ordering::Equal && d.1.sign() == Ordering::Equal {
                    seen.stopped += 1;
                    break;
                }
            }
        }
    }
    seen.contacts[n_contacts] += 1;
    if n_contacts == 0 {
        seen.free += 1;
    } else {
        seen.blocked += 1;
    }
    if diagonal {
        seen.diagonal += 1;
    }
    if outside {
        seen.out_of_bounds += 1;
    }
    if knife_edge {
        seen.knife_edge += 1;
    }
    RefSlide::Moved(p, n_contacts > 0, knife_edge)
}

/// Coordinates along one axis that put a box edge (half-extent `h`) on a grid line, a cut line (12, 20) or a bevel
/// vertex, the centre on them, and half a unit either side; inside `[lo, hi]`.
fn key_coordinates(cells: u32, h: f64, lo: f64, hi: f64) -> Vec<f64> {
    let mut out = vec![];
    for g in 0..=cells {
        for line in [0.0, 12.0, 16.0, 20.0] {
            let at = f64::from(g) * 32.0 + line;
            for shift in [0.0, h, -h, 6.0, -6.0, 10.0, -10.0] {
                for nudge in [0.0, 0.5, -0.5] {
                    let x = at + shift + nudge;
                    if x >= lo && x <= hi {
                        out.push(x);
                    }
                }
            }
        }
    }
    out.sort_by(f64::total_cmp);
    out.dedup();
    out
}

/// A small deterministic generator (SplitMix64) for picking cases.
struct Pick(u64);

impl Pick {
    fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_add(0x9e37_79b9_7f4a_7c15);
        let mut z = self.0;
        z = (z ^ (z >> 30)).wrapping_mul(0xbf58_476d_1ce4_e5b9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94d0_49bb_1331_11eb);
        z ^ (z >> 31)
    }
    fn of<T: Copy>(&mut self, xs: &[T]) -> T {
        xs[(self.next() % xs.len() as u64) as usize]
    }
}

fn dist(p: Vec2, q: Vec2) -> f64 {
    ((q.x - p.x) * (q.x - p.x) + (q.y - p.y) * (q.y - p.y)).sqrt()
}

fn extents() -> Vec<(f64, f64)> {
    vec![(10.0, 6.0), (6.0, 10.0), (0.5, 0.5), (15.5, 3.0)]
}

fn masks() -> [u8; 5] {
    [MASK_MOVE, MASK_MELEE, MASK_SIGHT, TILE_LOW, 0]
}

// ---------------------------------------------------------------------------------------------------------------------
// Named cases (absolute coordinates, owner (3,3) at (96,96); the 10 x 6 foot box)

#[test]
fn free_moves_are_unchanged_and_blocked_is_the_first_contact() {
    let floor = floor_map();
    let m = MASK_MOVE;
    for (a, b) in [
        (v(100.5, 100.25), v(130.75, 80.125)),
        (v(112.0, 112.0), v(112.0, 112.0)),
        (v(42.0, 38.0), v(182.0, 186.0)),
    ] {
        assert_eq!(
            slide(&floor, &[], a, b, m),
            Slide::Moved {
                end: b,
                blocked: false
            },
            "{a:?} -> {b:?}: a free move ends exactly at its target"
        );
    }
    // Sliding along a face from touching (tangent the whole way) is free: it neither stops nor is blocked.
    let rail = rail_map();
    assert_eq!(
        slide(&rail, &[(24, 1)], v(100.0, 102.0), v(124.0, 102.0), m),
        Slide::Moved {
            end: v(124.0, 102.0),
            blocked: false
        }
    );
    // A penetrating start does not move (recovery is not this function's).
    assert_eq!(
        slide(&rail, &[(24, 1)], v(112.0, 104.0), v(112.0, 60.0), m),
        Slide::Penetrating { cell: Some(24) }
    );
}

#[test]
fn slides_along_a_rail_and_a_bevel_and_stops_in_a_concave_corner() {
    let m = MASK_MOVE;
    // Along the horizontal rail: south-east from local (16,0) to (28,12); the box meets the rail's top at local y 6
    // halfway, and the eastward half remains.
    let rail = rail_map();
    assert_moved(
        "along the rail",
        slide(&rail, &[(24, 1)], v(112.0, 96.0), v(124.0, 108.0), m),
        v(124.0, 102.0),
        true,
    );
    // The same move against the vertical rail meets its west face (local x 2) and slides south.
    assert_moved(
        "along the vertical rail",
        slide(&rail, &[(24, 2)], v(92.0, 96.0), v(104.0, 108.0), m),
        v(98.0, 108.0),
        true,
    );
    // Into the NW bevel's diagonal: eastbound at local y -2 the box meets the cut's hull x + y = -4 at local x -2
    // (t 3/4); the last 6 east become 3 east and 3 north along the diagonal.
    let bevel = bevel_map();
    assert_moved(
        "into the bevel's diagonal",
        slide(&bevel, &[(24, 3)], v(76.0, 94.0), v(100.0, 94.0), m),
        v(97.0, 91.0),
        true,
    );
    // Head-on into the diagonal: nothing remains along the face.
    assert_moved(
        "head-on into the diagonal",
        slide(&bevel, &[(24, 3)], v(84.0, 84.0), v(100.0, 100.0), m),
        v(94.0, 94.0),
        true,
    );
    // An inexact contact: on the 8 x 8 map the box meets the NW bevel of cell 18 at t = 31/371, slides north-east
    // along its diagonal and stops in the corner it makes with the north border (x 91, y 38). A leg swept to a
    // recomputed endpoint `p + d` is no longer exactly parallel to the diagonal and re-enters it at t 0 until the cap.
    let mixed = mixed_map();
    assert_moved(
        "along the bevel from an inexact contact",
        slide(
            &mixed,
            &mixed_rows(),
            v(46.0, 62.5),
            v(176.0, 118.0),
            MASK_MELEE,
        ),
        v(91.0, 38.0),
        true,
    );
    // The concave corner (96,96) between walls 17 (north) and 23 (west), approached from the south-east: the box meets
    // 23's east face at x 106, slides north and stops on 17's south face at y 102.
    let corner = corner_map();
    assert_moved(
        "into the concave corner",
        slide(&corner, &[], v(116.0, 116.0), v(96.0, 96.0), m),
        v(106.0, 102.0),
        true,
    );
    // The same corner along a wall: north along 23's face from touching, the box stops on 17.
    assert_moved(
        "up the wall into the corner",
        slide(&corner, &[], v(106.0, 120.0), v(106.0, 90.0), m),
        v(106.0, 102.0),
        true,
    );
}

#[test]
fn slides_along_the_map_edge_and_stops_in_its_corner() {
    let floor = floor_map();
    for mask in [MASK_MOVE, TILE_LOW] {
        // The border is a whole WALL cell for MASK_MOVE (face 2 at x 32 + 10) and the outside cells under TILE_LOW
        // (face 2 at x 10): any face of an outside cell is the map edge.
        let wall = if mask == MASK_MOVE { 32.0 } else { 0.0 };
        assert_moved(
            &format!("along the west edge, mask {mask}"),
            slide(&floor, &[], v(wall + 30.0, 100.0), v(wall, 90.0), mask),
            v(wall + 10.0, 90.0),
            true,
        );
        assert_moved(
            &format!("into the north-west corner, mask {mask}"),
            slide(
                &floor,
                &[],
                v(wall + 30.0, wall + 30.0),
                v(wall, wall),
                mask,
            ),
            v(wall + 10.0, wall + 6.0),
            true,
        );
    }
}

/// One face per contact, at a seam: two collinear whole wall cells (the north border, cells 2 and 3, seam x 96). A box
/// arriving from the south-east exactly at the seam vertex of their hulls (106, 38) enters cell 2's corner and cell 3's
/// side at one t; the tie goes to the lower cell, whose reported face is its east side (normal (1,0)), a seam inside the
/// wall. The slide removes x, meets cell 3 at t 0, removes y and stops, instead of sliding west along the wall. The same
/// arrival from the south-west only touches cell 2 and slides east. Pinned as the rule gives it; flagged to the owner
/// (a seam-aware contact belongs to the wiring packet).
#[test]
fn one_face_per_contact_stops_a_box_arriving_exactly_at_a_seam() {
    let floor = floor_map();
    let m = MASK_MOVE;
    let (hx, hy) = foot();
    assert_eq!(
        first_contact(
            &floor,
            &set(&floor, &[]),
            v(126.0, 58.0),
            v(96.0, 28.0),
            hx,
            hy,
            m
        )
        .map(|c| match c {
            BodyContact::Entering { cell, feature, .. } => Some((cell, feature.index)),
            _ => None,
        }),
        Ok(Some((Some(2), 2))),
        "the seam tie goes to cell 2's east face"
    );
    assert_moved(
        "from the south-east: stops at the seam",
        slide(&floor, &[], v(126.0, 58.0), v(96.0, 28.0), m),
        v(106.0, 38.0),
        true,
    );
    assert_moved(
        "from the south-west: slides east",
        slide(&floor, &[], v(86.0, 58.0), v(116.0, 28.0), m),
        v(116.0, 38.0),
        true,
    );
}

#[test]
fn nonfinite_and_bad_extents_are_refused_and_huge_input_terminates() {
    let map = rail_map();
    let d = set(&map, &[(24, 1)]);
    let m = MASK_MOVE;
    let ok = [112.5, 90.5, 112.5, 140.5, 10.0, 6.0];
    for bad in [f64::NAN, f64::INFINITY, f64::NEG_INFINITY] {
        for i in 0..6 {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                slide_box(&map, &d, v(x[0], x[1]), v(x[2], x[3]), x[4], x[5], m),
                Err(BodyError::NonFinite),
                "argument {i} = {bad}"
            );
        }
    }
    for bad in [0.0, -0.0, -1.0] {
        for i in [4, 5] {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                slide_box(&map, &d, v(x[0], x[1]), v(x[2], x[3]), x[4], x[5], m),
                Err(BodyError::Extent),
                "extent {i} = {bad}"
            );
        }
    }
    let start = v(112.5, 90.5);
    for b in [
        v(1e300, 1e300),
        v(f64::MAX, -f64::MAX),
        v(-1e300, 90.5),
        v(112.5, 1e300),
    ] {
        match slide_box(&map, &d, start, b, 10.0, 6.0, m) {
            Ok(Slide::Moved { end, blocked }) => {
                assert!(blocked, "{start:?} -> {b:?}: blocked");
                assert_eq!(
                    box_clear(&map, &d, end, 10.0, 6.0, m),
                    Ok(true),
                    "{start:?} -> {b:?}: the end {end:?} is clear"
                );
            }
            got => panic!("{start:?} -> {b:?}: expected a blocked move, got {got:?}"),
        }
    }
    assert_eq!(
        slide_box(&map, &d, v(-1e300, 5.0), v(5.0, 5.0), 10.0, 6.0, m),
        Ok(Slide::Penetrating { cell: None })
    );
}

// ---------------------------------------------------------------------------------------------------------------------
// The sweep

/// The exact reference slide on every move of a deterministic sweep over the 8 x 8 map with every template, four box
/// sizes and five masks; and the properties that hold whatever the arithmetic: the end is clear, a free move is
/// unchanged, `blocked` is the first leg's verdict, the end is no farther than the move's length.
#[test]
fn the_exact_reference_slide_agrees_on_every_move() {
    let map = mixed_map();
    let rows = mixed_rows();
    let d = set(&map, &rows);
    let mut seen = Seen::default();
    let mut pick = Pick(0x0057_414c_4c30_3264);
    let mut failures = vec![];
    let mut n = 0usize;
    for &h in &extents() {
        let xs = key_coordinates(map.w, h.0, -30.0, 286.0);
        let ys = key_coordinates(map.h, h.1, -30.0, 286.0);
        for _ in 0..15_000 {
            let a = v(pick.of(&xs), pick.of(&ys));
            let b = match pick.next() % 10 {
                0..=2 => {
                    let s = pick.of(&[4.0, 8.0, 16.0, 24.5, 32.0, 48.0]);
                    v(
                        a.x + s * pick.of(&[1.0, -1.0]),
                        a.y + s * pick.of(&[1.0, -1.0]),
                    )
                }
                3..=5 => {
                    let s = pick.of(&[8.0, 16.0, 24.5, 32.0, 48.0, 64.0]);
                    let k = pick.of(&[0.5, 1.0, 2.0, 3.0]);
                    v(
                        a.x + s * pick.of(&[1.0, -1.0]),
                        a.y + s * k * pick.of(&[1.0, -1.0]),
                    )
                }
                _ => v(pick.of(&xs), pick.of(&ys)),
            };
            if b.x.max(b.y) > 286.0 || b.x.min(b.y) < -30.0 {
                continue;
            }
            let mask = masks()[(pick.next() % 5) as usize];
            n += 1;
            let got = match slide_box(&map, &d, a, b, h.0, h.1, mask) {
                Ok(got) => got,
                Err(e) => {
                    failures.push(format!("{a:?} -> {b:?} {h:?} mask {mask}: refused {e:?}"));
                    continue;
                }
            };
            let first = first_contact(&map, &d, a, b, h.0, h.1, mask).expect("finite");
            let want = reference(&map, &rows, a, b, h, mask, &mut seen);
            let ok = match (&got, &want) {
                (Slide::Penetrating { cell }, RefSlide::Penetrating(w)) => cell == w,
                (Slide::Moved { end, blocked }, RefSlide::Moved(p, wb, knife_edge)) => {
                    (*knife_edge
                        || (end.x - p.0.f64()).abs() <= 1e-9 && (end.y - p.1.f64()).abs() <= 1e-9)
                        && blocked == wb
                        && *blocked == matches!(first, BodyContact::Entering { .. })
                        && (*blocked || *end == b)
                        && box_clear(&map, &d, *end, h.0, h.1, mask) == Ok(true)
                        && dist(a, *end) <= dist(a, b) + 1e-9
                }
                _ => false,
            };
            if !ok {
                failures.push(format!(
                    "{a:?} -> {b:?} half-extents {h:?} mask {mask}: got {got:?}, reference {want:?}, first leg {first:?}"
                ));
            }
        }
    }
    assert!(
        failures.is_empty(),
        "{} of {n} moves disagree; first 10:\n{}",
        failures.len(),
        failures
            .iter()
            .take(10)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
    // Coverage floors: what the sweep reached (measured with the throwaway: free 11 583, blocked 11 611, penetrating
    // 31 429, one contact 8 782, two 2 750, three 9, capped at four 70, diagonal 306, out of bounds 3 321, stopped 2 733,
    // knife-edges 14 of 54 623 moves).
    assert!(seen.free > 5_000, "{seen:?}");
    assert!(seen.blocked > 5_000, "{seen:?}");
    assert!(seen.penetrating > 10_000, "{seen:?}");
    assert!(seen.contacts[2] > 1_000, "{seen:?}");
    assert!(seen.contacts[3] > 4, "{seen:?}");
    assert!(seen.capped > 30, "{seen:?}");
    assert!(seen.diagonal > 150, "{seen:?}");
    assert!(seen.out_of_bounds > 1_500, "{seen:?}");
    assert!(seen.stopped > 1_300, "{seen:?}");
    assert!(seen.knife_edge * 1_000 < n, "{n} moves: {seen:?}");
}
