//! What the `map_atlas` tool measures about a candidate map (P-MAP-ATLAS-1). Nothing here is read by a match.
use rh_sim::{
    map::{TILE_FLOOR, TILE_WALL},
    mapdata::{FeatureKind, MapExport, Zone},
    mapgen::{
        acceptance::{self, Problem, Report, Rule},
        landmarks::signature::frame::LandmarkFrame,
        style_rime::{dry_way_holds, lake_rule, mouth_lake_holds, second_lake_holds},
    },
    quests::board::map_admission,
    Secrets,
};
use serde::{Deserialize, Serialize};
use std::collections::VecDeque;

/// World units per tile.
const TILE: f64 = 32.0;
/// The terrain code of ice (the generator's terrain catalogue).
const TERRAIN_ICE: u8 = 6;
/// Wall groups smaller than this are not counted as rock formations.
const FORMATION_TILES: usize = 4;
/// Landmarks this many tiles apart or more count as nothing alike.
const LANDMARK_REACH: f64 = 48.0;

#[derive(Clone, Debug, Default, PartialEq)]
pub struct Measures {
    /// Floor tiles over all tiles.
    pub floor_share: f64,
    /// Tiles of each region (fire, sentenced, plague, frost, holy) over all tiles.
    pub region_share: [f64; 5],
    /// Fair walking: the worst spawn's mean walk to the camps minus the best spawn's, in world units.
    pub camp_walk_spread: f64,
    /// The same for the chests.
    pub chest_walk_spread: f64,
    /// The same for the walk to the centre.
    pub centre_walk_spread: f64,
    /// The longest straight run of border between two regions, in tiles.
    pub longest_border: u32,
    /// Rock formations (walls off the map's edge) that start in each region.
    pub rock_formations: [u32; 5],
    pub lake: FrostLake,
}

/// The owner's Frost lake rule (2026-11-14), the whole of it, as `rh-sim`'s `style_rime` checks it and
/// `rh-sim/tests/mapgen_land_frost.rs` `whole_rule` states it. The mouth lake is the largest body of ice.
#[derive(Clone, Debug, Default, PartialEq)]
pub struct FrostLake {
    pub tiles: usize,
    /// Dry tiles between the mouth and the lake's shore; `None` without a mouth or a lake.
    pub dry_gap: Option<u32>,
    pub other_sizes: Vec<usize>,
    /// The parts: the lake's size; on the line from the mouth to the centre; the dry tiles before the mouth; size, line
    /// and gap together; the dry way round it; the one smaller second lake.
    pub size_ok: bool,
    pub line_ok: bool,
    pub gap_ok: bool,
    pub mouth_ok: bool,
    pub way_ok: bool,
    pub second_ok: bool,
    /// `mouth_ok`, `way_ok` and `second_ok`.
    pub rule_met: bool,
}

fn neighbours(i: usize, w: usize, len: usize) -> impl Iterator<Item = usize> {
    [
        (i % w > 0).then(|| i - 1),
        (i % w + 1 < w).then(|| i + 1),
        i.checked_sub(w),
        (i + w < len).then_some(i + w),
    ]
    .into_iter()
    .flatten()
}

/// Fewest 4-connected floor steps from `from` to every tile.
fn steps(tiles: &[u8], w: usize, from: &[usize]) -> Vec<Option<u32>> {
    let mut dist = vec![None; tiles.len()];
    let mut queue = VecDeque::new();
    for &i in from {
        if tiles[i] == TILE_FLOOR {
            dist[i] = Some(0);
            queue.push_back((i, 0));
        }
    }
    while let Some((i, d)) = queue.pop_front() {
        for j in neighbours(i, w, tiles.len()) {
            if dist[j].is_none() && tiles[j] == TILE_FLOOR {
                dist[j] = Some(d + 1);
                queue.push_back((j, d + 1));
            }
        }
    }
    dist
}

/// Connected groups of `member` tiles, linked at most `reach` apart (Chebyshev), or 4-connected with `reach` 0.
fn groups(member: &[bool], w: usize, reach: usize) -> Vec<Vec<usize>> {
    let len = member.len();
    let mut seen = vec![false; len];
    let mut out = Vec::new();
    for start in 0..len {
        if !member[start] || seen[start] {
            continue;
        }
        seen[start] = true;
        let mut group = vec![start];
        let mut next = 0;
        while let Some(&i) = group.get(next) {
            next += 1;
            let mut visit = |j: usize, group: &mut Vec<usize>| {
                if member[j] && !seen[j] {
                    seen[j] = true;
                    group.push(j);
                }
            };
            if reach == 0 {
                neighbours(i, w, len).for_each(|j| visit(j, &mut group));
            } else {
                let (x, y) = (i % w, i / w);
                for ny in y.saturating_sub(reach)..=(y + reach).min(len / w - 1) {
                    for nx in x.saturating_sub(reach)..=(x + reach).min(w - 1) {
                        visit(ny * w + nx, &mut group);
                    }
                }
            }
        }
        out.push(group);
    }
    out
}

fn chebyshev(a: &[usize], b: &[usize], w: usize) -> Option<usize> {
    a.iter()
        .flat_map(|&p| {
            b.iter()
                .map(move |&q| (p % w).abs_diff(q % w).max((p / w).abs_diff(q / w)))
        })
        .min()
}

fn frost_lake(map: &MapExport) -> FrostLake {
    let m = &map.map;
    let (w, len) = (m.w as usize, m.tiles.len());
    let rule = lake_rule();
    let cave = m.features.iter().position(|f| f.kind == FeatureKind::Cave);
    // Frost floor carrying ice that the cave does not own.
    let ice: Vec<bool> = (0..len)
        .map(|i| {
            m.region_grid[i] == Zone::Frost.code()
                && m.tiles[i] == TILE_FLOOR
                && m.terrain[i] == TERRAIN_ICE
                && cave.is_none_or(|k| usize::from(m.feature_grid[i]) != k + 1)
        })
        .collect();
    let mouth: Vec<usize> = m
        .anchors
        .iter()
        .filter(|a| a.zone == Zone::Frost)
        .flat_map(|a| &a.entrance)
        .filter(|p| p.x >= 0 && p.y >= 0 && (p.x as usize) < w)
        .map(|p| p.y as usize * w + p.x as usize)
        .filter(|&i| i < len)
        .collect();
    // The largest body, the first in row order on a tie.
    let bodies = groups(&ice, w, 0);
    let largest = (0..bodies.len()).max_by_key(|&k| (bodies[k].len(), len - k));
    let lake = largest.map_or(&[][..], |k| &bodies[k]);
    let mut rest = ice.clone();
    for &i in lake {
        rest[i] = false;
    }
    let others = groups(&rest, w, rule.spacing as usize);
    let apart = chebyshev(&mouth, lake, w);
    let want = rule.mouth_gap as usize + 1;
    let gap_ok = apart == Some(want) && {
        let walk = steps(&m.tiles, w, &mouth);
        let fewest = lake.iter().filter_map(|&i| walk[i]).min();
        let every: Vec<usize> = (0..len).filter(|&i| ice[i]).collect();
        fewest == Some(want as u32) && chebyshev(&mouth, &every, w).is_some_and(|d| d >= want)
    };
    let mut out = FrostLake {
        tiles: lake.len(),
        dry_gap: apart.map(|d| d.saturating_sub(1) as u32),
        other_sizes: others.iter().map(Vec::len).collect(),
        size_ok: (rule.size.0..=rule.size.1).contains(&lake.len()),
        line_ok: on_line(map, &mouth, lake),
        gap_ok,
        ..FrostLake::default()
    };
    // The sim's checks read only the anchor of a frame.
    if let Some(anchor) = m.anchors.iter().find(|a| a.zone == Zone::Frost) {
        let frame = LandmarkFrame {
            anchor: anchor.clone(),
            landing: None,
            marks: Vec::new(),
            features: Vec::new(),
            cells: Vec::new(),
        };
        out.mouth_ok = mouth_lake_holds(m, &frame);
        out.way_ok = dry_way_holds(m, &frame);
        out.second_ok = second_lake_holds(m, &frame);
        out.rule_met = out.mouth_ok && out.way_ok && out.second_ok;
    }
    out
}

/// The line rule: the lake's centroid at most `axis_offset` off the line from the mouth to the coliseum's centre and
/// between the two along it, and the line crosses the lake.
fn on_line(map: &MapExport, mouth: &[usize], lake: &[usize]) -> bool {
    let m = &map.map;
    let w = m.w as usize;
    if mouth.is_empty() || lake.is_empty() {
        return false;
    }
    let point = |i: usize| ((i % w) as f64 + 0.5, (i / w) as f64 + 0.5);
    let mean = |tiles: &[usize]| {
        let n = tiles.len() as f64;
        let sum = tiles
            .iter()
            .fold((0.0, 0.0), |s, &i| (s.0 + point(i).0, s.1 + point(i).1));
        (sum.0 / n, sum.1 / n)
    };
    let origin = mean(mouth);
    let (dx, dy) = (
        (m.coliseum.centre.x / TILE).floor() + 0.5 - origin.0,
        (m.coliseum.centre.y / TILE).floor() + 0.5 - origin.1,
    );
    let reach = (dx * dx + dy * dy).sqrt();
    if reach <= 0.0 {
        return false;
    }
    let (ux, uy) = (dx / reach, dy / reach);
    let along = |p: (f64, f64)| (p.0 - origin.0) * ux + (p.1 - origin.1) * uy;
    let off = |p: (f64, f64)| ((p.0 - origin.0) * uy - (p.1 - origin.1) * ux).abs();
    let centroid = mean(lake);
    off(centroid) <= f64::from(lake_rule().axis_offset)
        && along(centroid) > 0.0
        && along(centroid) < reach
        && lake
            .iter()
            .any(|&i| along(point(i)) > 0.0 && off(point(i)) <= 0.5)
}

pub fn measure(map: &MapExport) -> Result<Measures, String> {
    let m = &map.map;
    let (w, len) = (m.w as usize, m.tiles.len());
    let grids = [&m.region_grid, &m.terrain, &m.feature_grid];
    if w == 0 || len != w * m.h as usize || grids.iter().any(|g| g.len() != len) {
        return Err("the map's grids do not match its size".into());
    }
    let share = |n: usize| n as f64 / len as f64;
    let mut out = Measures {
        floor_share: share(m.tiles.iter().filter(|&&t| t == TILE_FLOOR).count()),
        lake: frost_lake(map),
        ..Measures::default()
    };
    for (zone, s) in (1u8..).zip(&mut out.region_share) {
        *s = share(m.region_grid.iter().filter(|&&r| r == zone).count());
    }

    let tile = |x: f64, y: f64| {
        let i = (y / TILE) as usize * w + (x / TILE) as usize;
        i.min(len - 1)
    };
    // The centre's tile, or the floor tile nearest it.
    let centre = tile(m.coliseum.centre.x, m.coliseum.centre.y);
    let centre = (0..len)
        .filter(|&i| m.tiles[i] == TILE_FLOOR)
        .min_by_key(|&i| (i % w).abs_diff(centre % w) + (i / w).abs_diff(centre / w))
        .ok_or("the map has no floor")?;
    let targets = [
        m.camps.iter().map(|c| tile(c.x, c.y)).collect::<Vec<_>>(),
        m.crate_spots.iter().map(|p| tile(p.x, p.y)).collect(),
        vec![centre],
    ];
    let mut range = [(f64::MAX, f64::MIN); 3];
    for spawn in &m.spawn_pool {
        let walk = steps(&m.tiles, w, &[tile(spawn.x, spawn.y)]);
        for (targets, (low, high)) in targets.iter().zip(&mut range) {
            let reached: Vec<u32> = targets.iter().filter_map(|&i| walk[i]).collect();
            if !reached.is_empty() {
                let mean = reached.iter().map(|&d| f64::from(d) * TILE).sum::<f64>()
                    / reached.len() as f64;
                (*low, *high) = (low.min(mean), high.max(mean));
            }
        }
    }
    let [camp, chest, middle] = range.map(|(low, high)| (high - low).max(0.0));
    out.camp_walk_spread = camp;
    out.chest_walk_spread = chest;
    out.centre_walk_spread = middle;

    // Runs of tile edges along a line with the same two regions either side.
    let h = len / w;
    for (lines, along, step, across) in [(h - 1, w, 1, w), (w - 1, h, w, 1)] {
        for line in 0..lines {
            let (mut pair, mut run) = ((0, 0), 0);
            for k in 0..along {
                let i = line * across + k * step;
                let next = (m.region_grid[i], m.region_grid[i + across]);
                let border = next.0 != next.1 && next.0 != 0 && next.1 != 0;
                run = if !border {
                    0
                } else if next == pair {
                    run + 1
                } else {
                    1
                };
                pair = next;
                out.longest_border = out.longest_border.max(run);
            }
        }
    }

    let walls: Vec<bool> = m.tiles.iter().map(|&t| t == TILE_WALL).collect();
    for group in groups(&walls, w, 0) {
        let edge = group
            .iter()
            .any(|&i| i % w == 0 || i % w == w - 1 || i < w || i >= len - w);
        if !edge && group.len() >= FORMATION_TILES {
            let region = usize::from(m.region_grid[group[0]]);
            if (1..=5).contains(&region) {
                out.rock_formations[region - 1] += 1;
            }
        }
    }
    Ok(out)
}

/// One number for ordering candidates, 0..=1: fair walks, short straight borders, even regions, broken-up rock.
pub fn score(m: &Measures) -> f64 {
    // 1 at 0, a half at `half`.
    let less = |x: f64, half: f64| half / (half + x);
    let low = m.region_share.iter().copied().fold(f64::MAX, f64::min);
    let high = m.region_share.iter().copied().fold(0.0, f64::max);
    let balance = if high > 0.0 { low / high } else { 0.0 };
    let rocks = f64::from(m.rock_formations.iter().sum::<u32>());
    0.25 * less(m.camp_walk_spread, 1000.0)
        + 0.2 * less(m.chest_walk_spread, 1000.0)
        + 0.15 * less(m.centre_walk_spread, 1000.0)
        + 0.15 * less(f64::from(m.longest_border), 24.0)
        + 0.15 * balance
        + 0.1 * (rocks / 60.0).min(1.0)
}

/// Everything that is wrong with a finished map: the one answer the generator, a touch-up and the choice of the saved
/// maps share (`rh_sim::mapgen::acceptance`), whether the server can send it, and whether its props leave calm ground.
///
/// The props are those an untouched map is served with; a touched one is judged by [`judge_served`].
pub fn judge(map: &MapExport) -> Report {
    match crate::runtime::shipped_dress_rules() {
        Ok(rules) => {
            let hash = u64::from(map.legacy_map_hash_u32);
            judge_served(map, &rh_mapdress::dress_natural(&map.map, hash, rules))
        }
        // `admit` tells what is wrong with the rules.
        Err(_) => judge_served(map, &rh_mapdress::Dressing::default()),
    }
}

/// [`judge`] with the props the map is really served with (`SavedMap::dressing`): a region with too little calm ground is
/// one problem.
pub fn judge_served(map: &MapExport, served: &rh_mapdress::Dressing) -> Report {
    let mut report = acceptance::judge(map);
    if !report.holds(Rule::Loads) {
        return report;
    }
    if let Err(e) = super::into_arena(map.clone()).and_then(super::admit) {
        let problem = Problem {
            rule: Rule::Loads,
            name: "admit".into(),
            what: e,
            tiles: Vec::new(),
        };
        report.problems.insert(0, problem);
    }
    let full = rh_mapdress::calm_ground(&map.map, served)
        .into_iter()
        .filter(|(_, share)| *share < rh_mapdress::CALM_MIN)
        .map(|(zone, share)| Problem {
            rule: Rule::CalmGround,
            name: format!("calm-{}", zone.as_str()),
            what: format!(
                "{share:.3} of the region's floor is clear of props, {} wanted",
                rh_mapdress::CALM_MIN
            ),
            tiles: Vec::new(),
        });
    report.problems.extend(full);
    report.problems.sort_by_key(|p| p.rule);
    report
}

/// [`judge`] of a touched-up map, with the props that stay from the untouched one.
pub fn judge_touched(untouched: &MapExport, touched: &MapExport) -> Report {
    match crate::runtime::shipped_dress_rules() {
        Ok(rules) => judge_served(touched, &super::touch::dressing(untouched, touched, rules)),
        Err(_) => judge_served(touched, &rh_mapdress::Dressing::default()),
    }
}

/// The verdict on a candidate: `ok`, `touch` (only small things are wrong) or `rejected`.
pub fn verdict(report: &Report) -> &'static str {
    if report.accepted() {
        "ok"
    } else if report.touchable() {
        "touch"
    } else {
        "rejected"
    }
}

/// Every problem in one field of the table: no comma and no line break; empty for an accepted map.
pub fn reasons(report: &Report) -> String {
    let all: Vec<String> = report.problems.iter().map(Problem::to_string).collect();
    all.join(" | ").replace(',', ";").replace(['\n', '\r'], " ")
}

/// How many of the quest boards drawn from `Secrets::from_seed(0..boards)` the map cannot take.
pub fn board_refusals(map: &MapExport, boards: u64) -> u64 {
    let Ok(arena) = super::into_arena(map.clone()) else {
        return boards;
    };
    (0..boards)
        .filter(|&k| map_admission::takes(map, &arena, Secrets::from_seed(k)).is_err())
        .count() as u64
}

/// What [`likeness`] compares, small enough to keep for thousands of candidates.
#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Print {
    /// Region codes in order of their bearing from the centre.
    order: Vec<u8>,
    /// Landmark centre tiles by zone code.
    landmarks: [Option<(i32, i32)>; 5],
    /// One bit per tile: rock.
    rock: Vec<u64>,
}

impl Print {
    pub fn of(map: &MapExport) -> Self {
        let m = &map.map;
        let w = (m.w as usize).max(1);
        let (cx, cy) = (m.coliseum.centre.x / TILE, m.coliseum.centre.y / TILE);
        let mut sums = [(0.0, 0.0, 0u32); 5];
        for (i, &r) in m.region_grid.iter().enumerate() {
            if let Some(s) = usize::from(r).checked_sub(1).and_then(|z| sums.get_mut(z)) {
                *s = (s.0 + (i % w) as f64, s.1 + (i / w) as f64, s.2 + 1);
            }
        }
        // Ordering only: the platform's atan2 is good enough for a tool.
        let mut bearings: Vec<(f64, u8)> = (1u8..)
            .zip(sums)
            .filter(|(_, s)| s.2 > 0)
            .map(|(code, (x, y, n))| {
                let n = f64::from(n);
                ((y / n - cy).atan2(x / n - cx), code)
            })
            .collect();
        bearings.sort_by(|a, b| a.0.total_cmp(&b.0));
        let mut landmarks = [None; 5];
        for a in &m.anchors {
            landmarks[usize::from(a.zone.code()) - 1] = Some((a.centre.x, a.centre.y));
        }
        let mut rock = vec![0u64; m.tiles.len().div_ceil(64)];
        for (i, _) in m.tiles.iter().enumerate().filter(|(_, &t)| t == TILE_WALL) {
            rock[i / 64] |= 1 << (i % 64);
        }
        Self {
            order: bearings.into_iter().map(|(_, code)| code).collect(),
            landmarks,
            rock,
        }
    }

    /// The mean of: neighbouring region pairs shared (same way round), landmark closeness, rock overlap.
    pub fn likeness(&self, other: &Self) -> f64 {
        let pairs = |p: &Self| -> Vec<(u8, u8)> {
            let next = p.order.iter().cycle().skip(1);
            p.order.iter().copied().zip(next.copied()).collect()
        };
        let (a, b) = (pairs(self), pairs(other));
        let order = a.iter().filter(|p| b.contains(p)).count() as f64 / a.len().max(b.len()) as f64;
        let near: f64 = self
            .landmarks
            .iter()
            .zip(&other.landmarks)
            .map(|pair| match pair {
                (Some(p), Some(q)) => {
                    let (dx, dy) = (f64::from(p.0 - q.0), f64::from(p.1 - q.1));
                    (1.0 - (dx * dx + dy * dy).sqrt() / LANDMARK_REACH).max(0.0)
                }
                (None, None) => 1.0,
                _ => 0.0,
            })
            .sum::<f64>()
            / 5.0;
        let (mut both, mut either) = (0, 0);
        for (p, q) in self.rock.iter().zip(&other.rock) {
            both += (p & q).count_ones();
            either += (p | q).count_ones();
        }
        let rock = if either == 0 {
            1.0
        } else {
            f64::from(both) / f64::from(either)
        };
        (order + near + rock) / 3.0
    }
}

/// How alike two maps are, from 0 (nothing in common) to 1 (the same map).
pub fn likeness(a: &MapExport, b: &MapExport) -> f64 {
    Print::of(a).likeness(&Print::of(b))
}

/// Up to `want` distinct candidate indices, preferring high `scores` while keeping them unlike one another
/// (`likeness(i, j)` in 0..=1). The best-scored candidate is always among them.
pub fn pick_spread(
    scores: &[f64],
    likeness: impl Fn(usize, usize) -> f64,
    want: usize,
) -> Vec<usize> {
    let mut left: Vec<usize> = (0..scores.len()).collect();
    // Each candidate's likeness to the closest map picked so far.
    let mut closest = vec![0.0f64; scores.len()];
    let mut picked = Vec::new();
    while picked.len() < want {
        // Each score less its closest likeness: a near copy wins only when nothing else is left.
        let best = (0..left.len()).max_by(|&a, &b| {
            let value = |k: usize| scores[left[k]] - closest[left[k]];
            value(a).total_cmp(&value(b)).then(b.cmp(&a))
        });
        let Some(best) = best else { break };
        let chosen = left.remove(best);
        picked.push(chosen);
        for &i in &left {
            closest[i] = closest[i].max(likeness(i, chosen));
        }
    }
    picked
}
