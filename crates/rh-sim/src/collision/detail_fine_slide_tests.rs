//! WALL-02f oracle: one slide step of a box body against fine detail shapes (docs/backlog/packets/WALL-02f.md).
//!
//! An exact reference slide independent of the production code: every part of a small map (and every outside cell)
//! expanded by the box with its support sides (WALL-02e's hull), each leg's first contact found in checked i128
//! rationals, the rest of the move projected off the contact's integer normal in rationals, at most four contacts.
//! Where the rationals would overflow, or a later leg meets two faces with different normals at one exact t (rounding
//! decides there, as in WALL-02d), only the properties are compared. Hand-worked cases pin a slide along a 1:31 slope,
//! an L's inner corner (stops) and outer corner (slides), and the seam between parts of two cells. No `const` here.
use super::detail::{box_clear, first_contact, slide_box, BodyContact, DetailSet, FineRow, Slide};
use super::detail_fine_ref_tests::{
    admitted, cell_parts, coord, e8, extents, fine_set, masks, random_world, reachable_vertices,
    rect, row, support, v, Pick, Rat,
};
use crate::{map::TILE_WALL, TileMap, Vec2};
use std::cmp::Ordering;

// ---------------------------------------------------------------------------------------------------------------------
// Checked rationals

/// A reduced rational with a positive denominator; every operation is checked (`None` on overflow).
#[derive(Clone, Copy, Debug)]
struct Q(i128, i128);

fn gcd(mut a: i128, mut b: i128) -> i128 {
    a = a.abs();
    b = b.abs();
    while b != 0 {
        (a, b) = (b, a % b);
    }
    a.max(1)
}

impl Q {
    fn new(n: i128, d: i128) -> Option<Q> {
        if d == 0 {
            return None;
        }
        let g = gcd(n, d);
        let s = if d < 0 { -1 } else { 1 };
        Some(Q(s * (n / g), s * (d / g)))
    }
    fn int(n: i128) -> Q {
        Q(n, 1)
    }
    fn of(x: f64) -> Q {
        Q::new(i128::from(e8(x)), 8).expect("eighths")
    }
    fn add(self, o: Q) -> Option<Q> {
        let g = gcd(self.1, o.1);
        let (a, b) = (self.1 / g, o.1 / g);
        Q::new(
            self.0.checked_mul(b)?.checked_add(o.0.checked_mul(a)?)?,
            self.1.checked_mul(b)?,
        )
    }
    fn neg(self) -> Q {
        Q(-self.0, self.1)
    }
    fn sub(self, o: Q) -> Option<Q> {
        self.add(o.neg())
    }
    fn mul(self, o: Q) -> Option<Q> {
        let (g1, g2) = (gcd(self.0, o.1), gcd(o.0, self.1));
        Q::new(
            (self.0 / g1).checked_mul(o.0 / g2)?,
            (self.1 / g2).checked_mul(o.1 / g1)?,
        )
    }
    fn div(self, o: Q) -> Option<Q> {
        if o.0 == 0 {
            return None;
        }
        self.mul(Q(o.1 * o.0.signum(), o.0.abs()))
    }
    fn cmp(self, o: Q) -> Option<Ordering> {
        Some(self.0.checked_mul(o.1)?.cmp(&o.0.checked_mul(self.1)?))
    }
    fn sign(self) -> i128 {
        self.0.signum()
    }
    fn f64(self) -> f64 {
        self.0 as f64 / self.1 as f64
    }
}

fn q_of(r: Rat) -> Q {
    Q::new(r.0, r.1).expect("rational")
}

// ---------------------------------------------------------------------------------------------------------------------
// The reference slide

/// The expanded hulls of every part of every cell (and outside cell within two cells) that blocks `mask`, for one box:
/// (owner, part, cell origin, faces as (integer normal, bound) in local units: faces then support sides 16-19).
/// Owner, part, cell origin (world), and the hull's faces: (integer normal, bound) in local units.
type HullPart = (Option<u32>, u8, (i128, i128), Vec<((i128, i128), Q)>);

/// A leg's candidate: t, owner, part, face index, integer normal.
type LegHit = (Q, Option<u32>, u8, usize, (i128, i128));

struct Hulls {
    parts: Vec<HullPart>,
}

fn hulls(map: &TileMap, rows: &[FineRow], h: (f64, f64), mask: u8) -> Hulls {
    let (hx, hy) = (Q::of(h.0), Q::of(h.1));
    let mut parts = vec![];
    for cy in -2..=i64::from(map.h) + 1 {
        for cx in -2..=i64::from(map.w) + 1 {
            let Some((cell, pls)) = cell_parts(map, rows, cx, cy, mask) else {
                continue;
            };
            for (k, pl) in pls.iter().enumerate() {
                let mut faces: Vec<((i128, i128), Q)> = pl
                    .iter()
                    .map(|&(nx, ny, c)| {
                        let shift = hx
                            .mul(Q::int(i128::from(nx.abs())))
                            .and_then(|a| a.add(hy.mul(Q::int(i128::from(ny.abs())))?));
                        let bound = Q::int(i128::from(c))
                            .add(shift.expect("small"))
                            .expect("small");
                        ((i128::from(nx), i128::from(ny)), bound)
                    })
                    .collect();
                let [x0, y0, x1, y1] = support(pl);
                faces.push(((-1, 0), q_of(x0).neg().add(hx).expect("small")));
                faces.push(((0, -1), q_of(y0).neg().add(hy).expect("small")));
                faces.push(((1, 0), q_of(x1).add(hx).expect("small")));
                faces.push(((0, 1), q_of(y1).add(hy).expect("small")));
                parts.push((
                    cell,
                    k as u8,
                    (i128::from(cx) * 32, i128::from(cy) * 32),
                    faces,
                ));
            }
        }
    }
    Hulls { parts }
}

/// One leg's verdict.
enum Leg {
    Penetrating(Option<u32>),
    /// Whether the leg grazes a part (below).
    Free(bool),
    /// t, the contact's integer normal, and whether the contact is a knife-edge: another candidate at the same t has a
    /// different normal, or the leg grazes a part no later than t.
    Entering(Q, (i128, i128), bool),
}

/// The first contact of the box centre moving from `p` by `d` (rationals, world units); `None` on overflow. `slid` is
/// the normal of the face the previous leg met: running along a face parallel to it is the slide itself, not a graze.
fn leg(hl: &Hulls, p: (Q, Q), d: (Q, Q), slid: Option<(i128, i128)>) -> Option<Leg> {
    let mut pen: Option<Option<u32>> = None;
    let mut best: Option<LegHit> = None;
    let mut knife = false;
    // The least t at which the leg grazes a part: runs exactly along the line of one of its faces over a stretch the
    // other faces admit, or touches it at a single point. Exact arithmetic says touching (free); production's
    // position after an earlier contact is off by an ulp, and which side it falls decides whether the box scrapes.
    let mut graze: Option<Q> = None;
    for (cell, part, o, faces) in &hl.parts {
        let l = (p.0.sub(Q::int(o.0))?, p.1.sub(Q::int(o.1))?);
        let mut inside = true;
        let mut excluded = false;
        // On the line of one of its faces (`num == 0`, `den == 0`); `graze` when that face is not parallel to the one
        // slid along.
        let mut along = false;
        let mut grazing = false;
        let mut lo: Option<(Q, usize)> = None;
        // Another face of this part entered at the same t with a different normal.
        let mut tie = false;
        let mut hi: Option<Q> = None;
        for (i, &((nx, ny), bound)) in faces.iter().enumerate() {
            let nl = Q::int(nx).mul(l.0)?.add(Q::int(ny).mul(l.1)?)?;
            let num = bound.sub(nl)?;
            let den = Q::int(nx).mul(d.0)?.add(Q::int(ny).mul(d.1)?)?;
            if num.sign() <= 0 {
                inside = false;
            }
            if den.sign() == 0 {
                if num.sign() < 0 {
                    excluded = true;
                } else if num.sign() == 0 {
                    along = true;
                    grazing |= slid.is_none_or(|m| nx * m.1 != ny * m.0 || nx * m.0 + ny * m.1 < 0);
                }
                continue;
            }
            let t = num.div(den)?;
            if den.sign() < 0 {
                match lo {
                    None => {
                        lo = Some((t, i));
                        tie = false;
                    }
                    Some((m, j)) => match t.cmp(m)? {
                        Ordering::Greater => {
                            lo = Some((t, i));
                            tie = false;
                        }
                        Ordering::Equal => {
                            let (u, w) = (faces[i].0, faces[j].0);
                            if u.0 * w.1 != u.1 * w.0 || u.0 * w.0 + u.1 * w.1 < 0 {
                                tie = true;
                            }
                        }
                        Ordering::Less => {}
                    },
                }
            } else if hi.map_or(Some(true), |m| t.cmp(m).map(|c| c == Ordering::Less))? {
                hi = Some(t);
            }
        }
        if inside {
            if pen.is_none_or(|c| *cell < c) {
                pen = Some(*cell);
            }
            continue;
        }
        let Some((t, i)) = lo else { continue };
        if !excluded && t.cmp(Q::int(1))? == Ordering::Less {
            let lo0 = if t.sign() < 0 { Q::int(0) } else { t };
            let touch = match hi {
                None => grazing,
                Some(h) => match lo0.cmp(h)? {
                    Ordering::Less => grazing,
                    Ordering::Equal => !along,
                    Ordering::Greater => false,
                },
            };
            if touch && graze.map_or(Some(true), |g| lo0.cmp(g).map(|c| c == Ordering::Less))? {
                graze = Some(lo0);
            }
        }
        let ok = !excluded
            && !along
            && t.sign() >= 0
            && t.cmp(Q::int(1))? == Ordering::Less
            && hi.map_or(Some(true), |h| t.cmp(h).map(|c| c == Ordering::Less))?;
        if !ok {
            continue;
        }
        let index = if i < faces.len() - 4 {
            i
        } else {
            16 + i - (faces.len() - 4)
        };
        let cand = (t, *cell, *part, index, faces[i].0);
        best = match best {
            None => {
                knife = tie;
                Some(cand)
            }
            Some(b) => match t.cmp(b.0)? {
                Ordering::Less => {
                    knife = tie;
                    Some(cand)
                }
                Ordering::Greater => Some(b),
                Ordering::Equal => {
                    let parallel = cand.4 .0 * b.4 .1 == cand.4 .1 * b.4 .0
                        && cand.4 .0 * b.4 .0 + cand.4 .1 * b.4 .1 > 0;
                    if !parallel || tie {
                        knife = true;
                    }
                    if (cand.1, cand.2, cand.3) < (b.1, b.2, b.3) {
                        Some(cand)
                    } else {
                        Some(b)
                    }
                }
            },
        };
    }
    Some(match (pen, best) {
        (Some(c), _) => Leg::Penetrating(c),
        (None, None) => Leg::Free(graze.is_some()),
        (None, Some((t, _, _, _, n))) => {
            let grazed = graze.map_or(Some(false), |g| g.cmp(t).map(|c| c != Ordering::Greater))?;
            Leg::Entering(t, n, knife || grazed)
        }
    })
}

/// The exact slide.
#[derive(Debug)]
enum RefSlide {
    Penetrating(Option<u32>),
    Moved {
        end: (f64, f64),
        blocked: bool,
        contacts: usize,
    },
    /// The rationals overflowed, or a later leg is a knife-edge (a tie of different normals, or a graze): properties
    /// only.
    Inexact {
        overflow: bool,
    },
}

fn ref_slide(hl: &Hulls, a: Vec2, b: Vec2) -> RefSlide {
    let run = || -> Option<RefSlide> {
        let mut p = (Q::of(a.x), Q::of(a.y));
        let mut d = (Q::of(b.x).sub(p.0)?, Q::of(b.y).sub(p.1)?);
        let mut contacts = 0usize;
        let mut slid = None;
        loop {
            match leg(hl, p, d, slid)? {
                Leg::Penetrating(c) => {
                    return Some(if contacts == 0 {
                        RefSlide::Penetrating(c)
                    } else {
                        RefSlide::Moved {
                            end: (p.0.f64(), p.1.f64()),
                            blocked: true,
                            contacts,
                        }
                    })
                }
                Leg::Free(grazed) => {
                    if grazed && contacts > 0 {
                        return Some(RefSlide::Inexact { overflow: false });
                    }
                    let end = (p.0.add(d.0)?.f64(), p.1.add(d.1)?.f64());
                    return Some(RefSlide::Moved {
                        end,
                        blocked: contacts > 0,
                        contacts,
                    });
                }
                Leg::Entering(t, n, knife) => {
                    // A later leg at a knife-edge: f64 rounding of the earlier contact decides the face (WALL-02d's
                    // rule), or whether the box scrapes a part it grazes.
                    if knife && contacts > 0 {
                        return Some(RefSlide::Inexact { overflow: false });
                    }
                    contacts += 1;
                    slid = Some(n);
                    p = (p.0.add(t.mul(d.0)?)?, p.1.add(t.mul(d.1)?)?);
                    let rest = Q::int(1).sub(t)?;
                    let (rx, ry) = (rest.mul(d.0)?, rest.mul(d.1)?);
                    let (nx, ny) = (Q::int(n.0), Q::int(n.1));
                    let k = nx
                        .mul(rx)?
                        .add(ny.mul(ry)?)?
                        .div(Q::int(n.0 * n.0 + n.1 * n.1))?;
                    d = (rx.sub(k.mul(nx)?)?, ry.sub(k.mul(ny)?)?);
                    if contacts == 4 || (d.0.sign() == 0 && d.1.sign() == 0) {
                        return Some(RefSlide::Moved {
                            end: (p.0.f64(), p.1.f64()),
                            blocked: true,
                            contacts,
                        });
                    }
                }
            }
        }
    };
    run().unwrap_or(RefSlide::Inexact { overflow: true })
}

/// Counts for the floors.
#[derive(Default, Debug)]
struct SlideSeen {
    free: usize,
    blocked: usize,
    penetrating: usize,
    two_or_more: usize,
    knife: usize,
    overflow: usize,
}

/// Production against the reference and the properties; `None` when they hold.
#[allow(clippy::too_many_arguments)]
fn slide_disagreement(
    map: &TileMap,
    details: &DetailSet,
    hl: &Hulls,
    a: Vec2,
    b: Vec2,
    h: (f64, f64),
    mask: u8,
    seen: &mut SlideSeen,
) -> Option<String> {
    let got = slide_box(map, details, a, b, h.0, h.1, mask);
    let want = ref_slide(hl, a, b);
    let what =
        || format!("slide {a:?} -> {b:?} {h:?} mask {mask}: got {got:?}, reference {want:?}");
    let first = first_contact(map, details, a, b, h.0, h.1, mask);
    // The properties, on every move.
    match (got, first) {
        (Ok(Slide::Penetrating { cell }), Ok(BodyContact::Penetrating { cell: c }))
            if cell == c => {}
        (Ok(Slide::Moved { end, blocked }), Ok(f)) => {
            let entered = matches!(f, BodyContact::Entering { .. });
            if blocked != entered || (!blocked && end != b) {
                return Some(format!("{}: blocked / free end", what()));
            }
            if box_clear(map, details, end, h.0, h.1, mask) != Ok(true) {
                return Some(format!("{}: the end is not clear", what()));
            }
            let len = |x: f64, y: f64| (x * x + y * y).sqrt();
            let (ga, gb) = (len(end.x - a.x, end.y - a.y), len(b.x - a.x, b.y - a.y));
            if ga > gb + 1e-9 {
                return Some(format!("{}: the slide gained distance", what()));
            }
        }
        _ => return Some(format!("{}: against first_contact {first:?}", what())),
    }
    match (&want, got) {
        (RefSlide::Penetrating(c), Ok(Slide::Penetrating { cell })) => {
            seen.penetrating += 1;
            (*c != cell).then(what)
        }
        (
            RefSlide::Moved {
                end,
                blocked,
                contacts,
            },
            Ok(Slide::Moved { end: e, blocked: g }),
        ) => {
            if *blocked {
                seen.blocked += 1;
            } else {
                seen.free += 1;
            }
            if *contacts >= 2 {
                seen.two_or_more += 1;
            }
            ((e.x - end.0).abs() > 1e-9 || (e.y - end.1).abs() > 1e-9 || g != *blocked).then(what)
        }
        (RefSlide::Inexact { overflow }, _) => {
            if *overflow {
                seen.overflow += 1;
            } else {
                seen.knife += 1;
            }
            None
        }
        _ => Some(what()),
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Named cases (7 x 7 map, owner cell 24 = (3,3) at world (96,96))

fn floor_map() -> TileMap {
    admitted(7, &[])
}

fn slide(map: &TileMap, rows: &[FineRow], a: Vec2, b: Vec2, h: (f64, f64)) -> Slide {
    slide_box(
        map,
        &fine_set(map, rows),
        a,
        b,
        h.0,
        h.1,
        crate::map::MASK_MOVE,
    )
    .expect("finite")
}

fn assert_moved(what: &str, got: Slide, end: (f64, f64), blocked: bool) {
    let Slide::Moved { end: e, blocked: g } = got else {
        panic!("{what}: {got:?}")
    };
    assert!(
        (e.x - end.0).abs() <= 1e-9 && (e.y - end.1).abs() <= 1e-9 && g == blocked,
        "{what}: ends at {e:?} blocked {g} (expected {end:?} blocked {blocked})"
    );
}

/// The foot meets a 1:31 slope (`y >= 16 + x/31`) with its south-west corner at t 11/26 and slides along it, east
/// and a little south, to the exact end (11754/481, 5034/481) local: it keeps moving and does not stick.
#[test]
fn a_slide_along_a_1_in_31_slope_keeps_moving() {
    let map = floor_map();
    let slope = [row(24, TILE_WALL, &[&[(1, -31, -496)]])];
    let foot = (10.0, 6.0);
    let end = (96.0 + 11754.0 / 481.0, 96.0 + 5034.0 / 481.0);
    assert_moved(
        "down onto the slope",
        slide(&map, &slope, v(104.0, 96.0), v(120.0, 120.0), foot),
        end,
        true,
    );
    // The doubled cut is the same slope.
    let doubled = [row(24, TILE_WALL, &[&[(2, -62, -992)]])];
    assert_moved(
        "doubled",
        slide(&map, &doubled, v(104.0, 96.0), v(120.0, 120.0), foot),
        end,
        true,
    );
    // From touching the slope (the box's south-west corner on it: centre local (17.75, 10.25)), a move along the
    // slope is free and ends exactly at its target.
    let (p, q) = (v(96.0 + 17.75, 96.0 + 10.25), v(96.0 + 25.5, 96.0 + 10.5));
    assert_eq!(
        slide(&map, &slope, p, q, foot),
        Slide::Moved {
            end: q,
            blocked: false
        },
        "along the slope"
    );
}

/// An L (part 0 `[4,28] x [20,28]`, part 1 `[4,12] x [4,28]`): an 8 x 8 box sliding into the inner corner stops
/// there; one meeting the top of the left bar near its outer corner slides east off it.
#[test]
fn an_l_stops_a_slide_in_its_inner_corner_and_lets_it_round_the_outer() {
    let map = floor_map();
    let l = [row(
        24,
        TILE_WALL,
        &[&rect(4, 20, 28, 28), &rect(4, 4, 12, 28)],
    )];
    let b4 = (4.0, 4.0);
    assert_moved(
        "into the inner corner",
        slide(&map, &l, v(120.0, 104.0), v(104.0, 120.0), b4),
        (112.0, 112.0),
        true,
    );
    assert_moved(
        "along the floor into the corner",
        slide(&map, &l, v(124.0, 112.0), v(100.0, 116.0), b4),
        (112.0, 112.0),
        true,
    );
    assert_moved(
        "over the outer corner",
        slide(&map, &l, v(103.5, 88.0), v(119.5, 104.0), b4),
        (119.5, 96.0),
        true,
    );
}

/// Parts across the boundary of cells 23 and 24 (a sliver from world x 80 to 112, y 112..113): the foot meeting the
/// top in one cell slides across the seam without a snag, from either side. Arriving with a corner exactly on the seam
/// point from the north-east, the tie goes to the lower cell's east face, inside the sliver: the slide stops there
/// (WALL-02d's seam stop, owner decision 2 of the WALL-02 entry, pinned as the rule gives it); the mirrored arrival
/// slides.
#[test]
fn parts_across_cells_slide_without_a_snag_and_the_seam_stop_is_pinned() {
    let map = floor_map();
    let seam = [
        row(23, TILE_WALL, &[&rect(16, 16, 32, 17)]),
        row(24, TILE_WALL, &[&rect(0, 16, 16, 17)]),
    ];
    let foot = (10.0, 6.0);
    assert_moved(
        "from the west, over the seam",
        slide(&map, &seam, v(64.0, 96.0), v(104.0, 116.0), foot),
        (104.0, 106.0),
        true,
    );
    assert_moved(
        "from the east, over the seam",
        slide(&map, &seam, v(140.0, 96.0), v(100.0, 116.0), foot),
        (100.0, 106.0),
        true,
    );
    assert_moved(
        "corner on the seam from the north-east: stops",
        slide(&map, &seam, v(126.0, 86.0), v(96.0, 116.0), foot),
        (106.0, 106.0),
        true,
    );
    assert_moved(
        "corner on the seam from the north-west: slides",
        slide(&map, &seam, v(66.0, 86.0), v(96.0, 116.0), foot),
        (96.0, 106.0),
        true,
    );
}

/// Each template written as a one-part fine row slides exactly as the template.
#[test]
fn templates_as_fine_rows_slide_bit_for_bit() {
    use super::detail_fine_ref_tests::template_cuts;
    use crate::map::{TILE_FLOOR, TILE_LOW};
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
                        let (a, b) = (v(ax, ay), v(bx, by));
                        assert_eq!(
                            slide_box(&map, &fine, a, b, 10.0, 6.0, crate::map::MASK_MOVE),
                            slide_box(&map, &template, a, b, 10.0, 6.0, crate::map::MASK_MOVE),
                            "template {id}: slide {a:?} -> {b:?}"
                        );
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The sweep

/// Slides over random fine worlds (WALL-02e's generator, its own seed) against the exact reference slide and the
/// properties.
#[test]
fn the_exact_reference_slide_agrees_over_random_fine_shapes() {
    let mut pick = Pick(0x5745_4c4c_3032_6632); // "WELL02f2", a fixed constant
    let mut seen = SlideSeen::default();
    let mut failures = vec![];
    let mut count = 0usize;
    let mut total = 0usize;
    for _ in 0..30 {
        let (map, rows) = random_world(&mut pick);
        let details = fine_set(&map, &rows);
        let top = f64::from(map.w) * 32.0;
        let corners = reachable_vertices(&map, &rows);
        for h in extents() {
            for mask in masks() {
                let hl = hulls(&map, &rows, h, mask);
                for _ in 0..12 {
                    let lo = -40.0 + h.0.max(h.1);
                    let hi = top + 40.0 - h.0.max(h.1);
                    let a = v(
                        coord(&mut pick, 32.0, top - 32.0),
                        coord(&mut pick, 32.0, top - 32.0),
                    );
                    let b = if !corners.is_empty() && pick.below(2) == 0 {
                        let (x, y) = pick.of(&corners);
                        let off = |pick: &mut Pick| pick.of(&[0.0, 0.0, 0.125, -0.125]);
                        v(
                            x + pick.of(&[h.0, -h.0, 0.0]) + off(&mut pick),
                            y + pick.of(&[h.1, -h.1, 0.0]) + off(&mut pick),
                        )
                    } else {
                        v(coord(&mut pick, lo, hi), coord(&mut pick, lo, hi))
                    };
                    total += 1;
                    if let Some(f) =
                        slide_disagreement(&map, &details, &hl, a, b, h, mask, &mut seen)
                    {
                        count += 1;
                        failures.push(f);
                    }
                }
            }
        }
    }
    assert!(
        failures.is_empty(),
        "slides: {count} of {total} disagree; first:\n{}",
        failures
            .iter()
            .take(8)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    );
    eprintln!("MEASURE slides {seen:?} of {total}");
    // Measured on the throwaway (WALL-02f section 8): free 2292, blocked 3928, penetrating 4325, two or more contacts
    // 1451, knife-edges 255 of 10 800. Floors at about half; knife-edges (properties only) stay under 5 %.
    let floors = [
        (seen.free, 1100, "free"),
        (seen.blocked, 1900, "blocked"),
        (seen.penetrating, 2100, "penetrating"),
        (seen.two_or_more, 700, "two or more contacts"),
    ];
    for (n, floor, what) in floors {
        assert!(n >= floor, "coverage: {what} {n} < {floor}; {seen:?}");
    }
    assert!(
        seen.knife * 20 < total,
        "knife-edges {} of {total}; {seen:?}",
        seen.knife
    );
}
