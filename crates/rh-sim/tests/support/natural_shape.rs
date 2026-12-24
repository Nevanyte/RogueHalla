// How natural a finished map's outlines are, and what its natural shapes cost the walks. Used by the P-MAP-NATURAL-2
// and P-MAP-NATURAL-3 oracles; reads the finished map only and knows nothing of the generator's own passes.
#![allow(dead_code)]
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind as K, GameMapData};
use rh_sim::mapgen::pipeline::{Options, Pipeline};
use rh_sim::mapgen::{
    certify,
    landmarks::{recipe_support::DIR16, signature::wind_dir16},
};
use std::cmp::Reverse;
use std::collections::{BTreeMap, BinaryHeap};
use std::sync::atomic::{AtomicI64, Ordering};

pub const SEEDS: std::ops::RangeInclusive<i64> = 1..=8;

pub fn options() -> Options {
    Options {
        decor: false,
        signature: true,
        ..Options::default()
    }
}

/// The first certified map of every sweep seed with `generator`; `None` where the 16 certified attempts run out.
pub fn sweep(generator: &Pipeline<'_>) -> Vec<(i64, Option<GameMapData>)> {
    SEEDS
        .map(|s| {
            (
                s,
                generator.certified_styled(s, options()).expect("generator"),
            )
        })
        .collect()
}

/// The first certified map of each of `seeds`, in seed order, four at a time; a seed without one is left out.
pub fn many(generator: &Pipeline<'_>, seeds: std::ops::RangeInclusive<i64>) -> Vec<GameMapData> {
    let next = AtomicI64::new(*seeds.start());
    let work = || {
        let mut made = Vec::new();
        loop {
            let seed = next.fetch_add(1, Ordering::Relaxed);
            if !seeds.contains(&seed) {
                return made;
            }
            made.extend(
                generator
                    .certified_styled(seed, options())
                    .expect("generator"),
            );
        }
    };
    let mut maps: Vec<GameMapData> = std::thread::scope(|s| {
        let hands: Vec<_> = (0..4).map(|_| s.spawn(work)).collect();
        hands
            .into_iter()
            .flat_map(|h| h.join().expect("maps"))
            .collect()
    });
    maps.sort_by_key(|m| m.seed);
    maps
}

/// What a fixed set of tries comes to: the tries 0 to 2 of seeds 1 to 48, whether or not an earlier one gave a map. The
/// attempts a few seeds need until their first map say little: over twelve groups of eight seeds they ran from 12 to 33 on
/// one and the same generator.
pub struct Rate {
    pub maps: usize,
    /// The refusals by their first word.
    pub refused: BTreeMap<String, usize>,
}

pub const TRIES: usize = 144;
/// How many maps fewer are still chance. The two natural generators gave 38 to 62 maps on twenty-two sets of 48 seeds. Some
/// 40 of the tries are lost before the landmarks, the same ones as long as the prefix stays; the rest scatter by about 5
/// maps (one standard deviation). Two generators of the same worth then differ by about 7, and this is twice that: about
/// one change in forty turns it red for nothing. A change that loses three maps in ten turns it red every other time, one
/// that loses four in ten nine times in ten.
pub const ALLOWED: usize = 14;
/// The tries the generator has for one seed (`certified_styled`), which a server that makes its own maps waits for.
pub const TRIES_PER_MAP: u64 = 16;

pub fn rate(generator: &Pipeline<'_>) -> Rate {
    let next = AtomicI64::new(1);
    let work = || {
        let mut out: Vec<Option<String>> = Vec::new();
        loop {
            let seed = next.fetch_add(1, Ordering::Relaxed);
            if seed > 48 {
                return out;
            }
            for n in 0..3 {
                let (report, _) = generator
                    .styled_attempt_with_trace(seed, n, options())
                    .expect("generator");
                out.push(report.refusal.map(|r| format!("{r:?}")));
            }
        }
    };
    let tries: Vec<Option<String>> = std::thread::scope(|s| {
        let hands: Vec<_> = (0..4).map(|_| s.spawn(work)).collect();
        hands
            .into_iter()
            .flat_map(|h| h.join().expect("a hand"))
            .collect()
    });
    assert_eq!(tries.len(), TRIES);
    let mut refused = BTreeMap::new();
    for why in tries.iter().flatten() {
        let word = why.split([' ', '{']).next().unwrap_or(why);
        *refused.entry(word.to_string()).or_insert(0) += 1;
    }
    Rate {
        maps: tries.iter().filter(|t| t.is_none()).count(),
        refused,
    }
}

/// No real loss of maps: the 144 tries of `rate` give at most `ALLOWED` maps fewer than `pinned`, what they gave when it was
/// written down.
pub fn holds_the_rate(generator: &Pipeline<'_>, pinned: usize) {
    let r = rate(generator);
    println!("{} maps of {TRIES} tries, refused {:?}", r.maps, r.refused);
    assert!(
        r.maps + ALLOWED >= pinned,
        "{} maps of {TRIES} tries, at most {ALLOWED} fewer than the {pinned} pinned; refused {:?}",
        r.maps,
        r.refused
    );
}

pub fn certifies(m: &GameMapData) -> Vec<String> {
    certify::certify(
        m,
        &certify::Options {
            styled: true,
            zone: true,
            strict: certify::Strict::All,
        },
    )
    .expect("certifier")
    .failures
    .iter()
    .map(|f| f.message.clone())
    .collect()
}

pub fn w(m: &GameMapData) -> usize {
    m.w as usize
}
fn zone(m: &GameMapData, i: usize) -> bool {
    (1..=5).contains(&m.region_grid[i])
}
pub fn owner(m: &GameMapData, i: usize) -> Option<K> {
    usize::from(m.feature_grid[i])
        .checked_sub(1)
        .map(|k| m.features[k].kind)
}

/// Straight-run lengths of an outline.
#[derive(Clone, Debug, Default)]
pub struct Runs(pub Vec<usize>);
impl Runs {
    pub fn total(&self) -> usize {
        self.0.iter().sum()
    }
    /// Tiles of outline lying in straight runs of at least `n`.
    pub fn within(&self, n: usize) -> usize {
        self.0.iter().filter(|&&r| r >= n).sum()
    }
    pub fn share(&self, n: usize) -> f64 {
        100.0 * self.within(n) as f64 / self.total().max(1) as f64
    }
    pub fn longest(&self) -> usize {
        self.0.iter().copied().max().unwrap_or(0)
    }
    pub fn extend(&mut self, other: &Runs) {
        self.0.extend(&other.0);
    }
}

/// Runs of consecutive tile edges where `edge(i, j)` holds for the tile `i` and its right or lower neighbour `j`. The
/// two sides of a body are told apart by `side`, so a run ends where the body changes side.
fn runs(m: &GameMapData, edge: impl Fn(usize, usize) -> u8) -> Runs {
    let (w, h) = (w(m), m.h as usize);
    let mut out = Vec::new();
    for (cross, along, lines, len) in [(w, 1, h - 1, w), (1, w, w - 1, h)] {
        for c in 0..lines {
            let (mut run, mut side) = (0, 0);
            for k in 0..=len {
                let s = if k == len {
                    0
                } else {
                    let i = c * cross + k * along;
                    edge(i, i + cross)
                };
                if s != side && run > 0 {
                    out.push(run);
                    run = 0;
                }
                side = s;
                run += usize::from(s != 0);
            }
        }
    }
    Runs(out)
}

/// The borders between two of the five regions, as straight runs of tile edges.
pub fn borders(m: &GameMapData) -> Runs {
    runs(m, |i, j| {
        u8::from(zone(m, i) && zone(m, j) && m.region_grid[i] != m.region_grid[j])
    })
}

/// Pairs of blocked tiles that meet only at a corner: closed to every body, a gap to the eye.
pub fn corner_joins(m: &GameMapData) -> usize {
    let (w, h) = (w(m), m.h as usize);
    let full = |i: usize| m.tiles[i] != TILE_FLOOR;
    (0..(h - 1) * w)
        .filter(|i| i % w < w - 1)
        .filter(|&i| {
            let (a, b, c, d) = (full(i), full(i + 1), full(i + w), full(i + w + 1));
            (a && d && !b && !c) || (b && c && !a && !d)
        })
        .count()
}

/// Thickness of the outer wall (the border tile included) at each step round the map, corners left out: north, east,
/// south, west.
pub fn outer_wall(m: &GameMapData) -> Vec<Vec<usize>> {
    let (w, h) = (w(m), m.h as usize);
    let thick = |start: usize, step: i64| {
        (0..8)
            .take_while(|k| m.tiles[(start as i64 + k * step) as usize] == TILE_WALL)
            .count()
    };
    let mid = 6..w - 6;
    vec![
        mid.clone().map(|x| thick(x, w as i64)).collect(),
        mid.clone().map(|y| thick(y * w + w - 1, -1)).collect(),
        mid.clone()
            .map(|x| thick((h - 1) * w + x, -(w as i64)))
            .collect(),
        mid.map(|y| thick(y * w, 1)).collect(),
    ]
}

/// The longest stretch of outer wall whose thickness never changes.
pub fn ruler_wall(sides: &[Vec<usize>]) -> usize {
    sides
        .iter()
        .flat_map(|s| s.chunk_by(|a, b| a == b).map(<[usize]>::len))
        .max()
        .unwrap_or(0)
}

/// Rock that formed: the stylers' craters, barrows, headlands and spires, and the infill (outcrops, ridges, banks). The
/// built things (piers, fences, landmarks, the arena) are not in it.
pub fn natural_rock(m: &GameMapData) -> Vec<bool> {
    (0..m.tiles.len())
        .map(|i| {
            m.tiles[i] == TILE_WALL
                && matches!(
                    owner(m, i),
                    Some(K::Crater | K::Barrow | K::Headland | K::Spire | K::Infill)
                )
        })
        .collect()
}
pub fn rock_of(m: &GameMapData, kind: K) -> Vec<bool> {
    (0..m.tiles.len())
        .map(|i| m.tiles[i] == TILE_WALL && owner(m, i) == Some(kind))
        .collect()
}
/// Connected pieces of `on` (8-connected when `diagonal`), each in order of discovery.
pub fn pieces(m: &GameMapData, on: &[bool], diagonal: bool) -> Vec<Vec<usize>> {
    let (w, h) = (w(m) as i64, i64::from(m.h));
    let mut left = on.to_vec();
    let mut out = Vec::new();
    for s in 0..left.len() {
        if !left[s] {
            continue;
        }
        left[s] = false;
        let mut piece = vec![s];
        let mut at = 0;
        while at < piece.len() {
            let (x, y) = (piece[at] as i64 % w, piece[at] as i64 / w);
            at += 1;
            for (dx, dy) in (-1..=1).flat_map(|dy| (-1..=1).map(move |dx| (dx, dy))) {
                let (nx, ny) = (x + dx, y + dy);
                if nx < 0 || ny < 0 || nx >= w || ny >= h || (!diagonal && dx != 0 && dy != 0) {
                    continue;
                }
                let j = (ny * w + nx) as usize;
                if left[j] {
                    left[j] = false;
                    piece.push(j);
                }
            }
        }
        out.push(piece);
    }
    out
}

/// The cave's box as first and last column and row.
pub fn cave(m: &GameMapData) -> Option<[usize; 4]> {
    m.features.iter().find(|f| f.kind == K::Cave).map(|f| {
        let (x, y) = (f.bbox.x as usize, f.bbox.y as usize);
        [x, y, x + f.bbox.w as usize - 1, y + f.bbox.h as usize - 1]
    })
}
fn gap([x0, y0, x1, y1]: [usize; 4], x: usize, y: usize) -> usize {
    let off = |lo: usize, hi: usize, v: usize| lo.saturating_sub(v).max(v.saturating_sub(hi));
    off(x0, x1, x).max(off(y0, y1, y))
}
/// Infill rock banked straight against the cave's outer wall, in tiles.
pub fn cave_banks(m: &GameMapData) -> usize {
    let Some(c) = cave(m) else { return 0 };
    let w = w(m);
    rock_of(m, K::Infill)
        .iter()
        .enumerate()
        .filter(|&(i, &on)| on && gap(c, i % w, i / w) == 1)
        .count()
}

/// The direction a piece runs, as the doubled-angle unit vector of its longest axis (opposite directions are one).
pub fn axis(m: &GameMapData, piece: &[usize]) -> (f64, f64) {
    let w = w(m);
    let n = piece.len() as f64;
    let mean = |v: &dyn Fn(usize) -> f64| piece.iter().map(|&i| v(i)).sum::<f64>() / n;
    let x = |i: usize| (i % w) as f64;
    let y = |i: usize| (i / w) as f64;
    let (cx, cy) = (mean(&x), mean(&y));
    let a = mean(&|i| (x(i) - cx) * (x(i) - cx)) - mean(&|i| (y(i) - cy) * (y(i) - cy));
    let b = 2.0 * mean(&|i| (x(i) - cx) * (y(i) - cy));
    let len = (a * a + b * b).sqrt().max(1e-9);
    (a / len, b / len)
}

/// Share, in percent, of the map's tiles that are floor.
pub fn floor_share(m: &GameMapData) -> f64 {
    100.0 * m.tiles.iter().filter(|&&t| t == TILE_FLOOR).count() as f64 / m.tiles.len() as f64
}

/// Walk of every pool spawn to the arena over its walk with all natural rock lifted, in permille: what the
/// formations cost a route. A 5-7 field over floor, no corner cut.
pub fn stretch(m: &GameMapData) -> Vec<i64> {
    let rock = natural_rock(m);
    let now = field(m, |i| m.tiles[i] == TILE_FLOOR);
    let bare = field(m, |i| m.tiles[i] == TILE_FLOOR || rock[i]);
    m.spawn_pool
        .iter()
        .map(|s| {
            let i = (s.y / 32.0) as usize * w(m) + (s.x / 32.0) as usize;
            now[i] * 1000 / bare[i]
        })
        .collect()
}
fn field(m: &GameMapData, open: impl Fn(usize) -> bool) -> Vec<i64> {
    let w = w(m) as i64;
    let mut best = vec![i64::MAX; m.tiles.len()];
    // The arena's middle tile is stone in the round arena: the walks start at the tile inside.
    let inside = m.coliseum.inside();
    let start = (inside.y / 32.0) as usize * w as usize + (inside.x / 32.0) as usize;
    let mut heap = BinaryHeap::from([(Reverse(0), start)]);
    best[start] = 0;
    while let Some((Reverse(d), i)) = heap.pop() {
        if d > best[i] {
            continue;
        }
        for (dx, dy) in [
            (1, 0),
            (-1, 0),
            (0, 1),
            (0, -1),
            (1, 1),
            (1, -1),
            (-1, 1),
            (-1, -1),
        ] {
            let at = |dx: i64, dy: i64| (i as i64 + dy * w + dx) as usize;
            let j = at(dx, dy);
            if !open(j) || !open(at(dx, 0)) || !open(at(0, dy)) {
                continue;
            }
            let c = d + if dx != 0 && dy != 0 { 7 } else { 5 };
            if c < best[j] {
                best[j] = c;
                heap.push((Reverse(c), j));
            }
        }
    }
    best
}

/// The free-standing rock of a region: pieces of `natural_rock` that touch no other wall (so no crater rim with its
/// joined corners, no bank along the outer wall or the cave).
pub fn standing(m: &GameMapData, region: u8) -> Vec<Vec<usize>> {
    let rock: Vec<bool> = natural_rock(m)
        .into_iter()
        .enumerate()
        .map(|(i, on)| on && m.region_grid[i] == region && owner(m, i) != Some(K::Crater))
        .collect();
    let w = w(m);
    pieces(m, &rock, true)
        .into_iter()
        .filter(|p| {
            p.iter().all(|&i| {
                [
                    i - w - 1,
                    i - w,
                    i - w + 1,
                    i - 1,
                    i + 1,
                    i + w - 1,
                    i + w,
                    i + w + 1,
                ]
                .iter()
                .all(|&j| rock[j] || m.tiles[j] != TILE_WALL)
            })
        })
        .collect()
}
/// The longest distance between two tiles of a piece, in tiles, both ends counted.
pub fn length(m: &GameMapData, piece: &[usize]) -> f64 {
    let w = w(m);
    let mut most = 0;
    for &a in piece {
        for &b in piece {
            let (dx, dy) = ((a % w).abs_diff(b % w), (a / w).abs_diff(b / w));
            most = most.max(dx * dx + dy * dy);
        }
    }
    (most as f64).sqrt() + 1.0
}
/// Tiles of small pieces (under `big` tiles) and how many of them lie within `reach` of a piece of at least `big`.
pub fn gathered(m: &GameMapData, rock: &[Vec<usize>], big: usize, reach: usize) -> (usize, usize) {
    let w = w(m);
    let large: Vec<usize> = rock
        .iter()
        .filter(|p| p.len() >= big)
        .flatten()
        .copied()
        .collect();
    let small: Vec<usize> = rock
        .iter()
        .filter(|p| p.len() < big)
        .flatten()
        .copied()
        .collect();
    let near = small
        .iter()
        .filter(|&&a| {
            large
                .iter()
                .any(|&b| (a % w).abs_diff(b % w).max((a / w).abs_diff(b / w)) <= reach)
        })
        .count();
    (small.len(), near)
}
/// Degrees between a piece's long axis and direction (dx, dy), 0 to 90.
pub fn off_axis(m: &GameMapData, piece: &[usize], (dx, dy): (f64, f64)) -> f64 {
    let (a, b) = axis(m, piece);
    let n = dx * dx + dy * dy;
    let (c, s) = ((dx * dx - dy * dy) / n, 2.0 * dx * dy / n);
    rh_sim::math::atan2((a * s - b * c).abs(), a * c + b * s).to_degrees() / 2.0
}
/// Whether a piece is at least twice as long as it is wide, by its second moments.
pub fn elongated(m: &GameMapData, piece: &[usize]) -> bool {
    let area = piece.len() as f64;
    let long = length(m, piece);
    long * long >= 2.0 * area
}
/// The region's landmark centre, its slope and its wind, all from the finished map's anchors.
pub struct Lie {
    pub region: u8,
    pub zone: rh_sim::mapdata::Zone,
    pub centre: (f64, f64),
    pub slope: (f64, f64),
    pub wind: (f64, f64),
}
pub fn lies(m: &GameMapData) -> Vec<Lie> {
    let unit = |d: u8| {
        (
            f64::from(DIR16[usize::from(d)][0]),
            f64::from(DIR16[usize::from(d)][1]),
        )
    };
    m.anchors
        .iter()
        .map(|a| Lie {
            region: a.zone.code(),
            zone: a.zone,
            centre: (
                f64::from(a.footprint.x) + f64::from(a.footprint.w) / 2.0,
                f64::from(a.footprint.y) + f64::from(a.footprint.h) / 2.0,
            ),
            slope: unit(a.front),
            wind: unit(wind_dir16(a.front, a.zone)),
        })
        .collect()
}
pub fn middle(m: &GameMapData, piece: &[usize]) -> (f64, f64) {
    let (w, n) = (w(m), piece.len() as f64);
    (
        piece.iter().map(|i| (i % w) as f64).sum::<f64>() / n,
        piece.iter().map(|i| (i / w) as f64).sum::<f64>() / n,
    )
}
/// Side of the largest square of plain floor in a region.
pub fn clearest(m: &GameMapData, region: u8) -> usize {
    let w = w(m);
    let mut side = vec![0usize; m.tiles.len()];
    let mut most = 0;
    for i in w + 1..m.tiles.len() {
        if m.region_grid[i] == region && m.tiles[i] == TILE_FLOOR && m.terrain[i] == 0 {
            side[i] = 1 + side[i - 1].min(side[i - w]).min(side[i - w - 1]);
            most = most.max(side[i]);
        }
    }
    most
}
/// Field fences of seven tiles or more: how many there are and how many run dead straight.
pub fn fences(m: &GameMapData) -> (usize, usize) {
    let w = w(m);
    let on: Vec<bool> = (0..m.tiles.len())
        .map(|i| m.tiles[i] == TILE_LOW && owner(m, i) == Some(K::FenceRow))
        .collect();
    let runs: Vec<_> = pieces(m, &on, false)
        .into_iter()
        .filter(|p| p.len() >= 7)
        .collect();
    let straight = runs
        .iter()
        .filter(|p| p.iter().all(|i| i / w == p[0] / w) || p.iter().all(|i| i % w == p[0] % w))
        .count();
    (runs.len(), straight)
}
/// Old forges and watchtowers: how many there are and how many have all four corners standing (a wall within one tile of
/// each corner of the box).
pub fn huts(m: &GameMapData) -> (usize, usize) {
    let w = w(m);
    let (mut all, mut whole) = (0, 0);
    for (k, f) in m.features.iter().enumerate() {
        if f.kind != K::Landmark || !["forge", "watchtower"].contains(&f.variant.as_str()) {
            continue;
        }
        let (x0, y0) = (f.bbox.x as usize, f.bbox.y as usize);
        let (x1, y1) = (x0 + f.bbox.w as usize - 1, y0 + f.bbox.h as usize - 1);
        let near = |x: usize, y: usize| {
            (0..m.tiles.len()).any(|i| {
                usize::from(m.feature_grid[i]) == k + 1
                    && m.tiles[i] == TILE_WALL
                    && (i % w).abs_diff(x).max((i / w).abs_diff(y)) <= 1
            })
        };
        all += 1;
        whole += usize::from(near(x0, y0) && near(x1, y0) && near(x0, y1) && near(x1, y1));
    }
    (all, whole)
}
