//! Oracle of P-MAP-LAVA-1 (owner, 2026-12-22: the lava should spawn "more naturally" and look as if it "actually carves
//! the ground and not just 3 directional flows"). It measures the shape of the lava outside the cone on finished maps
//! and the limits that keep the zone playable. No legacy counterpart (DEV-020). Brief, with what each number was on the
//! three straight streams and on the measured prototype: `docs/backlog/packets/P-MAP-LAVA-1.md`.
//!
//! Maps: seeds 1-32 as the server's natural pool makes them (`grand_layout`, natural geography, signature on, no decor),
//! made once per test binary.
//!
//! Definitions (tile units):
//! * the field: the LOW lava tiles owned by the Fire `LavaStream` and `LavaPool` features; the cone's own lava is not in
//!   it. The cone: the Fire anchor's footprint.
//! * a ruler: a straight strip 2.5 tiles wide, in one of 32 directions.
//! * a flow: a `LavaStream` with the `LavaPool`s listed after it, up to the next stream. One leaves each breach of the
//!   cone; a test that names no number of flows holds for one to four.
//! * the width at a field tile: the shortest of the four runs of field tiles through it (row, column, both diagonals; a
//!   diagonal step counts 1.4), rounded.
//! * an island: a 4-connected group of 4 or more tiles that are neither field nor cone, shut in by field and cone. It
//!   exists where a flow splits and rejoins, or where two flows meet.
//! * a pond's roundness: the share of it that lies on the disc of its size about its centroid.
//! * crust: walkable ground between two pieces of the field, at most `CRUST` tiles across.
//! * the scorch: ember floor. The first ring is the free floor touching the field (8 neighbours), the second the free
//!   floor touching the first ring and not the field.
//! * a detour: the walk between the two floor tiles that face each other across at most 6 field tiles of one row or
//!   column.
use rh_sim::map::{TILE_FLOOR, TILE_LOW};
use rh_sim::mapdata::{FeatureKind, GameMapData, TileRect, Zone};
use rh_sim::mapgen::certify;
use rh_sim::mapgen::coliseum;
use rh_sim::mapgen::landmarks::signature::DEFAULT_DEFINITION;
use rh_sim::mapgen::pipeline::{Options, Pipeline};
use std::collections::{BTreeMap, BTreeSet, VecDeque};
use std::sync::OnceLock;

type Cell = (i32, i32);

struct Field {
    seed: i64,
    map: GameMapData,
    lava: BTreeSet<Cell>,
    ponds: Vec<Vec<Cell>>,
    flows: Vec<Vec<Cell>>,
    cone: TileRect,
    outlets: Vec<Cell>,
}

fn options() -> Options {
    Options {
        decor: false,
        signature: true,
        ..Options::default()
    }
}

fn fields() -> &'static [Field] {
    static MAPS: OnceLock<Vec<Field>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::grand_layout();
        let generator = Pipeline::new(&fixed).with_natural_geography();
        (1..=32)
            .map(|seed| {
                let map = generator
                    .certified_styled(seed, options())
                    .expect("generator error")
                    .unwrap_or_else(|| panic!("seed {seed}: no map"));
                read(seed, map)
            })
            .collect()
    })
}

fn read(seed: i64, map: GameMapData) -> Field {
    let of = |kind: FeatureKind| -> Vec<Vec<Cell>> {
        (0..map.features.len())
            .filter(|&k| map.features[k].kind == kind)
            .map(|k| {
                (0..map.tiles.len())
                    .filter(|&i| {
                        usize::from(map.feature_grid[i]) == k + 1 && map.tiles[i] == TILE_LOW
                    })
                    .map(|i| (i as i32 % map.w as i32, i as i32 / map.w as i32))
                    .collect()
            })
            .collect()
    };
    let ponds = of(FeatureKind::LavaPool);
    // A flow is a stream with the pools listed after it, up to the next stream.
    let mut flows: Vec<Vec<Cell>> = Vec::new();
    for k in 0..map.features.len() {
        let kind = map.features[k].kind;
        if kind == FeatureKind::LavaStream {
            flows.push(Vec::new());
        } else if kind != FeatureKind::LavaPool {
            continue;
        }
        let own = (0..map.tiles.len())
            .filter(|&i| usize::from(map.feature_grid[i]) == k + 1 && map.tiles[i] == TILE_LOW)
            .map(|i| (i as i32 % map.w as i32, i as i32 / map.w as i32));
        flows
            .last_mut()
            .expect("a stream before its pool")
            .extend(own);
    }
    let lava = of(FeatureKind::LavaStream)
        .into_iter()
        .chain(ponds.clone())
        .flatten()
        .collect();
    let a = map
        .anchors
        .iter()
        .find(|a| a.zone == Zone::Fire)
        .expect("a Fire anchor");
    let (cone, outlets) = (a.footprint, a.entrance.iter().map(|p| (p.x, p.y)).collect());
    Field {
        seed,
        map,
        lava,
        ponds,
        flows,
        cone,
        outlets,
    }
}

fn steps4(c: Cell) -> [Cell; 4] {
    [(1, 0), (0, 1), (-1, 0), (0, -1)].map(|d| (c.0 + d.0, c.1 + d.1))
}

fn steps8(c: Cell) -> impl Iterator<Item = Cell> {
    (-1..=1)
        .flat_map(|y| (-1..=1).map(move |x| (x, y)))
        .filter(|d| *d != (0, 0))
        .map(move |d| (c.0 + d.0, c.1 + d.1))
}

impl Field {
    fn index(&self, c: Cell) -> usize {
        c.1 as usize * self.map.w as usize + c.0 as usize
    }
    fn in_cone(&self, c: Cell) -> bool {
        let r = self.cone;
        c.0 >= r.x && c.1 >= r.y && c.0 < r.x + r.w as i32 && c.1 < r.y + r.h as i32
    }
    fn floor(&self, c: Cell) -> bool {
        self.map.tiles[self.index(c)] == TILE_FLOOR
    }
    /// The share of the field under the best three rulers, each laid where it covers most of what
    /// the ones before left bare.
    fn under_three_rulers(&self) -> f64 {
        let mut bare: Vec<Cell> = self.lava.iter().copied().collect();
        for _ in 0..3 {
            let mut best: (usize, f64, f64, f64) = (0, 0.0, 0.0, 0.0);
            for k in 0..32 {
                let a = f64::from(k) * std::f64::consts::PI / 32.0;
                let (nx, ny) = (-rh_sim::math::sin(a), rh_sim::math::cos(a));
                let mut off: Vec<f64> = bare
                    .iter()
                    .map(|c| f64::from(c.0) * nx + f64::from(c.1) * ny)
                    .collect();
                off.sort_by(f64::total_cmp);
                for (i, &o) in off.iter().enumerate() {
                    let n = off[i..].partition_point(|v| *v <= o + 1.5);
                    if n > best.0 {
                        best = (n, nx, ny, o);
                    }
                }
            }
            bare.retain(|c| {
                let o = f64::from(c.0) * best.1 + f64::from(c.1) * best.2;
                o < best.3 || o > best.3 + 1.5
            });
        }
        1.0 - bare.len() as f64 / self.lava.len() as f64
    }
    /// How many field tiles have each width.
    fn widths(&self) -> BTreeMap<i32, usize> {
        let mut out = BTreeMap::new();
        for &c in &self.lava {
            let run = |d: Cell| {
                let reach = |s: i32| {
                    (1..)
                        .take_while(|n| self.lava.contains(&(c.0 + s * n * d.0, c.1 + s * n * d.1)))
                        .count()
                };
                let scale = if d.0 != 0 && d.1 != 0 { 1.4 } else { 1.0 };
                (1 + reach(1) + reach(-1)) as f64 * scale
            };
            let w = [(1, 0), (0, 1), (1, 1), (1, -1)]
                .map(run)
                .into_iter()
                .fold(f64::MAX, f64::min);
            *out.entry(w.round() as i32).or_insert(0) += 1;
        }
        out
    }
    /// The islands (header definition).
    fn islands(&self) -> Vec<Vec<Cell>> {
        let mut seen = BTreeSet::new();
        let mut out = Vec::new();
        for &l in &self.lava {
            for s in steps4(l) {
                if self.lava.contains(&s) || self.in_cone(s) || !seen.insert(s) {
                    continue;
                }
                let mut cells = vec![s];
                let mut k = 0;
                while k < cells.len() {
                    for n in steps4(cells[k]) {
                        let on = n.0 >= 0
                            && n.1 >= 0
                            && n.0 < self.map.w as i32
                            && n.1 < self.map.h as i32;
                        if on && !self.lava.contains(&n) && !self.in_cone(n) && seen.insert(n) {
                            cells.push(n);
                        }
                    }
                    k += 1;
                }
                if (4..=200).contains(&cells.len()) {
                    out.push(cells);
                }
            }
        }
        out
    }
    /// The longest stretch over which the two banks run parallel: consecutive rows (or columns) of field tiles, each run
    /// 2 to 4 wide and as wide as the one before, both ends moved by the same step of at most 1 (a 45-degree channel
    /// counts like a straight one).
    fn parallel_banks(&self) -> usize {
        let runs = |flip: bool| -> BTreeMap<(i32, i32), i32> {
            let has = |a: i32, b: i32| self.lava.contains(&if flip { (b, a) } else { (a, b) });
            self.lava
                .iter()
                .map(|&c| if flip { (c.1, c.0) } else { c })
                .filter(|&(a, b)| !has(a - 1, b))
                .map(|(a, b)| ((b, a), (1..).find(|n| !has(a + n, b)).unwrap()))
                .collect()
        };
        let mut best = 0;
        for flip in [false, true] {
            let runs = runs(flip);
            for (&(b, a), &w) in runs.iter().filter(|r| (2..=4).contains(r.1)) {
                // The best chain down from this run, by breadth.
                let mut ends = BTreeSet::from([a]);
                let mut n = 0;
                while !ends.is_empty() {
                    n += 1;
                    ends = ends
                        .iter()
                        .flat_map(|e| [e - 1, *e, e + 1])
                        .filter(|e| runs.get(&(b + n, *e)) == Some(&w))
                        .collect();
                }
                best = best.max(n as usize);
            }
        }
        best
    }
    /// How far each flow gets: the longest straight distance from its tile nearest the cone's middle to one of its tiles,
    /// longest first.
    fn reaches(&self) -> Vec<f64> {
        let r = self.cone;
        let mid = (2 * r.x + r.w as i32 - 1, 2 * r.y + r.h as i32 - 1);
        let mut out: Vec<f64> = self
            .flows
            .iter()
            .map(|f| {
                let far = |a: Cell, b: Cell| (a.0 - b.0).pow(2) + (a.1 - b.1).pow(2);
                let from = *f
                    .iter()
                    .min_by_key(|c| far((2 * c.0, 2 * c.1), mid))
                    .unwrap();
                rh_sim::math::sqrt(f64::from(f.iter().map(|&c| far(c, from)).max().unwrap()))
            })
            .collect();
        out.sort_by(|a, b| b.total_cmp(a));
        out
    }
    /// The share of the field whose mirror image is field too, about the cone's upright or level middle line, whichever
    /// is more.
    fn mirrored(&self) -> f64 {
        let r = self.cone;
        let share = |flip: &dyn Fn(Cell) -> Cell| {
            let same = self.lava.iter().filter(|c| self.lava.contains(&flip(**c)));
            same.count() as f64 / self.lava.len() as f64
        };
        let level = share(&|c| (c.0, 2 * r.y + r.h as i32 - 1 - c.1));
        level.max(share(&|c| (2 * r.x + r.w as i32 - 1 - c.0, c.1)))
    }
    /// The straight distance from the nearest lava of the zone (cone and field) to the nearest of `points` (tiles).
    fn clearance(&self, points: &[Cell]) -> f64 {
        let hot = (0..self.map.tiles.len())
            .filter(|&i| {
                self.map.tiles[i] == TILE_LOW && self.map.terrain[i] == DEFAULT_DEFINITION.lava
            })
            .map(|i| (i as i32 % self.map.w as i32, i as i32 / self.map.w as i32));
        let best = hot
            .filter(|c| self.lava.contains(c) || self.in_cone(*c))
            .flat_map(|c| {
                points
                    .iter()
                    .map(move |p| (p.0 - c.0).pow(2) + (p.1 - c.1).pow(2))
            })
            .min();
        rh_sim::math::sqrt(f64::from(best.unwrap_or(i32::MAX)))
    }
    /// The free floor of the first and the second ring round the field.
    fn rings(&self) -> [BTreeSet<Cell>; 2] {
        let grow = |from: &BTreeSet<Cell>, not: &[&BTreeSet<Cell>]| -> BTreeSet<Cell> {
            from.iter()
                .flat_map(|&c| steps8(c))
                .filter(|c| {
                    self.floor(*c) && !self.in_cone(*c) && not.iter().all(|s| !s.contains(c))
                })
                .collect()
        };
        let one = grow(&self.lava, &[&self.lava]);
        let two = grow(&one, &[&self.lava, &one]);
        [one, two]
    }
    /// The share of `ring` that is scorched.
    fn scorched(&self, ring: &BTreeSet<Cell>) -> f64 {
        let n = ring
            .iter()
            .filter(|&&c| self.map.terrain[self.index(c)] == DEFAULT_DEFINITION.ember)
            .count();
        n as f64 / ring.len() as f64
    }
    /// Walking steps (4 neighbours) from `from` to `to`.
    fn walk(&self, from: Cell, to: Cell) -> usize {
        let mut dist = vec![usize::MAX; self.map.tiles.len()];
        dist[self.index(from)] = 0;
        let mut queue = VecDeque::from([from]);
        while let Some(c) = queue.pop_front() {
            if c == to {
                return dist[self.index(c)];
            }
            for n in steps4(c) {
                if self.floor(n) && dist[self.index(n)] == usize::MAX {
                    dist[self.index(n)] = dist[self.index(c)] + 1;
                    queue.push_back(n);
                }
            }
        }
        usize::MAX
    }
    /// The longest detour.
    fn detour(&self) -> (usize, Cell, Cell) {
        let mut pairs = BTreeSet::new();
        for &c in &self.lava {
            for d in [(1, 0), (0, 1)] {
                let end = |s: i32| {
                    let n = (1..)
                        .find(|n| !self.lava.contains(&(c.0 + s * n * d.0, c.1 + s * n * d.1)))
                        .unwrap();
                    (c.0 + s * n * d.0, c.1 + s * n * d.1)
                };
                let (a, b) = (end(-1), end(1));
                let gap = (b.0 - a.0) + (b.1 - a.1) - 1;
                if gap <= 6 && self.floor(a) && self.floor(b) {
                    pairs.insert((a, b));
                }
            }
        }
        pairs
            .into_iter()
            .map(|(a, b)| (self.walk(a, b), a, b))
            .max()
            .unwrap_or((0, (0, 0), (0, 0)))
    }
}

impl Field {
    /// The field's pieces no outlet feeds by unbroken lava, and those it does not feed across crusts either.
    fn cut_off(&self) -> (usize, usize) {
        const CRUST: i32 = 5;
        let flood = |gap: i32| {
            let mut got: BTreeSet<Cell> = BTreeSet::new();
            let mut queue: Vec<Cell> = self.outlets.clone();
            while let Some(c) = queue.pop() {
                for y in -gap..=gap {
                    for x in -gap..=gap {
                        let n = (c.0 + x, c.1 + y);
                        if self.lava.contains(&n) && got.insert(n) {
                            queue.push(n);
                        }
                    }
                }
            }
            let mut left: BTreeSet<Cell> = self.lava.difference(&got).copied().collect();
            let mut pieces = 0;
            while let Some(c) = left.pop_first() {
                pieces += 1;
                let mut queue = vec![c];
                while let Some(c) = queue.pop() {
                    queue.extend(steps8(c).filter(|n| left.remove(n)));
                }
            }
            pieces
        };
        (flood(1), flood(CRUST))
    }
}

/// A pond's roundness (header definition).
fn roundness(pond: &[Cell]) -> f64 {
    let n = pond.len();
    let sum = pond.iter().fold((0, 0), |s, c| (s.0 + c.0, s.1 + c.1));
    let mid = (f64::from(sum.0) / n as f64, f64::from(sum.1) / n as f64);
    let far = |c: Cell| {
        let (x, y) = (f64::from(c.0) - mid.0, f64::from(c.1) - mid.1);
        x * x + y * y
    };
    // The disc of the same size: the n tiles nearest the middle; what the pond shares with it.
    let mut near: Vec<f64> = (-12..=12)
        .flat_map(|y| (-12..=12).map(move |x| (x, y)))
        .map(|d| far((mid.0 as i32 + d.0, mid.1 as i32 + d.1)))
        .collect();
    near.sort_by(f64::total_cmp);
    let edge = near[n - 1] + 1e-9;
    pond.iter().filter(|&&c| far(c) <= edge).count() as f64 / n as f64
}

fn median(mut v: Vec<f64>) -> f64 {
    v.sort_by(f64::total_cmp);
    v[v.len() / 2]
}

/// `ok` holds on at least `want` maps.
fn tally(what: &str, want: usize, ok: impl Fn(&Field) -> bool) {
    let bad: Vec<i64> = fields().iter().filter(|f| !ok(f)).map(|f| f.seed).collect();
    let n = fields().len() - bad.len();
    assert!(
        n >= want,
        "{what}: {n} of {} maps, at least {want} wanted; not on seeds {bad:?}",
        fields().len()
    );
}

fn share_4_wide(f: &Field) -> f64 {
    let wide: usize = f.widths().range(4..).map(|w| w.1).sum();
    wide as f64 / f.lava.len() as f64
}

/// Not three directional flows: three straight strips no longer cover the lava.
#[test]
fn three_rulers_do_not_cover_the_lava() {
    let all: Vec<f64> = fields().iter().map(Field::under_three_rulers).collect();
    let mid = median(all.clone());
    assert!(
        mid <= 0.70,
        "three rulers cover {mid:.2} of the lava on the middle map: {all:.2?}"
    );
    tally("three rulers cover at most 0.74 of the lava", 28, |f| {
        f.under_three_rulers() <= 0.74
    });
}

/// No two arms are each other's mirror image.
#[test]
fn the_field_has_no_mirror_line() {
    let all: Vec<f64> = fields().iter().map(Field::mirrored).collect();
    let mid = median(all.clone());
    assert!(
        mid <= 0.50,
        "{mid:.2} of the lava has a mirror image on the middle map: {all:.2?}"
    );
    tally("at most 0.65 of the lava has a mirror image", 30, |f| {
        f.mirrored() <= 0.65
    });
}

/// One main flow; every other gets clearly less far. A map with one flow has nothing to compare.
#[test]
fn one_flow_is_the_main_one() {
    tally(
        "the longest flow reaches 1.25 times as far as the next",
        32,
        |f| {
            let r = f.reaches();
            r.len() < 2 || r[0] >= 1.25 * r[1]
        },
    );
}

/// The banks wander: no channel keeps one width along two parallel banks for long.
#[test]
fn the_banks_do_not_run_parallel() {
    tally("banks parallel for at most 7 tiles", 32, |f| {
        f.parallel_banks() <= 7
    });
}

/// The flows swell and pinch.
#[test]
fn the_flows_swell_and_pinch() {
    tally(
        "at least 0.07 of the lava lies where the flow is 4 or more wide",
        32,
        |f| share_4_wide(f) >= 0.07,
    );
}

/// Lava parts round higher ground and closes again, or two flows meet.
#[test]
fn lava_leaves_islands_standing() {
    tally("an island of 4 or more tiles", 10, |f| {
        !f.islands().is_empty()
    });
}

/// The ends differ in number from map to map, and a pond is no disc.
#[test]
fn the_ponds_differ_in_number_and_are_no_discs() {
    let mut counts: BTreeMap<usize, usize> = BTreeMap::new();
    for f in fields() {
        *counts.entry(f.ponds.len()).or_insert(0) += 1;
    }
    let top = *counts.values().max().unwrap();
    assert!(top <= 26, "ponds per map (number: maps) {counts:?}");
    let round = median(
        fields()
            .iter()
            .flat_map(|f| &f.ponds)
            .map(|p| roundness(p))
            .collect(),
    );
    assert!(
        round <= 0.92,
        "the middle pond shares {round:.2} of itself with the disc of its size"
    );
}

/// Somewhere the flow has cooled over: walkable crust parts its lower end from the lava that feeds it.
#[test]
fn a_cooled_crust_crosses_the_flow() {
    tally("lava beyond a crust", 12, |f| f.cut_off().0 > 0);
}

/// The scorch is patchy: bare ground touches the lava in places, and in others the burn reaches further out.
#[test]
fn the_scorch_is_uneven() {
    let near = median(fields().iter().map(|f| f.scorched(&f.rings()[0])).collect());
    assert!(
        near <= 0.90,
        "{near:.2} of the first ring is scorched on the middle map"
    );
    tally("at least 0.12 of the second ring is scorched", 32, |f| {
        f.scorched(&f.rings()[1]) >= 0.12
    });
}

/// Fair spawns: no spawn point within 6 tiles of the volcano's lava.
#[test]
fn spawn_points_keep_six_tiles_off_the_lava() {
    tally("spawn points 6 tiles off the lava", 32, |f| {
        let at: Vec<Cell> = f.map.spawn_pool.iter().map(|p| tile(p.x, p.y)).collect();
        f.clearance(&at) >= 6.0
    });
}

fn tile(x: f64, y: f64) -> Cell {
    use rh_sim::constants::TILE;
    ((x / TILE).floor() as i32, (y / TILE).floor() as i32)
}

/// GUARD (holds today): every piece of lava is fed: from an outlet, over crusts of at most `CRUST` tiles.
#[test]
fn guard_every_piece_of_lava_is_fed_by_an_outlet() {
    tally("all lava fed", 32, |f| f.cut_off().1 == 0);
}

/// GUARD (holds today): the lava does not grow into the zone: 200 to 310 tiles with the cone's, at most 0.08 of the
/// zone; camps keep 4 tiles.
#[test]
fn guard_the_lava_stays_in_its_budget_and_off_the_camps() {
    for f in fields() {
        let hot = (0..f.map.tiles.len())
            .filter(|&i| f.map.tiles[i] == TILE_LOW && f.map.terrain[i] == DEFAULT_DEFINITION.lava)
            .count();
        assert!(
            (200..=310).contains(&hot),
            "seed {}: {hot} lava tiles",
            f.seed
        );
        let fire = f
            .map
            .anchors
            .iter()
            .find(|a| a.zone == Zone::Fire)
            .unwrap()
            .centre;
        let zone = f.map.region_grid[f.index((fire.x, fire.y))];
        let ground = f.map.region_grid.iter().filter(|&&z| z == zone).count();
        assert!(
            hot as f64 <= 0.08 * ground as f64,
            "seed {}: {hot} of {ground} tiles",
            f.seed
        );
        let camps: Vec<Cell> = f.map.camps.iter().map(|c| tile(c.x, c.y)).collect();
        let near = f.clearance(&camps);
        assert!(
            near >= 4.0,
            "seed {}: a camp {near:.1} tiles from lava",
            f.seed
        );
    }
}

/// GUARD (holds today): a flow never cuts a route: whoever faces another across it walks round in 55 steps or fewer.
#[test]
fn guard_no_flow_forces_a_long_way_round() {
    for f in fields() {
        let (n, a, b) = f.detour();
        assert!(n <= 55, "seed {}: {n} steps from {a:?} to {b:?}", f.seed);
    }
}

/// GUARD (holds today): every map certifies strictly, and the lava does not make maps dear to find.
#[test]
fn guard_every_map_certifies_and_comes_cheaply() {
    let strict = certify::Options {
        styled: true,
        zone: true,
        strict: certify::Strict::All,
    };
    for f in fields() {
        let c = certify::certify(&f.map, &strict).expect("certifier error");
        assert!(c.failures.is_empty(), "seed {}: {:?}", f.seed, c.failures);
    }
    let tries: Vec<u64> = fields().iter().map(|f| f.map.attempt).collect();
    assert!(
        tries.iter().sum::<u64>() <= 75,
        "attempts refused on seeds 1-32: {tries:?}"
    );
    assert!(
        tries.iter().all(|&n| n <= 14),
        "attempts refused on seeds 1-32: {tries:?}"
    );
}

/// Not a check: prints the measures, for the brief (`-- --ignored --nocapture print_the_measures`).
#[test]
#[ignore = "prints the measures"]
fn print_the_measures() {
    for f in fields() {
        let [one, two] = f.rings();
        let spawns: Vec<Cell> = f.map.spawn_pool.iter().map(|p| tile(p.x, p.y)).collect();
        let camps: Vec<Cell> = f.map.camps.iter().map(|p| tile(p.x, p.y)).collect();
        println!(
            "seed {} attempt {} lava {} rulers {:.2} mirrored {:.2} reaches {:.1?} parallel {} wide {:.2} islands {} ponds {} crust {:?} rings {:.2} {:.2} spawn {:.1} camp {:.1} detour {}",
            f.seed,
            f.map.attempt,
            f.lava.len(),
            f.under_three_rulers(),
            f.mirrored(),
            f.reaches(),
            f.parallel_banks(),
            share_4_wide(f),
            f.islands().len(),
            f.ponds.len(),
            f.cut_off(),
            f.scorched(&one),
            f.scorched(&two),
            f.clearance(&spawns),
            f.clearance(&camps),
            f.detour().0,
        );
    }
}
