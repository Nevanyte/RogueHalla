//! Fire: the lava field below the cone (P-MAP-LAVA-1; no legacy counterpart, DEV-020). One flow leaves each outlet run of
//! the landed drawing. One of them is the main flow, the longest and widest; the others stay clearly shorter, or run into
//! it. All of it is laid as lines with a width that swells and pinches (`Line`), joined softly and cut out of the ground
//! in one go (`Ctx::carve`), so junctions, banks and lobes are rounded on the tile grid whatever the lines' headings.
//!
//! * Course: the cheapest way down a height field of value noise (`Ctx::course`) to a hollow (`Ctx::hollow`), smoothed.
//! * Island: over a stretch of the main flow two arms part round ground that is left standing; where two flows meet they
//!   shut in ground too. Such a pocket is floor here and rock after repair (`repair::safety_nets`), so it is reported
//!   (`Field::rock`) and counts as solid. A pocket too small to become a wall piece is flooded.
//! * Crust: a gap across the main flow, where it is narrowest, that has cooled: ember floor, a way across.
//! * Toe: a flow ends in a pond of unequal lobes, or thins out and has none; breakouts of the main flow have their own.
//! * Scorch: ember to an uneven distance from the lava, cold lobes beside the main toe and one old flow.
//!
//! No draw of the volcano's stream is taken here: everything comes from `hash_seed` of the caller's key and value noise.
use super::super::recipe_support::vnoise;
use super::blueprint::Cell;
use super::definition::LavaField;
use super::volcano::free;
use super::{at, Site};
use crate::map::TILE_FLOOR;
use crate::mapgen::certify::rules::R;
use crate::mapgen::coliseum::{H, W};
use crate::math::{cos, js_round, sin, sqrt};
use crate::rng::hash_seed;
use std::cmp::Reverse;
use std::collections::BinaryHeap;

/// Where lava leaves the cone: the side-by-side tiles of one breach on the edge of its box, and the way out from there
/// (a unit map axis).
pub(super) struct Outlet {
    pub tiles: Vec<Cell>,
    pub out: Cell,
}

/// Where the field starts: the cone's box (x0, y0, x1, y1 inclusive), its outlets (one or more, anywhere on the box), the
/// drawing's front and right as map axes, and the marks of the cone's tiles (nonzero).
pub(super) struct Foot<'a> {
    pub boxed: (i32, i32, i32, i32),
    pub outlets: &'a [Outlet],
    pub u: Cell,
    pub r: Cell,
    pub cone: &'a [u8],
}

/// A laid field, tiles ascending.
pub(super) struct Field {
    /// Per outlet run: the lava of its flow outside the ponds.
    pub streams: Vec<Vec<usize>>,
    /// Per pond: its flow's outlet run and its lava.
    pub ponds: Vec<(usize, Vec<usize>)>,
    /// Floor shut in by lava: rock after repair.
    pub rock: Vec<usize>,
    pub ember: Vec<usize>,
}

impl Field {
    pub fn lava(&self) -> impl Iterator<Item = usize> + '_ {
        self.streams
            .iter()
            .chain(self.ponds.iter().map(|p| &p.1))
            .flatten()
            .copied()
    }
}

/// A point of a line, with half the lava's width there.
#[derive(Clone, Copy)]
struct Pt {
    x: f64,
    y: f64,
    half: f64,
}

/// A stretch of lava: a tapering stroke through its points (one point: a disc), round at both ends.
struct Line {
    run: usize,
    pond: Option<usize>,
    pts: Vec<Pt>,
}

impl Line {
    /// How deep (x, y) lies inside the stroke; negative outside, where it is the distance to the bank.
    fn depth(&self, x: f64, y: f64) -> f64 {
        let last = self.pts.len() - 1;
        (0..=last)
            .map(|k| {
                let (a, b) = (self.pts[k], self.pts[(k + 1).min(last)]);
                let (dx, dy) = (b.x - a.x, b.y - a.y);
                let n = dx * dx + dy * dy;
                let t = if n > 0.0 {
                    (((x - a.x) * dx + (y - a.y) * dy) / n).clamp(0.0, 1.0)
                } else {
                    0.0
                };
                let (ex, ey) = (x - a.x - dx * t, y - a.y - dy * t);
                a.half + (b.half - a.half) * t - sqrt(ex * ex + ey * ey)
            })
            .fold(f64::MIN, f64::max)
    }
}

/// The depth inside `lines` together: they run into each other with a fillet of about `soft` tiles. With the index of the
/// line (x, y) lies deepest in.
fn depth_of(lines: &[Line], soft: f64, x: f64, y: f64) -> (f64, usize) {
    let (mut sum, mut best) = (f64::MIN, (f64::MIN, 0));
    for (k, l) in lines.iter().enumerate() {
        let d = l.depth(x, y);
        let h = (soft - (sum - d).abs()).max(0.0);
        sum = sum.max(d) + h * h / (4.0 * soft);
        if d > best.0 {
            best = (d, k);
        }
    }
    (sum, best.1)
}

fn xy(i: usize) -> Cell {
    ((i % W) as i32, (i / W) as i32)
}
fn d2(a: Cell, b: Cell) -> i32 {
    (a.0 - b.0).pow(2) + (a.1 - b.1).pow(2)
}
fn tile(p: Pt) -> Cell {
    (js_round(p.x) as i32, js_round(p.y) as i32)
}
fn spot(p: Cell) -> Pt {
    Pt {
        x: f64::from(p.0),
        y: f64::from(p.1),
        half: 0.0,
    }
}
fn apart(a: Pt, b: Pt) -> f64 {
    let (x, y) = (a.x - b.x, a.y - b.y);
    sqrt(x * x + y * y)
}
fn turned(v: (f64, f64), degrees: f64) -> (f64, f64) {
    let a = degrees * core::f64::consts::PI / 180.0;
    let (c, s) = (cos(a), sin(a));
    (v.0 * c - v.1 * s, v.0 * s + v.1 * c)
}
fn steps4() -> [Cell; 4] {
    [(1, 0), (0, 1), (-1, 0), (0, -1)]
}
fn steps8() -> [Cell; 8] {
    [
        (1, 0),
        (0, 1),
        (-1, 0),
        (0, -1),
        (1, 1),
        (-1, 1),
        (-1, -1),
        (1, -1),
    ]
}
/// The tiles within `n` rows and columns of `p`.
fn square(p: Cell, n: i32) -> impl Iterator<Item = Cell> {
    (-n..=n).flat_map(move |y| (-n..=n).map(move |x| (p.0 + x, p.1 + y)))
}

/// The 4-connected (or 8-connected) piece of `on` round `i`, marked in `seen`.
fn piece(i: usize, on: &dyn Fn(usize) -> bool, seen: &mut [bool], eight: bool) -> Vec<usize> {
    let ways = steps8();
    let ways = if eight { &ways[..] } else { &ways[..4] };
    let mut cells = vec![i];
    seen[i] = true;
    let mut k = 0;
    while k < cells.len() {
        let p = xy(cells[k]);
        k += 1;
        for v in ways {
            if let Some(j) = at(p.0 + v.0, p.1 + v.1).filter(|&j| on(j) && !seen[j]) {
                seen[j] = true;
                cells.push(j);
            }
        }
    }
    cells
}

struct Ctx<'a> {
    s: &'a Site<'a>,
    d: &'a LavaField,
    foot: &'a Foot<'a>,
    key: u32,
    /// Lava may lie here.
    open: Vec<bool>,
    /// Lava may lie here and two tiles round it.
    roomy: Vec<bool>,
    /// A flow may end here: roomy, with space for its toe before the end of the field.
    rest: Vec<bool>,
    /// The open tiles.
    ground: Vec<usize>,
}

impl Ctx<'_> {
    fn hash(&self, a: u32, b: u32) -> u32 {
        hash_seed(self.key, a, b, 0x6c61_7661)
    }
    fn unit(&self, a: u32, b: u32) -> f64 {
        f64::from(self.hash(a, b)) / 4_294_967_296.0
    }
    fn within(&self, a: u32, b: u32, (lo, hi): (f64, f64)) -> f64 {
        lo + (hi - lo) * self.unit(a, b)
    }
    fn noise(&self, p: Cell, cell: f64, salt: u32) -> f64 {
        vnoise(
            f64::from(p.0),
            f64::from(p.1),
            cell,
            f64::from(self.key ^ salt),
        )
    }
    /// The height of the ground the lava runs over, 0 to 1.
    fn height(&self, p: Cell) -> f64 {
        0.7 * self.noise(p, 4.6, 0x11) + 0.3 * self.noise(p, 2.3, 0x12)
    }
    fn is(&self, of: &[bool], p: Cell) -> bool {
        at(p.0, p.1).is_some_and(|i| of[i])
    }

    /// The cheapest way down the height field from `from` to `to`; `toll` adds to a tile's cost, `None` closes it.
    fn course(
        &self,
        from: Cell,
        to: Cell,
        toll: &dyn Fn(Cell) -> Option<i32>,
    ) -> Option<Vec<Cell>> {
        let (start, goal) = (at(from.0, from.1)?, at(to.0, to.1)?);
        let mut best = vec![i32::MAX; W * H];
        let mut prev = vec![usize::MAX; W * H];
        let mut heap = BinaryHeap::from([Reverse((0, start))]);
        best[start] = 0;
        while let Some(Reverse((c, i))) = heap.pop() {
            if i == goal {
                let mut out = vec![xy(i)];
                let mut k = i;
                while prev[k] != usize::MAX {
                    k = prev[k];
                    out.push(xy(k));
                }
                out.reverse();
                return Some(out);
            }
            if c > best[i] {
                continue;
            }
            let p = xy(i);
            for (n, v) in steps8().iter().enumerate() {
                let q = (p.0 + v.0, p.1 + v.1);
                let Some(j) = at(q.0, q.1).filter(|&j| self.open[j]) else {
                    continue;
                };
                let Some(t) = toll(q) else {
                    continue;
                };
                let h = self.height(q);
                // A flow leaves the foot of the cone at once and keeps off the edge of the open ground.
                let hug =
                    square(q, 2).any(|e| at(e.0, e.1).is_some_and(|e| self.foot.cone[e] != 0));
                let mut w = 10
                    + (h * h * 190.0) as i32
                    + t
                    + if hug { 45 } else { 0 }
                    + if self.roomy[j] { 0 } else { 40 };
                if n >= 4 {
                    w = w * 14 / 10;
                }
                if c + w < best[j] {
                    best[j] = c + w;
                    prev[j] = i;
                    heap.push(Reverse((c + w, j)));
                }
            }
        }
        None
    }

    /// Where a flow from `o` comes to rest: a low roomy tile about `reach` tiles away in direction `way`, 8 tiles off
    /// every end so far.
    fn hollow(&self, o: Cell, reach: f64, way: (f64, f64), ends: &[Pt]) -> Option<Cell> {
        let mut best: Option<(i32, Cell)> = None;
        for &i in &self.ground {
            let p = xy(i);
            let v = (f64::from(p.0 - o.0), f64::from(p.1 - o.1));
            let far = sqrt(v.0 * v.0 + v.1 * v.1);
            if !self.rest[i]
                || (far - reach).abs() > 0.35 * reach
                || ends.iter().any(|&e| apart(e, spot(p)) < 8.0)
            {
                continue;
            }
            let off = (v.0 / far - way.0, v.1 / far - way.1);
            let stray = sqrt(off.0 * off.0 + off.1 * off.1);
            let score =
                ((far - reach).abs() * 14.0 + stray * reach * 7.0 + self.height(p) * 60.0) as i32;
            if best.is_none_or(|b| score < b.0) {
                best = Some((score, p));
            }
        }
        best.map(|b| b.1)
    }

    /// The course as a smooth line: its corners rounded, its width between `half` by noise along it.
    fn line(&self, nodes: &[Cell], salt: u32, half: (f64, f64)) -> Vec<Pt> {
        let mut pts: Vec<Pt> = nodes
            .iter()
            .enumerate()
            .map(|(i, n)| {
                let v = vnoise(
                    i as f64 + self.unit(1, salt) * 50.0,
                    f64::from(salt) * 9.0,
                    3.0,
                    f64::from(self.key ^ 0x31),
                );
                let v = ((v - 0.5) * 1.7 + 0.5).clamp(0.0, 1.0);
                Pt {
                    x: f64::from(n.0),
                    y: f64::from(n.1),
                    half: half.0 + (half.1 - half.0) * v,
                }
            })
            .collect();
        for _ in 0..2 {
            let old = pts.clone();
            for i in 1..old.len().saturating_sub(1) {
                pts[i].x = (old[i - 1].x + 2.0 * old[i].x + old[i + 1].x) / 4.0;
                pts[i].y = (old[i - 1].y + 2.0 * old[i].y + old[i + 1].y) / 4.0;
            }
        }
        pts
    }

    /// The direction of `pts` at `i`.
    fn heading(pts: &[Pt], i: usize) -> (f64, f64) {
        let (a, b) = (pts[i.saturating_sub(2)], pts[(i + 2).min(pts.len() - 1)]);
        let n = apart(a, b).max(0.01);
        ((b.x - a.x) / n, (b.y - a.y) / n)
    }

    /// The toe of a flow: tongues of unequal length and size fanned out from its end.
    fn toe(&self, run: usize, pond: Option<usize>, pts: &[Pt], salt: u32, big: bool) -> Vec<Line> {
        let end = pts[pts.len() - 1];
        let way = Self::heading(pts, pts.len() - 1);
        let flip = if self.hash(20, salt) & 1 == 0 {
            1.0
        } else {
            -1.0
        };
        // Of each tongue: its bearing off the flow's way, how far that sways, its reach and its half width. A side flow
        // ends in one broad fan with a short shoulder.
        let wide = [(-16.0, 16.0), (2.2, 4.4), (1.05, 1.75)];
        let tongues: &[(f64, [(f64, f64); 3])] = if big {
            &[(12.0, wide), (-62.0, wide), (78.0, wide), (-125.0, wide)]
        } else {
            &[
                (0.0, [(-17.0, 18.0), (2.0, 3.6), (1.45, 2.05)]),
                (62.0, [(-17.0, 18.0), (0.6, 1.3), (0.9, 1.2)]),
            ]
        };
        let n = if big {
            3 + self.hash(21, salt) as usize % 2
        } else {
            2
        };
        tongues[..n]
            .iter()
            .enumerate()
            .map(|(l, &(bearing, [sway, reach, half]))| {
                let s = salt * 8 + l as u32;
                let v = turned(way, flip * bearing + self.within(22, s, sway));
                let (far, half) = (self.within(23, s, reach), self.within(24, s, half));
                Line {
                    run,
                    pond,
                    pts: vec![
                        Pt {
                            half: end.half.min(1.1),
                            ..end
                        },
                        Pt {
                            x: end.x + v.0 * far,
                            y: end.y + v.1 * far,
                            half,
                        },
                    ],
                }
            })
            .collect()
    }

    /// Two arms in place of `pts[a..=b]`, as unequal bows round the ground between them; `None` where they do not fit.
    fn arms(&self, pts: &[Pt], a: usize, b: usize, salt: u32) -> Option<[Vec<Pt>; 2]> {
        let wide = self.within(31, salt, self.d.island_gap);
        let share = 0.25 + 0.5 * self.unit(32, salt);
        let bow = |side: f64, n: u32| -> Option<Vec<Pt>> {
            (a..=b)
                .map(|i| {
                    let t = (i - a) as f64 / (b - a) as f64;
                    let v = Self::heading(pts, i);
                    let off = side * wide * sin(core::f64::consts::PI * t);
                    let v2 = vnoise(
                        i as f64,
                        f64::from(n) * 7.0,
                        2.6,
                        f64::from(self.key ^ 0x61),
                    );
                    let p = Pt {
                        x: pts[i].x - v.1 * off,
                        y: pts[i].y + v.0 * off,
                        half: self.d.arm_half.0 + (self.d.arm_half.1 - self.d.arm_half.0) * v2,
                    };
                    square(tile(p), 1)
                        .all(|q| self.is(&self.open, q))
                        .then_some(p)
                })
                .collect()
        };
        Some([bow(share, 1)?, bow(share - 1.0, 2)?])
    }
}

/// One try at the field of `foot`, or `None` when it does not come out: a flow without room, a pond or flow too small to
/// own, a pocket too big to stand as rock, or no clear main flow. `want` is the drawn length of each outlet run's flow:
/// together they say how far the main flow gets. `most` is the lava it may have.
pub(super) fn lay(
    s: &Site<'_>,
    foot: &Foot<'_>,
    want: &[i32],
    most: usize,
    key: u32,
) -> Option<Field> {
    let c = Ctx::new(s, foot, key);
    let n = foot.outlets.len();
    let mut flows = c.flows(want)?;
    let ring = c.ring(&flows);
    let forks = c.forks(&mut flows, ring.as_ref());
    let crusts = c.crusts(&flows, ring.as_ref());
    let (mut lines, ponds) = c.strokes(&flows, ring.as_ref(), forks, &crusts);
    let mut cut = c.carve(&lines)?;
    // More lava than the zone may hold: the same field, narrower.
    for _ in 0..4 {
        if cut.iter().flatten().count() <= most {
            break;
        }
        for p in lines.iter_mut().flat_map(|l| &mut l.pts) {
            p.half = p.half.min(c.d.thin + (p.half - c.d.thin) * 0.75);
        }
        cut = c.carve(&lines)?;
    }
    c.pockets(&mut cut)?;
    c.tidy(&mut cut);
    c.close(&mut cut)?;
    let rock = c.pockets(&mut cut)?;
    // Where flows run together at the foot of the cone, the lava on an outlet's doorstep is of its own flow.
    for (k, o) in foot.outlets.iter().enumerate() {
        for p in o.tiles.iter().flat_map(|&t| square(t, 1)) {
            if let Some(own) = at(p.0, p.1).and_then(|i| cut[i].as_mut()) {
                *own = (k, None);
            }
        }
    }
    let of = |k: usize, pond: Option<usize>| -> Vec<usize> {
        let own = |i: &usize| cut[*i] == Some((k, pond));
        c.ground.iter().copied().filter(own).collect()
    };
    let streams: Vec<Vec<usize>> = (0..n).map(|k| of(k, None)).collect();
    let ponds: Vec<(usize, Vec<usize>)> = ponds
        .iter()
        .enumerate()
        .map(|(e, &k)| (k, of(k, Some(e))))
        .collect();
    let small = |b: &Vec<usize>| b.len() < R.piece_min;
    // A pond has a body: two by two tiles of its own somewhere.
    let thread = |b: &Vec<usize>| {
        let own = |i: usize| b.binary_search(&i).is_ok();
        !b.iter()
            .any(|&i| own(i + 1) && own(i + W) && own(i + W + 1))
    };
    if streams.iter().any(small) || ponds.iter().any(|p| small(&p.1) || thread(&p.1)) {
        return None;
    }
    if !c.fed(&cut) || c.ruled(&cut) > c.d.banks || !c.led(&cut, &flows) {
        return None;
    }
    let ember = c.scorch(&lines, &cut, &rock, &flows, &crusts);
    Some(Field {
        streams,
        ponds,
        rock,
        ember,
    })
}

/// The flows as laid, before they are cut out.
struct Flows {
    /// The outlet run of the main flow.
    main: usize,
    /// Per outlet run: its course, from the outlets down.
    courses: Vec<Vec<Pt>>,
    /// Per outlet run: whether it runs into the main flow.
    joined: Vec<bool>,
    /// Where flows end.
    ends: Vec<Pt>,
    /// The points of the main flow where others leave or enter it.
    taken: Vec<usize>,
}

impl Flows {
    fn trunk(&self) -> &[Pt] {
        &self.courses[self.main]
    }
}

/// The island of the main flow: the points of it that two arms replace (first and last), and the arms.
struct Ring {
    from: usize,
    to: usize,
    arms: [Vec<Pt>; 2],
}

impl Ring {
    /// Whether point `k` of the main flow lies between the ends of the arms, or fewer than `by` points from there.
    fn holds(ring: Option<&Ring>, k: usize, by: usize) -> bool {
        ring.is_some_and(|r| k + by > r.from && k < r.to + by)
    }
}

/// The distance from `q` to the nearest of `pts`.
fn gap<'p>(pts: impl IntoIterator<Item = &'p Pt>, q: Cell) -> f64 {
    pts.into_iter()
        .map(|&p| apart(p, spot(q)))
        .fold(f64::MAX, f64::min)
}

/// Laying the lines.
impl Ctx<'_> {
    /// The flows' courses, the main one first; the others keep off it, or run into it.
    fn flows(&self, want: &[i32]) -> Option<Flows> {
        let (d, foot) = (self.d, self.foot);
        let n = foot.outlets.len();
        let main = self.hash(2, 0) as usize % n;
        let long = f64::from(want.iter().sum::<i32>()) * d.reach;
        let flip = self.hash(2, 1) as usize & 1;
        let b = foot.boxed;
        let mid = (f64::from(b.0 + b.2) / 2.0, f64::from(b.1 + b.3) / 2.0);
        let mut f = Flows {
            main,
            courses: vec![Vec::new(); n],
            joined: vec![false; n],
            ends: Vec::new(),
            taken: Vec::new(),
        };
        let order = std::iter::once(main).chain((0..n).filter(|&k| k != main));
        for (rank, k) in order.enumerate() {
            let salt = k as u32;
            let Outlet { tiles: run, out } = &foot.outlets[k];
            let m = run.len() as f64;
            let mouth = Pt {
                x: run.iter().map(|p| f64::from(p.0)).sum::<f64>() / m,
                y: run.iter().map(|p| f64::from(p.1)).sum::<f64>() / m,
                half: 1.05,
            };
            let first = run[run.len() / 2];
            let start = (first.0 + out.0, first.1 + out.1);
            if !self.is(&self.open, start) {
                return None;
            }
            let others = |q: Cell| gap(f.courses.iter().flatten(), q);
            let mut nodes = None;
            if rank > 0 && self.unit(4, salt) < d.join {
                let m = f.trunk();
                let i = m.len() * 9 / 20 + self.hash(5, salt) as usize % (m.len() / 4).max(1);
                // Not beside the main flow on the way.
                let toll = |q: Cell| {
                    let beside = others(q) < 4.0 && apart(m[i], spot(q)) > 5.0;
                    Some(if beside { 60 } else { 0 })
                };
                nodes = self.course(start, tile(m[i]), &toll).and_then(|mut p| {
                    let meet = p.iter().position(|&q| others(q) < 1.5)?;
                    p.truncate(meet + 1);
                    (meet >= 6 && meet * 2 <= m.len()).then_some(p)
                });
                f.joined[k] = nodes.is_some();
            }
            if nodes.is_none() {
                // Away from the middle of the cone, give or take.
                let (sway, reach) = if rank == 0 {
                    (45.0, long)
                } else {
                    (22.0, long * d.shares[(rank - 1 + flip) % 2])
                };
                let v = (mouth.x - mid.0, mouth.y - mid.1);
                let n = sqrt(v.0 * v.0 + v.1 * v.1).max(0.01);
                let sway = self.within(3, salt, (-sway, sway));
                let way = turned((v.0 / n, v.1 / n), sway);
                let to = self.hollow(start, reach, way, &f.ends)?;
                nodes = self.course(start, to, &|q| match others(q) {
                    g if g < 4.2 => None,
                    g if g < 6.0 => Some(60),
                    _ => Some(0),
                });
            }
            let half = if rank == 0 { d.main_half } else { d.side_half };
            let mut pts = self.line(&nodes?, salt, half);
            pts[0].half = pts[0].half.min(1.2);
            pts.insert(0, mouth);
            let end = pts[pts.len() - 1];
            if f.joined[k] {
                let m = f.trunk();
                let near = |&a: &usize, &b: &usize| apart(m[a], end).total_cmp(&apart(m[b], end));
                let at_node = (0..m.len()).min_by(near);
                f.taken.extend(at_node);
            } else {
                f.ends.push(end);
            }
            f.courses[k] = pts;
        }
        (f.trunk().len() >= 12).then_some(f)
    }

    /// The island in the main flow, if there is one and it fits.
    fn ring(&self, f: &Flows) -> Option<Ring> {
        let trunk = f.trunk();
        if self.unit(30, 0) >= self.d.island {
            return None;
        }
        (0..8).find_map(|t| {
            let span = 7 + self.hash(33, t) as usize % 4;
            let room = trunk.len().checked_sub(span + 6).filter(|&n| n > 0)?;
            let from = 3 + self.hash(34, t) as usize % room;
            let to = from + span;
            if f.taken.iter().any(|&k| k + 1 >= from && k <= to + 1) {
                return None;
            }
            let arms = self.arms(trunk, from, to, t)?;
            Some(Ring { from, to, arms })
        })
    }

    /// Breakouts: short flows that leave the main one sideways, each with an end of its own.
    fn forks(&self, f: &mut Flows, ring: Option<&Ring>) -> Vec<Vec<Pt>> {
        let trunk = f.trunk().to_vec();
        let len = trunk.len();
        let mut forks: Vec<Vec<Pt>> = Vec::new();
        for n in 0..[0, 1, 1, 2][self.hash(40, 0) as usize % 4] {
            let i = len * 3 / 10 + self.hash(41, n) as usize % (len / 2).max(1);
            if Ring::holds(ring, i, 1) || f.taken.iter().any(|&t| t.abs_diff(i) < 3) {
                continue;
            }
            let side = if self.hash(42, n) & 1 == 0 { 1.0 } else { -1.0 };
            let way = turned(
                Self::heading(&trunk, i),
                side * self.within(43, n, (45.0, 85.0)),
            );
            let from = tile(trunk[i]);
            let reach = self.within(44, n, self.d.fork_reach);
            let Some(to) = self.hollow(from, reach, way, &f.ends) else {
                continue;
            };
            let nodes = self.course(from, to, &|q| {
                let sides = (0..f.courses.len()).filter(|&k| k != f.main);
                let others = sides.map(|k| &f.courses[k]).chain(&forks).flatten();
                if gap(others, q) < 4.2 {
                    return None;
                }
                Some(if gap(&trunk, q) < 3.0 { 80 } else { 0 })
            });
            if let Some(nodes) = nodes.filter(|p| (5..=16).contains(&p.len())) {
                let pts = self.line(&nodes, 8 + n, self.d.fork_half);
                f.ends.push(pts[pts.len() - 1]);
                f.taken.push(i);
                forks.push(pts);
            }
        }
        forks
    }

    /// The middles of the crusts: the main flow has gone cold there, at its narrowest.
    fn crusts(&self, f: &Flows, ring: Option<&Ring>) -> Vec<Pt> {
        let trunk = f.trunk();
        let len = trunk.len();
        let mut crusts: Vec<Pt> = Vec::new();
        for (chance, lo, hi) in [
            (self.d.crust.0, len * 2 / 5, len * 3 / 4),
            (self.d.crust.1, len * 3 / 4, len - 3),
        ] {
            let at_node = (lo.max(5)..hi)
                .filter(|&i| {
                    !Ring::holds(ring, i, 3)
                        && !f.taken.iter().any(|&t| t.abs_diff(i) < 4)
                        && !crusts.iter().any(|&p| apart(p, trunk[i]) < 6.0)
                })
                .min_by(|&a, &b| trunk[a].half.total_cmp(&trunk[b].half));
            crusts.extend(
                at_node
                    .filter(|_| self.unit(50, lo as u32) < chance)
                    .map(|i| trunk[i]),
            );
        }
        crusts
    }

    /// The strokes to cut: the main flow less its island and crusts, the island's arms, the other flows and the toes;
    /// and per pond the outlet run of its flow.
    fn strokes(
        &self,
        f: &Flows,
        ring: Option<&Ring>,
        forks: Vec<Vec<Pt>>,
        crusts: &[Pt],
    ) -> (Vec<Line>, Vec<usize>) {
        let stroke = |run: usize, pts: Vec<Pt>| Line {
            run,
            pond: None,
            pts,
        };
        let trunk = f.trunk();
        let cold = |i: usize| {
            crusts
                .iter()
                .any(|&c| apart(trunk[i], c) < self.d.crust_gap / 2.0 + trunk[i].half)
        };
        let gone: Vec<bool> = (0..trunk.len())
            .map(|i| Ring::holds(ring, i, 0) || cold(i))
            .collect();
        let mut lines: Vec<Line> = Vec::new();
        let mut i = 0;
        while i < trunk.len() {
            let n = gone[i..].iter().take_while(|&&g| g == gone[i]).count();
            if !gone[i] {
                lines.push(stroke(f.main, trunk[i..i + n].to_vec()));
            }
            i += n;
        }
        if let Some(r) = ring {
            lines.extend(r.arms.iter().map(|a| stroke(f.main, a.clone())));
        }
        let mut ponds = vec![f.main];
        let mut toes = self.toe(f.main, Some(0), trunk, 0, true);
        for k in (0..f.courses.len()).filter(|&k| k != f.main) {
            let mut pts = f.courses[k].clone();
            if !f.joined[k] && self.unit(25, k as u32) < self.d.dry {
                // It thins out: no pond.
                let m = pts.len();
                for (i, p) in pts.iter_mut().enumerate() {
                    p.half = p.half.min(0.72 + (m - i) as f64 * 0.12);
                }
            } else if !f.joined[k] {
                toes.extend(self.toe(k, Some(ponds.len()), &pts, 1 + k as u32, false));
                ponds.push(k);
            }
            lines.push(stroke(k, pts));
        }
        for (n, pts) in forks.into_iter().enumerate() {
            toes.extend(self.toe(f.main, Some(ponds.len()), &pts, 5 + n as u32, false));
            ponds.push(f.main);
            lines.push(stroke(f.main, pts));
        }
        lines.extend(toes);
        (lines, ponds)
    }
}

/// Per tile: the outlet run and the pond of the lava on it.
type Cut = Vec<Option<(usize, Option<usize>)>>;

/// The ground, and what is cut out of it.
impl<'a> Ctx<'a> {
    fn new(s: &'a Site<'a>, foot: &'a Foot<'a>, key: u32) -> Self {
        let d = &s.ctx.rules.field;
        let b = foot.boxed;
        // The middle of the box's front side.
        let half = (b.2 - b.0) / 2;
        let m = (
            (b.0 + b.2) / 2 + foot.u.0 * half,
            (b.1 + b.3) / 2 + foot.u.1 * half,
        );
        // Solid ground, and the zone's own edge, which would cut the lava along a ruler.
        let shut = |p: Cell| {
            at(p.0, p.1).is_none_or(|i| {
                foot.cone[i] == 0 && (s.tiles[i] != TILE_FLOOR || s.zone[i] != s.slot)
            })
        };
        let camp = |p: Cell| at(p.0, p.1).is_some_and(|i| s.halo[i] != 0);
        let open: Vec<bool> = (0..W * H)
            .map(|i| {
                let p = xy(i);
                let q = (p.0 - m.0, p.1 - m.1);
                let ahead = q.0 * foot.u.0 + q.1 * foot.u.1;
                let across = (q.0 * foot.r.0 + q.1 * foot.r.1).abs();
                let boxed = p.0 >= b.0 && p.1 >= b.1 && p.0 <= b.2 && p.1 <= b.3;
                (-d.back..=d.depth).contains(&ahead)
                    && across <= d.side
                    && !boxed
                    && free(s, p.0, p.1)
                    && !square(p, 2).any(shut)
                    && !square(p, d.camp_gap)
                        .any(|q| d2(p, q) <= d.camp_gap * d.camp_gap && camp(q))
            })
            .collect();
        let ground: Vec<usize> = (0..W * H).filter(|&i| open[i]).collect();
        let mut roomy = vec![false; W * H];
        for &i in &ground {
            roomy[i] = square(xy(i), 2)
                .all(|q| at(q.0, q.1).is_some_and(|j| open[j] || foot.cone[j] != 0));
        }
        let rest = (0..W * H)
            .map(|i| {
                roomy[i]
                    && square(xy(i), 1).all(|q| {
                        at(q.0 + 4 * foot.u.0, q.1 + 4 * foot.u.1).is_some_and(|j| open[j])
                    })
            })
            .collect();
        Self {
            s,
            d,
            foot,
            key,
            open,
            roomy,
            rest,
            ground,
        }
    }

    /// Cuts `lines` out of the open ground.
    fn carve(&self, lines: &[Line]) -> Option<Cut> {
        let mut cut: Cut = vec![None; W * H];
        for &i in &self.ground {
            let p = xy(i);
            let (deep, k) = depth_of(lines, self.d.soft, f64::from(p.0), f64::from(p.1));
            if deep + (self.noise(p, 3.0, 0x71) - 0.5) * self.d.rough > 0.0 {
                cut[i] = Some((lines[k].run, lines[k].pond));
            }
        }
        self.tidy(&mut cut);
        self.close(&mut cut)?;
        Some(cut)
    }

    /// Lava that meets at a corner only would be a ford no one planned: closes every one; `None` where it cannot.
    fn close(&self, cut: &mut Cut) -> Option<()> {
        let mut again = true;
        while again {
            again = false;
            for &i in &self.ground {
                let p = xy(i);
                for v in [(1, 1), (-1, 1)] {
                    let q = (p.0 + v.0, p.1 + v.1);
                    let (Some(o), Some(j)) = (cut[i], at(q.0, q.1)) else {
                        continue;
                    };
                    let two = [(q.0, p.1), (p.0, q.1)].map(|t| at(t.0, t.1));
                    if cut[j].is_none() || two.iter().flatten().any(|&t| cut[t].is_some()) {
                        continue;
                    }
                    let fill = two.into_iter().flatten().find(|&t| self.open[t])?;
                    cut[fill] = Some(o);
                    again = true;
                }
            }
        }
        Some(())
    }

    /// Smooths the banks by a tile: a spur with too little lava round it goes, a notch with lava nearly all round fills;
    /// then specks too small to own go.
    fn tidy(&self, cut: &mut Cut) {
        for _ in 0..2 {
            let old = cut.clone();
            for &i in &self.ground {
                let p = xy(i);
                let round: Vec<usize> = steps8()
                    .iter()
                    .filter_map(|v| at(p.0 + v.0, p.1 + v.1))
                    .collect();
                let wet = round
                    .iter()
                    .filter(|&&j| old[j].is_some() || self.foot.cone[j] != 0)
                    .count();
                if old[i].is_some() && wet <= 2 {
                    cut[i] = None;
                } else if old[i].is_none() && wet >= 6 {
                    cut[i] = round.iter().find_map(|&j| old[j]);
                }
            }
        }
        let mut seen = vec![false; W * H];
        for &i in &self.ground {
            if cut[i].is_some() && !seen[i] {
                let cells = piece(i, &|j| cut[j].is_some(), &mut seen, false);
                if cells.len() < R.piece_min {
                    for j in cells {
                        cut[j] = None;
                    }
                }
            }
        }
    }

    /// The ground shut in by lava: too small to stand it floods, else it is returned; `None` when it is too big.
    fn pockets(&self, cut: &mut Cut) -> Option<Vec<usize>> {
        let mut rock = Vec::new();
        let mut seen = vec![false; W * H];
        for &i in &self.ground {
            if cut[i].is_some() || seen[i] {
                continue;
            }
            let floor = |j: usize| {
                cut[j].is_none() && self.foot.cone[j] == 0 && self.s.tiles[j] == TILE_FLOOR
            };
            let cells = piece(i, &floor, &mut seen, false);
            if cells.len() >= 400 {
                continue;
            }
            if cells.len() < R.piece_min {
                let own = cells.iter().find_map(|&j| {
                    let p = xy(j);
                    steps4().iter().find_map(|v| cut[at(p.0 + v.0, p.1 + v.1)?])
                });
                for j in cells {
                    cut[j] = own;
                }
            } else if cells.len() <= self.d.island_most {
                rock.extend(cells);
            } else {
                return None;
            }
        }
        Some(rock)
    }

    /// Whether all lava hangs together from the outlets, over crusts of a few tiles at most.
    fn fed(&self, cut: &Cut) -> bool {
        let mut left: Vec<bool> = cut.iter().map(Option::is_some).collect();
        let mut queue: Vec<Cell> = self
            .foot
            .outlets
            .iter()
            .flat_map(|o| o.tiles.iter().copied())
            .collect();
        while let Some(p) = queue.pop() {
            for q in square(p, self.d.crust_most) {
                if let Some(j) = at(q.0, q.1).filter(|&j| left[j]) {
                    left[j] = false;
                    queue.push(q);
                }
            }
        }
        !left.contains(&true)
    }

    /// Whether lava leaves every outlet run, no flow stops at the foot of the cone unless it runs into the main one, and the
    /// main one gets clearly further than each other: the straight distance from a flow's tile nearest the middle of the
    /// cone to its furthest.
    fn led(&self, cut: &Cut, f: &Flows) -> bool {
        let foot = self.foot;
        let lit = |o: &Outlet| {
            let ahead = |p: &Cell| at(p.0 + o.out.0, p.1 + o.out.1);
            o.tiles.iter().filter_map(ahead).any(|i| cut[i].is_some())
        };
        let twice = (foot.boxed.0 + foot.boxed.2, foot.boxed.1 + foot.boxed.3);
        let far = |k: usize| -> f64 {
            let own = |i: &&usize| cut[**i].is_some_and(|o| o.0 == k);
            let own = || self.ground.iter().filter(own).map(|&i| xy(i));
            let from = own().min_by_key(|p| d2((2 * p.0, 2 * p.1), twice));
            let most = from.and_then(|from| own().map(|p| d2(p, from)).max());
            sqrt(f64::from(most.unwrap_or(0)))
        };
        let lead = far(f.main);
        foot.outlets.iter().all(lit)
            && (0..foot.outlets.len()).all(|k| {
                let n = far(k);
                k == f.main || (lead >= self.d.lead * n && (f.joined[k] || n >= self.d.least))
            })
    }

    /// The longest stretch of parallel banks: successive rows (or columns) that cross a channel 2 to 4 wide, all equally
    /// wide, each shifted from the one before by a tile at most.
    fn ruled(&self, cut: &Cut) -> u32 {
        let mut most = 0;
        for flip in [false, true] {
            let wet = |a: i32, b: i32| {
                let (x, y) = if flip { (b, a) } else { (a, b) };
                at(x, y).is_some_and(|i| cut[i].is_some())
            };
            // Per row: the channels crossed (first tile, width) and how long each has run.
            let mut above: Vec<(i32, i32, u32)> = Vec::new();
            for b in 0..W.max(H) as i32 {
                let mut row = Vec::new();
                for a in (0..W.max(H) as i32).filter(|&a| wet(a, b) && !wet(a - 1, b)) {
                    let w = (1..).find(|n| !wet(a + n, b)).unwrap_or(0);
                    if (2..=4).contains(&w) {
                        let on = above.iter().filter(|r| r.1 == w && (r.0 - a).abs() <= 1);
                        row.push((a, w, 1 + on.map(|r| r.2).max().unwrap_or(0)));
                    }
                }
                most = row.iter().map(|r| r.2).fold(most, u32::max);
                above = row;
            }
        }
        most
    }

    /// The ember floor round the lava.
    fn scorch(
        &self,
        lines: &[Line],
        cut: &Cut,
        rock: &[usize],
        f: &Flows,
        crusts: &[Pt],
    ) -> Vec<usize> {
        let trunk = f.trunk();
        // Long cold: lobes beside the main toe, and a flow that once left the main one.
        let toe = trunk[trunk.len() - 1];
        let mut old: Vec<Line> = Vec::new();
        for l in 0..2 + self.hash(60, 0) % 2 {
            let v = turned((1.0, 0.0), 360.0 * self.unit(61, l));
            let far = self.within(62, l, (3.5, 6.0));
            old.push(Line {
                run: 0,
                pond: None,
                pts: vec![
                    Pt { half: 1.2, ..toe },
                    Pt {
                        x: toe.x + v.0 * far,
                        y: toe.y + v.1 * far,
                        half: self.within(63, l, (1.4, 2.4)),
                    },
                ],
            });
        }
        let i = trunk.len() / 3;
        let side = if self.hash(64, 0) & 1 == 0 { 1.0 } else { -1.0 };
        let way = turned(Self::heading(trunk, i), side * 65.0);
        let from = tile(trunk[i]);
        if let Some(nodes) = self
            .hollow(from, 11.0, way, &f.ends)
            .and_then(|to| self.course(from, to, &|_| Some(0)))
        {
            let pts = self.line(&nodes, 12, (0.9, 1.8));
            old.extend(self.toe(0, None, &pts, 9, false));
            old.push(Line {
                run: 0,
                pond: None,
                pts,
            });
        }
        let mut hot = vec![false; W * H];
        for y in 0..H as i32 {
            for x in 0..W as i32 {
                let i = y as usize * W + x as usize;
                if cut[i].is_some()
                    || self.foot.cone[i] != 0
                    || !free(self.s, x, y)
                    || rock.contains(&i)
                {
                    continue;
                }
                let p = (f64::from(x), f64::from(y));
                if apart(toe, spot((x, y))) > 60.0 {
                    continue;
                }
                let deep = depth_of(lines, self.d.soft, p.0, p.1).0;
                let v = self.noise((x, y), 3.3, 0x81);
                let wide = self.d.scorch.0 + (v - 0.5) * self.d.scorch.1;
                let crust = crusts
                    .iter()
                    .any(|&q| apart(q, spot((x, y))) < q.half + 1.4);
                hot[i] = deep > -wide
                    || crust
                    || (self.open[i] && depth_of(&old, self.d.soft, p.0, p.1).0 + (v - 0.5) > 0.0);
            }
        }
        // No lone cinders, no pinholes.
        (0..W * H)
            .filter(|&i| {
                let p = xy(i);
                let near = steps8()
                    .iter()
                    .filter_map(|v| at(p.0 + v.0, p.1 + v.1))
                    .filter(|&j| hot[j] || cut[j].is_some())
                    .count();
                let may = cut[i].is_none()
                    && self.foot.cone[i] == 0
                    && !rock.contains(&i)
                    && free(self.s, p.0, p.1);
                may && ((hot[i] && near >= 3) || near >= 7)
            })
            .collect()
    }
}

/// The longest walk between two floor tiles that face each other across at most 6 tiles of `lava`, with `solid` (indices)
/// closed too; more than `most` when there is a longer one or none.
pub(super) fn detour(tiles: &[u8], lava: &[usize], solid: &[usize], most: u32) -> u32 {
    worst_detour(tiles, lava, solid, most).0
}

/// [`detour`] and the two tiles it lies between; `[0, 0]` without any pair.
pub(super) fn worst_detour(
    tiles: &[u8],
    lava: &[usize],
    solid: &[usize],
    most: u32,
) -> (u32, [usize; 2]) {
    let mut shut: Vec<bool> = tiles.iter().map(|&t| t != TILE_FLOOR).collect();
    let mut wet = vec![false; W * H];
    for &i in lava {
        wet[i] = true;
    }
    for &i in solid.iter().chain(lava) {
        shut[i] = true;
    }
    let mut pairs: Vec<(usize, usize)> = Vec::new();
    for &i in lava {
        let p = xy(i);
        for v in [(1, 0), (0, 1)] {
            let end = |s: i32| {
                (1..=6).find_map(|n| at(p.0 + s * n * v.0, p.1 + s * n * v.1).filter(|&j| !wet[j]))
            };
            if let (Some(a), Some(b)) = (end(-1), end(1)) {
                let (p, q) = (xy(a), xy(b));
                if q.0 - p.0 + q.1 - p.1 <= 7 && !shut[a] && !shut[b] {
                    pairs.push((a, b));
                }
            }
        }
    }
    pairs.sort_unstable();
    pairs.dedup();
    let mut worst = (0, [0, 0]);
    let mut seen = vec![(0u32, 0u32); W * H];
    for (n, (a, b)) in pairs.into_iter().enumerate() {
        let mark = n as u32 + 1;
        let mut queue = vec![a];
        seen[a] = (mark, 0);
        let mut k = 0;
        let mut got = most + 1;
        while k < queue.len() {
            let i = queue[k];
            k += 1;
            let far = seen[i].1;
            if i == b {
                got = far;
                break;
            }
            if far >= most {
                break;
            }
            let p = xy(i);
            for v in steps4() {
                if let Some(j) = at(p.0 + v.0, p.1 + v.1).filter(|&j| !shut[j] && seen[j].0 != mark)
                {
                    seen[j] = (mark, far + 1);
                    queue.push(j);
                }
            }
        }
        if got > worst.0 {
            worst = (got, [a, b]);
        }
        if worst.0 > most {
            break;
        }
    }
    worst
}
