//! WALL-02f oracle: disc bodies against fine detail shapes (docs/backlog/packets/WALL-02f.md).
//!
//! An exact-predicate reference independent of the production code: each part of each cell (and every outside cell)
//! written out as its exact polygon (vertices from the integer half-planes); "the disc at p overlaps the part" and
//! "the disc moving from a to p overlaps the part somewhere" decided in i128 integers on a 2^-26 grid of the move; the
//! entry bracketed by bisection on the second predicate; the feature by the closest-feature region at both ends of the
//! bracket. A seeded sweep over random fine worlds (WALL-02e's generator) compares production with it; hand-worked
//! cases pin 1-unit slivers, gaps of exact body width, 1:31 slopes and the rounded corners of slanted vertices.
//! No `const` here (the content audit).
use super::detail::{disc_clear, first_disc_contact, BodyContact, DetailSet, FineRow};
use super::detail_fine_ref_tests::{
    admitted, cell_parts, coord, e8, fine_set, masks, normal_is, random_world, reachable_vertices,
    rect, row, template_cuts, v, Pick, Planes,
};
use crate::{
    map::{MASK_MOVE, TILE_FLOOR, TILE_LOW, TILE_WALL},
    TileMap, Vec2,
};
use std::cmp::Ordering;

// ---------------------------------------------------------------------------------------------------------------------
// Exact polygons

/// A rational point `(x / d, y / d)`, `d > 0`, in local units.
#[derive(Clone, Copy, Debug)]
struct Pt {
    x: i128,
    y: i128,
    d: i128,
}

impl Pt {
    fn same(self, o: Pt) -> bool {
        self.x * o.d == o.x * self.d && self.y * o.d == o.y * self.d
    }
    fn f64(self) -> (f64, f64) {
        (self.x as f64 / self.d as f64, self.y as f64 / self.d as f64)
    }
}

/// One edge of a part's polygon: its face, integer normal and constant, and its ends walking clockwise on screen
/// (the tangent `(-ny, nx)` points from `start` to `end`).
#[derive(Clone, Copy, Debug)]
struct Edge {
    face: u8,
    n: (i128, i128),
    c: i128,
    start: Pt,
    end: Pt,
}

/// A part as a polygon: its faces, vertices, edges (faces bounding a positive length) and, per vertex, its feature
/// index `8 + k` (the lowest face whose edge ends there).
#[derive(Clone, Debug)]
struct Poly {
    faces: Planes,
    verts: Vec<(Pt, u8)>,
    edges: Vec<Edge>,
}

fn poly(faces: &Planes) -> Poly {
    let mut verts: Vec<Pt> = vec![];
    for i in 0..faces.len() {
        for j in i + 1..faces.len() {
            let (a1, b1, c1) = (
                i128::from(faces[i].0),
                i128::from(faces[i].1),
                i128::from(faces[i].2),
            );
            let (a2, b2, c2) = (
                i128::from(faces[j].0),
                i128::from(faces[j].1),
                i128::from(faces[j].2),
            );
            let det = a1 * b2 - a2 * b1;
            if det == 0 {
                continue;
            }
            let s = det.signum();
            let p = Pt {
                x: s * (c1 * b2 - c2 * b1),
                y: s * (a1 * c2 - a2 * c1),
                d: s * det,
            };
            let feasible = faces
                .iter()
                .all(|&(a, b, c)| i128::from(a) * p.x + i128::from(b) * p.y <= i128::from(c) * p.d);
            if feasible && !verts.iter().any(|q| q.same(p)) {
                verts.push(p);
            }
        }
    }
    let mut edges = vec![];
    for (k, &(nx, ny, c)) in faces.iter().enumerate() {
        let (nx, ny, c) = (i128::from(nx), i128::from(ny), i128::from(c));
        let on: Vec<Pt> = verts
            .iter()
            .copied()
            .filter(|p| nx * p.x + ny * p.y == c * p.d)
            .collect();
        if on.len() < 2 {
            continue;
        }
        // Order along the tangent (-ny, nx): compare (-ny x + nx y) / d exactly.
        let key = |p: &Pt| (-ny * p.x + nx * p.y, p.d);
        let cmp = |p: &Pt, q: &Pt| {
            let (a, ad) = key(p);
            let (b, bd) = key(q);
            (a * bd).cmp(&(b * ad))
        };
        let start = *on.iter().min_by(|p, q| cmp(p, q)).expect("two points");
        let end = *on.iter().max_by(|p, q| cmp(p, q)).expect("two points");
        edges.push(Edge {
            face: k as u8,
            n: (nx, ny),
            c,
            start,
            end,
        });
    }
    let verts = verts
        .into_iter()
        .map(|p| {
            let k = edges
                .iter()
                .filter(|e| e.end.same(p))
                .map(|e| e.face)
                .min()
                .expect("an edge ends at every vertex");
            (p, 8 + k)
        })
        .collect();
    Poly {
        faces: faces.clone(),
        verts,
        edges,
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Exact predicates on the grid of the move: a point is `(X, Y) / s` in local units, s = 8 * 2^26.

fn grid_bits() -> u32 {
    26
}

fn scale() -> i128 {
    8 << grid_bits()
}

/// Is the closed polygon within distance < r (`rs = r * s`) of the point `p` (scaled)?
fn point_near(pg: &Poly, p: (i128, i128), rs: i128) -> bool {
    let s = scale();
    if pg
        .faces
        .iter()
        .all(|&(a, b, c)| i128::from(a) * p.0 + i128::from(b) * p.1 <= i128::from(c) * s)
    {
        return true;
    }
    for e in &pg.edges {
        let t = (-e.n.1, e.n.0);
        let along = |v: Pt| t.0 * (p.0 * v.d - v.x * s) + t.1 * (p.1 * v.d - v.y * s);
        if along(e.start) >= 0 && along(e.end) <= 0 {
            let off = e.n.0 * p.0 + e.n.1 * p.1 - e.c * s;
            if off * off < rs * rs * (e.n.0 * e.n.0 + e.n.1 * e.n.1) {
                return true;
            }
        }
    }
    pg.verts.iter().any(|&(v, _)| {
        let (dx, dy) = (p.0 * v.d - v.x * s, p.1 * v.d - v.y * s);
        dx * dx + dy * dy < (rs * v.d) * (rs * v.d)
    })
}

/// Does the disc moving from `a` to `p` (scaled; the move's direction `dir` in eighths) overlap the polygon at some
/// point of the closed segment?
fn segment_near(pg: &Poly, a: (i128, i128), p: (i128, i128), dir: (i128, i128), rs: i128) -> bool {
    if point_near(pg, a, rs) || point_near(pg, p, rs) {
        return true;
    }
    let s = scale();
    // The segment meets the closed polygon (closed Cyrus-Beck on [0, 1]).
    let (dx, dy) = (p.0 - a.0, p.1 - a.1);
    let (mut lo, mut hi) = ((0i128, 1i128), (1i128, 1i128));
    let mut meets = true;
    for &(nx, ny, c) in &pg.faces {
        let (nx, ny) = (i128::from(nx), i128::from(ny));
        let num = i128::from(c) * s - (nx * a.0 + ny * a.1);
        let den = nx * dx + ny * dy;
        if den == 0 {
            if num < 0 {
                meets = false;
            }
            continue;
        }
        let (n, d) = if den < 0 { (-num, -den) } else { (num, den) };
        if den < 0 {
            if n * lo.1 > lo.0 * d {
                lo = (n, d);
            }
        } else if n * hi.1 < hi.0 * d {
            hi = (n, d);
        }
    }
    if meets && lo.0 * hi.1 <= hi.0 * lo.1 {
        return true;
    }
    // A vertex within r of the segment's interior.
    pg.verts.iter().any(|&(v, _)| {
        let w = (v.x * s - a.0 * v.d, v.y * s - a.1 * v.d);
        let u = (v.x * s - p.0 * v.d, v.y * s - p.1 * v.d);
        let inside = w.0 * dir.0 + w.1 * dir.1 > 0 && u.0 * dir.0 + u.1 * dir.1 < 0;
        let cross = dir.0 * w.1 - dir.1 * w.0;
        inside && cross * cross < (rs * v.d) * (rs * v.d) * (dir.0 * dir.0 + dir.1 * dir.1)
    })
}

/// The feature whose region holds the point (outside the polygon): the lowest edge whose closed slab holds it on the
/// outer side of its line, else the nearest vertex.
fn closest_feature(pg: &Poly, p: (i128, i128)) -> u8 {
    let s = scale();
    for e in &pg.edges {
        let t = (-e.n.1, e.n.0);
        let along = |v: Pt| t.0 * (p.0 * v.d - v.x * s) + t.1 * (p.1 * v.d - v.y * s);
        if along(e.start) >= 0 && along(e.end) <= 0 && e.n.0 * p.0 + e.n.1 * p.1 >= e.c * s {
            return e.face;
        }
    }
    let d2 = |v: Pt| {
        let (dx, dy) = (p.0 * v.d - v.x * s, p.1 * v.d - v.y * s);
        // Compare dx^2 + dy^2 over d^2 exactly: as (dx^2 + dy^2, d^2).
        (dx * dx + dy * dy, v.d * v.d)
    };
    let (mut best, mut idx) = (d2(pg.verts[0].0), pg.verts[0].1);
    for &(v, i) in &pg.verts[1..] {
        let c = d2(v);
        if (c.0 * best.1).cmp(&(best.0 * c.1)) == Ordering::Less {
            best = c;
            idx = i;
        }
    }
    idx
}

// ---------------------------------------------------------------------------------------------------------------------
// The disc reference

/// One blocking cell of the reference world: column, row, owner, the class it blocks with (0xff outside), polygons.
type RefCell = (i64, i64, Option<u32>, u8, Vec<Poly>);

/// Every part of a small map and of the outside cells within two cells, as exact polygons.
fn world(map: &TileMap, rows: &[FineRow]) -> Vec<RefCell> {
    let mut cells = vec![];
    for cy in -2..=i64::from(map.h) + 1 {
        for cx in -2..=i64::from(map.w) + 1 {
            let Some((cell, parts)) = cell_parts(map, rows, cx, cy, 0xff) else {
                continue;
            };
            let class = match cell {
                None => 0xff,
                Some(c) => rows
                    .iter()
                    .find(|r| r.cell == c)
                    .map_or(map.tiles[c as usize], |r| r.blocks_as),
            };
            cells.push((cx, cy, cell, class, parts.iter().map(poly).collect()));
        }
    }
    cells
}

/// A part that can hold the least entry: owner, part, cell origin (world), the features at both ends of its bracket,
/// and its polygon.
#[derive(Debug)]
struct Cand {
    cell: Option<u32>,
    part: u8,
    origin: (f64, f64),
    features: [u8; 2],
    poly: Poly,
}

/// What the disc reference reports. `Entering` holds the least bracket `[k - 1, k] / 2^26` and every part whose own
/// bracket can hold the least entry (more than one only within 2^-26).
#[derive(Debug)]
enum RefDisc {
    Free,
    Penetrating(Option<u32>),
    Entering(i128, Vec<Cand>),
}

/// A part's own entry: its bracket's upper end, owner, part, cell (column, row) and polygon.
type Entry<'a> = (i128, Option<u32>, u8, (i64, i64), &'a Poly);

/// Coverage counts.
#[derive(Default, Debug)]
struct DiscSeen {
    entering: usize,
    vertex: usize,
    general_edge: usize,
    general_vertex: usize,
    later_part: usize,
    penetrating: usize,
    free: usize,
    ambiguous: usize,
}

fn ref_disc(w: &[RefCell], a: Vec2, b: Vec2, r: f64, mask: u8, seen: &mut DiscSeen) -> RefDisc {
    let k = grid_bits();
    let (a8, b8) = ((e8(a.x), e8(a.y)), (e8(b.x), e8(b.y)));
    let dir = (i128::from(b8.0 - a8.0), i128::from(b8.1 - a8.1));
    let rs = i128::from(e8(r)) << k;
    let full: i128 = 1 << k;
    let mut pen: Option<Option<u32>> = None;
    let mut entries: Vec<Entry> = vec![];
    for (cx, cy, cell, class, polys) in w {
        if cell.is_some() && class & mask == 0 {
            continue;
        }
        let at = |i: i128| {
            (
                (i128::from(a8.0 - cx * 256) << k) + i * dir.0,
                (i128::from(a8.1 - cy * 256) << k) + i * dir.1,
            )
        };
        let start = at(0);
        for (pi, pg) in polys.iter().enumerate() {
            if point_near(pg, start, rs) {
                if pen.is_none_or(|p| *cell < p) {
                    pen = Some(*cell);
                }
                continue;
            }
            if !segment_near(pg, start, at(full), dir, rs) {
                continue;
            }
            let (mut lo, mut hi) = (0i128, full);
            while hi - lo > 1 {
                let mid = (lo + hi) / 2;
                if segment_near(pg, start, at(mid), dir, rs) {
                    hi = mid;
                } else {
                    lo = mid;
                }
            }
            entries.push((hi, *cell, pi as u8, (*cx, *cy), pg));
        }
    }
    if let Some(cell) = pen {
        seen.penetrating += 1;
        return RefDisc::Penetrating(cell);
    }
    let Some(least) = entries.iter().map(|e| e.0).min() else {
        seen.free += 1;
        return RefDisc::Free;
    };
    let mut cands: Vec<Cand> = entries
        .iter()
        .filter(|e| e.0 - 1 <= least)
        .map(|&(kk, cell, part, (cx, cy), pg)| {
            let at = |i: i128| {
                (
                    (i128::from(a8.0 - cx * 256) << k) + i * dir.0,
                    (i128::from(a8.1 - cy * 256) << k) + i * dir.1,
                )
            };
            Cand {
                cell,
                part,
                origin: (cx as f64 * 32.0, cy as f64 * 32.0),
                features: [closest_feature(pg, at(kk - 1)), closest_feature(pg, at(kk))],
                poly: pg.clone(),
            }
        })
        .collect();
    cands.sort_by_key(|c| (c.cell, c.part));
    seen.entering += 1;
    seen.ambiguous += usize::from(cands.len() > 1);
    let c = &cands[0];
    seen.later_part += usize::from(c.part > 0);
    let general = |i: u8| {
        let (nx, ny, _) = c.poly.faces[usize::from(i)];
        nx != 0 && ny != 0 && nx.abs() != ny.abs()
    };
    for &f in &c.features {
        if f < 8 {
            seen.general_edge += usize::from(general(f));
        } else {
            seen.vertex += 1;
            // A vertex where an edge of a general slope arrives.
            seen.general_vertex += usize::from(general(f - 8));
        }
    }
    RefDisc::Entering(least, cands)
}

#[allow(clippy::too_many_arguments)]
fn disc_disagreement(
    map: &TileMap,
    details: &DetailSet,
    w: &[RefCell],
    a: Vec2,
    b: Vec2,
    r: f64,
    mask: u8,
    seen: &mut DiscSeen,
) -> Option<String> {
    let got = first_disc_contact(map, details, a, b, r, mask);
    let want = ref_disc(w, a, b, r, mask, seen);
    let grid = (1u64 << grid_bits()) as f64;
    let same = match (&got, &want) {
        (Ok(BodyContact::Free), RefDisc::Free) => true,
        (Ok(BodyContact::Penetrating { cell }), RefDisc::Penetrating(c)) => cell == c,
        (Ok(BodyContact::Entering { t, cell, feature }), RefDisc::Entering(kk, cands)) => {
            let (lo, hi) = ((*kk - 1) as f64 / grid - 1e-12, *kk as f64 / grid + 1e-12);
            let p = (a.x + t * (b.x - a.x), a.y + t * (b.y - a.y));
            *t >= lo
                && *t <= hi
                && cands.iter().any(|c| {
                    c.cell == *cell
                        && c.part == feature.part
                        && c.features.contains(&feature.index)
                        && if feature.index < 8 {
                            let (nx, ny, _) = c.poly.faces[usize::from(feature.index)];
                            normal_is(feature.normal, nx, ny)
                        } else {
                            c.poly
                                .verts
                                .iter()
                                .filter(|(_, i)| *i == feature.index)
                                .any(|(q, _)| {
                                    let (qx, qy) = q.f64();
                                    let n =
                                        ((p.0 - c.origin.0 - qx) / r, (p.1 - c.origin.1 - qy) / r);
                                    (feature.normal.x - n.0).abs() <= 1e-6
                                        && (feature.normal.y - n.1).abs() <= 1e-6
                                })
                        }
                })
        }
        _ => false,
    };
    (!same)
        .then(|| format!("disc {a:?} -> {b:?} r {r} mask {mask}: got {got:?}, reference {want:?}"))
}

// ---------------------------------------------------------------------------------------------------------------------
// Named cases (7 x 7 map, owner cell 24 = (3,3) at world (96,96); the disc of radius 12, `PLAYER_RADIUS`)

fn floor_map() -> TileMap {
    admitted(7, &[])
}

fn disc(map: &TileMap, rows: &[FineRow], a: Vec2, b: Vec2, r: f64) -> BodyContact {
    first_disc_contact(map, &fine_set(map, rows), a, b, r, MASK_MOVE).expect("finite")
}

/// (t, cell, part, feature index, unit normal).
type Want = (f64, Option<u32>, u8, u8, (f64, f64));

fn assert_entering(what: &str, got: BodyContact, want: Want) {
    let BodyContact::Entering { t, cell, feature } = got else {
        panic!("{what}: {got:?} (expected entering at t {})", want.0)
    };
    assert!(
        (t - want.0).abs() <= 1e-12,
        "{what}: t {t} (expected {}); {got:?}",
        want.0
    );
    assert_eq!(cell, want.1, "{what}: cell; {got:?}");
    assert_eq!(
        (feature.part, feature.index),
        (want.2, want.3),
        "{what}: (part, feature); {got:?}"
    );
    let n = feature.normal;
    assert!(
        (n.x - want.4 .0).abs() <= 1e-12 && (n.y - want.4 .1).abs() <= 1e-12,
        "{what}: normal {n:?} (expected {:?})",
        want.4
    );
    assert!(
        (n.x * n.x + n.y * n.y - 1.0).abs() <= 2e-15,
        "{what}: |normal| {n:?}"
    );
}

/// A 1-unit sliver stops a disc in a 140-unit move: its edge, its end vertex, and the same sliver on a 1:31 slope.
#[test]
fn one_unit_slivers_stop_a_disc() {
    let map = floor_map();
    let flat = [row(24, TILE_WALL, &[&rect(0, 16, 32, 17)])];
    assert_entering(
        "edge",
        disc(&map, &flat, v(112.0, 50.0), v(112.0, 180.0), 12.0),
        (50.0 / 130.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    // Five units east of the end vertex (32,16) (world (128,112)): its rounded corner, index 8 + 5 (the north edge
    // arrives there walking clockwise).
    let s119 = 119f64.sqrt();
    assert_entering(
        "end vertex",
        disc(&map, &flat, v(133.0, 50.0), v(133.0, 180.0), 12.0),
        (
            (62.0 - s119) / 130.0,
            Some(24),
            0,
            13,
            (5.0 / 12.0, -s119 / 12.0),
        ),
    );
    let slope = [row(24, TILE_WALL, &[&[(1, -31, -496), (-1, 31, 527)]])];
    let s962 = 962f64.sqrt();
    let y = (512.0 - 12.0 * s962) / 31.0;
    assert_entering(
        "1:31 sliver",
        disc(&map, &slope, v(112.0, 50.0), v(112.0, 180.0), 12.0),
        (
            (46.0 + y) / 130.0,
            Some(24),
            0,
            4,
            (1.0 / s962, -31.0 / s962),
        ),
    );
    assert_eq!(
        disc(&map, &flat, v(112.0, 50.0), v(112.0, 100.0), 12.0),
        BodyContact::Free,
        "finishing tangent"
    );
}

/// Posts 24 apart let a disc of radius 12 pass (touching is free); 23 apart they stop it at the nearer post's rounded
/// corner, in one cell and across the boundary of cells 23 and 24.
#[test]
fn gaps_at_exact_disc_width() {
    let map = floor_map();
    let set = |rows: &[FineRow]| fine_set(&map, rows);
    let post = |x: i32| rect(x, 16, x + 1, 17);
    let s23 = 23f64.sqrt();
    let corner = (-11.0 / 12.0, -s23 / 12.0);
    // One cell: posts at world x 99..100 and 124..125; the disc at x 112.
    let (a, b) = (v(112.0, 50.0), v(112.0, 180.0));
    let wide = [row(24, TILE_WALL, &[&post(3), &post(28)])];
    assert_eq!(disc(&map, &wide, a, b, 12.0), BodyContact::Free, "gap 24");
    assert!(
        disc_clear(&map, &set(&wide), v(112.0, 112.5), 12.0, MASK_MOVE).expect("finite"),
        "between the posts"
    );
    let narrow = [row(24, TILE_WALL, &[&post(3), &post(27)])];
    assert_entering(
        "gap 23",
        disc(&map, &narrow, a, b, 12.0),
        ((62.0 - s23) / 130.0, Some(24), 1, 12, corner),
    );
    assert!(
        !disc_clear(&map, &set(&narrow), v(112.0, 112.5), 12.0, MASK_MOVE).expect("finite"),
        "gap 23"
    );
    // Across cells: world 91..92 in cell 23, 116..117 or 115..116 in cell 24; the disc at x 104.
    let (a, b) = (v(104.0, 50.0), v(104.0, 180.0));
    let across = [
        row(23, TILE_WALL, &[&post(27)]),
        row(24, TILE_WALL, &[&post(20)]),
    ];
    assert_eq!(
        disc(&map, &across, a, b, 12.0),
        BodyContact::Free,
        "gap 24 across cells"
    );
    let tight = [
        row(23, TILE_WALL, &[&post(27)]),
        row(24, TILE_WALL, &[&post(19)]),
    ];
    assert_entering(
        "gap 23 across cells",
        disc(&map, &tight, a, b, 12.0),
        ((62.0 - s23) / 130.0, Some(24), 0, 12, corner),
    );
}

/// The apex of a roof of slopes 1:2 (`x + 2y <= 52`, `-x + 2y <= 20`; apex (16, 18)) is a rounded corner: a disc
/// moving north under it meets the vertex circle (index 8 + 4, normal straight down), not an offset edge.
#[test]
fn slanted_vertices_are_rounded_corners() {
    let map = floor_map();
    let roof = [row(24, TILE_WALL, &[&[(1, 2, 52), (-1, 2, 20)]])];
    assert_entering(
        "apex",
        disc(&map, &roof, v(112.0, 170.0), v(112.0, 110.0), 12.0),
        (11.0 / 15.0, Some(24), 0, 12, (0.0, 1.0)),
    );
    // The same roof with tripled coefficients is the same shape.
    let tripled = [row(24, TILE_WALL, &[&[(3, 6, 156), (-3, 6, 60)]])];
    assert_entering(
        "apex, tripled",
        disc(&map, &tripled, v(112.0, 170.0), v(112.0, 110.0), 12.0),
        (11.0 / 15.0, Some(24), 0, 12, (0.0, 1.0)),
    );
    // A disc whose centre ends right under the apex at distance 12 is clear there.
    assert!(disc_clear(
        &map,
        &fine_set(&map, &roof),
        v(112.0, 126.0),
        12.0,
        MASK_MOVE
    )
    .expect("finite"));
    assert!(!disc_clear(
        &map,
        &fine_set(&map, &roof),
        v(112.0, 125.875),
        12.0,
        MASK_MOVE
    )
    .expect("finite"));
}

/// An L inside one cell (part 0 `[4,28] x [20,28]`, part 1 `[4,12] x [4,28]`): a disc of radius 4 into its inner corner
/// meets both parts at once (the first part); parts across the boundary of cells 23 and 24 meet as one surface (the
/// lower cell on a tie; tangent along the top is free); a part never reaches outside its cell.
#[test]
fn concave_corners_seams_and_cell_bounds_for_discs() {
    let map = floor_map();
    let l = [row(
        24,
        TILE_WALL,
        &[&rect(4, 20, 28, 28), &rect(4, 4, 12, 28)],
    )];
    assert_entering(
        "into the L's corner",
        disc(&map, &l, v(120.0, 104.0), v(104.0, 120.0), 4.0),
        (0.5, Some(24), 0, 5, (0.0, -1.0)),
    );
    let seam = [
        row(23, TILE_WALL, &[&rect(16, 16, 32, 17)]),
        row(24, TILE_WALL, &[&rect(0, 16, 16, 17)]),
    ];
    assert_entering(
        "over the seam",
        disc(&map, &seam, v(96.0, 50.0), v(96.0, 180.0), 12.0),
        (50.0 / 130.0, Some(23), 0, 5, (0.0, -1.0)),
    );
    assert_eq!(
        disc(&map, &seam, v(50.0, 100.0), v(170.0, 100.0), 12.0),
        BodyContact::Free,
        "tangent along the top"
    );
    let east = [row(24, TILE_WALL, &[&[(-1, 0, -30)]])];
    let set = fine_set(&map, &east);
    assert!(
        disc_clear(&map, &set, v(140.0, 112.0), 12.0, MASK_MOVE).expect("finite"),
        "touching from the east neighbour"
    );
    assert!(!disc_clear(&map, &set, v(139.875, 112.0), 12.0, MASK_MOVE).expect("finite"));
    assert_eq!(
        disc(&map, &east, v(140.0, 112.0), v(178.0, 112.0), 12.0),
        BodyContact::Free,
        "moving away"
    );
}

/// Each template written as a one-part fine row gives the template's disc results exactly.
#[test]
fn templates_as_fine_rows_give_the_template_disc_contacts() {
    let lines = [
        84.0, 92.0, 100.0, 104.0, 108.0, 112.0, 116.0, 120.0, 124.0, 132.0, 140.0,
    ];
    let targets = [70.0, 99.5, 112.0, 124.5, 154.0];
    for id in 1..=7u8 {
        let base = match id {
            1 | 2 => (24, TILE_LOW, 2),
            7 => (24, TILE_FLOOR, 0),
            _ => (24, TILE_WALL, 0),
        };
        let map = admitted(7, &[base]);
        let template = DetailSet::checked_experimental(&map, &[(24, id)]).expect("template");
        let (class, cuts) = template_cuts(id);
        let fine = fine_set(&map, &[row(24, class, &[&cuts])]);
        for &ax in &lines {
            for &ay in &lines {
                for &bx in &targets {
                    for &by in &targets {
                        for r in [12.0, 4.0] {
                            let (a, b) = (v(ax, ay), v(bx, by));
                            assert_eq!(
                                first_disc_contact(&map, &fine, a, b, r, MASK_MOVE),
                                first_disc_contact(&map, &template, a, b, r, MASK_MOVE),
                                "template {id}: disc {r} {a:?} -> {b:?}"
                            );
                        }
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The sweep

/// Disc moves and clearance over random fine worlds (WALL-02e's generator, its own seed) against the exact-predicate
/// reference.
#[test]
fn the_exact_predicate_reference_agrees_on_discs_over_random_fine_shapes() {
    let mut pick = Pick(0x5745_4c4c_3032_6631); // "WELL02f1", a fixed constant
    let mut seen = DiscSeen::default();
    let mut failures = vec![];
    let mut count = 0usize;
    for _ in 0..30 {
        let (map, rows) = random_world(&mut pick);
        let details = fine_set(&map, &rows);
        let w = world(&map, &rows);
        let top = f64::from(map.w) * 32.0;
        let corners = reachable_vertices(&map, &rows);
        for _ in 0..300 {
            let mask = pick.of(&masks());
            let r = pick.of(&[12.0, 12.0, 6.0, 0.5, 3.25]);
            let a = v(
                coord(&mut pick, 32.0, top - 32.0),
                coord(&mut pick, 32.0, top - 32.0),
            );
            let b = if !corners.is_empty() && pick.below(2) == 0 {
                let (x, y) = pick.of(&corners);
                let (ox, oy) = pick.of(&[(r, 0.0), (-r, 0.0), (0.0, r), (0.0, -r), (0.0, 0.0)]);
                let off = |pick: &mut Pick| pick.of(&[0.0, 0.125, -0.125]);
                v(x + ox + off(&mut pick), y + oy + off(&mut pick))
            } else {
                v(
                    coord(&mut pick, -20.0, top + 20.0),
                    coord(&mut pick, -20.0, top + 20.0),
                )
            };
            if let Some(f) = disc_disagreement(&map, &details, &w, a, b, r, mask, &mut seen) {
                count += 1;
                failures.push(f);
            }
            let clear = matches!(
                ref_disc(&w, a, a, r, mask, &mut DiscSeen::default()),
                RefDisc::Free
            );
            if disc_clear(&map, &details, a, r, mask) != Ok(clear) {
                count += 1;
                failures.push(format!(
                    "disc_clear {a:?} r {r} mask {mask}: reference {clear}"
                ));
            }
        }
    }
    assert!(
        failures.is_empty(),
        "discs: {count} disagreements with the exact reference; first:\n{}",
        failures
            .iter()
            .take(8)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
    eprintln!("MEASURE discs {seen:?}");
    // Measured on the throwaway (WALL-02f section 8): entering 3284, vertex 1198, general_edge 1082, general_vertex
    // 292, later_part 772, penetrating 3686, free 2030, ambiguous 80. Floors at about half.
    let floors = [
        (seen.entering, 1600, "entering"),
        (seen.vertex, 600, "vertex features"),
        (seen.general_edge, 500, "edges of a general slope"),
        (seen.general_vertex, 140, "vertices after a general edge"),
        (seen.later_part, 380, "contacts on a part after the first"),
        (seen.penetrating, 1800, "penetrating"),
        (seen.free, 1000, "free"),
    ];
    for (n, floor, what) in floors {
        assert!(n >= floor, "coverage: {what} {n} < {floor}; {seen:?}");
    }
}
