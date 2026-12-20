//! WALL-02f-fix oracle: a box slid tick after tick along a general slope never ends inside it and keeps moving
//! (docs/backlog/packets/WALL-02f-fix.md).
//!
//! Every chain starts clear in front of one single-cut cell, then runs ticks each starting from the previous end, with
//! real-valued (off-grid) speeds and angles. Each tick must end `box_clear` (so the next never starts penetrating) and
//! within 1e-9 of the exact slide. With one face and the box kept clear of the cell's corners, the exact slide from a
//! start on the clear side is the projection of the target `b` onto the hull's face, computed here in checked i128 on
//! the exact value of the f64 inputs: `b + (bound - N.b) / |N|^2 * N` when `N.b < bound`, else `b`.
//! No `const` or `static` item here.
use super::detail::{box_clear, first_contact, slide_box, BodyContact, Slide};
use super::detail_fine_ref_tests::{admitted, fine_set, row, v, Pick};
use crate::{map::MASK_MOVE, map::TILE_WALL, TileMap, Vec2};

/// `x * 2^52` as an exact integer (every coordinate here is at least 1 in magnitude, so its ulp is at least 2^-52).
fn scaled(x: f64) -> i128 {
    let s = x * 4_503_599_627_370_496.0;
    assert!(s == s.trunc(), "{x} is not exact at 2^-52");
    s as i128
}

/// One site: a map, the cell of the cut and its world origin.
struct Site {
    map: TileMap,
    cell: u32,
    origin: f64,
}

/// A single-cut slope: the solid is `n . p <= c` in the cell's local units.
struct Cut {
    n: (i32, i32),
    c: i32,
}

struct Seen {
    ticks: usize,
    free_first_leg: usize,
    free_and_target_not_clear: usize,
    blocked: usize,
    skipped: usize,
}

/// The hull bound of the box (hx, hy): the centre overlaps the solid when `n . (p - origin) < bound`.
fn bound(cut: &Cut, h: (f64, f64)) -> i128 {
    i128::from(cut.c)
        + i128::from(cut.n.0.abs()) * h.0 as i128
        + i128::from(cut.n.1.abs()) * h.1 as i128
}

/// The exact slide from a clear start to `b`: `b`, or `b` pushed out along the normal onto the hull's face.
fn exact_end(site: &Site, cut: &Cut, h: (f64, f64), b: Vec2) -> (f64, f64) {
    let o = scaled(site.origin);
    let (nx, ny) = (i128::from(cut.n.0), i128::from(cut.n.1));
    let s = 1i128 << 52;
    let n_b = nx * (scaled(b.x) - o) + ny * (scaled(b.y) - o);
    let depth = bound(cut, h) * s - n_b;
    if depth <= 0 {
        return (b.x, b.y);
    }
    let m = (nx * nx + ny * ny) as f64;
    let k = depth as f64 / (m * s as f64);
    (b.x + k * nx as f64, b.y + k * ny as f64)
}

/// The box corner that meets the face, in local x (the cut's lateral position); the centre's x when the face is flat.
fn corner_x(cut: &Cut, h: (f64, f64), p: Vec2, site: &Site) -> f64 {
    p.x - site.origin - f64::from(cut.n.0.signum()) * h.0
}

#[allow(clippy::too_many_arguments)]
fn run_site(
    site: &Site,
    cut: &Cut,
    h: (f64, f64),
    chains: usize,
    ticks: usize,
    pick: &mut Pick,
    seen: &mut Seen,
    failures: &mut Vec<String>,
) {
    let details = fine_set(
        &site.map,
        &[row(site.cell, TILE_WALL, &[&[(cut.n.0, cut.n.1, cut.c)]])],
    );
    let (nx, ny) = (f64::from(cut.n.0), f64::from(cut.n.1));
    let len = (nx * nx + ny * ny).sqrt();
    let face = (-ny / len, nx / len);
    let unit = |pick: &mut Pick| (pick.below(1_000_000) as f64) / 1_000_000.0;
    for chain in 0..chains {
        // A start in front of the face, off the grid: the corner at local x in 8..24 and a gap of 0.02..3.
        let cx = 8.0 + 16.0 * unit(pick);
        let sx = f64::from(cut.n.0.signum());
        let sy = f64::from(cut.n.1.signum());
        let cy = if cut.n.1 == 0 {
            16.0
        } else {
            (f64::from(cut.c) - nx * cx) / ny
        };
        let gap = 0.02 + 2.98 * unit(pick);
        let mut p = v(
            site.origin + cx + sx * h.0 + nx / len * gap,
            site.origin + cy + sy * h.1 + ny / len * gap,
        );
        if box_clear(&site.map, &details, p, h.0, h.1, MASK_MOVE) != Ok(true) {
            seen.skipped += 1;
            continue;
        }
        let mode = chain % 3;
        let mut dir = if pick.below(2) == 0 { 1.0 } else { -1.0 };
        let mut last: Option<(f64, f64)> = None;
        for tick in 0..ticks {
            let speed = 2.3 + 9.0 * unit(pick);
            let (ux, uy) = if tick == 0 || (mode == 2 && pick.below(4) == 0) {
                let a = (pick.below(400) as f64 + unit(pick)) * std::f64::consts::TAU / 400.0;
                (crate::math::cos(a), crate::math::sin(a))
            } else if mode == 0 && last.is_some() {
                let (lx, ly) = last.unwrap();
                let l = (lx * lx + ly * ly).sqrt();
                if l > 1e-6 {
                    (lx / l, ly / l)
                } else {
                    (face.0 * dir, face.1 * dir)
                }
            } else {
                (face.0 * dir, face.1 * dir)
            };
            let mut b = v(p.x + speed * ux, p.y + speed * uy);
            // Stay near the face (the map's border wall is not in the reference): a move that would end far from it
            // runs along it instead.
            let o = site.origin;
            let far = nx * (b.x - o) + ny * (b.y - o) - bound(cut, h) as f64 > 6.0 * len;
            if far {
                b = v(p.x + speed * face.0 * dir, p.y + speed * face.1 * dir);
            }
            // Keep the box clear of the cell's corners: the lateral window of the exact reference.
            let want = exact_end(site, cut, h, b);
            let lateral = |x: f64, y: f64| {
                let _ = y;
                corner_x(cut, h, v(x, 0.0), site)
            };
            if !(2.0..=30.0).contains(&lateral(b.x, b.y))
                || !(2.0..=30.0).contains(&lateral(want.0, want.1))
            {
                if tick == 0 {
                    seen.skipped += 1;
                    break;
                }
                dir = -dir;
                last = None;
                continue;
            }
            seen.ticks += 1;
            let first = first_contact(&site.map, &details, p, b, h.0, h.1, MASK_MOVE);
            if first == Ok(BodyContact::Free) {
                seen.free_first_leg += 1;
                if box_clear(&site.map, &details, b, h.0, h.1, MASK_MOVE) != Ok(true) {
                    seen.free_and_target_not_clear += 1;
                }
            }
            let what = || {
                format!(
                    "cut {:?} {} h {h:?} chain {chain} tick {tick}: {p:?} -> {b:?}",
                    cut.n, cut.c
                )
            };
            match slide_box(&site.map, &details, p, b, h.0, h.1, MASK_MOVE) {
                Ok(Slide::Moved { end, blocked }) => {
                    if blocked {
                        seen.blocked += 1;
                    }
                    if box_clear(&site.map, &details, end, h.0, h.1, MASK_MOVE) != Ok(true) {
                        failures.push(format!("{}: the end {end:?} is not clear", what()));
                        break;
                    }
                    if (end.x - want.0).abs() > 1e-9 || (end.y - want.1).abs() > 1e-9 {
                        failures.push(format!(
                            "{}: ends {end:?}, the exact slide ends {want:?}",
                            what()
                        ));
                        break;
                    }
                    last = Some((end.x - p.x, end.y - p.y));
                    p = end;
                }
                other => {
                    failures.push(format!("{}: {other:?}", what()));
                    break;
                }
            }
        }
    }
}

fn sweep(site: &Site, cuts: &[Cut], chains: usize, ticks: usize, seed: u64) -> (Seen, Vec<String>) {
    let mut pick = Pick(seed);
    let mut seen = Seen {
        ticks: 0,
        free_first_leg: 0,
        free_and_target_not_clear: 0,
        blocked: 0,
        skipped: 0,
    };
    let mut failures = vec![];
    for cut in cuts {
        let before = seen.ticks;
        run_site(
            site,
            cut,
            (10.0, 6.0),
            chains,
            ticks,
            &mut pick,
            &mut seen,
            &mut failures,
        );
        eprintln!("MEASURE cut {:?}: {} ticks", cut.n, seen.ticks - before);
        assert!(
            seen.ticks - before >= chains * ticks / 4 || !failures.is_empty(),
            "coverage: cut {:?} ran {} ticks",
            cut.n,
            seen.ticks - before
        );
    }
    eprintln!(
        "MEASURE ticks {} free {} free-not-clear {} blocked {} skipped {} failures {}",
        seen.ticks,
        seen.free_first_leg,
        seen.free_and_target_not_clear,
        seen.blocked,
        seen.skipped,
        failures.len()
    );
    (seen, failures)
}

/// Cuts through the cell's centre: the reviewer's slopes (1:31, 3:7, 1:2, 64:63), both mirrors, and the 45 degree and
/// flat controls.
fn cuts() -> Vec<Cut> {
    let through = |a: i32, b: i32| Cut {
        n: (a, b),
        c: 16 * (a + b),
    };
    vec![
        through(1, -31),
        through(-1, -31),
        through(3, -7),
        through(-3, -7),
        through(1, -2),
        through(64, -63),
        through(-64, -63),
        through(1, -1),
        through(0, -1),
    ]
}

fn report(failures: &[String]) -> String {
    format!(
        "{} chained ticks went wrong; first:\n{}",
        failures.len(),
        failures
            .iter()
            .take(8)
            .cloned()
            .collect::<Vec<_>>()
            .join("\n")
    )
}

/// 7 x 7 map, the cut in cell 24 (world origin 96).
#[test]
fn chained_slides_along_general_slopes_end_clear_and_keep_moving() {
    let site = Site {
        map: admitted(7, &[]),
        cell: 24,
        origin: 96.0,
    };
    let (seen, failures) = sweep(&site, &cuts(), 400, 12, 0x5741_4c4c_3032_6631);
    assert!(failures.is_empty(), "{}", report(&failures));
    // Measured on the throwaway: 32 885 ticks, 29 951 with a free first leg, 871 of those with a target that is not
    // clear, 3 801 blocked. Floors at about half.
    assert!(
        seen.ticks >= 16_000
            && seen.free_first_leg >= 15_000
            && seen.free_and_target_not_clear >= 430
            && seen.blocked >= 1_900,
        "coverage: {} ticks, {} free, {} free with a target inside, {} blocked",
        seen.ticks,
        seen.free_first_leg,
        seen.free_and_target_not_clear,
        seen.blocked
    );
}

/// 160 x 160 map (the real size), the cut in cell (150, 150): world coordinates near 4800 to 4850.
#[test]
fn chained_slides_stay_clear_at_large_world_coordinates() {
    let site = Site {
        map: admitted(160, &[]),
        cell: 150 * 160 + 150,
        origin: 4800.0,
    };
    let (seen, failures) = sweep(&site, &cuts(), 300, 12, 0x5741_4c4c_3032_6632);
    assert!(failures.is_empty(), "{}", report(&failures));
    // Measured on the throwaway: 24 588 ticks, 22 339 free, 677 free with a target inside, 2 926 blocked.
    assert!(
        seen.ticks >= 12_000
            && seen.free_first_leg >= 11_000
            && seen.free_and_target_not_clear >= 330
            && seen.blocked >= 1_400,
        "coverage: {} ticks, {} free, {} free with a target inside, {} blocked",
        seen.ticks,
        seen.free_first_leg,
        seen.free_and_target_not_clear,
        seen.blocked
    );
}
