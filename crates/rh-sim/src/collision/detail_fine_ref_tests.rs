//! WALL-02e oracle: fine detail shapes against an exact rational reference (docs/backlog/packets/WALL-02e.md).
//!
//! The reference is independent of the production code: every part of every cell of a small map, and every outside
//! cell around it, written out as integer half-planes; vertices and support sides found in exact rationals; points,
//! rays and box moves clipped in i128 rationals (inputs are eighths of a unit, so each is an exact integer). A seeded
//! sweep (a fixed constant, never entropy) builds random fine shapes and compares production with the reference.
//! The builders, the reference and the generator are shared with `detail_fine_tests.rs` and WALL-02f. No `const` here
//! (the content audit).
use super::detail::{
    box_clear, first_contact, first_ray_hit, point_blocked, BodyContact, DetailSet, FineRow,
};
use crate::{
    map::{MASK_MELEE, MASK_MOVE, MASK_SIGHT, TILE_FLOOR, TILE_LOW, TILE_WALL},
    TileMap, Vec2,
};
use std::cmp::Ordering;

// ---------------------------------------------------------------------------------------------------------------------
// Fixtures

/// A `w` x `w` admitted map: WALL border, FLOOR inside, then `cells` overridden as (index, tile class, terrain code).
pub(super) fn admitted(w: u32, cells: &[(u32, u8, u8)]) -> TileMap {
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

/// The admitted set of fine rows (production's door).
pub(super) fn fine_set(map: &TileMap, rows: &[FineRow]) -> DetailSet {
    match DetailSet::checked_fine(map, rows) {
        Ok(set) => set,
        Err(e) => panic!("fixture fine rows refused: {e:?} for {rows:?}"),
    }
}

/// A fine row.
pub(super) fn row(cell: u32, blocks_as: u8, parts: &[&[(i32, i32, i32)]]) -> FineRow {
    FineRow {
        cell,
        blocks_as,
        parts: parts.iter().map(|p| p.to_vec()).collect(),
    }
}

/// The cuts of the closed local rectangle [x0, x1] x [y0, y1]: west, north, east, south.
pub(super) fn rect(x0: i32, y0: i32, x1: i32, y1: i32) -> Vec<(i32, i32, i32)> {
    vec![(-1, 0, -x0), (0, -1, -y0), (1, 0, x1), (0, 1, y1)]
}

pub(super) fn v(x: f64, y: f64) -> Vec2 {
    Vec2 { x, y }
}

/// The seven templates as fine rows: their cut lists (WALL-02a section 6) and the class they block with.
pub(super) fn template_cuts(id: u8) -> (u8, Vec<(i32, i32, i32)>) {
    match id {
        1 => (TILE_LOW, vec![(0, -1, -12), (0, 1, 20)]),
        2 => (TILE_LOW, vec![(-1, 0, -12), (1, 0, 20)]),
        3 => (TILE_WALL, vec![(-1, -1, -12)]),
        4 => (TILE_WALL, vec![(1, -1, 20)]),
        5 => (TILE_WALL, vec![(1, 1, 52)]),
        6 => (TILE_WALL, vec![(-1, 1, 20)]),
        7 => (TILE_LOW, rect(12, 12, 20, 20)),
        _ => panic!("no template {id}"),
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Exact arithmetic

/// An exact rational with a positive denominator, kept reduced.
#[derive(Clone, Copy, Debug)]
pub(super) struct Rat(pub(super) i128, pub(super) i128);

fn gcd(mut a: i128, mut b: i128) -> i128 {
    a = a.abs();
    b = b.abs();
    while b != 0 {
        (a, b) = (b, a % b);
    }
    a
}

impl Rat {
    pub(super) fn new(num: i128, den: i128) -> Self {
        assert!(den != 0, "zero denominator");
        let g = gcd(num, den).max(1);
        let s = if den < 0 { -1 } else { 1 };
        Rat(s * num / g, s * den / g)
    }
    pub(super) fn int(n: i128) -> Self {
        Rat(n, 1)
    }
    pub(super) fn cmp(self, o: Rat) -> Ordering {
        (self.0 * o.1).cmp(&(o.0 * self.1))
    }
    pub(super) fn sub(self, o: Rat) -> Self {
        Rat::new(self.0 * o.1 - o.0 * self.1, self.1 * o.1)
    }
    pub(super) fn mul(self, o: Rat) -> Self {
        Rat::new(self.0 * o.0, self.1 * o.1)
    }
    pub(super) fn f64(self) -> f64 {
        self.0 as f64 / self.1 as f64
    }
}

/// A coordinate that is a multiple of 1/8, in eighths, exactly.
pub(super) fn e8(x: f64) -> i64 {
    let d = x * 8.0;
    assert!(
        d == d.trunc() && d.abs() < 1e7,
        "{x} is not a small multiple of 1/8"
    );
    d as i64
}

/// The faces of a part in production's order: the square's sides 0 west, 1 north, 2 east, 3 south, then the cuts.
pub(super) fn planes(cuts: &[(i32, i32, i32)]) -> Vec<(i64, i64, i64)> {
    let mut p = vec![(-1, 0, 0), (0, -1, 0), (1, 0, 32), (0, 1, 32)];
    p.extend(
        cuts.iter()
            .map(|&(a, b, c)| (i64::from(a), i64::from(b), i64::from(c))),
    );
    p
}

/// The exact vertices of the closed part: every intersection of two face lines that satisfies every face.
pub(super) fn vertices(pl: &[(i64, i64, i64)]) -> Vec<(Rat, Rat)> {
    let mut out: Vec<(Rat, Rat)> = vec![];
    for i in 0..pl.len() {
        for j in i + 1..pl.len() {
            let (a1, b1, c1) = (
                i128::from(pl[i].0),
                i128::from(pl[i].1),
                i128::from(pl[i].2),
            );
            let (a2, b2, c2) = (
                i128::from(pl[j].0),
                i128::from(pl[j].1),
                i128::from(pl[j].2),
            );
            let mut det = a1 * b2 - a2 * b1;
            if det == 0 {
                continue;
            }
            let mut xn = c1 * b2 - c2 * b1;
            let mut yn = a1 * c2 - a2 * c1;
            if det < 0 {
                (det, xn, yn) = (-det, -xn, -yn);
            }
            let feasible = pl
                .iter()
                .all(|&(a, b, c)| i128::from(a) * xn + i128::from(b) * yn <= i128::from(c) * det);
            let p = (Rat::new(xn, det), Rat::new(yn, det));
            if feasible
                && !out
                    .iter()
                    .any(|q| q.0.cmp(p.0).is_eq() && q.1.cmp(p.1).is_eq())
            {
                out.push(p);
            }
        }
    }
    out
}

/// Whether the closed part has a positive area (three of its vertices are not collinear).
pub(super) fn has_area(pl: &[(i64, i64, i64)]) -> bool {
    let vs = vertices(pl);
    let cross = |o: (Rat, Rat), p: (Rat, Rat), q: (Rat, Rat)| {
        let (ux, uy) = (p.0.sub(o.0), p.1.sub(o.1));
        let (wx, wy) = (q.0.sub(o.0), q.1.sub(o.1));
        ux.mul(wy).sub(uy.mul(wx)).0
    };
    for i in 0..vs.len() {
        for j in i + 1..vs.len() {
            for k in j + 1..vs.len() {
                if cross(vs[i], vs[j], vs[k]) != 0 {
                    return true;
                }
            }
        }
    }
    false
}

/// The extreme vertex coordinates of a part: [x min, y min, x max, y max].
pub(super) fn support(pl: &[(i64, i64, i64)]) -> [Rat; 4] {
    let vs = vertices(pl);
    assert!(!vs.is_empty(), "support of an empty part");
    let pick = |f: &dyn Fn(&(Rat, Rat)) -> Rat, want: Ordering| {
        vs.iter()
            .map(f)
            .reduce(|m, x| if x.cmp(m) == want { x } else { m })
            .unwrap_or(Rat::int(0))
    };
    [
        pick(&|p| p.0, Ordering::Less),
        pick(&|p| p.1, Ordering::Less),
        pick(&|p| p.0, Ordering::Greater),
        pick(&|p| p.1, Ordering::Greater),
    ]
}

/// A part's faces, `(nx, ny, c)`: `nx * x + ny * y <= c` in local units.
pub(super) type Planes = Vec<(i64, i64, i64)>;

/// A box reference entry: t, owner, part, face index, integer normal.
type BoxEntry = (Rat, Option<u32>, u8, u8, (i64, i64));

/// The parts of cell (cx, cy) that block `mask`, as face lists, with the owner (`None` outside the map, a whole square
/// that blocks every mask). `None` when the cell does not block.
pub(super) fn cell_parts(
    map: &TileMap,
    rows: &[FineRow],
    cx: i64,
    cy: i64,
    mask: u8,
) -> Option<(Option<u32>, Vec<Planes>)> {
    let Some(tile) = map.tile(cx, cy) else {
        return Some((None, vec![planes(&[])]));
    };
    let index = (cy as u32) * map.w + cx as u32;
    match rows.iter().find(|r| r.cell == index) {
        Some(r) => (r.blocks_as & mask != 0)
            .then(|| (Some(index), r.parts.iter().map(|p| planes(p)).collect())),
        None => (tile & mask != 0).then(|| (Some(index), vec![planes(&[])])),
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The reference: points and rays (closed parts)

/// Is the world point blocked: its owner cell (`floor`, the high side of a grid line) blocks `mask` and one of its
/// closed parts contains it.
pub(super) fn ref_point(map: &TileMap, rows: &[FineRow], p: Vec2, mask: u8) -> bool {
    let (x, y) = (e8(p.x), e8(p.y));
    let (cx, cy) = (x.div_euclid(256), y.div_euclid(256));
    cell_parts(map, rows, cx, cy, mask).is_some_and(|(_, parts)| {
        parts.iter().any(|pl| {
            pl.iter()
                .all(|&(a, b, c)| a * (x - cx * 256) + b * (y - cy * 256) <= 8 * c)
        })
    })
}

/// A reference ray contact: exact t, owner, part, and the entered face (index, integer normal) if any.
#[derive(Clone, Copy, Debug)]
pub(super) struct RefRay {
    pub(super) t: Rat,
    pub(super) cell: Option<u32>,
    pub(super) part: u8,
    pub(super) face: Option<(u8, i64, i64)>,
}

/// Closed Cyrus-Beck of `a + t d` (local eighths), t in [0, 1], against one part: the first parameter in it and the
/// entered face (lowest index on a tie; none when the start lies inside and no face is entered at 0).
fn clip_closed(
    pl: &[(i64, i64, i64)],
    a: (i64, i64),
    d: (i64, i64),
) -> Option<(Rat, Option<usize>)> {
    let mut entry: Option<(Rat, usize)> = None;
    let mut hi = Rat::int(1);
    for (i, &(nx, ny, c)) in pl.iter().enumerate() {
        let (nx, ny) = (i128::from(nx), i128::from(ny));
        let den = nx * i128::from(d.0) + ny * i128::from(d.1);
        let num = 8 * i128::from(c) - (nx * i128::from(a.0) + ny * i128::from(a.1));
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
    let (t_in, face) = match entry {
        Some((m, i)) if m.0 >= 0 => (m, Some(i)),
        _ => (Rat::int(0), None),
    };
    (t_in.cmp(hi) != Ordering::Greater).then_some((t_in, face))
}

/// The least (t, cell, part, face) over every part of every cell and the outside ring. Valid for segments with both
/// endpoints off the grid lines and inside the ring (`general`), where the legacy traversal visits every cell the
/// closed segment touches.
pub(super) fn ref_ray(
    map: &TileMap,
    rows: &[FineRow],
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Option<RefRay> {
    let a8 = (e8(a.x), e8(a.y));
    let d8 = (e8(b.x) - a8.0, e8(b.y) - a8.1);
    let mut best: Option<RefRay> = None;
    for cy in -1..=i64::from(map.h) {
        for cx in -1..=i64::from(map.w) {
            let Some((cell, parts)) = cell_parts(map, rows, cx, cy, mask) else {
                continue;
            };
            for (k, pl) in parts.iter().enumerate() {
                let local = (a8.0 - cx * 256, a8.1 - cy * 256);
                let Some((t, face)) = clip_closed(pl, local, d8) else {
                    continue;
                };
                let hit = RefRay {
                    t,
                    cell,
                    part: k as u8,
                    face: face.map(|i| (i as u8, pl[i].0, pl[i].1)),
                };
                let better = best.is_none_or(|b| match t.cmp(b.t) {
                    Ordering::Less => true,
                    Ordering::Greater => false,
                    Ordering::Equal => {
                        (cell, hit.part, hit.face.map(|f| f.0))
                            < (b.cell, b.part, b.face.map(|f| f.0))
                    }
                });
                if better {
                    best = Some(hit);
                }
            }
        }
    }
    best
}

/// Both coordinates off the grid lines and inside the outside ring.
pub(super) fn general(map: &TileMap, p: Vec2) -> bool {
    let off = |x: f64, cells: u32| {
        x > -32.0 && x < f64::from(cells + 1) * 32.0 && x.rem_euclid(32.0) != 0.0
    };
    off(p.x, map.w) && off(p.y, map.h)
}

/// Whether the unit normal `n` is the direction of the integer normal (nx, ny) within 1e-12, and of length 1.
pub(super) fn normal_is(n: Vec2, nx: i64, ny: i64) -> bool {
    let len = ((nx * nx + ny * ny) as f64).sqrt();
    (n.x - nx as f64 / len).abs() <= 1e-12 && (n.y - ny as f64 / len).abs() <= 1e-12
}

/// Production's ray against the reference; `None` when they agree on t (1e-12), cell, face, normal and part.
pub(super) fn ray_disagreement(
    map: &TileMap,
    details: &DetailSet,
    rows: &[FineRow],
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Option<String> {
    let got = first_ray_hit(map, details, a, b, mask);
    let want = ref_ray(map, rows, a, b, mask);
    let same = match (got, want) {
        (Ok(None), None) => true,
        (Ok(Some(g)), Some(w)) => {
            let face = match (g.feature, w.face) {
                (None, None) => true,
                (Some(f), Some((i, nx, ny))) => {
                    f.index == i && f.part == w.part && normal_is(f.normal, nx, ny)
                }
                _ => false,
            };
            (g.t - w.t.f64()).abs() <= 1e-12 && g.cell == w.cell && face
        }
        _ => false,
    };
    (!same).then(|| format!("ray {a:?} -> {b:?} mask {mask}: got {got:?}, reference {want:?}"))
}

// ---------------------------------------------------------------------------------------------------------------------
// The reference: boxes (open interiors, the Minkowski hull with support sides)

/// What the box reference reports.
#[derive(Clone, Copy, Debug)]
pub(super) enum RefBody {
    Free,
    /// Exact t, owner, part, face index (0-7 a face, 16-19 a support side) and its integer normal.
    Entering(Rat, Option<u32>, u8, u8, (i64, i64)),
    Penetrating(Option<u32>),
}

/// The open hull of a part expanded by the box (half-extents in eighths), as (index, nx, ny, bound) with
/// `n . P < bound` in local eighths: every face shifted by `hx |nx| + hy |ny|`, then the support sides 16-19.
pub(super) fn hull(pl: &[(i64, i64, i64)], h8: (i64, i64)) -> Vec<(u8, i64, i64, Rat)> {
    let mut out: Vec<(u8, i64, i64, Rat)> = pl
        .iter()
        .enumerate()
        .map(|(i, &(nx, ny, c))| {
            let bound = 8 * c + h8.0 * nx.abs() + h8.1 * ny.abs();
            (i as u8, nx, ny, Rat::int(i128::from(bound)))
        })
        .collect();
    let [x0, y0, x1, y1] = support(pl);
    let (hx, hy) = (i128::from(h8.0), i128::from(h8.1));
    out.push((16, -1, 0, Rat::new(-8 * x0.0 + hx * x0.1, x0.1)));
    out.push((17, 0, -1, Rat::new(-8 * y0.0 + hy * y0.1, y0.1)));
    out.push((18, 1, 0, Rat::new(8 * x1.0 + hx * x1.1, x1.1)));
    out.push((19, 0, 1, Rat::new(8 * y1.0 + hy * y1.1, y1.1)));
    out
}

/// One part's verdict against the box centre moving from `a` by `d` (local eighths).
pub(super) enum RefClip {
    /// The box at the start overlaps the part's interior.
    Inside,
    /// The interiors meet from t on, entering through the hull face at this position (lowest index on a tie).
    Enters(Rat, usize),
    /// The closed box touches the closed part somewhere on the move and never overlaps it.
    Touches,
    Misses,
}

/// Strict Cyrus-Beck against an open hull (bounds rational), as WALL-02b's reference.
pub(super) fn clip_open(hull: &[(u8, i64, i64, Rat)], a: (i64, i64), d: (i64, i64)) -> RefClip {
    let (ax, ay) = (i128::from(a.0), i128::from(a.1));
    let (dx, dy) = (i128::from(d.0), i128::from(d.1));
    let mut inside = true;
    let mut lo: Option<(Rat, usize)> = None;
    let mut hi: Option<Rat> = None;
    let mut open_possible = true;
    let mut closed_possible = true;
    for (i, &(_, nx, ny, bound)) in hull.iter().enumerate() {
        let (nx, ny) = (i128::from(nx), i128::from(ny));
        // num = bound - n . a, on the bound's denominator (positive).
        let num = bound.0 - bound.1 * (nx * ax + ny * ay);
        let den = (nx * dx + ny * dy) * bound.1;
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
            if lo.is_none_or(|(m, _)| t.cmp(m) == Ordering::Greater) {
                lo = Some((t, i));
            }
        } else if hi.is_none_or(|m| t.cmp(m) == Ordering::Less) {
            hi = Some(t);
        }
    }
    if inside {
        return RefClip::Inside;
    }
    let (zero, one) = (Rat::int(0), Rat::int(1));
    if open_possible {
        if let Some((l, i)) = lo {
            let below_hi = hi.is_none_or(|h| l.cmp(h) == Ordering::Less);
            if l.cmp(zero) != Ordering::Less && l.cmp(one) == Ordering::Less && below_hi {
                return RefClip::Enters(l, i);
            }
        }
    }
    if closed_possible {
        let l = lo.map_or(zero, |(l, _)| if l.0 < 0 { zero } else { l });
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

/// Counts of what the box reference saw, for the coverage floors.
#[derive(Default, Debug)]
pub(super) struct Seen {
    pub(super) entering: usize,
    pub(super) entering_at_zero: usize,
    pub(super) penetrating: usize,
    pub(super) free: usize,
    pub(super) free_touching: usize,
    /// Winners on a part after the first.
    pub(super) later_part: usize,
    /// Winners on a face whose normal is neither axis-aligned nor 45 degrees.
    pub(super) general_face: usize,
    /// Winners on a support side (16-19).
    pub(super) support_side: usize,
    /// Winners tied at their t with another part of the same cell.
    pub(super) part_ties: usize,
    /// Winners tied at their t with another in-map cell.
    pub(super) cell_ties: usize,
}

/// The box reference over every in-map part and every outside cell within two cells: penetration first (least cell,
/// `None` first), else the least (t, cell, part, face index).
pub(super) fn ref_box(
    map: &TileMap,
    rows: &[FineRow],
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut Seen,
) -> RefBody {
    for p in [a, b] {
        for (x, n) in [(p.x, map.w), (p.y, map.h)] {
            assert!(
                x - h.0.max(h.1) > -64.0 && x + h.0.max(h.1) < f64::from(n) * 32.0 + 64.0,
                "reference window too small for {p:?}"
            );
        }
    }
    let a8 = (e8(a.x), e8(a.y));
    let d8 = (e8(b.x) - a8.0, e8(b.y) - a8.1);
    let h8 = (e8(h.0), e8(h.1));
    let mut pen: Option<Option<u32>> = None;
    let mut best: Option<BoxEntry> = None;
    let mut ties = (false, false);
    let mut touching = false;
    for cy in -2..=i64::from(map.h) + 1 {
        for cx in -2..=i64::from(map.w) + 1 {
            let Some((cell, parts)) = cell_parts(map, rows, cx, cy, mask) else {
                continue;
            };
            let local = (a8.0 - cx * 256, a8.1 - cy * 256);
            for (k, pl) in parts.iter().enumerate() {
                let hl = hull(pl, h8);
                match clip_open(&hl, local, d8) {
                    RefClip::Inside => {
                        if pen.is_none_or(|p| cell < p) {
                            pen = Some(cell);
                        }
                    }
                    RefClip::Enters(t, i) => {
                        let cand = (t, cell, k as u8, hl[i].0, (hl[i].1, hl[i].2));
                        match best {
                            None => {
                                best = Some(cand);
                                ties = (false, false);
                            }
                            Some(bst) => match t.cmp(bst.0) {
                                Ordering::Less => {
                                    best = Some(cand);
                                    ties = (false, false);
                                }
                                Ordering::Greater => {}
                                Ordering::Equal => {
                                    if cell == bst.1 {
                                        ties.0 = true;
                                    } else if cell.is_some() && bst.1.is_some() {
                                        ties.1 = true;
                                    }
                                    if (cell, cand.2, cand.3) < (bst.1, bst.2, bst.3) {
                                        best = Some(cand);
                                    }
                                }
                            },
                        }
                    }
                    RefClip::Touches => touching = true,
                    RefClip::Misses => {}
                }
            }
        }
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
        Some((t, cell, part, index, n)) => {
            seen.entering += 1;
            if t.0 == 0 {
                seen.entering_at_zero += 1;
            }
            if part > 0 {
                seen.later_part += 1;
            }
            if n.0 != 0 && n.1 != 0 && n.0.abs() != n.1.abs() {
                seen.general_face += 1;
            }
            if index >= 16 {
                seen.support_side += 1;
            }
            if ties.0 {
                seen.part_ties += 1;
            }
            if ties.1 {
                seen.cell_ties += 1;
            }
            RefBody::Entering(t, cell, part, index, n)
        }
    }
}

/// Production's box move against the reference; `None` when they agree (t within 1e-12).
#[allow(clippy::too_many_arguments)]
pub(super) fn box_disagreement(
    map: &TileMap,
    details: &DetailSet,
    rows: &[FineRow],
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut Seen,
) -> Option<String> {
    let got = first_contact(map, details, a, b, h.0, h.1, mask);
    let want = ref_box(map, rows, a, b, h, mask, seen);
    let same = match (got, want) {
        (Ok(BodyContact::Free), RefBody::Free) => true,
        (Ok(BodyContact::Penetrating { cell }), RefBody::Penetrating(w)) => cell == w,
        (
            Ok(BodyContact::Entering { t, cell, feature }),
            RefBody::Entering(wt, wc, wp, wi, (nx, ny)),
        ) => {
            (t - wt.f64()).abs() <= 1e-12
                && cell == wc
                && feature.part == wp
                && feature.index == wi
                && normal_is(feature.normal, nx, ny)
        }
        _ => false,
    };
    (!same)
        .then(|| format!("box {a:?} -> {b:?} {h:?} mask {mask}: got {got:?}, reference {want:?}"))
}

// ---------------------------------------------------------------------------------------------------------------------
// Random fine worlds

/// A small deterministic generator (SplitMix64), seeded with fixed constants only.
pub(super) struct Pick(pub(super) u64);

impl Pick {
    pub(super) fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_add(0x9e37_79b9_7f4a_7c15);
        let mut z = self.0;
        z = (z ^ (z >> 30)).wrapping_mul(0xbf58_476d_1ce4_e5b9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94d0_49bb_1331_11eb);
        z ^ (z >> 31)
    }
    pub(super) fn below(&mut self, n: u64) -> u64 {
        self.next() % n
    }
    pub(super) fn of<T: Copy>(&mut self, xs: &[T]) -> T {
        xs[self.below(xs.len() as u64) as usize]
    }
    /// An integer in lo..=hi.
    pub(super) fn int(&mut self, lo: i64, hi: i64) -> i64 {
        lo + self.below((hi - lo + 1) as u64) as i64
    }
}

/// A cut direction: often a shallow, steep or extreme slope, otherwise any coefficients in -64..=64.
fn direction(pick: &mut Pick) -> (i32, i32) {
    loop {
        let (a, b) = if pick.below(2) == 0 {
            pick.of(&[
                (1, 31),
                (31, 1),
                (1, 2),
                (2, 1),
                (1, 1),
                (2, 2),
                (0, 1),
                (1, 0),
                (64, 63),
                (1, 64),
                (3, 7),
                (5, 64),
            ])
        } else {
            (pick.int(-64, 64) as i32, pick.int(-64, 64) as i32)
        };
        let sx = if pick.below(2) == 0 { 1 } else { -1 };
        let sy = if pick.below(2) == 0 { 1 } else { -1 };
        if (a, b) != (0, 0) {
            return (sx * a, sy * b);
        }
    }
}

/// A cut with direction (a, b) through the integer local point (px, py), loosened by `slack`.
fn cut_through(a: i32, b: i32, px: i32, py: i32, slack: i32) -> (i32, i32, i32) {
    (a, b, a * px + b * py + slack)
}

/// One random part with positive area: posts, rails and slivers down to one unit, slanted cuts of any direction.
pub(super) fn random_part(pick: &mut Pick) -> Vec<(i32, i32, i32)> {
    loop {
        let size = |pick: &mut Pick| pick.of(&[1, 1, 1, 2, 3, 4, 6, 8, 12, 20, 32]);
        let mut cuts = match pick.below(5) {
            0 => {
                let (w, h) = (size(pick), size(pick));
                let (x0, y0) = (pick.int(0, 32 - w) as i32, pick.int(0, 32 - h) as i32);
                rect(x0, y0, x0 + w as i32, y0 + h as i32)
            }
            1 => {
                // A band one to a few units thick along any direction.
                let (a, b) = direction(pick);
                let (px, py) = (pick.int(0, 32) as i32, pick.int(0, 32) as i32);
                let width = pick.int(1, i64::from(a.abs().max(b.abs())).max(1)) as i32;
                let (_, _, c) = cut_through(a, b, px, py, 0);
                vec![(a, b, c + width), (-a, -b, -c)]
            }
            2 => {
                let (w, h) = (size(pick).max(4), size(pick).max(4));
                let (x0, y0) = (pick.int(0, 32 - w) as i32, pick.int(0, 32 - h) as i32);
                let mut r = rect(x0, y0, x0 + w as i32, y0 + h as i32);
                r.truncate(pick.int(2, 3) as usize);
                let (a, b) = direction(pick);
                let (px, py) = (
                    pick.int(i64::from(x0), i64::from(x0) + w) as i32,
                    pick.int(i64::from(y0), i64::from(y0) + h) as i32,
                );
                r.push(cut_through(a, b, px, py, 0));
                r
            }
            _ => {
                let n = pick.int(1, 4) as usize;
                (0..n)
                    .map(|_| {
                        let (a, b) = direction(pick);
                        let (px, py) = (pick.int(0, 32) as i32, pick.int(0, 32) as i32);
                        let slack = pick.of(&[0, 0, 1, 3]);
                        cut_through(a, b, px, py, slack)
                    })
                    .collect()
            }
        };
        cuts.truncate(4);
        let ok = cuts.iter().all(|&(_, _, c)| c.abs() <= 4096);
        if ok && has_area(&planes(&cuts)) {
            return cuts;
        }
    }
}

/// A random 6 x 6 world: border WALL, inner cells FLOOR, WALL or LOW, and fine rows on about half the inner cells
/// (one to four parts, WALL or LOW), over every base class.
pub(super) fn random_world(pick: &mut Pick) -> (TileMap, Vec<FineRow>) {
    let w = 6u32;
    let mut cells = vec![];
    let mut rows = vec![];
    for cy in 1..w - 1 {
        for cx in 1..w - 1 {
            let index = cy * w + cx;
            match pick.below(6) {
                0 => cells.push((index, TILE_WALL, 0)),
                1 => cells.push((index, TILE_LOW, 2)),
                _ => {}
            }
            if pick.below(2) == 0 {
                let n = pick.of(&[1, 1, 2, 2, 3, 4]);
                rows.push(FineRow {
                    cell: index,
                    blocks_as: pick.of(&[TILE_WALL, TILE_LOW]),
                    parts: (0..n).map(|_| random_part(pick)).collect(),
                });
            }
        }
    }
    (admitted(w, &cells), rows)
}

/// The vertices of the fine parts of `rows` in world units that are multiples of 1/8 (the only ones an input can
/// reach exactly).
pub(super) fn reachable_vertices(map: &TileMap, rows: &[FineRow]) -> Vec<(f64, f64)> {
    let mut out = vec![];
    for r in rows {
        let (ox, oy) = (
            f64::from(r.cell % map.w) * 32.0,
            f64::from(r.cell / map.w) * 32.0,
        );
        for p in &r.parts {
            for (x, y) in vertices(&planes(p)) {
                if 8 % x.1 == 0 && 8 % y.1 == 0 {
                    out.push((ox + x.f64(), oy + y.f64()));
                }
            }
        }
    }
    out
}

/// A coordinate in eighths, uniformly in [lo, hi].
pub(super) fn coord(pick: &mut Pick, lo: f64, hi: f64) -> f64 {
    pick.int(e8(lo), e8(hi)) as f64 / 8.0
}

pub(super) fn masks() -> [u8; 5] {
    [MASK_MOVE, MASK_MELEE, MASK_SIGHT, TILE_LOW, 0]
}

pub(super) fn extents() -> [(f64, f64); 6] {
    [
        (10.0, 6.0),
        (6.0, 10.0),
        (0.5, 0.5),
        (1.0, 1.0),
        (12.0, 12.0),
        (3.5, 0.125),
    ]
}

/// The seed of the sweeps: a fixed constant.
fn seed() -> u64 {
    0x5745_4c4c_3032_6531 // "WELL02e1"
}

fn report(what: &str, failures: &[String], count: usize) {
    assert!(
        failures.is_empty(),
        "{what}: {count} disagreements with the exact reference; first:\n{}",
        failures
            .iter()
            .take(8)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
}

// ---------------------------------------------------------------------------------------------------------------------
// Tests

/// The reference on the seven templates written as fine rows reproduces the frozen template answers (WALL-02a/02b,
/// already reviewed): a check of the reference itself, support sides and tie rules included. Green on the stub.
#[test]
fn the_reference_reproduces_the_frozen_template_answers() {
    let w = 7u32;
    // Every template on its required base: rails on LOW fence, bevels on WALL, the post on FLOOR.
    let placed: [(u32, u8); 7] = [(9, 1), (11, 2), (17, 3), (19, 4), (23, 5), (25, 6), (31, 7)];
    let cells: Vec<(u32, u8, u8)> = placed
        .iter()
        .map(|&(c, id)| match id {
            1 | 2 => (c, TILE_LOW, 2),
            7 => (c, TILE_FLOOR, 0),
            _ => (c, TILE_WALL, 0),
        })
        .collect();
    let map = admitted(w, &cells);
    let template_rows: Vec<(u32, u8)> = placed.to_vec();
    let templates = DetailSet::checked_experimental(&map, &template_rows).expect("templates");
    let rows: Vec<FineRow> = placed
        .iter()
        .map(|&(c, id)| {
            let (class, cuts) = template_cuts(id);
            row(c, class, &[&cuts])
        })
        .collect();
    let mut pick = Pick(seed() ^ 1);
    let mut seen = Seen::default();
    let mut failures = vec![];
    let mut count = 0usize;
    let top = f64::from(w) * 32.0;
    for _ in 0..6000 {
        let mask = pick.of(&masks());
        let h = pick.of(&extents());
        let a = v(
            coord(&mut pick, 16.0, top - 16.0),
            coord(&mut pick, 16.0, top - 16.0),
        );
        let b = if pick.below(4) == 0 {
            // Aim a box corner at a template vertex (integer) or a cut line.
            let (x, y) = (
                f64::from(pick.int(1, 6) as i32 * 32 + pick.of(&[0, 12, 20, 32])),
                f64::from(pick.int(1, 6) as i32 * 32 + pick.of(&[0, 12, 20, 32])),
            );
            v(x + pick.of(&[h.0, -h.0]), y + pick.of(&[h.1, -h.1]))
        } else {
            v(
                coord(&mut pick, 16.0, top - 16.0),
                coord(&mut pick, 16.0, top - 16.0),
            )
        };
        let got = first_contact(&map, &templates, a, b, h.0, h.1, mask);
        let want = ref_box(&map, &rows, a, b, h, mask, &mut seen);
        let same = match (got, want) {
            (Ok(BodyContact::Free), RefBody::Free) => true,
            (Ok(BodyContact::Penetrating { cell }), RefBody::Penetrating(w)) => cell == w,
            (
                Ok(BodyContact::Entering { t, cell, feature }),
                RefBody::Entering(wt, wc, 0, wi, (nx, ny)),
            ) => {
                (t - wt.f64()).abs() <= 1e-12
                    && cell == wc
                    && feature.index == wi
                    && normal_is(feature.normal, nx, ny)
            }
            _ => false,
        };
        if !same {
            count += 1;
            failures.push(format!(
                "{a:?} -> {b:?} {h:?} mask {mask}: templates {got:?}, reference {want:?}"
            ));
        }
        if general(&map, a) && general(&map, b) {
            let got = first_ray_hit(&map, &templates, a, b, mask);
            let want = ref_ray(&map, &rows, a, b, mask);
            let same = match (got, want) {
                (Ok(None), None) => true,
                (Ok(Some(g)), Some(w)) => {
                    (g.t - w.t.f64()).abs() <= 1e-12
                        && g.cell == w.cell
                        && w.part == 0
                        && match (g.feature, w.face) {
                            (None, None) => true,
                            (Some(f), Some((i, nx, ny))) => {
                                f.index == i && normal_is(f.normal, nx, ny)
                            }
                            _ => false,
                        }
                }
                _ => false,
            };
            if !same {
                count += 1;
                failures.push(format!(
                    "ray {a:?} -> {b:?} mask {mask}: templates {got:?}, reference {want:?}"
                ));
            }
        }
        if point_blocked(&map, &templates, a, mask) != ref_point(&map, &rows, a, mask) {
            count += 1;
            failures.push(format!("point {a:?} mask {mask}"));
        }
    }
    report("templates", &failures, count);
    assert!(
        seen.entering >= 500 && seen.free >= 500 && seen.penetrating >= 500,
        "{seen:?}"
    );
}

/// Points and rays over random fine worlds: `point_blocked` and `first_ray_hit` equal the exact reference.
#[test]
fn the_exact_reference_agrees_on_points_and_rays_over_random_fine_shapes() {
    let mut pick = Pick(seed());
    let mut failures = vec![];
    let mut count = 0usize;
    let (mut hits, mut later_part, mut general_face, mut inside, mut blocked_points, mut fine_hits) =
        (0usize, 0usize, 0usize, 0usize, 0usize, 0usize);
    for _ in 0..40 {
        let (map, rows) = random_world(&mut pick);
        let details = fine_set(&map, &rows);
        let top = f64::from(map.w) * 32.0;
        let corners = reachable_vertices(&map, &rows);
        for _ in 0..400 {
            let mask = pick.of(&masks());
            let p = v(
                coord(&mut pick, -24.0, top + 24.0),
                coord(&mut pick, -24.0, top + 24.0),
            );
            let p = if !corners.is_empty() && pick.below(3) == 0 {
                let (x, y) = pick.of(&corners);
                v(
                    x + pick.of(&[0.0, 0.125, -0.125]),
                    y + pick.of(&[0.0, 0.125, -0.125]),
                )
            } else {
                p
            };
            let want = ref_point(&map, &rows, p, mask);
            blocked_points += usize::from(want);
            if point_blocked(&map, &details, p, mask) != want {
                count += 1;
                failures.push(format!("point {p:?} mask {mask}: reference {want}"));
            }
        }
        for _ in 0..400 {
            let mask = pick.of(&masks());
            let a = v(
                coord(&mut pick, -24.0, top + 24.0),
                coord(&mut pick, -24.0, top + 24.0),
            );
            let b = if !corners.is_empty() && pick.below(3) == 0 {
                let (x, y) = pick.of(&corners);
                v(
                    x + pick.of(&[0.0, 0.125, -0.125]),
                    y + pick.of(&[0.125, -0.125]),
                )
            } else if pick.below(2) == 0 {
                // A short move.
                v(
                    a.x + coord(&mut pick, -40.0, 40.0),
                    a.y + coord(&mut pick, -40.0, 40.0),
                )
            } else {
                v(
                    coord(&mut pick, -24.0, top + 24.0),
                    coord(&mut pick, -24.0, top + 24.0),
                )
            };
            if !(general(&map, a) && general(&map, b)) {
                continue;
            }
            if let Some(w) = ref_ray(&map, &rows, a, b, mask) {
                hits += 1;
                if w.cell.is_some_and(|c| rows.iter().any(|r| r.cell == c)) {
                    fine_hits += 1;
                }
                later_part += usize::from(w.part > 0);
                inside += usize::from(w.face.is_none());
                if let Some((_, nx, ny)) = w.face {
                    general_face += usize::from(nx != 0 && ny != 0 && nx.abs() != ny.abs());
                }
            }
            if let Some(f) = ray_disagreement(&map, &details, &rows, a, b, mask) {
                count += 1;
                failures.push(f);
            }
        }
    }
    report("points and rays", &failures, count);
    let counts = (
        hits,
        fine_hits,
        later_part,
        general_face,
        inside,
        blocked_points,
    );
    assert!(
        hits >= 5000
            && fine_hits >= 900
            && later_part >= 400
            && general_face >= 250
            && inside >= 1000
            && blocked_points >= 4000,
        "coverage (hits, fine hits, later part, general face, inside, blocked points): {counts:?}"
    );
}

/// Box moves and clearance over random fine worlds: `first_contact` and `box_clear` equal the exact reference.
#[test]
fn the_exact_reference_agrees_on_boxes_over_random_fine_shapes() {
    let mut pick = Pick(seed() ^ 2);
    let mut seen = Seen::default();
    let mut failures = vec![];
    let mut count = 0usize;
    let mut long = 0usize;
    for _ in 0..40 {
        let (map, rows) = random_world(&mut pick);
        let details = fine_set(&map, &rows);
        let top = f64::from(map.w) * 32.0;
        let corners = reachable_vertices(&map, &rows);
        for _ in 0..500 {
            let mask = pick.of(&masks());
            let h = pick.of(&extents());
            let lo = -40.0 + h.0.max(h.1);
            let hi = top + 40.0 - h.0.max(h.1);
            // Starts mostly inside the map's open interior, ends anywhere in the window.
            let a = if pick.below(4) == 0 {
                v(coord(&mut pick, lo, hi), coord(&mut pick, lo, hi))
            } else {
                v(
                    coord(&mut pick, 32.0, top - 32.0),
                    coord(&mut pick, 32.0, top - 32.0),
                )
            };
            let b = if !corners.is_empty() && pick.below(2) == 0 {
                // A box corner or side at a part's vertex, or an eighth off it.
                let (x, y) = pick.of(&corners);
                let off = |pick: &mut Pick| pick.of(&[0.0, 0.0, 0.125, -0.125]);
                v(
                    x + pick.of(&[h.0, -h.0, 0.0]) + off(&mut pick),
                    y + pick.of(&[h.1, -h.1, 0.0]) + off(&mut pick),
                )
            } else {
                v(coord(&mut pick, lo, hi), coord(&mut pick, lo, hi))
            };
            let (a, b) = if pick.below(2) == 0 { (a, b) } else { (b, a) };
            if (a.x - b.x).abs().max((a.y - b.y).abs()) >= 64.0 {
                long += 1;
            }
            if let Some(f) = box_disagreement(&map, &details, &rows, a, b, h, mask, &mut seen) {
                count += 1;
                failures.push(f);
            }
            let clear = matches!(
                ref_box(&map, &rows, a, a, h, mask, &mut Seen::default()),
                RefBody::Free
            );
            if box_clear(&map, &details, a, h.0, h.1, mask) != Ok(clear) {
                count += 1;
                failures.push(format!(
                    "box_clear {a:?} {h:?} mask {mask}: reference {clear}"
                ));
            }
        }
    }
    report("boxes", &failures, count);
    assert!(
        seen.entering >= 2500
            && seen.penetrating >= 5000
            && seen.free >= 1800
            && seen.free_touching >= 60
            && seen.entering_at_zero >= 100
            && seen.later_part >= 600
            && seen.general_face >= 340
            && seen.support_side >= 90
            && seen.part_ties >= 230
            && seen.cell_ties >= 75
            && long >= 6000,
        "coverage: {seen:?}, long moves {long}"
    );
}
