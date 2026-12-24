// The Frost lakes and watchtowers of finished natural maps, for the P-MAP-LAKE-1 oracle. Reads the finished map only; the
// lake rule itself is the generator's own reading of it (`style_rime::targets`, proven by `mapgen_land_frost.rs`).
#![allow(dead_code)]
use rh_sim::map::TILE_FLOOR;
use rh_sim::mapdata::{FeatureKind as K, GameMapData, Zone};
use rh_sim::mapgen::landmarks::signature::{band, frame::LandmarkFrame, Band};
use rh_sim::mapgen::style_rime::{dry_way_holds, mouth_lake_holds, second_lake_holds};

pub struct Frost {
    pub mouth_lake: bool,
    pub way: bool,
    pub second: bool,
    /// Watchtowers a player can walk to.
    pub towers: usize,
    /// Tiles of the lakes, the largest first.
    pub lakes: Vec<usize>,
    /// The largest lake's share of tiles outside the ellipse of its own middle, spread and slant, and its longest
    /// straight stretch of shore.
    pub bays: f64,
    pub ruler: usize,
    /// Whether the largest lake shuts in dry ground.
    pub island: bool,
    /// Players who start in Frost.
    pub starts: usize,
    /// Share of the Frost floor outside the cave and its apron that is ice.
    pub ice: f64,
}
impl Frost {
    pub fn rule(&self) -> bool {
        self.mouth_lake && self.way && self.second
    }
    pub fn read(m: &GameMapData) -> Self {
        let anchor = m.anchors.iter().find(|a| a.zone == Zone::Frost);
        let frame = LandmarkFrame {
            anchor: anchor.expect("the Frost cave").clone(),
            landing: None,
            marks: vec![],
            features: vec![],
            cells: vec![],
        };
        let lakes = lakes(m);
        let lake: &[usize] = lakes.first().map_or(&[], |l| l);
        Self {
            mouth_lake: mouth_lake_holds(m, &frame),
            way: dry_way_holds(m, &frame),
            second: second_lake_holds(m, &frame),
            towers: towers(m),
            bays: bays(m, lake),
            ruler: ruler(m, lake),
            island: island(m, lake),
            starts: starts(m),
            ice: ice_share(m),
            lakes: lakes.iter().map(Vec::len).collect(),
        }
    }
}

fn starts(m: &GameMapData) -> usize {
    let at = |v: f64| (v / 32.0) as usize;
    let home = |x: f64, y: f64| frost(m, at(y) * m.w as usize + at(x));
    m.spawn_pool.iter().filter(|p| home(p.x, p.y)).count()
}

/// Also of a map without a cave, whose whole Frost floor counts.
pub fn ice_share(m: &GameMapData) -> f64 {
    let anchor = m.anchors.iter().find(|a| a.zone == Zone::Frost);
    let free: Vec<usize> = (0..m.tiles.len())
        .filter(|&i| frost(m, i) && m.tiles[i] == TILE_FLOOR)
        .filter(|&i| {
            let (x, y) = ((i % m.w as usize) as i32, (i / m.w as usize) as i32);
            anchor.is_none_or(|a| band(a, x, y) != Band::Core)
        })
        .collect();
    let ice = free.iter().filter(|&&i| m.terrain[i] == 6).count();
    ice as f64 / free.len().max(1) as f64
}

fn frost(m: &GameMapData, i: usize) -> bool {
    m.region_grid[i] == Zone::Frost.code()
}

fn flood(m: &GameMapData, from: usize, open: impl Fn(usize) -> bool) -> Vec<usize> {
    let w = m.w as usize;
    let mut seen = vec![false; m.tiles.len()];
    seen[from] = true;
    let mut body = vec![from];
    let mut head = 0;
    while head < body.len() {
        let i = body[head];
        head += 1;
        for j in [i - 1, i + 1, i - w, i + w] {
            if !seen[j] && open(j) {
                seen[j] = true;
                body.push(j);
            }
        }
    }
    body
}

/// The bodies of Frost's ice that the cave does not own, the largest first.
fn lakes(m: &GameMapData) -> Vec<Vec<usize>> {
    let cave = m.features.iter().position(|f| f.kind == K::Cave);
    let ice = |i: usize| {
        frost(m, i)
            && m.tiles[i] == TILE_FLOOR
            && m.terrain[i] == 6
            && cave.is_none_or(|k| usize::from(m.feature_grid[i]) != k + 1)
    };
    let mut seen = vec![false; m.tiles.len()];
    let mut out = Vec::new();
    for i in 0..m.tiles.len() {
        if ice(i) && !seen[i] {
            let body = flood(m, i, ice);
            body.iter().for_each(|&t| seen[t] = true);
            out.push(body);
        }
    }
    out.sort_by_key(|l| std::cmp::Reverse(l.len()));
    out
}

/// The quest board's own condition (`quests/board/placement.rs`): a watchtower with a Frost tile in its box that can be
/// walked to.
fn towers(m: &GameMapData) -> usize {
    let w = m.w as usize;
    let start = &m.spawn_pool[0];
    let from = (start.y / 32.0) as usize * w + (start.x / 32.0) as usize;
    let mut reached = vec![false; m.tiles.len()];
    for t in flood(m, from, |i| m.tiles[i] == TILE_FLOOR) {
        reached[t] = true;
    }
    m.features
        .iter()
        .filter(|f| f.zone == Zone::Frost && f.variant == "watchtower")
        .filter(|f| {
            let (x, y) = (f.bbox.x as usize, f.bbox.y as usize);
            (y..y + f.bbox.h as usize)
                .flat_map(|y| (x..x + f.bbox.w as usize).map(move |x| y * w + x))
                .any(|i| reached[i] && frost(m, i))
        })
        .count()
}

fn bays(m: &GameMapData, lake: &[usize]) -> f64 {
    let w = m.w as usize;
    let n = lake.len().max(1) as f64;
    let at = |i: usize| ((i % w) as f64, (i / w) as f64);
    let (mx, my) = lake
        .iter()
        .fold((0.0, 0.0), |s, &i| (s.0 + at(i).0 / n, s.1 + at(i).1 / n));
    let (mut xx, mut xy, mut yy) = (1.0 / 12.0, 0.0, 1.0 / 12.0);
    for &i in lake {
        let (x, y) = (at(i).0 - mx, at(i).1 - my);
        xx += x * x / n;
        xy += x * y / n;
        yy += y * y / n;
    }
    // A filled ellipse reaches to twice its spread.
    let det = xx * yy - xy * xy;
    let outside = lake.iter().filter(|&&i| {
        let (x, y) = (at(i).0 - mx, at(i).1 - my);
        (yy * x * x - 2.0 * xy * x * y + xx * y * y) / det > 4.0
    });
    outside.count() as f64 / n
}

fn island(m: &GameMapData, lake: &[usize]) -> bool {
    let (w, h) = (m.w as usize, m.h as usize);
    let mut seen = vec![false; w * h];
    lake.iter().for_each(|&i| seen[i] = true);
    seen[0] = true;
    let mut body = vec![0];
    while let Some(i) = body.pop() {
        let (x, y) = (i % w, i / w);
        let beside = [
            (x > 0).then(|| i - 1),
            (x + 1 < w).then(|| i + 1),
            (y > 0).then(|| i - w),
            (y + 1 < h).then(|| i + w),
        ];
        for j in beside.into_iter().flatten() {
            if !seen[j] {
                seen[j] = true;
                body.push(j);
            }
        }
    }
    seen.contains(&false)
}

fn ruler(m: &GameMapData, lake: &[usize]) -> usize {
    let w = m.w as usize;
    let mut wet = vec![false; m.tiles.len()];
    lake.iter().for_each(|&i| wet[i] = true);
    let mut longest = 0;
    // Each side of a tile in turn: the neighbour across the shore, and the step along it.
    for (across, along) in [(-(w as i64), 1), (w as i64, 1), (-1, w), (1, w)] {
        let shore = |i: usize| wet[i] && !wet[(i as i64 + across) as usize];
        for &i in lake.iter().filter(|&&i| shore(i) && !shore(i - along)) {
            let run = (0..).take_while(|k| shore(i + k * along)).count();
            longest = longest.max(run);
        }
    }
    longest
}
