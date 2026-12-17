//! WALL-02b oracle: axis-aligned box bodies against per-cell detail shapes (docs/backlog/packets/WALL-02b.md).
//!
//! References, each independent of the production traversal:
//! - the existing whole-tile `geometry::box_clear` (an empty table keeps its answer at every point, grid lines included)
//!   and `geometry::segment_box_clear` (on whole tiles the exact sweep never blocks where it passes);
//! - an exhaustive exact reference in this file: every solid of a tiny map and every out-of-bounds cell around it, each
//!   expanded by the box as integer half-planes and clipped in exact rational arithmetic, on moves that start, end and
//!   slide on grid lines, faces and hull vertices;
//! - hand-derived named cases: the planning file's box segments, the study's post and sealed rail, and the edge cases of
//!   the brief (touching, sliding, vertex grazes, penetration, ties, out of bounds, refusals, huge input).
//!
//! Maps are built as in WALL-01 and WALL-02a. No `const` here (the content audit).
use super::detail::{box_clear, first_contact, BodyContact, BodyError, DetailSet};
use crate::{
    geometry,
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

/// 7 x 7, owner cell 24 = (3,3), world origin (96,96), LOW with fence terrain (`plain_low`, `rail_*`).
fn rail_map() -> TileMap {
    admitted(7, &[(24, TILE_LOW, 2)])
}

/// 7 x 7, owner cell 24 an interior WALL with terrain 0 (`bank_*`).
fn bevel_map() -> TileMap {
    admitted(7, &[(24, TILE_WALL, 0)])
}

/// 7 x 7, every interior cell FLOOR (`post_test_only`).
fn floor_map() -> TileMap {
    admitted(7, &[])
}

/// 7 x 7, interior row 3 all LOW fence (`sealed` with the horizontal rail on 24, `opened` without cell 24).
fn sealed_map() -> TileMap {
    admitted(
        7,
        &[
            (22, TILE_LOW, 2),
            (23, TILE_LOW, 2),
            (24, TILE_LOW, 2),
            (25, TILE_LOW, 2),
            (26, TILE_LOW, 2),
        ],
    )
}

/// 7 x 7, cells 17 = (3,2) and 23 = (2,3) interior WALLs: the two orthogonal neighbours of corner (96,96).
fn corner_map() -> TileMap {
    admitted(7, &[(17, TILE_WALL, 0), (23, TILE_WALL, 0)])
}

/// 8 x 8 with every template, whole WALL and whole LOW cells (the WALL-02a sweep map):
///
/// ```text
///   x 0 1 2 3 4 5 6 7
/// y 0 # # # # # # # #
///   1 # . . . . . . #
///   2 # . 3 # 4 . = #      3..6 bevels on WALL, # whole WALL, = whole LOW (fence)
///   3 # . 2 7 2 . . #      2 vertical rail, 7 post on FLOOR
///   4 # . 6 1 5 . . #      1 horizontal rail
///   5 # 1 1 . # 3 . #
///   6 # . . . . . . #
///   7 # # # # # # # #
/// ```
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

fn r2() -> f64 {
    std::f64::consts::FRAC_1_SQRT_2
}

/// The caller's foot box (`archetype::FOOT`).
fn foot() -> (f64, f64) {
    (10.0, 6.0)
}

fn sweep(map: &TileMap, rows: &[(u32, u8)], a: Vec2, b: Vec2, mask: u8) -> BodyContact {
    let (hx, hy) = foot();
    first_contact(map, &set(map, rows), a, b, hx, hy, mask).expect("finite input")
}

/// Asserts an entry: `t` within 1e-12, the owner cell, the feature index and its outward unit normal (1e-12).
#[track_caller]
fn assert_entering(what: &str, got: BodyContact, t: f64, cell: Option<u32>, f: (u8, f64, f64)) {
    match got {
        BodyContact::Entering {
            t: gt,
            cell: gc,
            feature,
        } => {
            assert!(
                (gt - t).abs() <= 1e-12,
                "{what}: t = {gt} (expected {t}); {got:?}"
            );
            assert_eq!(gc, cell, "{what}: owner cell; {got:?}");
            assert_eq!(feature.index, f.0, "{what}: feature index; {got:?}");
            assert!(
                (feature.normal.x - f.1).abs() <= 1e-12 && (feature.normal.y - f.2).abs() <= 1e-12,
                "{what}: outward unit normal ({}, {}); {got:?}",
                f.1,
                f.2
            );
        }
        _ => panic!(
            "{what}: expected entering at t = {t} in cell {cell:?} through face {f:?}, got {got:?}"
        ),
    }
}

#[track_caller]
fn assert_free(what: &str, got: BodyContact) {
    assert_eq!(got, BodyContact::Free, "{what}");
}

#[track_caller]
fn assert_penetrating(what: &str, got: BodyContact, cell: Option<u32>) {
    assert_eq!(got, BodyContact::Penetrating { cell }, "{what}");
}

// ---------------------------------------------------------------------------------------------------------------------
// The exact reference (independent of production: every cell, no traversal, no f64 decision)

/// The faces of a solid as integer half-planes `nx * x + ny * y <= c` in local cell coordinates, in WALL-02a's fixed
/// order: the cell square's west, north, east, south sides (0..=3), then the template's own cuts (4..).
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

/// An exact rational with a positive denominator.
#[derive(Clone, Copy, Debug)]
struct Rat(i128, i128);

impl Rat {
    fn new(num: i128, den: i128) -> Self {
        assert!(den != 0);
        if den < 0 {
            Rat(-num, -den)
        } else {
            Rat(num, den)
        }
    }
    fn cmp(self, o: Rat) -> Ordering {
        (self.0 * o.1).cmp(&(o.0 * self.1))
    }
    fn f64(self) -> f64 {
        self.0 as f64 / self.1 as f64
    }
}

/// What the reference reports.
#[derive(Clone, Copy, Debug)]
enum RefBody {
    Free,
    /// Exact t, owner cell, feature index and its integer normal.
    Entering(Rat, Option<u32>, u8, (i64, i64)),
    Penetrating(Option<u32>),
}

/// One solid's verdict against the box moving from `a2` by `d2` (all coordinates doubled, so exact integers), with the
/// solid's local origin at `o2` and the box half-extents `h2` (doubled).
enum RefClip {
    /// The box at the start overlaps the solid's interior.
    Inside,
    /// The box's interior enters the solid's interior at t through this face (lowest index among the faces entered
    /// at t; the flag says whether another face tied), and stays inside over an interval.
    Enters(Rat, usize, bool),
    /// The closed box touches the closed solid somewhere on the move, and never enters its interior.
    Touches,
    Misses,
}

fn reference_clip(
    planes: &[(i64, i64, i64)],
    a2: (i64, i64),
    d2: (i64, i64),
    o2: (i64, i64),
    h2: (i64, i64),
) -> RefClip {
    let (ax, ay) = (i128::from(a2.0 - o2.0), i128::from(a2.1 - o2.1));
    let (dx, dy) = (i128::from(d2.0), i128::from(d2.1));
    let mut inside = true;
    // The open hull: strict inequalities, the interval (lo, hi). The closed hull: lo_c..=hi_c.
    let mut lo: Option<(Rat, usize)> = None;
    let mut tied = false;
    let mut hi: Option<Rat> = None;
    let mut open_possible = true;
    let mut closed_possible = true;
    for (i, &(nx, ny, c)) in planes.iter().enumerate() {
        let (nx, ny, c) = (i128::from(nx), i128::from(ny), i128::from(c));
        // Minkowski expansion by the box: n . p <= c + hx |nx| + hy |ny|.
        let bound = 2 * c + i128::from(h2.0) * nx.abs() + i128::from(h2.1) * ny.abs();
        let num = bound - (nx * ax + ny * ay);
        let den = nx * dx + ny * dy;
        if num <= 0 {
            inside = false;
        }
        if den == 0 {
            if num <= 0 {
                open_possible = false;
            }
            if num < 0 {
                closed_possible = false;
            }
            continue;
        }
        let t = Rat::new(num, den);
        if den < 0 {
            match lo.map(|(m, _)| t.cmp(m)) {
                None | Some(Ordering::Greater) => {
                    lo = Some((t, i));
                    tied = false;
                }
                Some(Ordering::Equal) => tied = true,
                Some(Ordering::Less) => {}
            }
        } else if hi.is_none_or(|m| t.cmp(m) == Ordering::Less) {
            hi = Some(t);
        }
    }
    if inside {
        return RefClip::Inside;
    }
    let (zero, one) = (Rat(0, 1), Rat(1, 1));
    if open_possible {
        if let Some((l, i)) = lo {
            let below_hi = hi.is_none_or(|h| l.cmp(h) == Ordering::Less);
            if l.cmp(zero) != Ordering::Less && l.cmp(one) == Ordering::Less && below_hi {
                return RefClip::Enters(l, i, tied);
            }
        }
    }
    if closed_possible {
        // The closed interval clipped to [0, 1].
        let l = lo.map_or(zero, |(l, _)| {
            if l.cmp(zero) == Ordering::Less {
                zero
            } else {
                l
            }
        });
        let h = hi.map_or(one, |h| {
            if h.cmp(one) == Ordering::Greater {
                one
            } else {
                h
            }
        });
        if l.cmp(h) != Ordering::Greater {
            return RefClip::Touches;
        }
    }
    RefClip::Misses
}

/// A candidate entry: t, owner cell, feature index, its integer normal, the solid's kind (as in `Seen::faces`) and
/// whether another face of the same solid tied at t.
type RefEntry = (Rat, Option<u32>, u8, (i64, i64), u8, bool);

/// Counts of what the reference saw, for the coverage floors.
#[derive(Default, Debug)]
struct Seen {
    /// (template id or 0 for a whole square or 8 for out of bounds, face index) entered as the winning contact.
    faces: std::collections::BTreeSet<(u8, u8)>,
    entering: usize,
    entering_at_zero: usize,
    penetrating: usize,
    free: usize,
    free_touching: usize,
    out_of_bounds: usize,
    /// Winning entries tied at their t with another cell (out of bounds against out of bounds not counted).
    cell_ties: usize,
    /// Winning entries whose face tied with another face of the same solid.
    face_ties: usize,
    zero_length: usize,
}

fn doubled(x: f64) -> i64 {
    let d = x * 2.0;
    assert!(
        d == d.trunc() && d.abs() < 1e6,
        "{x} is not a small multiple of 0.5"
    );
    d as i64
}

/// Every in-map solid that blocks `mask` and every out-of-bounds cell within two cells of the map (enough for the
/// points and extents used here: |coordinate outside the map| + half-extent < 64), each clipped exactly; the earliest
/// contact by (t, owner cell with out of bounds first, feature index); penetration first, least cell.
fn reference(
    map: &TileMap,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut Seen,
) -> RefBody {
    let a2 = (doubled(a.x), doubled(a.y));
    let d2 = (doubled(b.x) - a2.0, doubled(b.y) - a2.1);
    let h2 = (doubled(h.0), doubled(h.1));
    for p in [a, b] {
        for (x, n) in [(p.x, map.w), (p.y, map.h)] {
            assert!(
                x - h.0.max(h.1) > -64.0 && x + h.0.max(h.1) < f64::from(n) * 32.0 + 64.0,
                "reference window too small for {p:?}"
            );
        }
    }
    let mut pen: Option<Option<u32>> = None;
    let mut best: Option<RefEntry> = None;
    let mut touching = false;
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
            let planes = reference_planes(template);
            match reference_clip(&planes, a2, d2, (cx * 64, cy * 64), h2) {
                RefClip::Inside => {
                    if pen.is_none_or(|p| cell < p) {
                        pen = Some(cell);
                    }
                }
                RefClip::Enters(t, i, tied) => {
                    let kind = if cell.is_none() {
                        8
                    } else {
                        template.unwrap_or(0)
                    };
                    let cand = (t, cell, i as u8, (planes[i].0, planes[i].1), kind, tied);
                    best = match best {
                        None => Some(cand),
                        Some(bst) => match t.cmp(bst.0) {
                            Ordering::Less => Some(cand),
                            Ordering::Greater => Some(bst),
                            Ordering::Equal => {
                                if cell.is_some() || bst.1.is_some() {
                                    seen.cell_ties += 1;
                                }
                                if (cell, cand.2) < (bst.1, bst.2) {
                                    Some(cand)
                                } else {
                                    Some(bst)
                                }
                            }
                        },
                    };
                }
                RefClip::Touches => touching = true,
                RefClip::Misses => {}
            }
        }
    }
    if d2 == (0, 0) {
        seen.zero_length += 1;
    }
    if let Some(cell) = pen {
        seen.penetrating += 1;
        return RefBody::Penetrating(cell);
    }
    match best {
        None => {
            seen.free += 1;
            if touching {
                seen.free_touching += 1;
            }
            RefBody::Free
        }
        Some((t, cell, i, n, kind, tied)) => {
            seen.entering += 1;
            if tied {
                seen.face_ties += 1;
            }
            if t.0 == 0 {
                seen.entering_at_zero += 1;
            }
            if cell.is_none() {
                seen.out_of_bounds += 1;
            }
            seen.faces.insert((kind, i));
            RefBody::Entering(t, cell, i, n)
        }
    }
}

/// Production against the reference on one move; `None` when they agree.
#[allow(clippy::too_many_arguments)]
fn disagreement(
    map: &TileMap,
    details: &DetailSet,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut Seen,
) -> Option<String> {
    let got = match first_contact(map, details, a, b, h.0, h.1, mask) {
        Ok(got) => got,
        Err(e) => return Some(format!("{a:?} -> {b:?} {h:?} mask {mask}: refused {e:?}")),
    };
    let want = reference(map, rows, a, b, h, mask, seen);
    let same = match (got, want) {
        (BodyContact::Free, RefBody::Free) => true,
        (BodyContact::Penetrating { cell }, RefBody::Penetrating(w)) => cell == w,
        (BodyContact::Entering { t, cell, feature }, RefBody::Entering(wt, wc, wi, (nx, ny))) => {
            let len = ((nx * nx + ny * ny) as f64).sqrt();
            (t - wt.f64()).abs() <= 1e-12
                && cell == wc
                && feature.index == wi
                && (feature.normal.x - nx as f64 / len).abs() <= 1e-12
                && (feature.normal.y - ny as f64 / len).abs() <= 1e-12
        }
        _ => false,
    };
    (!same).then(|| {
        format!("{a:?} -> {b:?} half-extents {h:?} mask {mask}: got {got:?}, reference {want:?}")
    })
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

fn extents() -> Vec<(f64, f64)> {
    vec![
        (10.0, 6.0),
        (6.0, 10.0),
        (0.5, 0.5),
        (15.5, 3.0),
        (16.0, 16.0),
        (24.0, 4.5),
    ]
}

fn masks() -> [u8; 5] {
    [MASK_MOVE, MASK_MELEE, MASK_SIGHT, TILE_LOW, 0]
}

// ---------------------------------------------------------------------------------------------------------------------
// The planning file's box segments (absolute coordinates, owner (3,3) at (96,96)), the study's post and sealed rail

#[test]
fn the_planning_box_segments_and_the_studys_post_and_sealed_rail() {
    let (low, rail) = (rail_map(), rail_map());
    let (bevel, floor) = (bevel_map(), floor_map());
    let h_rail = [(24, 1)];
    let v_rail = [(24, 2)];
    let post = [(24, 7)];
    let m = MASK_MOVE;

    // P01: the whole LOW square is entered through its north side when the box's south edge reaches y 96.
    assert_entering(
        "P01 whole LOW",
        sweep(&low, &[], v(112.0, 80.0), v(112.0, 144.0), m),
        0.15625,
        Some(24),
        (1, 0.0, -1.0),
    );
    // P02, P03: the horizontal rail keeps 12 <= y <= 20: entered at y 102 southbound (face 4), 122 northbound (face 5).
    assert_entering(
        "P02 rail southbound",
        sweep(&rail, &h_rail, v(112.0, 80.0), v(112.0, 144.0), m),
        0.34375,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_entering(
        "P03 rail northbound",
        sweep(&rail, &h_rail, v(112.0, 144.0), v(112.0, 80.0), m),
        0.34375,
        Some(24),
        (5, 0.0, 1.0),
    );
    // P04, P05: the vertical rail, against the box's wider x half-extent: x 98 eastbound, 126 westbound.
    assert_entering(
        "P04 vertical rail eastbound",
        sweep(&rail, &v_rail, v(80.0, 112.0), v(144.0, 112.0), m),
        0.28125,
        Some(24),
        (4, -1.0, 0.0),
    );
    assert_entering(
        "P05 vertical rail westbound",
        sweep(&rail, &v_rail, v(144.0, 112.0), v(80.0, 112.0), m),
        0.28125,
        Some(24),
        (5, 1.0, 0.0),
    );
    // P06: starting in contact and leaving is free. P07: finishing in contact is free.
    assert_free(
        "P06 leaving from contact",
        sweep(&rail, &h_rail, v(112.0, 102.0), v(112.0, 97.0), m),
    );
    assert_free(
        "P07 finishing in contact",
        sweep(&rail, &h_rail, v(112.0, 97.0), v(112.0, 102.0), m),
    );
    // P08: entering from contact is t 0, through the face it was touching.
    assert_entering(
        "P08 entering from contact",
        sweep(&rail, &h_rail, v(112.0, 102.0), v(112.0, 103.0), m),
        0.0,
        Some(24),
        (4, 0.0, -1.0),
    );
    // P09: sliding along the rail's expanded face is free.
    assert_free(
        "P09 sliding along the rail",
        sweep(&rail, &h_rail, v(100.0, 102.0), v(124.0, 102.0), m),
    );
    // P10, P21: a short move that ends inside.
    assert_entering(
        "P10",
        sweep(&rail, &h_rail, v(112.0, 101.0), v(112.0, 102.5), m),
        2.0 / 3.0,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_entering(
        "P21",
        sweep(&rail, &h_rail, v(112.0, 100.0), v(112.0, 104.0), m),
        0.5,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_free(
        "P22 moving away",
        sweep(&rail, &h_rail, v(112.0, 100.0), v(112.0, 80.0), m),
    );
    assert_entering(
        "P23",
        sweep(&rail, &v_rail, v(97.0, 112.0), v(101.0, 112.0), m),
        0.25,
        Some(24),
        (4, -1.0, 0.0),
    );
    // P42, P45: the NW bevel x + y >= 12 expanded by the box is x + y > -4 locally; eastbound at local y 4 and 0 the
    // box centre stops at local x -8 (world 88) and -4 (world 92), on the cut face.
    assert_entering(
        "P42 NW bevel at local y 4",
        sweep(&bevel, &[(24, 3)], v(80.0, 100.0), v(144.0, 100.0), m),
        0.125,
        Some(24),
        (4, -r2(), -r2()),
    );
    assert_entering(
        "P45 NW bevel at local y 0",
        sweep(&bevel, &[(24, 3)], v(80.0, 96.0), v(144.0, 96.0), m),
        0.1875,
        Some(24),
        (4, -r2(), -r2()),
    );
    // P46-P58: the post [108,116]^2 crossed southbound. The box (hx 10) overlaps it only for 98 < x < 126; a box
    // tangent at x 98 or 126 slides past. Entered through the post's north cut (face 5) at y 102.
    for x in [95.0, 96.0, 97.0, 98.0, 126.0, 127.0, 128.0, 129.0] {
        assert_free(
            &format!("post missed at x {x}"),
            sweep(&floor, &post, v(x, 80.0), v(x, 144.0), m),
        );
    }
    for x in [99.0, 106.5, 112.0, 117.5, 125.0] {
        assert_entering(
            &format!("post met at x {x}"),
            sweep(&floor, &post, v(x, 80.0), v(x, 144.0), m),
            0.34375,
            Some(24),
            (5, 0.0, -1.0),
        );
    }
    // The study's post (section 14): at local x 10.5 the existing three-ray box sweep passes (the post sits between
    // its rays and on FLOOR), yet the box first touches at local y 6.
    assert!(geometry::segment_box_clear(
        &floor,
        v(106.5, 80.0),
        v(106.5, 144.0),
        10.0,
        6.0,
        m
    ));
    // The Warren cut (study section 14): the ray (-14,22) -> (22,-14) local clears the NW cut, a box along it does
    // not. The centre path keeps x + y = 8, inside the expanded cut x + y > -4, so the box enters through the cell's
    // west side (local x -10) at t 4 / 36.
    assert_entering(
        "Warren box along the cleared ray",
        sweep(&bevel, &[(24, 3)], v(82.0, 118.0), v(118.0, 82.0), m),
        4.0 / 36.0,
        Some(24),
        (0, -1.0, 0.0),
    );

    // The sealed rail (study section 14): box centres local (16,4) and (16,28) are legal, direct travel enters the
    // rail at local y 6, and with the owner opened the segment clears.
    let sealed = sealed_map();
    let rows = [(24, 1)];
    let d = set(&sealed, &rows);
    let (hx, hy) = foot();
    for p in [v(112.0, 100.0), v(112.0, 124.0)] {
        assert_eq!(
            box_clear(&sealed, &d, p, hx, hy, m),
            Ok(true),
            "sealed: {p:?} is legal"
        );
    }
    assert_entering(
        "sealed: direct travel",
        sweep(&sealed, &rows, v(112.0, 100.0), v(112.0, 124.0), m),
        2.0 / 24.0,
        Some(24),
        (4, 0.0, -1.0),
    );
    let opened = admitted(
        7,
        &[
            (22, TILE_LOW, 2),
            (23, TILE_LOW, 2),
            (25, TILE_LOW, 2),
            (26, TILE_LOW, 2),
        ],
    );
    assert_free(
        "opened: direct travel",
        sweep(&opened, &[], v(112.0, 100.0), v(112.0, 124.0), m),
    );
}

#[test]
fn touching_and_sliding_are_free_and_only_an_interval_inside_blocks() {
    let m = MASK_MOVE;
    // A box sliding along the north border wall (its top edge on y 32) is free; half a unit higher it overlaps the
    // border's cells 1 and 2, and the least owner is reported.
    let floor = floor_map();
    assert_free(
        "sliding along the border",
        sweep(&floor, &[], v(44.0, 38.0), v(180.0, 38.0), m),
    );
    assert_penetrating(
        "half a unit into the border",
        sweep(&floor, &[], v(44.0, 37.5), v(180.0, 37.5), m),
        Some(1),
    );
    // A vertex graze: the post's hull is 2 < x < 30, 6 < y < 26 locally; a centre path through its corner (2,6) along
    // (1,-1) never enters it. Half a unit further east it enters through face 4 (x >= 12) at t 7.5 / 16.
    let post = [(24, 7)];
    assert_free(
        "post hull vertex graze",
        sweep(&floor, &post, v(90.0, 110.0), v(106.0, 94.0), m),
    );
    assert_entering(
        "post hull corner clipped",
        sweep(&floor, &post, v(90.5, 110.0), v(106.5, 94.0), m),
        7.5 / 16.0,
        Some(24),
        (4, -1.0, 0.0),
    );
    // Sliding along the NW bevel's expanded face x + y = -4 (local) is free; half a unit inside is penetration.
    let bevel = bevel_map();
    assert_free(
        "sliding along the expanded bevel",
        sweep(&bevel, &[(24, 3)], v(88.0, 100.0), v(97.0, 91.0), m),
    );
    assert_penetrating(
        "half a unit inside the expanded bevel",
        sweep(&bevel, &[(24, 3)], v(88.5, 100.0), v(97.5, 91.0), m),
        Some(24),
    );
    // The rail's released shoulder (sealed map: whole LOW at 23 and 25, the rail on 24): the box (20 wide) fits the
    // 32-unit gap above the rail exactly, tangent to both neighbours, and may finish touching the rail.
    let sealed = sealed_map();
    let rows = [(24, 1)];
    assert_free(
        "shoulder: tangent to both neighbours",
        sweep(&sealed, &rows, v(106.0, 100.0), v(118.0, 100.0), m),
    );
    assert_free(
        "shoulder: finishing on the rail and the east neighbour",
        sweep(&sealed, &rows, v(106.0, 100.0), v(118.0, 102.0), m),
    );
    assert_entering(
        "shoulder: into the rail",
        sweep(&sealed, &rows, v(106.0, 100.0), v(118.0, 102.5), m),
        0.8,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_entering(
        "shoulder: into the east neighbour",
        sweep(&sealed, &rows, v(106.0, 100.0), v(118.5, 100.0), m),
        0.96,
        Some(25),
        (0, -1.0, 0.0),
    );
    assert_penetrating(
        "shoulder: half a unit into the west neighbour",
        sweep(&sealed, &rows, v(105.5, 100.0), v(118.0, 100.0), m),
        Some(23),
    );
    // Through the shoulder corridor down to the rail: the box (hx 10) enters the rail between the whole neighbours.
    assert_entering(
        "shoulder: southbound onto the rail",
        sweep(&sealed, &rows, v(112.0, 70.0), v(112.0, 110.0), m),
        32.0 / 40.0,
        Some(24),
        (4, 0.0, -1.0),
    );
}

#[test]
fn penetration_is_reported_never_free() {
    let m = MASK_MOVE;
    let rail = rail_map();
    let h_rail = [(24, 1)];
    let (hx, hy) = foot();
    // Strictly inside the rail's hull (102 < y < 122): moving out, along, or not at all is penetration.
    for (a, b) in [
        (v(112.0, 104.0), v(112.0, 80.0)),
        (v(112.0, 104.0), v(140.0, 104.0)),
        (v(112.0, 104.0), v(112.0, 104.0)),
        (v(112.0, 121.5), v(112.0, 144.0)),
    ] {
        assert_penetrating(
            &format!("{a:?} -> {b:?}"),
            sweep(&rail, &h_rail, a, b, m),
            Some(24),
        );
        assert_eq!(
            box_clear(&rail, &set(&rail, &h_rail), a, hx, hy, m),
            Ok(false),
            "box_clear at {a:?}"
        );
    }
    // The rail's released halves of its cell are free: the box at local y 4 (world 100) overlaps the cell's square
    // but not the rail.
    assert_eq!(
        box_clear(&rail, &set(&rail, &h_rail), v(112.0, 100.0), hx, hy, m),
        Ok(true)
    );
    assert_eq!(
        box_clear(&rail, &set(&rail, &[]), v(112.0, 100.0), hx, hy, m),
        Ok(false),
        "the whole LOW square without the row"
    );
    // The class decides: a LOW rail does not block sight, blocks melee.
    assert_free(
        "rail under sight",
        sweep(&rail, &h_rail, v(112.0, 104.0), v(112.0, 144.0), MASK_SIGHT),
    );
    assert_penetrating(
        "rail under melee",
        sweep(&rail, &h_rail, v(112.0, 104.0), v(112.0, 144.0), MASK_MELEE),
        Some(24),
    );
    // Two solids overlapped at the start: the least owner is reported, whatever the move.
    let corner = corner_map();
    for b in [v(60.0, 60.0), v(130.0, 130.0), v(96.0, 96.0)] {
        assert_penetrating(
            &format!("corner (96,96) -> {b:?}"),
            sweep(&corner, &[], v(96.0, 96.0), b, m),
            Some(17),
        );
    }
}

#[test]
fn expanded_hull_faces_and_ties() {
    let m = MASK_MOVE;
    // Each expanded face keeps the index and normal of the face it expands (WALL-02a's table). The four sides of a
    // whole square, approached from each direction through the middle of the owner (3,3) of the plain LOW map.
    let low = rail_map();
    for (a, b, f) in [
        (v(64.0, 112.0), v(112.0, 112.0), (0, -1.0, 0.0)),
        (v(112.0, 64.0), v(112.0, 112.0), (1, 0.0, -1.0)),
        (v(160.0, 112.0), v(112.0, 112.0), (2, 1.0, 0.0)),
        (v(112.0, 160.0), v(112.0, 112.0), (3, 0.0, 1.0)),
    ] {
        let t = if f.0 % 2 == 0 {
            22.0 / 48.0
        } else {
            26.0 / 48.0
        };
        assert_entering(
            &format!("whole square face {}", f.0),
            sweep(&low, &[], a, b, m),
            t,
            Some(24),
            f,
        );
    }
    // The four bevels, each approached head-on along its cut's normal through the cell centre: the expanded cut is
    // entered (face 4) once the centre's distance to the cut line, along the diagonal, is (hx + hy) / sqrt 2.
    let bevel = bevel_map();
    for (id, a, n) in [
        (3u8, v(80.0, 80.0), (-r2(), -r2())),
        (4, v(144.0, 80.0), (r2(), -r2())),
        (5, v(144.0, 144.0), (r2(), r2())),
        (6, v(80.0, 144.0), (-r2(), r2())),
    ] {
        // NW: x + y > 12 - 16 locally: from (-16,-16) towards (16,16) the centre reaches x = y = -2 at t 14/32.
        assert_entering(
            &format!("bevel {id} head-on"),
            sweep(&bevel, &[(24, id)], a, v(112.0, 112.0), m),
            14.0 / 32.0,
            Some(24),
            (4, n.0, n.1),
        );
    }
    // A whole square entered exactly at its hull corner: west side (0) before north side (1).
    let one = admitted(7, &[(17, TILE_WALL, 0)]);
    assert_entering(
        "hull corner: face 0 before face 1",
        sweep(&one, &[], v(80.0, 52.0), v(92.0, 64.0), m),
        0.5,
        Some(17),
        (0, -1.0, 0.0),
    );
    // Two whole walls (17 above, 23 to the west of corner (96,96)) entered at the same t: the lower cell wins.
    assert_entering(
        "two cells at one t: lower cell",
        sweep(&corner_map(), &[], v(80.0, 84.0), v(100.0, 104.0), m),
        0.3,
        Some(17),
        (0, -1.0, 0.0),
    );
    // The NW bevel's cut corner: the box moving diagonally into the cell's corner meets the cut (face 4) at local
    // x = y = -2, where a whole square's hull corner (-10,-6) would have been met at t 6 / 16: the corner is released.
    assert_entering(
        "NW bevel instead of the corner",
        sweep(&bevel, &[(24, 3)], v(80.0, 80.0), v(96.0, 96.0), m),
        14.0 / 16.0,
        Some(24),
        (4, -r2(), -r2()),
    );
}

#[test]
fn out_of_bounds_blocks_every_mask() {
    let floor = floor_map();
    // A box reaching outside the map penetrates the out-of-bounds region (cell None, ordered before every in-map
    // cell, here the border wall it also overlaps) for every mask, 0 included.
    for mask in masks() {
        assert_penetrating(
            &format!("west edge, mask {mask}"),
            sweep(&floor, &[], v(5.0, 100.0), v(100.0, 100.0), mask),
            None,
        );
    }
    // Leaving the map under a mask the border does not block: the outside cell is entered through its side facing
    // the map.
    let (w, mask) = (224.0, TILE_LOW);
    for (a, b, t, f) in [
        (v(30.0, 100.0), v(0.0, 100.0), 20.0 / 30.0, (2, 1.0, 0.0)),
        (v(100.0, 30.0), v(100.0, 0.0), 24.0 / 30.0, (3, 0.0, 1.0)),
        (v(w - 30.0, 100.0), v(w, 100.0), 20.0 / 30.0, (0, -1.0, 0.0)),
        (v(100.0, w - 30.0), v(100.0, w), 24.0 / 30.0, (1, 0.0, -1.0)),
        // Leaving through the map's corner, both sides at one t: the lowest face index among the outside cells.
        (v(20.0, 16.0), v(0.0, -4.0), 0.5, (2, 1.0, 0.0)),
    ] {
        assert_entering(
            &format!("{a:?} -> {b:?}"),
            sweep(&floor, &[], a, b, mask),
            t,
            None,
            f,
        );
    }
}

#[test]
fn nonfinite_and_bad_extents_are_refused_and_huge_input_terminates() {
    let map = rail_map();
    let d = set(&map, &[(24, 1)]);
    let m = MASK_MOVE;
    let ok = [112.5, 100.5, 112.5, 140.5, 10.0, 6.0];
    for bad in [f64::NAN, f64::INFINITY, f64::NEG_INFINITY] {
        for i in 0..6 {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                first_contact(&map, &d, v(x[0], x[1]), v(x[2], x[3]), x[4], x[5], m),
                Err(BodyError::NonFinite),
                "first_contact with argument {i} = {bad}"
            );
        }
        for i in [0, 1, 4, 5] {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                box_clear(&map, &d, v(x[0], x[1]), x[4], x[5], m),
                Err(BodyError::NonFinite),
                "box_clear with argument {i} = {bad}"
            );
        }
    }
    for bad in [0.0, -0.0, -1.0, -f64::MAX] {
        for i in [4, 5] {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                first_contact(&map, &d, v(x[0], x[1]), v(x[2], x[3]), x[4], x[5], m),
                Err(BodyError::Extent),
                "first_contact with extent {i} = {bad}"
            );
            assert_eq!(
                box_clear(&map, &d, v(x[0], x[1]), x[4], x[5], m),
                Err(BodyError::Extent),
                "box_clear with extent {i} = {bad}"
            );
        }
    }
    // Huge finite input is valid: the query terminates with a contact.
    let start = v(112.5, 90.5);
    for b in [v(1e300, 1e300), v(f64::MAX, -f64::MAX), v(-1e300, 90.5)] {
        match first_contact(&map, &d, start, b, 10.0, 6.0, m) {
            Ok(BodyContact::Entering { t, .. }) => {
                assert!((0.0..1.0).contains(&t), "{start:?} -> {b:?}: t {t}")
            }
            got => panic!("{start:?} -> {b:?}: expected an entry, got {got:?}"),
        }
    }
    for (a, b, hx) in [
        (v(-1e300, 5.0), v(5.0, 5.0), 10.0),
        (v(-f64::MAX, -f64::MAX), v(f64::MAX, f64::MAX), 10.0),
        (start, start, 1e300),
        (start, v(f64::MAX, f64::MAX), f64::MAX),
    ] {
        assert_eq!(
            first_contact(&map, &d, a, b, hx, 6.0, m),
            Ok(BodyContact::Penetrating { cell: None }),
            "{a:?} -> {b:?} hx {hx}"
        );
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Sweeps

/// Points on every grid line, cut line and touching position of each extent, over three maps.
#[test]
fn control_an_empty_table_is_the_existing_box_clear() {
    let mut checked = 0usize;
    for map in [floor_map(), corner_map(), mixed_map()] {
        let empty = set(&map, &[]);
        let edge = f64::from(map.w) * 32.0;
        for &(hx, hy) in &extents() {
            let xs = key_coordinates(map.w, hx, -30.0, edge + 30.0);
            let ys = key_coordinates(map.h, hy, -30.0, edge + 30.0);
            for &y in &ys {
                for &x in &xs {
                    for mask in masks() {
                        let p = v(x, y);
                        let want = geometry::box_clear(&map, p, hx, hy, mask);
                        assert_eq!(
                            box_clear(&map, &empty, p, hx, hy, mask),
                            Ok(want),
                            "{p:?} half-extents ({hx}, {hy}) mask {mask}"
                        );
                        checked += 1;
                    }
                }
            }
        }
    }
    assert!(checked > 200_000, "{checked} points");
}

/// With detail: `box_clear` is the reference's "no penetration", and is zero-length `first_contact`.
#[test]
fn box_clear_is_the_expanded_hulls_and_the_zero_length_move() {
    let map = mixed_map();
    let rows = mixed_rows();
    let d = set(&map, &rows);
    let mut seen = Seen::default();
    let (mut blocked, mut clear) = (0usize, 0usize);
    for &h in &extents() {
        let xs = key_coordinates(map.w, h.0, -30.0, 286.0);
        let ys = key_coordinates(map.h, h.1, -30.0, 286.0);
        for (k, &y) in ys.iter().enumerate() {
            for (j, &x) in xs.iter().enumerate() {
                let p = v(x, y);
                let mask = masks()[(j + k) % 5];
                let want = !matches!(
                    reference(&map, &rows, p, p, h, mask, &mut seen),
                    RefBody::Penetrating(_)
                );
                assert_eq!(
                    box_clear(&map, &d, p, h.0, h.1, mask),
                    Ok(want),
                    "box_clear {p:?} half-extents {h:?} mask {mask}"
                );
                let zero = first_contact(&map, &d, p, p, h.0, h.1, mask);
                assert!(
                    match zero {
                        Ok(BodyContact::Free) => want,
                        Ok(BodyContact::Penetrating { .. }) => !want,
                        _ => false,
                    },
                    "zero-length move at {p:?} half-extents {h:?} mask {mask}: {zero:?}, clear {want}"
                );
                if want {
                    clear += 1;
                } else {
                    blocked += 1;
                }
            }
        }
    }
    assert!(
        blocked > 10_000 && clear > 10_000,
        "{blocked} blocked, {clear} clear"
    );
}

/// The corridor, pinned by results: moves between key coordinates (on grid lines, cut lines, touching positions and
/// half a unit off them), along a shared row or column three times in ten, diagonally (through hull vertices) one
/// time in five, zero length one time in twenty.
#[test]
fn the_exact_reference_agrees_on_every_move() {
    let map = mixed_map();
    let rows = mixed_rows();
    let d = set(&map, &rows);
    let mut seen = Seen::default();
    let mut pick = Pick(0x0057_414c_4c30_3262);
    let mut failures = vec![];
    let mut n = 0usize;
    for &h in &extents() {
        let xs = key_coordinates(map.w, h.0, -30.0, 286.0);
        let ys = key_coordinates(map.h, h.1, -30.0, 286.0);
        for _ in 0..30_000 {
            let a = v(pick.of(&xs), pick.of(&ys));
            let b = match pick.next() % 20 {
                0 => a,
                1..=3 => v(a.x, pick.of(&ys)),
                4..=6 => v(pick.of(&xs), a.y),
                7..=10 => {
                    let s = pick.of(&[4.0, 8.0, 16.0, 24.5, 32.0, 48.0]);
                    v(
                        a.x + s * pick.of(&[1.0, -1.0]),
                        a.y + s * pick.of(&[1.0, -1.0]),
                    )
                }
                _ => v(pick.of(&xs), pick.of(&ys)),
            };
            if b.x.abs().max(b.y.abs()) > 286.0 || b.x.min(b.y) < -30.0 {
                continue;
            }
            let mask = masks()[(pick.next() % 5) as usize];
            n += 1;
            if let Some(f) = disagreement(&map, &d, &rows, a, b, h, mask, &mut seen) {
                failures.push(f);
            }
        }
    }
    assert!(
        failures.is_empty(),
        "{} of {n} moves disagree with the exact reference; first 10:\n{}",
        failures.len(),
        failures
            .iter()
            .take(10)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
    // Coverage floors: what the sweep reached, so a passing run means something (measured with the throwaway: entering
    // 30 783, at t 0 725, penetrating 113 148, free 32 735 of which touching 1 130, out of bounds 8 732, cell ties
    // 39 940, face ties 87, zero length 9 116; every face below and more).
    for (kind, face) in [
        (0u8, 0u8),
        (0, 1),
        (0, 2),
        (0, 3),
        (1, 4),
        (1, 5),
        (2, 4),
        (2, 5),
        (3, 4),
        (4, 4),
        (5, 4),
        (6, 4),
        (7, 4),
        (7, 5),
        (7, 6),
        (7, 7),
        (8, 0),
        (8, 1),
        (8, 2),
        (8, 3),
    ] {
        assert!(
            seen.faces.contains(&(kind, face)),
            "no move entered face {face} of kind {kind} (0 whole, 1-7 templates, 8 out of bounds): {seen:?}"
        );
    }
    assert!(seen.entering > 20_000, "{seen:?}");
    assert!(seen.entering_at_zero > 300, "{seen:?}");
    assert!(seen.penetrating > 20_000, "{seen:?}");
    assert!(seen.free > 10_000, "{seen:?}");
    assert!(seen.free_touching > 500, "{seen:?}");
    assert!(seen.out_of_bounds > 1_000, "{seen:?}");
    assert!(seen.cell_ties > 10_000, "{seen:?}");
    assert!(seen.face_ties > 40, "{seen:?}");
    assert!(seen.zero_length > 5_000, "{seen:?}");
}

/// On whole tiles the exact sweep blocks only where the existing three-ray box sweep blocks (its corner rays are
/// closed, so it also blocks some grazes the exact sweep lets slide: counted, not pinned). Extents with a diagonal
/// shorter than a tile, as `segment_box_clear` requires.
#[test]
fn on_whole_tiles_the_exact_sweep_blocks_only_where_the_three_ray_sweep_does() {
    let mut pick = Pick(0x3352_4159);
    let mut checked = 0usize;
    for map in [floor_map(), corner_map(), mixed_map()] {
        let empty = set(&map, &[]);
        let edge = f64::from(map.w) * 32.0;
        for &(hx, hy) in &[(10.0, 6.0), (6.0, 10.0), (0.5, 0.5), (15.5, 3.0)] {
            let xs = key_coordinates(map.w, hx, 0.0, edge);
            let ys = key_coordinates(map.h, hy, 0.0, edge);
            for _ in 0..10_000 {
                let a = v(pick.of(&xs), pick.of(&ys));
                let b = match pick.next() % 3 {
                    0 => v(a.x, pick.of(&ys)),
                    1 => v(pick.of(&xs), a.y),
                    _ => v(pick.of(&xs), pick.of(&ys)),
                };
                let mask = masks()[(pick.next() % 5) as usize];
                let exact = first_contact(&map, &empty, a, b, hx, hy, mask).expect("finite");
                if exact != BodyContact::Free {
                    assert!(
                        !geometry::segment_box_clear(&map, a, b, hx, hy, mask),
                        "{a:?} -> {b:?} ({hx}, {hy}) mask {mask}: exact {exact:?}, three-ray sweep clear"
                    );
                }
                checked += 1;
            }
        }
    }
    assert!(checked >= 120_000);
}
