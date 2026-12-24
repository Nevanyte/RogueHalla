//! P-MAP-QUEST-LAND-1: a natural map holds the places its quests visit. Every quest that needs a landmark finds it (the
//! watchtowers are P-MAP-LAKE-1's), the pilgrims' shrine stands beside the way to the temple, and the barrows are a
//! village with a tunnel. The quest rules themselves are asked (`placement::plan`); nothing here restates them.
#[path = "support/natural_shape.rs"]
mod shape;
use rh_sim::map::TILE_FLOOR;
use rh_sim::mapdata::{FeatureKind, GameMapData, MapExport, MapFeature, Zone};
use rh_sim::mapgen::{
    coliseum,
    geography::Parts,
    map_hash::map_hash,
    pipeline::{Phase, Pipeline},
};
use rh_sim::quests::board::placement;
use std::collections::BTreeMap;
use std::sync::atomic::{AtomicI64, Ordering};
use std::sync::{Mutex, OnceLock};

/// The first certified map of each seed, in seed order; four at a time.
fn sweep(seeds: std::ops::RangeInclusive<i64>) -> Vec<GameMapData> {
    let fixed = coliseum::grand_layout();
    let generator = Pipeline::new(&fixed).with_natural_geography();
    let next = AtomicI64::new(*seeds.start());
    let made = Mutex::new(BTreeMap::new());
    std::thread::scope(|s| {
        for _ in 0..4 {
            s.spawn(|| loop {
                let seed = next.fetch_add(1, Ordering::Relaxed);
                if !seeds.contains(&seed) {
                    break;
                }
                let map = generator
                    .certified_styled(seed, shape::options())
                    .expect("generator");
                made.lock().unwrap().insert(seed, map);
            });
        }
    });
    made.into_inner().unwrap().into_values().flatten().collect()
}

/// The maps of seeds 1 to 32, made once for all tests.
fn maps() -> &'static [GameMapData] {
    static MAPS: OnceLock<Vec<GameMapData>> = OnceLock::new();
    MAPS.get_or_init(|| sweep(1..=32))
}

/// What refuses the map, over twenty boards that deal every ordered pair of every region's five quests. Two watchtowers
/// are not asked here.
fn refusals(map: &GameMapData) -> Vec<String> {
    let arena = MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&map_hash(map), 16).unwrap(),
        map: map.clone(),
    }
    .validate()
    .expect("valid map")
    .into_arena()
    .expect("arena");
    let mut out: Vec<String> = (0..20)
        .filter_map(|pair| {
            let words = [f64::from(pair / 4) + 0.5, f64::from(pair % 4) + 0.5];
            let mut n = 0;
            placement::plan(&arena.map, &mut || {
                n += 1;
                if n % 2 == 1 {
                    words[0] / 5.0
                } else {
                    words[1] / 4.0
                }
            })
            .err()
        })
        .filter(|why| !why.contains("Watchtowers"))
        .collect();
    out.sort();
    out.dedup();
    out
}

fn accepted(maps: &[GameMapData]) -> (usize, BTreeMap<String, Vec<i64>>) {
    let mut why: BTreeMap<String, Vec<i64>> = BTreeMap::new();
    let mut good = 0;
    for m in maps {
        let refused = refusals(m);
        good += usize::from(refused.is_empty());
        for r in refused {
            why.entry(r).or_default().push(m.seed);
        }
    }
    (good, why)
}

fn features(m: &GameMapData, on: impl Fn(&MapFeature) -> bool) -> Vec<(usize, &MapFeature)> {
    m.features
        .iter()
        .enumerate()
        .filter(|(_, f)| on(f))
        .collect()
}
fn barrows(m: &GameMapData) -> Vec<(usize, &MapFeature)> {
    features(m, |f| f.kind == FeatureKind::Barrow)
}
fn shrines(m: &GameMapData) -> Vec<(usize, &MapFeature)> {
    features(m, |f| f.variant == "shrine")
}
/// Middle of a feature's box.
fn middle(f: &MapFeature) -> (f64, f64) {
    let b = &f.bbox;
    (
        f64::from(b.x) + f64::from(b.w) / 2.0,
        f64::from(b.y) + f64::from(b.h) / 2.0,
    )
}
fn apart(a: (f64, f64), b: (f64, f64)) -> f64 {
    let (x, y) = (a.0 - b.0, a.1 - b.1);
    (x * x + y * y).sqrt()
}
/// Free tiles between two boxes, the longer way of the two axes.
fn gap(a: &rh_sim::mapdata::TileRect, b: &rh_sim::mapdata::TileRect) -> i32 {
    let x = (b.x - a.x - a.w as i32).max(a.x - b.x - b.w as i32);
    let y = (b.y - a.y - a.h as i32).max(a.y - b.y - b.h as i32);
    x.max(y)
}

/// The goal on 32 maps, with room for two of them to fail.
#[test]
fn natural_maps_hold_every_place_a_quest_visits() {
    let maps = maps();
    let (good, why) = accepted(maps);
    assert!(
        maps.len() >= 30 && good * 100 >= maps.len() * 93,
        "{good} of {} maps accept every quest but the watchtowers'; refusals by seed: {why:?}",
        maps.len()
    );
}

/// The goal itself: at least 95 of 100.
#[test]
#[cfg_attr(debug_assertions, ignore = "a hundred maps: release only")]
fn ninety_five_of_a_hundred_natural_maps_hold_every_place() {
    let maps = sweep(1..=100);
    let (good, why) = accepted(&maps);
    assert!(
        maps.len() >= 98 && good >= 95,
        "{good} of {} maps accept every quest but the watchtowers'; refusals by seed: {why:?}",
        maps.len()
    );
}

/// One shrine stands apart from the temple, beside the way a pilgrim walks from the arena to the temple's front, and its
/// door opens on plain sand.
#[test]
fn the_shrine_stands_by_the_way_to_the_temple() {
    let maps = maps();
    let (mut by_the_way, mut far) = (0, Vec::new());
    for m in maps {
        let found = shrines(m);
        assert_eq!(
            found.len(),
            1,
            "seed {}: one shrine besides the temple's",
            m.seed
        );
        let shrine = found[0].1;
        let temple = m.anchors.iter().find(|a| a.zone == Zone::Holy).unwrap();
        let n = temple.entrance.len() as f64;
        let front = temple.entrance.iter().fold((0.0, 0.0), |s, p| {
            (
                s.0 + (f64::from(p.x) + 0.5) / n,
                s.1 + (f64::from(p.y) + 0.5) / n,
            )
        });
        let arena = (f64::from(m.w) / 2.0, f64::from(m.h) / 2.0);
        let off = (0..=100)
            .map(|k| {
                let k = f64::from(k) / 100.0;
                let on = (
                    front.0 + k * (arena.0 - front.0),
                    front.1 + k * (arena.1 - front.1),
                );
                apart(middle(shrine), on)
            })
            .fold(f64::MAX, f64::min);
        by_the_way += usize::from(off <= 24.0);
        far.push((m.seed, off.round()));
        let doors = &shrine.p[2..];
        let w = m.w as i32;
        let out = (0..4)
            .map(|k| [1, -1, w, -w][k])
            .find(|&o| doors.iter().all(|&d| !inside(shrine, d + o, w)))
            .expect("a door on the edge of the shrine");
        for &d in doors {
            for k in 1..=2 {
                let t = (d + k * out) as usize;
                assert!(
                    m.tiles[t] == TILE_FLOOR && m.terrain[t] == 0,
                    "seed {}: something stands {k} tiles before the shrine's door",
                    m.seed
                );
            }
        }
    }
    assert!(
        by_the_way * 100 >= maps.len() * 55,
        "{by_the_way} of {} shrines within 24 tiles of the way to the temple, at least 55%: {far:?}",
        maps.len()
    );
}
fn inside(f: &MapFeature, t: i32, w: i32) -> bool {
    let b = &f.bbox;
    (b.x..b.x + b.w as i32).contains(&(t % w)) && (b.y..b.y + b.h as i32).contains(&(t / w))
}

/// Three to five barrows lie together round a green, not in a row, and a body walks through exactly one of them.
#[test]
fn the_barrows_are_a_village_and_one_is_a_tunnel() {
    let maps = maps();
    let (mut together, mut round, mut shapes) = (0, 0, Vec::new());
    for m in maps {
        let all = barrows(m);
        assert!(
            (3..=5).contains(&all.len()),
            "seed {}: {} barrows",
            m.seed,
            all.len()
        );
        let bored: Vec<_> = all.iter().filter(|b| b.1.p[1] == 1).collect();
        assert_eq!(bored.len(), 1, "seed {}: barrows with a tunnel", m.seed);
        assert!(
            walks_through(m, bored[0].0),
            "seed {}: the tunnel is not open at both ends",
            m.seed
        );
        let lonely = all
            .iter()
            .map(|a| {
                let others = all.iter().filter(|b| b.0 != a.0);
                others.map(|b| gap(&a.1.bbox, &b.1.bbox)).min().unwrap()
            })
            .max()
            .unwrap();
        let breadth = breadth(&all.iter().map(|b| middle(b.1)).collect::<Vec<_>>());
        together += usize::from(lonely <= 9);
        round += usize::from(breadth >= 0.35);
        shapes.push((m.seed, lonely, (100.0 * breadth).round()));
    }
    let most = maps.len() * 80;
    assert!(
        together * 100 >= most && round * 100 >= most,
        "of {} villages {together} have every barrow within 9 tiles of another and {round} are broader than 35% of their \
         length, at least 80% each: (seed, loneliest, breadth) {shapes:?}",
        maps.len()
    );
}
/// Breadth over length of some points: 0 in a row, 1 in a ring.
fn breadth(at: &[(f64, f64)]) -> f64 {
    let n = at.len() as f64;
    let (x, y) = at
        .iter()
        .fold((0.0, 0.0), |s, p| (s.0 + p.0 / n, s.1 + p.1 / n));
    let (a, b, c) = at.iter().fold((0.0, 0.0, 0.0), |s, p| {
        let (dx, dy) = (p.0 - x, p.1 - y);
        (s.0 + dx * dx, s.1 + dx * dy, s.2 + dy * dy)
    });
    let swing = ((a - c) * (a - c) + 4.0 * b * b).sqrt();
    ((a + c - swing) / (a + c + swing)).max(0.0).sqrt()
}
/// Whether the floor a barrow owns is one passage, open at two ends that face away
/// from each other.
fn walks_through(m: &GameMapData, k: usize) -> bool {
    let w = m.w as usize;
    let own: Vec<bool> = (0..m.tiles.len())
        .map(|t| usize::from(m.feature_grid[t]) == k + 1 && m.tiles[t] == TILE_FLOOR)
        .collect();
    let slot = shape::pieces(m, &own, false);
    if slot.len() != 1 {
        return false;
    }
    let ends: Vec<bool> = {
        let mut ends = vec![false; m.tiles.len()];
        for &t in &slot[0] {
            for q in [t - 1, t + 1, t - w, t + w] {
                ends[q] |= m.tiles[q] == TILE_FLOOR && !own[q];
            }
        }
        ends
    };
    let (x0, y0) = (f64::from(m.features[k].ax), f64::from(m.features[k].ay));
    let ways: Vec<(f64, f64)> = (0..ends.len())
        .filter(|&t| ends[t])
        .map(|t| ((t % w) as f64 - x0, (t / w) as f64 - y0))
        .collect();
    ways.iter()
        .any(|a| ways.iter().any(|b| a.0 * b.0 + a.1 * b.1 < -4.0))
}

/// The foot of the volcano is kept for a later building.
#[test]
fn nothing_is_put_at_the_volcanos_foot() {
    for m in maps() {
        let volcano = &m.features[features(m, |f| f.kind == FeatureKind::Volcano)[0].0].bbox;
        for (_, f) in barrows(m).into_iter().chain(shrines(m)) {
            let near = gap(volcano, &f.bbox);
            assert!(
                near >= 4,
                "seed {}: a {:?} {near} tiles from the volcano's box, at least 4",
                m.seed,
                f.kind
            );
        }
    }
}

/// The places draw nothing: the same attempt with and without them leaves the main stream where it was after the
/// landmarks, and the great landmarks and the camps stand where they stood. The same call gives the same map.
#[test]
fn the_places_draw_nothing_and_move_no_landmark() {
    let fixed = coliseum::grand_layout();
    let without = Pipeline::new(&fixed).with_natural_parts(Parts {
        places: false,
        ..Parts::all()
    });
    let with = Pipeline::new(&fixed).with_natural_geography();
    let mut pairs = 0;
    for seed in shape::SEEDS {
        for n in 0..2 {
            let make = |p: &Pipeline<'_>| {
                p.styled_attempt_with_trace(seed, n, shape::options())
                    .unwrap()
            };
            let ((a, ta), (b, tb)) = (make(&without), make(&with));
            for phase in [Phase::Prefix, Phase::Landmarks] {
                let at = |t: &[rh_sim::mapgen::pipeline::Trace]| {
                    t.iter().find(|t| t.phase == phase).map(|t| t.continuation)
                };
                assert_eq!(at(&ta), at(&tb), "seed {seed} attempt {n} {phase:?}");
            }
            let (Some(a), Some(b)) = (a.map, b.map) else {
                continue;
            };
            pairs += 1;
            assert!(a.anchors == b.anchors, "seed {seed}: a landmark moved");
            let camps = |m: &GameMapData| -> Vec<_> {
                m.camps
                    .iter()
                    .map(|c| (c.id.clone(), c.x, c.y, c.chest))
                    .collect()
            };
            assert!(camps(&a) == camps(&b), "seed {seed}: a camp moved");
            assert!(make(&with).0.map == Some(b), "seed {seed}: another map");
        }
    }
    assert!(pairs >= 4, "only {pairs} attempts gave a map both ways");
}
