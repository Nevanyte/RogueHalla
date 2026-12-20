//! WALL-02a oracle: the first ray hit against per-cell detail shapes (docs/backlog/packets/WALL-02a.md).
//!
//! Three references, each independent of the production traversal:
//! - the legacy whole-tile `geometry::raycast` (an empty table keeps its hit/no-hit and hit point on every segment,
//!   grid lines, corners and boundary starts included);
//! - an exhaustive exact reference in this file: every solid of a tiny map plus its out-of-bounds ring, each clipped as a
//!   list of integer half-planes with exact rational arithmetic, on segments in general position (no endpoint on a grid
//!   line), where the legacy cell ownership and the closed-solid rule coincide;
//! - hand-derived named cases: the planning file's point-ray segments P24..P41, the Warren cut, and the edge cases of the
//!   brief (grid-line travel, rail edges, shared corners, bevel grazing, start inside, out of bounds, nonfinite input).
//!
//! Maps are built as in WALL-01: `TileMap::new`, terrain through `source_terrain_fixture`, and production's per-cell
//! tile/terrain agreement must refuse only the fixture's coliseum centre. No `const` here (the content audit).
use super::detail::{first_ray_hit, point_blocked, DetailSet, NonFinite, RayContact};
use crate::{
    geometry::raycast,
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

/// 7 x 7, cells 17 = (3,2) and 23 = (2,3) interior WALLs: the two orthogonal neighbours of corner (96,96).
fn corner_map() -> TileMap {
    admitted(7, &[(17, TILE_WALL, 0), (23, TILE_WALL, 0)])
}

/// 8 x 8 with every template, whole WALL and whole LOW cells, for the sweeps:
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

fn ray(map: &TileMap, rows: &[(u32, u8)], a: Vec2, b: Vec2, mask: u8) -> Option<RayContact> {
    first_ray_hit(map, &set(map, rows), a, b, mask).expect("finite input")
}

fn r2() -> f64 {
    std::f64::consts::FRAC_1_SQRT_2
}

/// Asserts a contact: `t` within 1e-12, the owner cell, and the feature (index and outward unit normal, 1e-12).
#[track_caller]
fn assert_contact(
    what: &str,
    got: Option<RayContact>,
    t: f64,
    cell: Option<u32>,
    feature: Option<(u8, f64, f64)>,
) {
    let c = got.unwrap_or_else(|| panic!("{what}: expected a contact at t = {t}, got none"));
    assert!(
        (c.t - t).abs() <= 1e-12,
        "{what}: t = {} (expected {t}); contact {c:?}",
        c.t
    );
    assert_eq!(c.cell, cell, "{what}: owner cell; contact {c:?}");
    match (c.feature, feature) {
        (None, None) => {}
        (Some(f), Some((index, nx, ny))) => {
            assert_eq!(f.index, index, "{what}: feature index; contact {c:?}");
            assert!(
                (f.normal.x - nx).abs() <= 1e-12 && (f.normal.y - ny).abs() <= 1e-12,
                "{what}: outward unit normal ({nx}, {ny}); contact {c:?}"
            );
        }
        (got, want) => panic!("{what}: feature {got:?}, expected {want:?}; contact {c:?}"),
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The exact reference (independent of production: no DDA, no f64 decisions)

/// The faces of a solid as integer half-planes `nx * x + ny * y <= c` in local cell coordinates, in the fixed order the
/// brief documents: the cell square's west, north, east, south sides (0..=3), then the template's own cuts (4..).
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

/// An exact non-negative-denominator rational.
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

/// A face as the reference reports it: index and integer outward normal.
type RefFace = (u8, i64, i64);

/// What the reference reports: t exactly, the owner cell, the feature index and its integer normal.
#[derive(Clone, Copy, Debug)]
struct RefHit {
    t: Rat,
    cell: Option<u32>,
    feature: Option<RefFace>,
}

/// Clips the closed segment `a2 + t d2` (coordinates doubled, so exact integers) against one solid whose local origin is
/// `(ox2, oy2)` (doubled). Returns the first parameter in the solid and the entering face (lowest index among the faces
/// entered at that parameter; none when the parameter is the clamp at 0 and no face is entered there).
fn clip(
    planes: &[(i64, i64, i64)],
    a2: (i64, i64),
    d2: (i64, i64),
    o2: (i64, i64),
) -> Option<(Rat, Option<RefFace>)> {
    let (lx, ly) = (i128::from(a2.0 - o2.0), i128::from(a2.1 - o2.1));
    let (dx, dy) = (i128::from(d2.0), i128::from(d2.1));
    let mut entry: Option<(Rat, usize)> = None;
    let mut hi = Rat(1, 1);
    for (i, &(nx, ny, c)) in planes.iter().enumerate() {
        let (nx, ny, c) = (i128::from(nx), i128::from(ny), i128::from(c));
        let den = nx * dx + ny * dy;
        let num = 2 * c - (nx * lx + ny * ly);
        if den == 0 {
            if num < 0 {
                return None;
            }
            continue;
        }
        let t = Rat::new(num, den);
        if den < 0 {
            if entry.is_none_or(|(m, _)| t.cmp(m) == Ordering::Greater) {
                entry = Some((t, i));
            }
        } else if t.cmp(hi) == Ordering::Less {
            hi = t;
        }
    }
    let zero = Rat(0, 1);
    let (t_in, feature) = match entry {
        Some((m, i)) if m.cmp(zero) != Ordering::Less => {
            (m, Some((i as u8, planes[i].0, planes[i].1)))
        }
        _ => (zero, None),
    };
    (t_in.cmp(hi) != Ordering::Greater).then_some((t_in, feature))
}

/// The tile class and template of cell (cx, cy), or `None` out of bounds.
fn reference_cell(
    map: &TileMap,
    rows: &[(u32, u8)],
    cx: i64,
    cy: i64,
) -> Option<(u32, u8, Option<u8>)> {
    let tile = map.tile(cx, cy)?;
    let index = (cy as u32) * map.w + cx as u32;
    let template = rows.iter().find(|&&(c, _)| c == index).map(|&(_, id)| id);
    Some((index, tile, template))
}

/// Every solid of the map and the ring of out-of-bounds cells around it, clipped exactly; the earliest contact by
/// (t, owner cell with out of bounds first, feature index). Only valid for segments inside the ring (`general`).
fn reference_first_hit(
    map: &TileMap,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Option<RefHit> {
    let a2 = (doubled(a.x), doubled(a.y));
    let d2 = (doubled(b.x) - a2.0, doubled(b.y) - a2.1);
    let mut best: Option<RefHit> = None;
    for cy in -1..=i64::from(map.h) {
        for cx in -1..=i64::from(map.w) {
            let (cell, template) = match reference_cell(map, rows, cx, cy) {
                None => (None, None),
                Some((index, tile, template)) => {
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
            let Some((t, feature)) = clip(&reference_planes(template), a2, d2, (cx * 64, cy * 64))
            else {
                continue;
            };
            let hit = RefHit { t, cell, feature };
            let better = match best {
                None => true,
                Some(b) => match t.cmp(b.t) {
                    Ordering::Less => true,
                    Ordering::Greater => false,
                    Ordering::Equal => {
                        (cell, feature.map(|f| f.0)) < (b.cell, b.feature.map(|f| f.0))
                    }
                },
            };
            if better {
                best = Some(hit);
            }
        }
    }
    best
}

/// A coordinate that is a multiple of 0.5, doubled exactly.
fn doubled(x: f64) -> i64 {
    let d = x * 2.0;
    assert!(
        d == d.trunc() && d.abs() < 1e6,
        "{x} is not a small multiple of 0.5"
    );
    d as i64
}

/// Inside the out-of-bounds ring (so the reference sees every solid it can meet) and off every grid line.
fn general(map: &TileMap, p: Vec2) -> bool {
    let off = |x: f64, cells: u32| {
        x > -32.0 && x < f64::from(cells + 1) * 32.0 && x.rem_euclid(32.0) != 0.0
    };
    off(p.x, map.w) && off(p.y, map.h)
}

/// Compares production with the reference on one segment; `None` when they agree.
fn disagreement(
    map: &TileMap,
    details: &DetailSet,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Option<String> {
    let got = match first_ray_hit(map, details, a, b, mask) {
        Ok(got) => got,
        Err(e) => return Some(format!("{a:?} -> {b:?} mask {mask}: refused {e:?}")),
    };
    let want = reference_first_hit(map, rows, a, b, mask);
    let same = match (got, want) {
        (None, None) => true,
        (Some(g), Some(w)) => {
            let feature_same = match (g.feature, w.feature) {
                (None, None) => true,
                (Some(gf), Some((index, nx, ny))) => {
                    let len = ((nx * nx + ny * ny) as f64).sqrt();
                    gf.index == index
                        && (gf.normal.x - nx as f64 / len).abs() <= 1e-12
                        && (gf.normal.y - ny as f64 / len).abs() <= 1e-12
                }
                _ => false,
            };
            (g.t - w.t.f64()).abs() <= 1e-12 && g.cell == w.cell && feature_same
        }
        _ => false,
    };
    (!same).then(|| {
        format!(
            "{a:?} -> {b:?} mask {mask}: got {got:?}, reference {want:?} (t = {:?})",
            want.map(|w| w.t.f64())
        )
    })
}

// ---------------------------------------------------------------------------------------------------------------------
// The planning file's point rays and the Warren cut (absolute coordinates, owner (3,3) at (96,96))

#[test]
fn the_planning_point_rays_p24_to_p41_and_the_warren_cut() {
    let (rail, bevel, floor) = (rail_map(), bevel_map(), floor_map());
    let (n, w) = ((0.0, -1.0), (-1.0, 0.0));
    // (id, map, row, start, end, mask, expected (t, feature index, normal) in owner cell 24, or clear)
    type Case<'a> = (
        &'a str,
        &'a TileMap,
        u8,
        (f64, f64),
        (f64, f64),
        u8,
        Option<(f64, Option<(u8, (f64, f64))>)>,
    );
    let cases: Vec<Case> = vec![
        (
            "P24 sight passes the horizontal rail",
            &rail,
            1,
            (112.0, 80.0),
            (112.0, 144.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P25 melee meets the rail's north face at y 108",
            &rail,
            1,
            (112.0, 80.0),
            (112.0, 144.0),
            MASK_MELEE,
            Some((0.4375, Some((4, n)))),
        ),
        (
            "P26 sight passes the vertical rail",
            &rail,
            2,
            (80.0, 112.0),
            (144.0, 112.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P27 melee meets the rail's west face at x 108",
            &rail,
            2,
            (80.0, 112.0),
            (144.0, 112.0),
            MASK_MELEE,
            Some((0.4375, Some((4, w)))),
        ),
        (
            "P28 sight passes the post",
            &floor,
            7,
            (112.0, 80.0),
            (112.0, 144.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P29 melee meets the post's north face at y 108",
            &floor,
            7,
            (112.0, 80.0),
            (112.0, 144.0),
            MASK_MELEE,
            Some((0.4375, Some((5, n)))),
        ),
        (
            "P30 eastbound at local y 4 meets the NW cut at local x 8",
            &bevel,
            3,
            (80.0, 100.0),
            (144.0, 100.0),
            MASK_SIGHT,
            Some((0.375, Some((4, (-r2(), -r2()))))),
        ),
        (
            "P31 the cut NW corner is passable diagonally",
            &bevel,
            3,
            (100.0, 92.0),
            (92.0, 100.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P32 starting on the NW diagonal and running along it",
            &bevel,
            3,
            (106.0, 98.0),
            (98.0, 106.0),
            MASK_SIGHT,
            Some((0.0, None)),
        ),
        (
            "P33 southbound at local x 28 meets the NE cut at local y 8",
            &bevel,
            4,
            (124.0, 80.0),
            (124.0, 144.0),
            MASK_SIGHT,
            Some((0.375, Some((4, (r2(), -r2()))))),
        ),
        (
            "P34 the cut NE corner is passable diagonally",
            &bevel,
            4,
            (132.0, 100.0),
            (124.0, 92.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P35 starting on the NE diagonal and running along it",
            &bevel,
            4,
            (126.0, 106.0),
            (118.0, 98.0),
            MASK_SIGHT,
            Some((0.0, None)),
        ),
        (
            "P36 westbound at local y 28 meets the SE cut at local x 24",
            &bevel,
            5,
            (144.0, 124.0),
            (80.0, 124.0),
            MASK_SIGHT,
            Some((0.375, Some((4, (r2(), r2()))))),
        ),
        (
            "P37 the cut SE corner is passable diagonally",
            &bevel,
            5,
            (124.0, 132.0),
            (132.0, 124.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P38 starting on the SE diagonal and running along it",
            &bevel,
            5,
            (118.0, 126.0),
            (126.0, 118.0),
            MASK_SIGHT,
            Some((0.0, None)),
        ),
        (
            "P39 northbound at local x 4 meets the SW cut at local y 24",
            &bevel,
            6,
            (100.0, 144.0),
            (100.0, 80.0),
            MASK_SIGHT,
            Some((0.375, Some((4, (-r2(), r2()))))),
        ),
        (
            "P40 the cut SW corner is passable diagonally",
            &bevel,
            6,
            (92.0, 124.0),
            (100.0, 132.0),
            MASK_SIGHT,
            None,
        ),
        (
            "P41 starting on the SW diagonal and running along it",
            &bevel,
            6,
            (98.0, 118.0),
            (106.0, 126.0),
            MASK_SIGHT,
            Some((0.0, None)),
        ),
        (
            "Warren: (-14,22) -> (22,-14) local clears the NW cut",
            &bevel,
            3,
            (82.0, 118.0),
            (118.0, 82.0),
            MASK_SIGHT,
            None,
        ),
        (
            "Warren: the same ray for movement",
            &bevel,
            3,
            (82.0, 118.0),
            (118.0, 82.0),
            MASK_MOVE,
            None,
        ),
    ];
    for (what, map, template, a, b, mask, want) in cases {
        let got = ray(map, &[(24, template)], v(a.0, a.1), v(b.0, b.1), mask);
        match want {
            None => assert_eq!(got, None, "{what}"),
            Some((t, feature)) => assert_contact(
                what,
                got,
                t,
                Some(24),
                feature.map(|(i, (nx, ny))| (i, nx, ny)),
            ),
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Edge cases of the brief

#[test]
fn grid_line_travel_keeps_the_legacy_floor_ownership() {
    let map = rail_map();
    let (n, s) = ((0.0, -1.0), (0.0, 1.0));
    // Along x = 96, the owner's west edge: the cells visited are column 3 (floor(96 / 32)), so the rail is met.
    assert_contact(
        "along x 96 southbound: column 3 is visited, the rail's north face at y 108",
        ray(&map, &[(24, 1)], v(96.0, 100.0), v(96.0, 124.0), MASK_MOVE),
        1.0 / 3.0,
        Some(24),
        Some((4, n.0, n.1)),
    );
    assert_contact(
        "along x 96 northbound: the rail's south face at y 116",
        ray(&map, &[(24, 1)], v(96.0, 124.0), v(96.0, 100.0), MASK_MOVE),
        1.0 / 3.0,
        Some(24),
        Some((5, s.0, s.1)),
    );
    // Along x = 128, the owner's east edge: column 4 is visited, never cell 24, so the rail's east end is not met
    // (the closed solid touches x = 128; legacy whole tiles have the same asymmetry, see LEGACY DOUBTS).
    assert_eq!(
        ray(
            &map,
            &[(24, 1)],
            v(128.0, 100.0),
            v(128.0, 124.0),
            MASK_MOVE
        ),
        None,
        "along x 128: column 4 only; the rail's end on that line is not visited"
    );
    // The vertical rail reaches the owner's north and south edges.
    assert_contact(
        "along y 96 eastbound: row 3 is visited, the vertical rail's west face at x 108",
        ray(&map, &[(24, 2)], v(90.0, 96.0), v(140.0, 96.0), MASK_MOVE),
        18.0 / 50.0,
        Some(24),
        Some((4, -1.0, 0.0)),
    );
    assert_eq!(
        ray(&map, &[(24, 2)], v(90.0, 128.0), v(140.0, 128.0), MASK_MOVE),
        None,
        "along y 128: row 4 only; the vertical rail's south end is not visited"
    );
    assert_eq!(
        ray(&map, &[(24, 1)], v(90.0, 96.0), v(140.0, 96.0), MASK_MOVE),
        None,
        "along y 96 with the horizontal rail: local y 0 is outside 12..20"
    );
}

#[test]
fn travel_along_a_rail_edge_touches_it() {
    let map = rail_map();
    for y in [108.0, 116.0] {
        assert_contact(
            &format!("eastbound along y {y}: enters the owner through its west side, already on the closed rail"),
            ray(&map, &[(24, 1)], v(84.0, y), v(140.0, y), MASK_MOVE),
            12.0 / 56.0,
            Some(24),
            Some((0, -1.0, 0.0)),
        );
        assert_contact(
            &format!("westbound along y {y}: through its east side"),
            ray(&map, &[(24, 1)], v(140.0, y), v(84.0, y), MASK_MOVE),
            12.0 / 56.0,
            Some(24),
            Some((2, 1.0, 0.0)),
        );
    }
    for y in [107.5, 116.5] {
        assert_eq!(
            ray(&map, &[(24, 1)], v(84.0, y), v(140.0, y), MASK_MOVE),
            None,
            "y {y} passes half a unit outside the rail"
        );
    }
}

#[test]
fn shared_corners_and_ties() {
    // Two whole walls meet the diagonal at corner (96,96) at the same t: the lower cell index (17) wins, entered through
    // its west side (west and south of 17 are both at that t, but south is a leaving face).
    assert_contact(
        "corner (96,96) squeezed by walls 17 and 23",
        ray(
            &corner_map(),
            &[],
            v(88.0, 88.0),
            v(104.0, 104.0),
            MASK_MOVE,
        ),
        0.5,
        Some(17),
        Some((0, -1.0, 0.0)),
    );
    // Entering a whole square exactly at its corner: west (0) and north (1) are entered at the same t; the lower wins.
    let bevel = bevel_map();
    assert_contact(
        "whole wall entered at its NW corner",
        ray(&bevel, &[], v(88.0, 88.0), v(104.0, 104.0), MASK_SIGHT),
        0.5,
        Some(24),
        Some((0, -1.0, 0.0)),
    );
    // The same diagonal with the NW bevel: the corner is cut, the face x + y = 12 is met at local (6,6).
    assert_contact(
        "the NW bevel: corner cut, met at world (102,102)",
        ray(
            &bevel,
            &[(24, 3)],
            v(88.0, 88.0),
            v(104.0, 104.0),
            MASK_SIGHT,
        ),
        0.875,
        Some(24),
        Some((4, -r2(), -r2())),
    );
}

#[test]
fn grazing_a_bevel() {
    let map = bevel_map();
    // Along the NW diagonal line x + y = 204 from the floor cell above: it enters the owner at local (12,0), on the
    // closed face, through the north side.
    assert_contact(
        "along the NW diagonal from outside",
        ray(&map, &[(24, 3)], v(116.0, 88.0), v(92.0, 112.0), MASK_SIGHT),
        1.0 / 3.0,
        Some(24),
        Some((1, 0.0, -1.0)),
    );
    // Through the vertex (12,0) only, from inside the cut: a single closed point of contact blocks.
    assert_contact(
        "touching the NW bevel's vertex (12,0) only",
        ray(&map, &[(24, 3)], v(98.0, 101.0), v(118.0, 91.0), MASK_SIGHT),
        0.5,
        Some(24),
        Some((4, -r2(), -r2())),
    );
    assert_eq!(
        ray(&map, &[(24, 3)], v(98.0, 100.5), v(118.0, 90.5), MASK_SIGHT),
        None,
        "half a unit north of the vertex: clear"
    );
}

#[test]
fn a_start_in_a_solid_is_t_zero_and_names_a_face_only_when_entering_through_it() {
    assert_contact(
        "strictly inside a whole wall",
        ray(
            &bevel_map(),
            &[],
            v(112.5, 112.5),
            v(150.5, 150.5),
            MASK_SIGHT,
        ),
        0.0,
        Some(24),
        None,
    );
    let rail = rail_map();
    assert_contact(
        "on the rail's north face, moving in",
        ray(
            &rail,
            &[(24, 1)],
            v(112.0, 108.0),
            v(112.0, 120.0),
            MASK_MOVE,
        ),
        0.0,
        Some(24),
        Some((4, 0.0, -1.0)),
    );
    assert_contact(
        "on the rail's north face, moving out",
        ray(
            &rail,
            &[(24, 1)],
            v(112.0, 108.0),
            v(112.0, 100.0),
            MASK_MOVE,
        ),
        0.0,
        Some(24),
        None,
    );
    assert_contact(
        "on the rail's north face, moving along it",
        ray(
            &rail,
            &[(24, 1)],
            v(112.0, 108.0),
            v(120.0, 108.0),
            MASK_MOVE,
        ),
        0.0,
        Some(24),
        None,
    );
    assert_contact(
        "zero length on the rail's north face",
        ray(
            &rail,
            &[(24, 1)],
            v(112.0, 108.0),
            v(112.0, 108.0),
            MASK_MOVE,
        ),
        0.0,
        Some(24),
        None,
    );
    assert_eq!(
        ray(
            &rail,
            &[(24, 1)],
            v(112.0, 100.0),
            v(112.0, 100.0),
            MASK_MOVE
        ),
        None,
        "zero length on the rail's released shoulder"
    );
}

#[test]
fn out_of_bounds_blocks_every_mask() {
    let map = floor_map();
    for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT, 0] {
        assert_contact(
            &format!("a start outside the map, mask {mask}"),
            ray(&map, &[], v(-10.5, 50.5), v(20.0, 50.0), mask),
            0.0,
            None,
            None,
        );
    }
    // With mask 0 nothing in the map blocks; leaving through the south edge enters out-of-bounds cell (3,7) through its
    // north side.
    assert_contact(
        "mask 0 leaves the map at y 224",
        ray(&map, &[], v(112.5, 112.5), v(112.5, 300.5), 0),
        111.5 / 188.0,
        None,
        Some((1, 0.0, -1.0)),
    );
}

#[test]
fn nonfinite_input_is_refused_and_huge_input_does_not_panic() {
    let map = rail_map();
    let details = set(&map, &[(24, 1)]);
    for bad in [f64::NAN, f64::INFINITY, f64::NEG_INFINITY] {
        for k in 0..4 {
            let mut c = [112.5, 100.5, 112.5, 130.5];
            c[k] = bad;
            assert_eq!(
                first_ray_hit(&map, &details, v(c[0], c[1]), v(c[2], c[3]), MASK_MOVE),
                Err(NonFinite),
                "coordinate {k} = {bad}"
            );
        }
    }
    for (a, b) in [
        (v(112.5, 100.5), v(1e300, 1e300)),
        (v(-1e300, 5.0), v(5.0, 5.0)),
        (v(112.5, 100.5), v(f64::MAX, -f64::MAX)),
    ] {
        let got = first_ray_hit(&map, &details, a, b, MASK_MOVE);
        let Ok(Some(c)) = got else {
            panic!("{a:?} -> {b:?}: expected a contact (the border or out of bounds), got {got:?}");
        };
        assert!((0.0..=1.0).contains(&c.t), "{a:?} -> {b:?}: t {}", c.t);
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Sweeps

/// With an empty table, hit/no-hit and the hit point equal the legacy `raycast` on every segment of a lattice that
/// includes grid lines, corners and boundary starts, on maps with whole WALL and LOW cells, for every mask.
#[test]
fn control_an_empty_table_is_the_legacy_raycast() {
    let coords: Vec<f64> = (0..=37)
        .flat_map(|k| [-24.0 + 8.0 * k as f64, -20.5 + 8.0 * k as f64])
        .filter(|x| *x < 280.0)
        .collect();
    let dirs = [
        (0.0, 0.0),
        (40.0, 0.0),
        (-40.0, 0.0),
        (0.0, 40.0),
        (0.0, -40.0),
        (32.0, 32.0),
        (-32.0, 32.0),
        (32.0, -32.0),
        (-32.0, -32.0),
        (48.0, 16.0),
        (-16.0, 64.0),
        (24.0, -72.0),
        (-96.0, -32.0),
        (5.0, 3.0),
    ];
    let mut compared = 0usize;
    let mut failures = vec![];
    for map in [mixed_map(), rail_map(), corner_map()] {
        let empty = set(&map, &[]);
        for (j, &y) in coords.iter().enumerate() {
            for (i, &x) in coords.iter().enumerate() {
                if (i + j) % 2 == 1 && !(x.rem_euclid(32.0) == 0.0 || y.rem_euclid(32.0) == 0.0) {
                    continue;
                }
                for &(dx, dy) in &dirs {
                    let (a, b) = (v(x, y), v(x + dx, y + dy));
                    for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT, 0] {
                        let legacy = raycast(&map, a.x, a.y, b.x, b.y, mask);
                        let got = first_ray_hit(&map, &empty, a, b, mask);
                        compared += 1;
                        let agrees = match got {
                            Ok(None) => !legacy.hit,
                            Ok(Some(c)) => {
                                let (px, py) = (a.x + c.t * dx, a.y + c.t * dy);
                                legacy.hit
                                    && (px - legacy.x).abs() <= 1e-9
                                    && (py - legacy.y).abs() <= 1e-9
                            }
                            Err(_) => false,
                        };
                        if !agrees && failures.len() < 8 {
                            failures.push(format!(
                                "{a:?} -> {b:?} mask {mask}: {got:?}, legacy {legacy:?}"
                            ));
                        }
                    }
                }
            }
        }
    }
    assert!(compared > 100_000, "the sweep compared {compared} segments");
    assert!(
        failures.is_empty(),
        "an empty table must keep the legacy raycast:\n{}",
        failures.join("\n")
    );
}

/// Zero-length segments are the point rule: a contact exactly where `point_blocked` blocks, at t = 0 in the containing
/// cell, with no feature; and `point_blocked` itself agrees with the half-plane faces of the reference.
#[test]
fn zero_length_rays_are_the_point_rule_and_the_point_rule_is_the_half_planes() {
    let map = mixed_map();
    let rows = mixed_rows();
    let details = set(&map, &rows);
    let mut failures = vec![];
    for j in -64..=576 {
        for i in -64..=576 {
            if (i + j) % 3 != 0 && i % 8 != 0 && j % 8 != 0 {
                continue;
            }
            let p = v(f64::from(i) * 0.5, f64::from(j) * 0.5);
            let (cx, cy) = ((i as i64).div_euclid(64), (j as i64).div_euclid(64));
            let cell = reference_cell(&map, &rows, cx, cy);
            for mask in [MASK_MOVE, MASK_SIGHT, 0] {
                let blocked = point_blocked(&map, &details, p, mask);
                let reference = match cell {
                    None => true,
                    Some((_, tile, template)) => {
                        let class = match template {
                            Some(1 | 2 | 7) => TILE_LOW,
                            Some(_) => TILE_WALL,
                            None => tile,
                        };
                        class & mask != 0
                            && reference_planes(template).iter().all(|&(nx, ny, c)| {
                                nx * (i64::from(i) - cx * 64) + ny * (i64::from(j) - cy * 64)
                                    <= 2 * c
                            })
                    }
                };
                let want = blocked.then_some(RayContact {
                    t: 0.0,
                    cell: cell.map(|(index, _, _)| index),
                    feature: None,
                });
                let got = first_ray_hit(&map, &details, p, p, mask);
                if (blocked != reference || got != Ok(want)) && failures.len() < 8 {
                    failures.push(format!(
                        "{p:?} mask {mask}: point_blocked {blocked}, half-planes {reference}, zero-length {got:?}"
                    ));
                }
            }
        }
    }
    assert!(failures.is_empty(), "{}", failures.join("\n"));
}

/// The exhaustive exact reference against `first_ray_hit` on the mixed map: a lattice of starts in many directions, and
/// segments through every grid corner and every shape vertex and face midpoint (grazes, corner ties, starts and ends on
/// faces). Every segment is in general position. Both the boolean and the first contact must agree.
#[test]
fn the_exact_reference_agrees_on_every_general_segment() {
    let map = mixed_map();
    let rows = mixed_rows();
    let details = set(&map, &rows);
    let mut segments: Vec<(Vec2, Vec2)> = vec![];
    let coords: Vec<f64> = (0..32)
        .flat_map(|k| [-28.0 + 10.0 * k as f64, -23.5 + 10.0 * k as f64])
        .collect();
    let dirs = [
        (40.0, 0.0),
        (0.0, 40.0),
        (-40.0, 0.0),
        (0.0, -40.0),
        (24.0, 24.0),
        (-24.0, 24.0),
        (24.0, -24.0),
        (-24.0, -24.0),
        (52.0, 26.0),
        (-26.0, 52.0),
        (13.0, -39.0),
        (-45.0, -15.0),
        (7.0, 61.0),
        (90.0, -30.0),
        (64.0, 64.0),
    ];
    for &y in &coords {
        for &x in &coords {
            for &(dx, dy) in &dirs {
                segments.push((v(x, y), v(x + dx, y + dy)));
            }
        }
    }
    // Through-points: every grid corner of the ring, and every shape vertex and face midpoint of every row.
    let mut through: Vec<(f64, f64)> = vec![];
    for cy in -1..=9 {
        for cx in -1..=9 {
            through.push((f64::from(cx) * 32.0, f64::from(cy) * 32.0));
        }
    }
    let local: [&[(f64, f64)]; 8] = [
        &[],
        &[
            (0.0, 12.0),
            (32.0, 12.0),
            (0.0, 20.0),
            (32.0, 20.0),
            (16.0, 12.0),
            (16.0, 20.0),
        ],
        &[
            (12.0, 0.0),
            (12.0, 32.0),
            (20.0, 0.0),
            (20.0, 32.0),
            (12.0, 16.0),
            (20.0, 16.0),
        ],
        &[(12.0, 0.0), (0.0, 12.0), (6.0, 6.0)],
        &[(20.0, 0.0), (32.0, 12.0), (26.0, 6.0)],
        &[(32.0, 20.0), (20.0, 32.0), (26.0, 26.0)],
        &[(0.0, 20.0), (12.0, 32.0), (6.0, 26.0)],
        &[
            (12.0, 12.0),
            (20.0, 12.0),
            (12.0, 20.0),
            (20.0, 20.0),
            (16.0, 12.0),
            (12.0, 16.0),
        ],
    ];
    for &(cell, id) in &rows {
        let (ox, oy) = (f64::from(cell % 8) * 32.0, f64::from(cell / 8) * 32.0);
        for &(lx, ly) in local[id as usize] {
            through.push((ox + lx, oy + ly));
        }
    }
    let through_dirs = [
        (1.0, 1.0),
        (1.0, -1.0),
        (-1.0, 1.0),
        (-1.0, -1.0),
        (2.0, 1.0),
        (-1.0, 2.0),
        (1.0, -2.0),
        (-2.0, -1.0),
        (1.0, 0.0),
        (0.0, 1.0),
        (-1.0, 0.0),
        (0.0, -1.0),
        (3.0, 1.0),
    ];
    for &(px, py) in &through {
        for &(dx, dy) in &through_dirs {
            for (k, m) in [
                (3.5, 3.5),
                (10.0, 7.0),
                (0.0, 9.0),
                (9.0, 0.0),
                (0.0, 0.0),
                (17.0, 2.5),
            ] {
                segments.push((v(px - k * dx, py - k * dy), v(px + m * dx, py + m * dy)));
            }
        }
    }
    let mut compared = 0usize;
    let mut cut_faces_seen = std::collections::BTreeSet::new();
    let mut starts_inside = 0usize;
    let mut failures = vec![];
    for &(a, b) in &segments {
        if !general(&map, a) || !general(&map, b) {
            continue;
        }
        for mask in [MASK_MOVE, MASK_SIGHT, 0] {
            compared += 1;
            if let Some(w) = reference_first_hit(&map, &rows, a, b, mask) {
                match (w.cell, w.feature) {
                    (Some(cell), Some((index, _, _))) if index >= 4 => {
                        let id = rows.iter().find(|r| r.0 == cell).map(|r| r.1);
                        cut_faces_seen.insert((id, index));
                    }
                    (_, None) => starts_inside += 1,
                    _ => {}
                }
            }
            if let Some(d) = disagreement(&map, &details, &rows, a, b, mask) {
                if failures.len() < 8 {
                    failures.push(d);
                }
            }
        }
    }
    // Coverage floors: the sweep reaches every cut face of every template, and many starts inside a solid.
    let every_cut: Vec<(Option<u8>, u8)> = [(1, 2), (2, 2), (3, 1), (4, 1), (5, 1), (6, 1), (7, 4)]
        .iter()
        .flat_map(|&(id, cuts)| (4..4 + cuts).map(move |f| (Some(id), f)))
        .collect();
    for face in &every_cut {
        assert!(
            cut_faces_seen.contains(face),
            "the sweep never reaches template face {face:?}"
        );
    }
    assert!(compared > 100_000, "the sweep compared {compared} segments");
    assert!(
        starts_inside > 1_000,
        "the sweep starts inside a solid only {starts_inside} times"
    );
    assert!(
        failures.is_empty(),
        "first_ray_hit disagrees with the exact reference:\n{}",
        failures.join("\n")
    );
}

// ---------------------------------------------------------------------------------------------------------------------
// WALL-02a-fix

/// A start far outside the map is a contact at t = 0 in an out-of-bounds cell, for every mask and every direction,
/// and never panics (the review of WALL-02a found an overflow in the walk and a "clear" answer for these).
#[test]
fn a_far_out_of_bounds_start_is_an_immediate_contact_and_never_panics() {
    let map = rail_map();
    let details = set(&map, &[(24, 1)]);
    let cases = [
        (v(1e300, 5.0), v(1.5e300, 5.0)),
        (v(1e300, 5.0), v(f64::MAX, 5.0)),
        (v(-1e300, 5.0), v(-1.5e300, 5.0)),
        (v(1e300, 1e300), v(5.0, 5.0)),
        (v(5.0, -1e300), v(5.0, 1e300)),
        (v(-f64::MAX, -f64::MAX), v(f64::MAX, f64::MAX)),
        (v(f64::MAX, 112.5), v(-f64::MAX, 112.5)),
        (v(1e20, 1e20), v(1e20, 1e20)),
        (v(1e17, 5.0), v(1e17 + 1e4, 5.0)),
        (v(-1e6, 5.0), v(-1e6 - 1.0, 5.0)),
    ];
    for (a, b) in cases {
        for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT, 0] {
            let got = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
                first_ray_hit(&map, &details, a, b, mask)
            }));
            let Ok(got) = got else {
                panic!("{a:?} -> {b:?}, mask {mask}: first_ray_hit panicked");
            };
            let Ok(Some(c)) = got else {
                panic!("{a:?} -> {b:?}, mask {mask}: expected a contact at t 0 out of bounds, got {got:?}");
            };
            assert_eq!(c.t, 0.0, "{a:?} -> {b:?}, mask {mask}: t");
            assert_eq!(c.cell, None, "{a:?} -> {b:?}, mask {mask}: cell");
        }
    }
}
