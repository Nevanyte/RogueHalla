//! The walk from every start into the arena: how long it is, how much hazard it crosses, and what natural rock adds to it.
use super::{Problem, Rule};
use crate::constants::TILE;
use crate::map::{TILE_FLOOR, TILE_WALL};
use crate::mapdata::{FeatureKind, GameMapData, WorldPt};
use crate::mapgen::coliseum::{TilePt, H, W};
use crate::mapgen::{pipeline::spawn_walks, spawns, terrain_gate};
use std::collections::BTreeSet;

/// Tiles of `walk` with ground that hurts or slows.
pub(in crate::mapgen) fn hazard(
    walk: &[usize],
    terrain: &[u8],
    kinds: &terrain_gate::TerrainGateDefinition<'_>,
) -> u32 {
    walk.iter()
        .filter(|&&i| {
            let kind = kinds.kinds.get(terrain[i] as usize).map(|k| k.key);
            matches!(kind, Some("ember" | "bog" | "ice"))
        })
        .count() as u32
}

fn tile(x: f64, y: f64) -> Option<usize> {
    let (x, y) = ((x / TILE).floor(), (y / TILE).floor());
    let inside = x >= 0.0 && y >= 0.0 && x < W as f64 && y < H as f64;
    inside.then(|| y as usize * W + x as usize)
}

/// The start rule on a finished map: the generator dropped every start that breaks it (`spawns::gate_spawn_walks`), so
/// all that are left keep it.
pub(super) fn problems(map: &GameMapData, d: &spawns::SpawnDefinition) -> Vec<Problem> {
    let named =
        |what: String, tiles: &[usize]| Problem::new(Rule::Generator, "spawn-walks", what, tiles);
    let pool: Vec<usize> = map
        .spawn_pool
        .iter()
        .filter_map(|s| tile(s.x, s.y))
        .collect();
    let arena = map.coliseum.inside();
    let arena = TilePt {
        x: (arena.x / TILE).floor() as i32,
        y: (arena.y / TILE).floor() as i32,
    };
    let mut out = Vec::new();
    let zones = (1..=5)
        .filter(|z| map.spawn_pool.iter().any(|s| s.zone.code() == *z))
        .count();
    if pool.len() < d.pool_min || zones < d.pool_zones {
        out.push(named(
            format!(
                "{} starts in {zones} regions, at least {} in {} wanted",
                pool.len(),
                d.pool_min,
                d.pool_zones
            ),
            &[],
        ));
    }
    let Ok(walks) = spawn_walks(&map.tiles, &pool, arena) else {
        return out;
    };
    let kinds = terrain_gate::default_definition();
    let mut range: Option<[(f64, usize); 2]> = None;
    for (&at, (length, walk)) in pool.iter().zip(&walks) {
        if walk.is_empty() {
            out.push(named("a start has no way to the middle".into(), &[at]));
            continue;
        }
        let n = hazard(walk, &map.terrain, &kinds);
        if n > d.hazard_walk_max {
            let most = d.hazard_walk_max;
            let what = format!("the way from a start crosses {n} tiles of hazard, {most} at most");
            out.push(named(what, &[at]));
        }
        let [low, high] = range.get_or_insert([(*length, at); 2]);
        if *length < low.0 {
            *low = (*length, at);
        }
        if *length > high.0 {
            *high = (*length, at);
        }
    }
    if let Some([low, high]) = range {
        if high.0 > d.walk_ratio_max * low.0 {
            let what = format!(
                "the longest way from a start is {:.2} times the shortest, {} at most",
                high.0 / low.0,
                d.walk_ratio_max
            );
            out.push(named(what, &[high.1, low.1]));
        }
    }
    out
}

/// The longest walk of a start into the arena over the same walk without natural rock, in permille, and every start whose
/// walk is over `most`. `None` when a start has no way.
pub(super) fn rock_way(map: &GameMapData, most: u32) -> (Option<u32>, Vec<Problem>) {
    let floor = |i: usize| map.tiles[i] == TILE_FLOOR;
    let rock = |i: usize| {
        let owner = usize::from(map.feature_grid[i]).checked_sub(1);
        let kind = owner.and_then(|k| map.features.get(k)).map(|f| f.kind);
        map.tiles[i] == TILE_WALL
            && matches!(
                kind,
                Some(
                    FeatureKind::Crater
                        | FeatureKind::Barrow
                        | FeatureKind::Headland
                        | FeatureKind::Spire
                        | FeatureKind::Infill
                )
            )
    };
    let arena = map.coliseum.inside();
    let now = steps(&arena, floor);
    let bare = steps(&arena, |i| floor(i) || rock(i));
    let mut longest = Some(0);
    let mut out = Vec::new();
    for at in map.spawn_pool.iter().filter_map(|s| tile(s.x, s.y)) {
        let (Some(now), Some(bare)) = (now[at], bare[at]) else {
            longest = None;
            continue;
        };
        let share = now * 1000 / bare.max(1);
        longest = longest.map(|l: u32| l.max(share));
        if share > most {
            let what = format!(
                "a start walks {share} permille of its way without the natural rock, {most} at most"
            );
            out.push(Problem::new(Rule::RockWay, "rock-way", what, &[at]));
        }
    }
    (longest, out)
}

/// Walking steps from `start` over open tiles, 5 straight and 7 aslant, no corner cut.
fn steps(start: &WorldPt, open: impl Fn(usize) -> bool) -> Vec<Option<u32>> {
    let mut best = vec![None; W * H];
    let Some(start) = tile(start.x, start.y) else {
        return best;
    };
    best[start] = Some(0);
    let mut next = BTreeSet::from([(0, start)]);
    while let Some((d, i)) = next.pop_first() {
        let (x, y) = ((i % W) as i32, (i / W) as i32);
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
            let at = |dx: i32, dy: i32| {
                let (x, y) = (x + dx, y + dy);
                let on = x >= 0 && y >= 0 && x < W as i32 && y < H as i32;
                on.then(|| y as usize * W + x as usize).filter(|&i| open(i))
            };
            let (Some(to), Some(_), Some(_)) = (at(dx, dy), at(dx, 0), at(0, dy)) else {
                continue;
            };
            let d = d + if dx != 0 && dy != 0 { 7 } else { 5 };
            if best[to].is_none_or(|b| d < b) {
                best[to] = Some(d);
                next.insert((d, to));
            }
        }
    }
    best
}
