//! WALL-02c oracle: disc bodies against per-cell detail shapes (docs/backlog/packets/WALL-02c.md).
//!
//! References, each independent of the production code:
//! - the existing whole-tile `geometry::circle_clear` (an empty table keeps its answer for every positive radius) and
//!   `geometry::segment_clear` (on whole tiles the exact sweep never blocks where legacy's three-ray sweep passes);
//! - an exhaustive reference in this file over every solid of a tiny map and every out-of-bounds cell around it. Each
//!   solid is written out as its polygon (vertices, not half-planes). The outcome (free, entering, penetrating) is decided
//!   in exact integer arithmetic (the distance from the swept segment to the polygon against the radius); the entry `t`
//!   is bracketed by bisection on the exact predicate "the disc at `t` overlaps the polygon's interior" over the grid
//!   `k / 2^44`, and the feature is the closest-point region on both sides of the bracket;
//! - hand-derived named cases: the planning file's 25 disc segments, the study's Warren cut and post, and the edge cases
//!   of the brief (touching, sliding, rounded corners, junctions, penetration, ties, out of bounds, refusals, huge input).
//!
//! Maps are built as in WALL-01, 02a and 02b. No `const` here (the content audit).
use super::detail::{disc_clear, first_disc_contact, BodyContact, BodyError, DetailSet};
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

/// 7 x 7, interior row 3 all LOW fence (`sealed` with the horizontal rail on 24, `opened` without it).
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

/// 8 x 8 with every template, whole WALL and whole LOW cells (the WALL-02a and 02b sweep map):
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

/// `PLAYER_RADIUS` (`packages/shared/src/constants.ts:62`), the study's disc.
fn radius() -> f64 {
    12.0
}

fn sweep(map: &TileMap, rows: &[(u32, u8)], a: Vec2, b: Vec2, mask: u8) -> BodyContact {
    first_disc_contact(map, &set(map, rows), a, b, radius(), mask).expect("finite input")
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
            "{what}: expected entering at t = {t} in cell {cell:?} through feature {f:?}, got {got:?}"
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
// The reference (independent of production: polygons written out, every cell, exact decisions)

/// The polygon of a solid in local cell coordinates, walked clockwise on screen (x east, y south, the solid on the
/// right): each vertex with the face index of the edge that leaves it (brief section 6, rule 1).
fn reference_polygon(template: Option<u8>) -> Vec<((i64, i64), u8)> {
    match template {
        None => vec![((0, 0), 1), ((32, 0), 2), ((32, 32), 3), ((0, 32), 0)],
        Some(1) => vec![((0, 12), 4), ((32, 12), 2), ((32, 20), 5), ((0, 20), 0)],
        Some(2) => vec![((12, 0), 1), ((20, 0), 5), ((20, 32), 3), ((12, 32), 4)],
        Some(3) => vec![
            ((12, 0), 1),
            ((32, 0), 2),
            ((32, 32), 3),
            ((0, 32), 0),
            ((0, 12), 4),
        ],
        Some(4) => vec![
            ((0, 0), 1),
            ((20, 0), 4),
            ((32, 12), 2),
            ((32, 32), 3),
            ((0, 32), 0),
        ],
        Some(5) => vec![
            ((0, 0), 1),
            ((32, 0), 2),
            ((32, 20), 4),
            ((20, 32), 3),
            ((0, 32), 0),
        ],
        Some(6) => vec![
            ((0, 0), 1),
            ((32, 0), 2),
            ((32, 32), 3),
            ((12, 32), 4),
            ((0, 20), 0),
        ],
        Some(7) => vec![((12, 12), 5), ((20, 12), 6), ((20, 20), 7), ((12, 20), 4)],
        Some(id) => panic!("no template {id}"),
    }
}

/// One solid in world coordinates doubled (so every input, a multiple of 0.5, is an integer).
struct RefSolid {
    /// 0 for a whole in-map square, the template id, or 8 for an out-of-bounds cell (for the coverage counts).
    kind: u8,
    /// Doubled world vertices, clockwise, with the face of the edge leaving each.
    verts: Vec<((i128, i128), u8)>,
}

/// The grid of the bisection: `t = k / 2^44`.
fn grid() -> i128 {
    1i128 << 44
}

/// A point on the move scaled by the grid: `a2 * 2^44 + k * d2` (doubled world coordinates times 2^44).
fn at(a2: (i128, i128), d2: (i128, i128), k: i128) -> (i128, i128) {
    (a2.0 * grid() + k * d2.0, a2.1 * grid() + k * d2.1)
}

fn edge(s: &RefSolid, i: usize) -> ((i128, i128), (i128, i128), u8) {
    let (u, f) = s.verts[i];
    let (w, _) = s.verts[(i + 1) % s.verts.len()];
    (u, (w.0 - u.0, w.1 - u.1), f)
}

/// `dist(P, S)` against `R`, both scaled by `scale` (P scaled, vertices and edges unscaled): Less, Equal or Greater.
fn cmp_point(s: &RefSolid, p: (i128, i128), rr: i128, scale: i128) -> Ordering {
    let mut inside = true;
    let mut best = Ordering::Greater;
    for i in 0..s.verts.len() {
        let (u, e, _) = edge(s, i);
        let (px, py) = (p.0 - u.0 * scale, p.1 - u.1 * scale);
        // Outward normal of a clockwise-on-screen edge: (ey, -ex).
        if e.1 * px - e.0 * py > 0 {
            inside = false;
        }
        let reach = (rr + e.0.abs().max(e.1.abs()) * scale) * 2;
        if px.abs() > reach || py.abs() > reach {
            continue;
        }
        let ee = e.0 * e.0 + e.1 * e.1;
        let proj = px * e.0 + py * e.1;
        let o = if proj <= 0 {
            (px * px + py * py).cmp(&(rr * rr))
        } else if proj >= ee * scale {
            let (qx, qy) = (px - e.0 * scale, py - e.1 * scale);
            (qx * qx + qy * qy).cmp(&(rr * rr))
        } else {
            let cross = px * e.1 - py * e.0;
            (cross * cross).cmp(&(rr * rr * ee))
        };
        best = best.min(o);
    }
    if inside {
        Ordering::Less
    } else {
        best
    }
}

/// Is the closed segment `a2 -> a2 + d2` (doubled, unscaled) meeting the closed polygon?
fn segment_meets(s: &RefSolid, a2: (i128, i128), d2: (i128, i128)) -> Option<(i128, i128)> {
    // Closed Cyrus-Beck: the segment parameter interval inside every edge's half-plane, as rationals (num, den > 0).
    let (mut lo, mut hi) = ((0i128, 1i128), (1i128, 1i128));
    for i in 0..s.verts.len() {
        let (u, e, _) = edge(s, i);
        let (nx, ny) = (e.1, -e.0);
        let num = -(nx * (a2.0 - u.0) + ny * (a2.1 - u.1));
        let den = nx * d2.0 + ny * d2.1;
        if den == 0 {
            if num < 0 {
                return None;
            }
            continue;
        }
        let t = if den < 0 { (-num, -den) } else { (num, den) };
        if den < 0 {
            if t.0 * lo.1 > lo.0 * t.1 {
                lo = t;
            }
        } else if t.0 * hi.1 < hi.0 * t.1 {
            hi = t;
        }
    }
    (lo.0 * hi.1 <= hi.0 * lo.1).then_some(lo)
}

/// `dist(segment, S)` against `R` (all doubled, unscaled), with a parameter `t* = (num, den)` on the segment where the
/// distance is least.
fn cmp_segment(
    s: &RefSolid,
    a2: (i128, i128),
    d2: (i128, i128),
    rr: i128,
) -> (Ordering, (i128, i128)) {
    if let Some(t) = segment_meets(s, a2, d2) {
        return (Ordering::Less, t);
    }
    let mut best = (cmp_point(s, a2, rr, 1), (0, 1));
    let b2 = (a2.0 + d2.0, a2.1 + d2.1);
    let at_b = cmp_point(s, b2, rr, 1);
    if at_b < best.0 {
        best = (at_b, (1, 1));
    }
    let dd = d2.0 * d2.0 + d2.1 * d2.1;
    for &(w, _) in &s.verts {
        let (px, py) = (w.0 - a2.0, w.1 - a2.1);
        let proj = px * d2.0 + py * d2.1;
        let (o, t) = if dd == 0 || proj <= 0 {
            ((px * px + py * py).cmp(&(rr * rr)), (0, 1))
        } else if proj >= dd {
            let (qx, qy) = (px - d2.0, py - d2.1);
            ((qx * qx + qy * qy).cmp(&(rr * rr)), (1, 1))
        } else {
            let cross = px * d2.1 - py * d2.0;
            ((cross * cross).cmp(&(rr * rr * dd)), (proj, dd))
        };
        if o < best.0 {
            best = (o, t);
        }
    }
    best
}

/// The feature whose region holds the scaled point `p` (outside the polygon): the lowest face whose closed slab holds
/// `p` on its outer side, else the vertex `8 + k` where `k` is the face of the edge arriving at it; with the unit normal.
fn region(s: &RefSolid, p: (i128, i128)) -> (u8, Vec2) {
    let mut found: Option<(u8, Vec2)> = None;
    for i in 0..s.verts.len() {
        let (u, e, f) = edge(s, i);
        let (px, py) = (p.0 - u.0 * grid(), p.1 - u.1 * grid());
        let ee = e.0 * e.0 + e.1 * e.1;
        let proj = px * e.0 + py * e.1;
        if e.1 * px - e.0 * py > 0
            && proj >= 0
            && proj <= ee * grid()
            && found.is_none_or(|g| f < g.0)
        {
            let len = (ee as f64).sqrt();
            found = Some((f, v(e.1 as f64 / len, -e.0 as f64 / len)));
        }
    }
    if let Some(found) = found {
        return found;
    }
    let n = s.verts.len();
    for j in 0..n {
        let (_, e_in, f_in) = edge(s, (j + n - 1) % n);
        let (w, e_out, _) = edge(s, j);
        let (px, py) = (p.0 - w.0 * grid(), p.1 - w.1 * grid());
        if px * e_in.0 + py * e_in.1 > 0 && px * e_out.0 + py * e_out.1 < 0 {
            let (x, y) = (px as f64, py as f64);
            let len = (x * x + y * y).sqrt();
            return (8 + f_in, v(x / len, y / len));
        }
    }
    panic!("reference: no region for a point outside the polygon")
}

/// What the reference reports.
#[derive(Clone, Debug)]
enum RefBody {
    Free,
    /// Bracket `(lo_k, lo_k + 1)` of the entry on the grid, owner cell, the accepted features (one, or the two sides of
    /// a junction the bracket straddles) with their unit normals.
    Entering(i128, Option<u32>, Vec<(u8, Vec2)>),
    Penetrating(Option<u32>),
}

/// A candidate entry: the bracket's lower grid index, owner cell, accepted features, the solid's kind (as in
/// `Seen::features`) and whether the disc started touching it and entered at once.
type RefEntry = (i128, Option<u32>, Vec<(u8, Vec2)>, u8, bool);

/// Counts of what the reference saw, for the coverage floors.
#[derive(Default, Debug)]
struct Seen {
    /// (kind: 0 whole square, 1-7 template, 8 out of bounds; feature index) entered as the winning contact.
    features: std::collections::BTreeSet<(u8, u8)>,
    entering: usize,
    entering_from_touch: usize,
    vertex: usize,
    penetrating: usize,
    free: usize,
    free_touching: usize,
    out_of_bounds: usize,
    /// Winning entries tied at their bracket with another cell (out of bounds against out of bounds not counted).
    cell_ties: usize,
    /// Winning entries whose bracket straddles an edge-vertex junction (both features accepted).
    junctions: usize,
    zero_length: usize,
}

fn doubled(x: f64) -> i128 {
    let d = x * 2.0;
    assert!(
        d == d.trunc() && d.abs() < 1e6,
        "{x} is not a small multiple of 0.5"
    );
    d as i128
}

/// Every in-map solid that blocks `mask` and every out-of-bounds cell within three cells of the map, each decided
/// exactly; the earliest contact by (bracket, owner cell with out of bounds first, feature index); penetration first,
/// least cell.
fn reference(
    map: &TileMap,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    r: f64,
    mask: u8,
    seen: &mut Seen,
) -> RefBody {
    let a2 = (doubled(a.x), doubled(a.y));
    let d2 = (doubled(b.x) - a2.0, doubled(b.y) - a2.1);
    let rr = doubled(r);
    for p in [a, b] {
        for (x, n) in [(p.x, map.w), (p.y, map.h)] {
            assert!(
                x - r > -96.0 && x + r < f64::from(n) * 32.0 + 96.0,
                "reference window too small for {p:?} radius {r}"
            );
        }
    }
    // Broad phase, conservative: a cell whose closed square misses the swept bounding box grown by r cannot be met.
    let lo2 = (a2.0.min(a2.0 + d2.0) - rr, a2.1.min(a2.1 + d2.1) - rr);
    let hi2 = (a2.0.max(a2.0 + d2.0) + rr, a2.1.max(a2.1 + d2.1) + rr);
    let mut pen: Option<Option<u32>> = None;
    let mut best: Option<RefEntry> = None;
    let mut touching = false;
    let mut tie = false;
    for cy in -3..=i64::from(map.h) + 2 {
        for cx in -3..=i64::from(map.w) + 2 {
            let (ox, oy) = (i128::from(cx) * 64, i128::from(cy) * 64);
            if ox > hi2.0 || ox + 64 < lo2.0 || oy > hi2.1 || oy + 64 < lo2.1 {
                continue;
            }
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
            let solid = RefSolid {
                kind: if cell.is_none() {
                    8
                } else {
                    template.unwrap_or(0)
                },
                verts: reference_polygon(template)
                    .into_iter()
                    .map(|((x, y), f)| ((ox + 2 * i128::from(x), oy + 2 * i128::from(y)), f))
                    .collect(),
            };
            let start = cmp_point(&solid, a2, rr, 1);
            if start == Ordering::Less {
                if pen.is_none_or(|p| cell < p) {
                    pen = Some(cell);
                }
                continue;
            }
            let (o, tstar) = cmp_segment(&solid, a2, d2, rr);
            match o {
                Ordering::Greater => continue,
                Ordering::Equal => {
                    touching = true;
                    continue;
                }
                Ordering::Less => {}
            }
            // A grid point where the disc overlaps: next to t*, where the distance is least.
            let k0 = tstar.0 * grid() / tstar.1;
            let inside =
                |k: i128| cmp_point(&solid, at(a2, d2, k), rr * grid(), grid()) == Ordering::Less;
            let mut hi = [k0, k0 + 1]
                .into_iter()
                .find(|&k| k <= grid() && inside(k))
                .expect("reference: an overlap shorter than the grid step");
            let mut lo = 0i128;
            while hi - lo > 1 {
                let mid = (lo + hi) / 2;
                if inside(mid) {
                    hi = mid;
                } else {
                    lo = mid;
                }
            }
            let f_in = region(&solid, at(a2, d2, hi));
            let f_out = region(&solid, at(a2, d2, lo));
            let mut features = vec![f_in];
            if f_out.0 != f_in.0 {
                features.push(f_out);
                features.sort_by_key(|f| f.0);
            }
            let from_touch = start == Ordering::Equal && lo == 0;
            let cand = (lo, cell, features, solid.kind, from_touch);
            best = match best {
                None => Some(cand),
                Some(bst) => match cand.0.cmp(&bst.0) {
                    Ordering::Less => {
                        tie = false;
                        Some(cand)
                    }
                    Ordering::Greater => Some(bst),
                    Ordering::Equal => {
                        if cand.1.is_some() || bst.1.is_some() {
                            tie = true;
                        }
                        if (cand.1, cand.2[0].0) < (bst.1, bst.2[0].0) {
                            Some(cand)
                        } else {
                            Some(bst)
                        }
                    }
                },
            };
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
        Some((lo, cell, features, kind, from_touch)) => {
            seen.entering += 1;
            if tie {
                seen.cell_ties += 1;
            }
            if from_touch {
                seen.entering_from_touch += 1;
            }
            if cell.is_none() {
                seen.out_of_bounds += 1;
            }
            if features.len() > 1 {
                seen.junctions += 1;
            }
            if features[0].0 >= 8 {
                seen.vertex += 1;
            }
            for f in &features {
                seen.features.insert((kind, f.0));
            }
            RefBody::Entering(lo, cell, features)
        }
    }
}

/// Production against the reference on one move; `None` when they agree. `t` within 1e-10 of the bracket's middle (the
/// bracket is 2^-44 wide), the cell, the feature index and the unit normal (1e-9).
#[allow(clippy::too_many_arguments)]
fn disagreement(
    map: &TileMap,
    details: &DetailSet,
    rows: &[(u32, u8)],
    a: Vec2,
    b: Vec2,
    r: f64,
    mask: u8,
    seen: &mut Seen,
) -> Option<String> {
    let got = match first_disc_contact(map, details, a, b, r, mask) {
        Ok(got) => got,
        Err(e) => {
            return Some(format!(
                "{a:?} -> {b:?} radius {r} mask {mask}: refused {e:?}"
            ))
        }
    };
    let want = reference(map, rows, a, b, r, mask, seen);
    let same = match (&got, &want) {
        (BodyContact::Free, RefBody::Free) => true,
        (BodyContact::Penetrating { cell }, RefBody::Penetrating(w)) => cell == w,
        (BodyContact::Entering { t, cell, feature }, RefBody::Entering(lo, wc, features)) => {
            let mid = (*lo as f64 + 0.5) / grid() as f64;
            (t - mid).abs() <= 1e-10
                && cell == wc
                && features.iter().any(|&(i, n)| {
                    feature.index == i
                        && (feature.normal.x - n.x).abs() <= 1e-9
                        && (feature.normal.y - n.y).abs() <= 1e-9
                })
        }
        _ => false,
    };
    (!same)
        .then(|| format!("{a:?} -> {b:?} radius {r} mask {mask}: got {got:?}, reference {want:?}"))
}

/// Coordinates along one axis that put the disc's rim (radius `r`) on a grid line, a cut line (12, 20) or a bevel
/// vertex, the centre on them, and half a unit either side; inside `[lo, hi]`.
fn key_coordinates(cells: u32, r: f64, lo: f64, hi: f64) -> Vec<f64> {
    let mut out = vec![];
    for g in 0..=cells {
        for line in [0.0, 12.0, 16.0, 20.0] {
            let at = f64::from(g) * 32.0 + line;
            for shift in [0.0, r, -r, 6.0, -6.0, 9.0, -9.0] {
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

/// `PLAYER_RADIUS`, a speck, half a rail, half a tile, an odd half-unit and more than a tile (two rings of cells).
fn radii() -> [f64; 6] {
    [12.0, 0.5, 6.0, 16.0, 20.5, 40.0]
}

fn masks() -> [u8; 5] {
    [MASK_MOVE, MASK_MELEE, MASK_SIGHT, TILE_LOW, 0]
}

// ---------------------------------------------------------------------------------------------------------------------
// The planning file's disc segments (absolute coordinates, owner (3,3) at (96,96)) and the study's cases

#[test]
fn the_planning_disc_segments_and_the_studys_warren_cut_and_post() {
    let (low, rail, bevel, floor) = (rail_map(), rail_map(), bevel_map(), floor_map());
    let (h_rail, v_rail, nw, post) = ([(24, 1)], [(24, 2)], [(24, 3)], [(24, 7)]);
    let m = MASK_MOVE;

    // P11: the whole LOW square, entered through its north side when the rim reaches y 96.
    assert_entering(
        "P11 whole LOW",
        sweep(&low, &[], v(112.0, 80.0), v(112.0, 144.0), m),
        0.0625,
        Some(24),
        (1, 0.0, -1.0),
    );
    // P12-P15: the rails, centre stops 12 from the strip on each side.
    assert_entering(
        "P12 rail southbound",
        sweep(&rail, &h_rail, v(112.0, 80.0), v(112.0, 144.0), m),
        0.25,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_entering(
        "P13 rail northbound",
        sweep(&rail, &h_rail, v(112.0, 144.0), v(112.0, 80.0), m),
        0.25,
        Some(24),
        (5, 0.0, 1.0),
    );
    assert_entering(
        "P14 vertical rail eastbound",
        sweep(&rail, &v_rail, v(80.0, 112.0), v(144.0, 112.0), m),
        0.25,
        Some(24),
        (4, -1.0, 0.0),
    );
    assert_entering(
        "P15 vertical rail westbound",
        sweep(&rail, &v_rail, v(144.0, 112.0), v(80.0, 112.0), m),
        0.25,
        Some(24),
        (5, 1.0, 0.0),
    );
    // P16-P20: leave from touching, finish touching, enter from touching (t 0), slide along, enter at 2/3.
    assert_free(
        "P16 leaves from touching",
        sweep(&rail, &h_rail, v(112.0, 96.0), v(112.0, 91.0), m),
    );
    assert_free(
        "P17 finishes touching",
        sweep(&rail, &h_rail, v(112.0, 91.0), v(112.0, 96.0), m),
    );
    assert_entering(
        "P18 enters from touching",
        sweep(&rail, &h_rail, v(112.0, 96.0), v(112.0, 97.0), m),
        0.0,
        Some(24),
        (4, 0.0, -1.0),
    );
    assert_free(
        "P19 slides along the rail",
        sweep(&rail, &h_rail, v(100.0, 96.0), v(124.0, 96.0), m),
    );
    assert_entering(
        "P20",
        sweep(&rail, &h_rail, v(112.0, 95.0), v(112.0, 96.5), m),
        2.0 / 3.0,
        Some(24),
        (4, 0.0, -1.0),
    );
    // P43 (the study's Warren cut, "disc center x = -sqrt 80"): at local y 4 eastbound the disc meets the NW bevel's
    // vertex (0,12), which ends face 0: index 8, normal from the vertex to the centre.
    let s80 = 80f64.sqrt();
    assert_entering(
        "P43 NW bevel vertex",
        sweep(&bevel, &nw, v(80.0, 100.0), v(144.0, 100.0), m),
        (16.0 - s80) / 64.0,
        Some(24),
        (8, -s80 / 12.0, -8.0 / 12.0),
    );
    // P44: at local y 0 the disc meets the cut itself, centre at local x 12 - 12 sqrt 2.
    assert_entering(
        "P44 NW bevel cut",
        sweep(&bevel, &nw, v(80.0, 96.0), v(144.0, 96.0), m),
        (28.0 - 12.0 * 2f64.sqrt()) / 64.0,
        Some(24),
        (4, -r2(), -r2()),
    );
    // P59-P71: the post [12,20]^2 crossed southbound at local x -1 .. 33. Its north-west vertex (12,12) ends face 4
    // (index 12), its north-east vertex (20,12) ends face 5 (index 13); between them the north side, face 5.
    for (id, x) in [("P59", 95.0), ("P60", 96.0), ("P70", 128.0), ("P71", 129.0)] {
        assert_free(
            &format!("{id} passes the post (P60, P70 touching)"),
            sweep(&floor, &post, v(x, 80.0), v(x, 144.0), m),
        );
    }
    for (id, x, vx, index) in [
        ("P61", 97.0, 108.0, 12u8),
        ("P62", 98.0, 108.0, 12),
        ("P63", 99.0, 108.0, 12),
        ("P64", 106.5, 108.0, 12),
        ("P66", 117.5, 116.0, 13),
        ("P67", 125.0, 116.0, 13),
        ("P68", 126.0, 116.0, 13),
        ("P69", 127.0, 116.0, 13),
    ] {
        let dx = x - vx;
        let dy = (144.0_f64 - dx * dx).sqrt();
        assert_entering(
            &format!("{id} post vertex"),
            sweep(&floor, &post, v(x, 80.0), v(x, 144.0), m),
            (28.0 - dy) / 64.0,
            Some(24),
            (index, dx / 12.0, -dy / 12.0),
        );
    }
    assert_entering(
        "P65 post north side",
        sweep(&floor, &post, v(112.0, 80.0), v(112.0, 144.0), m),
        0.25,
        Some(24),
        (5, 0.0, -1.0),
    );
}

#[test]
fn rounded_corners_junctions_touching_and_sliding() {
    let floor = floor_map();
    let post = [(24, 7)];
    let d = set(&floor, &post);
    let m = MASK_MOVE;
    // Half-planes alone over-block: centre local (3,3) is 9 sqrt 2 > 12 from the post's corner, (4,4) is 8 sqrt 2 < 12.
    assert_eq!(disc_clear(&floor, &d, v(99.0, 99.0), 12.0, m), Ok(true));
    assert_eq!(disc_clear(&floor, &d, v(100.0, 100.0), 12.0, m), Ok(false));
    // Exactly 12 from the corner along the axis: touching is clear.
    assert_eq!(disc_clear(&floor, &d, v(108.0, 96.0), 12.0, m), Ok(true));
    assert_eq!(disc_clear(&floor, &d, v(108.0, 96.5), 12.0, m), Ok(false));
    // A diagonal pass outside the rounded corner (closest approach 9 sqrt 2) is free; the box-like hull would block it.
    assert_free(
        "diagonal past the rounded corner",
        sweep(&floor, &post, v(87.0, 111.0), v(111.0, 87.0), m),
    );
    // The diagonal straight at the corner meets the vertex circle: centre (108 - 6 sqrt 2, 108 - 6 sqrt 2).
    let c = 108.0 - 6.0 * 2f64.sqrt();
    assert_entering(
        "diagonal at the corner",
        sweep(&floor, &post, v(84.0, 84.0), v(108.0, 108.0), m),
        (c - 84.0) / 24.0,
        Some(24),
        (12, -r2(), -r2()),
    );
    // Junctions: a centre straight above a vertex is in the closed slab of the edge; the edge's lower index wins.
    assert_entering(
        "junction above the north-west vertex",
        sweep(&floor, &post, v(108.0, 80.0), v(108.0, 144.0), m),
        0.25,
        Some(24),
        (5, 0.0, -1.0),
    );
    assert_entering(
        "junction above the north-east vertex",
        sweep(&floor, &post, v(116.0, 80.0), v(116.0, 144.0), m),
        0.25,
        Some(24),
        (5, 0.0, -1.0),
    );
    assert_entering(
        "junction left of the north-west vertex",
        sweep(&floor, &post, v(80.0, 108.0), v(144.0, 108.0), m),
        0.25,
        Some(24),
        (4, -1.0, 0.0),
    );
    // Finishing tangent to the post's west side, having passed outside its vertex circle, is free.
    assert_free(
        "finishing tangent past the vertex circle",
        sweep(&floor, &post, v(96.0, 80.0), v(96.0, 108.0), m),
    );
    // Sliding along an offset edge, starting and ending on the arcs.
    assert_free(
        "along the north offset edge",
        sweep(&floor, &post, v(100.0, 96.0), v(124.0, 96.0), m),
    );
    // The sealed rail (study section 14): a disc on the rail's tangent line, local y 0, slides west until its rim
    // reaches the corner of the whole LOW neighbour 23 at local x 12: the junction is that cell's east face.
    let sealed = sealed_map();
    let rows = [(24, 1)];
    let ds = set(&sealed, &rows);
    for x in [108.0, 112.0, 116.0] {
        assert_eq!(
            disc_clear(&sealed, &ds, v(x, 96.0), 12.0, m),
            Ok(true),
            "sealed: local ({}, 0) is legal",
            x - 96.0
        );
    }
    assert_eq!(
        disc_clear(&sealed, &ds, v(112.0, 100.0), 12.0, m),
        Ok(false)
    );
    assert_entering(
        "sealed: slide into the neighbour's corner",
        sweep(&sealed, &rows, v(112.0, 96.0), v(104.0, 96.0), m),
        0.5,
        Some(23),
        (2, 1.0, 0.0),
    );
    assert_entering(
        "sealed: direct travel",
        sweep(&sealed, &rows, v(112.0, 80.0), v(112.0, 144.0), m),
        0.25,
        Some(24),
        (4, 0.0, -1.0),
    );
    // Opened (the owner removed): the disc passes 16 from both whole neighbours.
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
        sweep(&opened, &[], v(112.0, 80.0), v(112.0, 144.0), m),
    );
}

#[test]
fn penetration_is_reported_never_free_and_masks_choose_the_solids() {
    let rail = rail_map();
    let h_rail = [(24, 1)];
    let m = MASK_MOVE;
    // Local (16,4): 8 from the strip. Moving away, along, or not at all: penetrating.
    for b in [v(112.0, 60.0), v(130.0, 100.0), v(112.0, 100.0)] {
        assert_penetrating(
            "inside the rail's rounded hull",
            sweep(&rail, &h_rail, v(112.0, 100.0), b, m),
            Some(24),
        );
    }
    // Sight passes the rail, melee does not.
    assert_free(
        "sight over the rail",
        sweep(&rail, &h_rail, v(112.0, 80.0), v(112.0, 144.0), MASK_SIGHT),
    );
    assert_entering(
        "melee into the rail",
        sweep(&rail, &h_rail, v(112.0, 80.0), v(112.0, 144.0), MASK_MELEE),
        0.25,
        Some(24),
        (4, 0.0, -1.0),
    );
    // Two walls overlapped at once (corner map: 17 north, 23 west of the corner (96,96)): the lower cell.
    let corner = corner_map();
    assert_penetrating(
        "two walls",
        sweep(&corner, &[], v(100.0, 100.0), v(150.0, 150.0), m),
        Some(17),
    );
    // Two cells entered at one t (the sealed row, centre on the grid line x 128): the lower cell.
    let sealed = sealed_map();
    assert_entering(
        "two cells at one t",
        sweep(&sealed, &[], v(128.0, 60.0), v(128.0, 100.0), m),
        0.6,
        Some(24),
        (1, 0.0, -1.0),
    );
    // The concave corner (96,96) between 17 and 23, approached diagonally from the south-east: 17's south face and
    // 23's east face at one t, the lower cell.
    assert_entering(
        "into the concave corner",
        sweep(&corner, &[], v(140.0, 140.0), v(100.0, 100.0), m),
        0.8,
        Some(17),
        (3, 0.0, 1.0),
    );
}

#[test]
fn out_of_bounds_blocks_every_mask() {
    let map = floor_map();
    let empty = set(&map, &[]);
    for mask in masks() {
        // Reaching outside the map: penetrating, out of bounds, for every mask.
        assert_penetrating(
            &format!("reaching west, mask {mask}"),
            first_disc_contact(&map, &empty, v(11.5, 100.0), v(50.0, 100.0), 12.0, mask)
                .expect("finite"),
            None,
        );
        assert_eq!(
            disc_clear(&map, &empty, v(100.0, 212.5), 12.0, mask),
            Ok(false),
            "reaching south, mask {mask}"
        );
    }
    // Under a mask the border does not block (TILE_LOW), the disc leaves the map through the facing side.
    let low = TILE_LOW;
    for (what, a, b, t, f) in [
        ("west", v(40.0, 100.0), v(0.0, 100.0), 0.7, (2, 1.0, 0.0)),
        ("north", v(100.0, 40.0), v(100.0, 0.0), 0.7, (3, 0.0, 1.0)),
        (
            "east",
            v(184.0, 100.0),
            v(224.0, 100.0),
            0.7,
            (0, -1.0, 0.0),
        ),
        (
            "south",
            v(100.0, 184.0),
            v(100.0, 224.0),
            0.7,
            (1, 0.0, -1.0),
        ),
        (
            "west from touching",
            v(12.0, 100.0),
            v(0.0, 100.0),
            0.0,
            (2, 1.0, 0.0),
        ),
        (
            "west on a grid line",
            v(40.0, 96.0),
            v(0.0, 96.0),
            0.7,
            (2, 1.0, 0.0),
        ),
        (
            "through the map corner",
            v(40.0, 40.0),
            v(0.0, 0.0),
            0.7,
            (2, 1.0, 0.0),
        ),
    ] {
        assert_entering(
            what,
            first_disc_contact(&map, &empty, a, b, 12.0, low).expect("finite"),
            t,
            None,
            f,
        );
    }
}

#[test]
fn nonfinite_and_bad_radii_are_refused_and_huge_input_terminates() {
    let map = rail_map();
    let d = set(&map, &[(24, 1)]);
    let m = MASK_MOVE;
    let ok = [112.5, 90.5, 112.5, 140.5, 12.0];
    for bad in [f64::NAN, f64::INFINITY, f64::NEG_INFINITY] {
        for i in 0..5 {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                first_disc_contact(&map, &d, v(x[0], x[1]), v(x[2], x[3]), x[4], m),
                Err(BodyError::NonFinite),
                "first_disc_contact with argument {i} = {bad}"
            );
        }
        for i in [0, 1, 4] {
            let mut x = ok;
            x[i] = bad;
            assert_eq!(
                disc_clear(&map, &d, v(x[0], x[1]), x[4], m),
                Err(BodyError::NonFinite),
                "disc_clear with argument {i} = {bad}"
            );
        }
    }
    // NaN wins over a bad radius: nonfinite is checked first.
    assert_eq!(
        first_disc_contact(&map, &d, v(f64::NAN, 0.0), v(0.0, 0.0), 0.0, m),
        Err(BodyError::NonFinite)
    );
    for bad in [0.0, -0.0, -1.0, -f64::MAX] {
        assert_eq!(
            first_disc_contact(&map, &d, v(ok[0], ok[1]), v(ok[2], ok[3]), bad, m),
            Err(BodyError::Extent),
            "first_disc_contact with radius {bad}"
        );
        assert_eq!(
            disc_clear(&map, &d, v(ok[0], ok[1]), bad, m),
            Err(BodyError::Extent),
            "disc_clear with radius {bad}"
        );
    }
    // Huge finite input is valid: the query terminates with a contact.
    let start = v(112.5, 90.5);
    for b in [v(1e300, 1e300), v(f64::MAX, -f64::MAX), v(-1e300, 90.5)] {
        match first_disc_contact(&map, &d, start, b, 12.0, m) {
            Ok(BodyContact::Entering { t, .. }) => {
                assert!((0.0..1.0).contains(&t), "{start:?} -> {b:?}: t {t}")
            }
            got => panic!("{start:?} -> {b:?}: expected an entry, got {got:?}"),
        }
    }
    for (a, b, r) in [
        (v(-1e300, 5.0), v(5.0, 5.0), 12.0),
        (v(-f64::MAX, -f64::MAX), v(f64::MAX, f64::MAX), 12.0),
        (start, start, 1e300),
        (start, v(f64::MAX, f64::MAX), f64::MAX),
    ] {
        assert_eq!(
            first_disc_contact(&map, &d, a, b, r, m),
            Ok(BodyContact::Penetrating { cell: None }),
            "{a:?} -> {b:?} radius {r}"
        );
    }
    assert_eq!(disc_clear(&map, &d, start, f64::MAX, m), Ok(false));
}

// ---------------------------------------------------------------------------------------------------------------------
// Sweeps

/// Points on every grid line, cut line and touching position of each radius, over three maps (section 7).
#[test]
fn control_an_empty_table_is_the_existing_circle_clear() {
    let mut checked = 0usize;
    for map in [floor_map(), corner_map(), mixed_map()] {
        let empty = set(&map, &[]);
        let edge = f64::from(map.w) * 32.0;
        for r in radii() {
            let xs = key_coordinates(map.w, r, -30.0, edge + 30.0);
            for &y in &xs {
                for &x in &xs {
                    for mask in masks() {
                        let p = v(x, y);
                        let want = geometry::circle_clear(&map, p, r, mask);
                        assert_eq!(
                            disc_clear(&map, &empty, p, r, mask),
                            Ok(want),
                            "{p:?} radius {r} mask {mask}"
                        );
                        checked += 1;
                    }
                }
            }
        }
    }
    assert!(checked > 200_000, "{checked} points");
}

/// With detail: `disc_clear` is the reference's "no penetration", and is the zero-length `first_disc_contact`.
#[test]
fn disc_clear_is_the_rounded_hulls_and_the_zero_length_move() {
    let map = mixed_map();
    let rows = mixed_rows();
    let d = set(&map, &rows);
    let mut seen = Seen::default();
    let (mut blocked, mut clear) = (0usize, 0usize);
    for r in radii() {
        let xs = key_coordinates(map.w, r, -20.0, 276.0);
        for (k, &y) in xs.iter().enumerate() {
            for (j, &x) in xs.iter().enumerate() {
                let p = v(x, y);
                let mask = masks()[(j + k) % 5];
                let want = !matches!(
                    reference(&map, &rows, p, p, r, mask, &mut seen),
                    RefBody::Penetrating(_)
                );
                assert_eq!(
                    disc_clear(&map, &d, p, r, mask),
                    Ok(want),
                    "disc_clear {p:?} radius {r} mask {mask}"
                );
                let zero = first_disc_contact(&map, &d, p, p, r, mask);
                assert!(
                    match zero {
                        Ok(BodyContact::Free) => want,
                        Ok(BodyContact::Penetrating { .. }) => !want,
                        _ => false,
                    },
                    "zero-length move at {p:?} radius {r} mask {mask}: {zero:?}, clear {want}"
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

/// The corridor and the rounded corners, pinned by results: moves between key coordinates (rim on grid lines, cut
/// lines and vertices, and half a unit off), along a shared row or column three times in ten, diagonally one time in
/// five, zero length one time in twenty.
#[test]
fn the_reference_agrees_on_every_move() {
    let map = mixed_map();
    let rows = mixed_rows();
    let d = set(&map, &rows);
    let mut seen = Seen::default();
    let mut pick = Pick(0x0057_414c_4c30_3263);
    let mut failures = vec![];
    let mut n = 0usize;
    for r in radii() {
        let xs = key_coordinates(map.w, r, -20.0, 276.0);
        for _ in 0..20_000 {
            let a = v(pick.of(&xs), pick.of(&xs));
            let b = match pick.next() % 20 {
                0 => a,
                1..=3 => v(a.x, pick.of(&xs)),
                4..=6 => v(pick.of(&xs), a.y),
                7..=10 => {
                    let s = pick.of(&[4.0, 8.0, 16.0, 24.5, 32.0, 48.0]);
                    v(
                        a.x + s * pick.of(&[1.0, -1.0]),
                        a.y + s * pick.of(&[1.0, -1.0]),
                    )
                }
                _ => v(pick.of(&xs), pick.of(&xs)),
            };
            if b.x.max(b.y) > 276.0 || b.x.min(b.y) < -20.0 {
                continue;
            }
            let mask = masks()[(pick.next() % 5) as usize];
            n += 1;
            if let Some(f) = disagreement(&map, &d, &rows, a, b, r, mask, &mut seen) {
                failures.push(f);
            }
        }
    }
    assert!(
        failures.is_empty(),
        "{} of {n} moves disagree with the reference; first 10:\n{}",
        failures.len(),
        failures
            .iter()
            .take(10)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
    // Coverage floors: what the sweep reached, so a passing run means something.
    for (kind, feature) in [
        (0u8, 0u8),
        (0, 1),
        (0, 2),
        (0, 3),
        (0, 8),
        (0, 9),
        (0, 10),
        (0, 11),
        (1, 4),
        (1, 5),
        (2, 4),
        (2, 5),
        (3, 4),
        (3, 8),
        (3, 12),
        (4, 4),
        (4, 9),
        (4, 12),
        (5, 4),
        (5, 8),
        (5, 10),
        (6, 4),
        (6, 11),
        (6, 12),
        (7, 4),
        (7, 5),
        (7, 6),
        (7, 7),
        (7, 12),
        (7, 13),
        (7, 14),
        (7, 15),
        (8, 0),
        (8, 1),
        (8, 2),
        (8, 3),
    ] {
        assert!(
            seen.features.contains(&(kind, feature)),
            "no move entered feature {feature} of kind {kind} (0 whole, 1-7 templates, 8 out of bounds): {seen:?}"
        );
    }
    assert!(seen.entering > 12_000, "{seen:?}");
    assert!(seen.vertex > 1_500, "{seen:?}");
    assert!(seen.entering_from_touch > 150, "{seen:?}");
    assert!(seen.penetrating > 40_000, "{seen:?}");
    assert!(seen.free > 10_000, "{seen:?}");
    assert!(seen.free_touching > 250, "{seen:?}");
    assert!(seen.out_of_bounds > 2_500, "{seen:?}");
    assert!(seen.cell_ties > 10, "{seen:?}");
    assert!(seen.junctions > 15, "{seen:?}");
    assert!(seen.zero_length > 3_000, "{seen:?}");
}

/// On whole tiles the exact sweep blocks only where legacy's three-ray disc sweep blocks (its rays are closed, so it
/// also blocks grazes the exact sweep lets slide: not pinned). Radii up to half a tile.
#[test]
fn on_whole_tiles_the_exact_sweep_blocks_only_where_the_three_ray_sweep_does() {
    let mut pick = Pick(0x3352_4163);
    let mut checked = 0usize;
    for map in [floor_map(), corner_map(), mixed_map()] {
        let empty = set(&map, &[]);
        let edge = f64::from(map.w) * 32.0;
        for r in [12.0, 0.5, 6.0, 16.0] {
            let xs = key_coordinates(map.w, r, 0.0, edge);
            for _ in 0..10_000 {
                let a = v(pick.of(&xs), pick.of(&xs));
                let b = match pick.next() % 3 {
                    0 => v(a.x, pick.of(&xs)),
                    1 => v(pick.of(&xs), a.y),
                    _ => v(pick.of(&xs), pick.of(&xs)),
                };
                let mask = masks()[(pick.next() % 5) as usize];
                let exact = first_disc_contact(&map, &empty, a, b, r, mask).expect("finite");
                if exact != BodyContact::Free {
                    assert!(
                        !geometry::segment_clear(&map, a, b, r, mask),
                        "{a:?} -> {b:?} radius {r} mask {mask}: exact {exact:?}, three-ray sweep clear"
                    );
                }
                checked += 1;
            }
        }
    }
    assert!(checked >= 120_000);
}
