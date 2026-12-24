//! P-MAP-SCENERY-1: on natural maps scenery stands in groups with a cause and leaves calm ground between them.
//!
//! "Scenery" is every rule-placed (non-legacy) prop in the MID or FAR band of its region's landmark
//! (`signature::band`, Chebyshev distance over 6 tiles from the anchor's footprint). Core and near band props belong to
//! the landmark rings, which stay as they are. Distances are tiles. Wind: DIR16 step `(front + K) mod 16` is the
//! direction the wind blows TOWARD, so upwind of a prop is the opposite way.
//!
//! Every per-region bound holds on every one of the eight maps; a kind that only some maps have has a floor over the sweep.
//! Clumping, calm ground and groves are shares that one deal of the props decides by chance: they are judged over `deals`.
//! Ranges come from a throwaway prototype on these seeds (the packet records the measured values).
//! Tests marked GUARD pass today.
mod common;
use common::{bytes, idx, required_clear, ZONES};
use rh_mapdress::{
    calm_ground, dress, dress_natural, tall_corridor, DressProp, Dressing, Rules, CALM_MIN,
    FLAG_LEGACY, FLAG_TALL, MAX_PROPS,
};
use rh_sim::mapdata::{GameMapData, Zone};
use rh_sim::mapgen::landmarks::recipe_support::DIR16;
use rh_sim::mapgen::landmarks::signature::{self, Band, DEFAULT_DEFINITION};
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use std::sync::OnceLock;

const SEEDS: i64 = 8;
/// A kind only some maps have must still appear on this many of the eight.
const PRESENT_FLOOR: usize = 6;

struct Natural {
    seed: i64,
    map: GameMapData,
    hash: u64,
    /// `dress`: today's output, the baseline for counts and landmark rings.
    base: Dressing,
    out: Dressing,
}

fn rules() -> &'static Rules {
    static RULES: OnceLock<Rules> = OnceLock::new();
    RULES.get_or_init(Rules::starter)
}

/// A natural map as `rh-server`'s `NaturalMaker` makes it: round arena, natural geography, signature, no decor.
fn natural(seed: i64) -> Natural {
    let layout = coliseum::round_layout();
    let generator = pipeline::Pipeline::new(&layout).with_natural_geography();
    let options = pipeline::Options {
        signature: true,
        decor: false,
        ..pipeline::Options::default()
    };
    let map = generator
        .certified_styled(seed, options)
        .expect("generator runs")
        .unwrap_or_else(|| panic!("natural seed {seed} certifies"));
    assert_eq!(map.anchors.len(), 5, "seed {seed} has its five anchors");
    let hash = u64::from_str_radix(&map_hash::map_hash(&map), 16).expect("hex hash");
    let base = dress(&map, hash, rules());
    let out = dress_natural(&map, hash, rules());
    Natural {
        seed,
        map,
        hash,
        base,
        out,
    }
}
fn maps() -> &'static Vec<Natural> {
    static MAPS: OnceLock<Vec<Natural>> = OnceLock::new();
    MAPS.get_or_init(|| (1..=SEEDS).map(natural).collect())
}

fn code(name: &str) -> u8 {
    rules()
        .kinds
        .iter()
        .find(|k| k.name == name)
        .unwrap_or_else(|| panic!("kind {name}"))
        .code
}
fn codes(names: &[&str]) -> Vec<u8> {
    names.iter().map(|n| code(n)).collect()
}
fn name_of(zone: Zone) -> &'static str {
    ["fire", "sentenced", "plague", "frost", "holy"][usize::from(zone.code() - 1)]
}

/// The tile `(x + dx, y + dy)`, if on the map.
fn offset(map: &GameMapData, i: usize, dx: i64, dy: i64) -> Option<usize> {
    let w = map.w as i64;
    let (x, y) = (i as i64 % w + dx, i as i64 / w + dy);
    (x >= 0 && y >= 0 && x < w && y < map.h as i64).then(|| (y * w + x) as usize)
}
/// Whether a tile within Chebyshev distance `r` of tile `i` satisfies `f`.
fn within(map: &GameMapData, i: usize, r: i64, f: impl Fn(usize) -> bool) -> bool {
    (-r..=r).any(|dy| (-r..=r).any(|dx| offset(map, i, dx, dy).is_some_and(&f)))
}

fn lava_pool(map: &GameMapData, i: usize) -> bool {
    map.tiles[i] == 2 && map.terrain[i] == DEFAULT_DEFINITION.lava
}
fn bog(map: &GameMapData, i: usize) -> bool {
    map.terrain[i] == DEFAULT_DEFINITION.bog
}
fn ice(map: &GameMapData, i: usize) -> bool {
    map.terrain[i] == DEFAULT_DEFINITION.ice
}
/// Lava (pool or ember), bog or ice.
fn hazard(map: &GameMapData, i: usize) -> bool {
    lava_pool(map, i) || map.terrain[i] == DEFAULT_DEFINITION.ember || bog(map, i) || ice(map, i)
}
/// A wall, or low rock that is not a pool.
fn rock(map: &GameMapData, i: usize) -> bool {
    map.tiles[i] == 1 || (map.tiles[i] == 2 && !lava_pool(map, i) && !bog(map, i) && !ice(map, i))
}

fn band_at(map: &GameMapData, zone: Zone, i: usize) -> Band {
    let anchor = map
        .anchors
        .iter()
        .find(|a| a.zone == zone)
        .expect("anchored");
    let w = map.w as usize;
    signature::band(anchor, (i % w) as i32, (i / w) as i32)
}
fn scenery_band(map: &GameMapData, zone: Zone, i: usize) -> bool {
    matches!(band_at(map, zone, i), Band::Mid | Band::Far)
}

/// Rock within 5 tiles of tile `i`, within 45 degrees of straight upwind.
fn in_lee(map: &GameMapData, zone: Zone, i: usize) -> bool {
    let front = map
        .anchors
        .iter()
        .find(|a| a.zone == zone)
        .map_or(4, |a| a.front);
    let k = [3, 14, 1, 15, 2][usize::from(zone.code() - 1)];
    let [wx, wy] = DIR16[(usize::from(front) + k) % 16];
    (-5i64..=5).any(|dy| {
        (-5i64..=5).any(|dx| {
            let d2 = dx * dx + dy * dy;
            let dot = -(dx * i64::from(wx) + dy * i64::from(wy));
            (1..=25).contains(&d2)
                && dot > 0
                && 2 * dot * dot >= d2 * 1024 * 1024
                && offset(map, i, dx, dy).is_some_and(|j| rock(map, j))
        })
    })
}

#[derive(Clone, Copy)]
struct Placed {
    kind: u8,
    tall: bool,
    x: f64,
    y: f64,
    tile: usize,
    zone: Option<Zone>,
    scenery: bool,
}

fn placed(n: &Natural) -> Vec<Placed> {
    n.out
        .props
        .iter()
        .filter(|p| p.flags & FLAG_LEGACY == 0)
        .map(|p| {
            let tile = idx(&n.map, p.x as usize / 32, p.y as usize / 32);
            let zone = ZONES
                .iter()
                .copied()
                .find(|z| z.code() == n.map.region_grid[tile]);
            Placed {
                kind: p.kind,
                tall: p.flags & FLAG_TALL != 0,
                x: f64::from(p.x) / 32.0,
                y: f64::from(p.y) / 32.0,
                tile,
                zone,
                scenery: zone.is_some_and(|z| scenery_band(&n.map, z, tile)),
            }
        })
        .collect()
}

fn d2(a: &Placed, b: &Placed) -> f64 {
    (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y)
}

/// Run `f` for every map and region, collect the failure lines and panic with all of them.
fn every_region(label: &str, mut f: impl FnMut(&Natural, &[Placed], Zone) -> Option<String>) {
    let mut bad = Vec::new();
    for n in maps() {
        let all = placed(n);
        for zone in ZONES {
            if let Some(why) = f(n, &all, zone) {
                bad.push(format!("  seed {} {}: {why}", n.seed, name_of(zone)));
            }
        }
    }
    report(label, bad);
}
fn report(label: &str, bad: Vec<String>) {
    assert!(
        bad.is_empty(),
        "{label}: {} failure(s)\n{}",
        bad.len(),
        bad.join("\n")
    );
}

/// Clark-Evans ratio: mean nearest-neighbour distance of a region's scenery over the mean a random scatter of the same
/// density on the region's scenery floor would have (`0.5 * sqrt(area / n)`). 1 is random, under 1 is clumped.
/// Maps and deals for what holds of the dressing and not of each map. Props are dealt from the map's hash, so any change to a
/// map deals them afresh, and one deal of eight maps decides a share by chance.
const MAPS: i64 = 24;
const DEALS: u64 = 8;
/// Every one of `MAPS` maps dealt `DEALS` times; the first deal of a map is its own.
fn deals() -> &'static [Natural] {
    static ALL: OnceLock<Vec<Natural>> = OnceLock::new();
    ALL.get_or_init(|| {
        let seeds: Vec<i64> = (SEEDS + 1..=MAPS).collect();
        let more: Vec<Natural> = std::thread::scope(|s| {
            let parts: Vec<_> = seeds
                .chunks(4)
                .map(|part| s.spawn(|| part.iter().map(|&seed| natural(seed)).collect::<Vec<_>>()))
                .collect();
            parts
                .into_iter()
                .flat_map(|p| p.join().expect("maps"))
                .collect()
        });
        let deal = |n: &Natural, k: u64| {
            let hash = n.hash ^ k.wrapping_mul(0x9e37_79b9_7f4a_7c15);
            Natural {
                seed: n.seed,
                map: n.map.clone(),
                hash,
                base: n.base.clone(),
                out: dress_natural(&n.map, hash, rules()),
            }
        };
        maps()
            .iter()
            .chain(&more)
            .flat_map(|n| (0..DEALS).map(move |k| deal(n, k)))
            .collect()
    })
}

/// Scenery stands in groups: the mean distance of a prop to its nearest neighbour is on average at most 0.62 of what a random
/// scatter of the same density has (Clark-Evans ratio), and few single deals are over 0.65 or have under 30 props.
///
/// Until 2026-12-24 every region of eight maps had to keep 0.65 and 30 props in its one deal. The temple's own region breaks
/// that on one map in eight (its mean is 0.59, a map's own 0.025 round it), Plague puts fewer than 30 props on one dry map in
/// a hundred, and 27 to 29 of 80 sets of eight maps failed, before and after a change alike. Over 200 maps 38 of 4000 deals
/// fall outside. A cap of 25 on 960 is reached by chance less than once in two hundred times.
#[test]
fn scenery_stands_in_groups() {
    const MEAN: f64 = 0.62;
    const DEAL: f64 = 0.65;
    const OUTSIDE: usize = 25;
    let mut sum = [0.0; 5];
    let mut outside = [0usize; 5];
    for n in deals() {
        let all = placed(n);
        for (z, zone) in ZONES.into_iter().enumerate() {
            let area = (0..n.map.tiles.len())
                .filter(|&i| {
                    n.map.region_grid[i] == zone.code()
                        && n.map.tiles[i] == 0
                        && scenery_band(&n.map, zone, i)
                })
                .count();
            let nearest: Vec<f64> = all
                .iter()
                .enumerate()
                .filter(|(_, p)| p.zone == Some(zone) && p.scenery)
                .map(|(i, p)| {
                    all.iter()
                        .enumerate()
                        .filter(|&(j, _)| j != i)
                        .map(|(_, q)| d2(p, q))
                        .fold(f64::INFINITY, f64::min)
                        .sqrt()
                })
                .collect();
            let count = nearest.len().max(1) as f64;
            let ratio = nearest.iter().sum::<f64>() / count / (0.5 * (area as f64 / count).sqrt());
            sum[z] += ratio;
            outside[z] += usize::from(ratio > DEAL || nearest.len() < 30);
        }
    }
    let mean = sum.map(|s| s / deals().len() as f64);
    println!("clumping by region {mean:.3?}, deals outside {outside:?}");
    assert!(
        mean.iter().all(|&m| m <= MEAN),
        "Clark-Evans ratio on average by region (fire, sentenced, plague, frost, holy) {mean:.3?}, wanted <= {MEAN}"
    );
    assert!(
        outside.iter().sum::<usize>() <= OUTSIDE,
        "{} of 960 single deals over {DEAL} or under 30 props by region {outside:?}, at most {OUTSIDE}",
        outside.iter().sum::<usize>()
    );
}

/// Scenery leaves calm ground: on average every region keeps at least 22% of its scenery floor clear of props by four
/// tiles, and few single deals fall short.
///
/// Until 2026-12-23 every region of eight maps had to reach 22% in its one deal, which chance decided: before the rock
/// formations of P-MAP-NATURAL-3, 17 of 960 deals fell short, enough to fail about every second set of eight maps. Now the
/// average counts, with the limit unchanged; the cap on single deals catches ground that gets fuller while the average
/// still holds. Over 640 maps round the round arena 37.6 of 960 deals fall short; 24 of these maps give 8 more or fewer, and
/// more than 62 by chance less than once in two hundred times (round the old arena 29 fell short, and the cap was 55). The saved maps are held to the limit in every region of the one deal they are served with
/// (P-MAP-ACCEPT-1), by the same measure (`calm_ground`).
#[test]
fn every_region_has_calm_ground() {
    /// Measured 57 of 960 (Fire 2, Sentenced 3, Frost 28, Holy 24).
    const SHORT: usize = 62;
    let mut sum = [0.0; 5];
    let mut short = [0usize; 5];
    for n in deals() {
        for (z, (_, share)) in calm_ground(&n.map, &n.out).into_iter().enumerate() {
            sum[z] += share;
            short[z] += usize::from(share < CALM_MIN);
        }
    }
    let mean = sum.map(|s| s / deals().len() as f64);
    println!("calm ground by region {mean:.3?}, short deals {short:?}");
    assert!(
        mean.iter().all(|&m| m >= CALM_MIN),
        "calm ground on average by region (fire, sentenced, plague, frost, holy) {mean:.3?}, wanted >= {CALM_MIN}"
    );
    assert!(
        short.iter().sum::<usize>() <= SHORT,
        "{} of 960 single deals under {CALM_MIN} by region {short:?}: at most {SHORT}, measured 57 on 2026-12-24. The \
         ground is getting fuller",
        short.iter().sum::<usize>()
    );
}

#[test]
fn few_props_stand_alone() {
    const MAX: f64 = 0.15;
    let lines = codes(&["sent.lantern", "sent.lamp"]);
    every_region(
        "singles (no other prop within 3 tiles, wanted <= 0.15)",
        |_, all, zone| {
            let mine: Vec<usize> = (0..all.len())
                .filter(|&i| {
                    all[i].zone == Some(zone) && all[i].scenery && !lines.contains(&all[i].kind)
                })
                .collect();
            let alone = mine
                .iter()
                .filter(|&&i| (0..all.len()).all(|j| j == i || d2(&all[i], &all[j]) > 9.0))
                .count();
            let share = alone as f64 / mine.len().max(1) as f64;
            (share > MAX).then(|| format!("{alone} of {} alone ({share:.2})", mine.len()))
        },
    );
}

/// The wind-laid kinds of one region lie downwind of rock, and do appear.
fn lee_family(zone: Zone, names: &[&str]) {
    let kinds = codes(names);
    let mut bad = Vec::new();
    let mut present = 0;
    for n in maps() {
        let all: Vec<Placed> = placed(n)
            .into_iter()
            .filter(|p| kinds.contains(&p.kind) && p.zone == Some(zone))
            .collect();
        present += usize::from(all.len() >= 3);
        let ok = all.iter().filter(|p| in_lee(&n.map, zone, p.tile)).count();
        let share = ok as f64 / all.len().max(1) as f64;
        if !all.is_empty() && share < 0.8 {
            bad.push(format!(
                "  seed {} {}: {ok} of {} {names:?} have rock upwind ({share:.2}, wanted >= 0.80)",
                n.seed,
                name_of(zone),
                all.len()
            ));
        }
    }
    if present < PRESENT_FLOOR {
        bad.push(format!(
            "  {names:?}: at least 3 on only {present} of {SEEDS} maps, wanted {PRESENT_FLOOR}"
        ));
    }
    report("lee", bad);
}
#[test]
fn snow_lies_in_the_lee_of_rock() {
    lee_family(
        Zone::Frost,
        &["frost.drift", "frost.snowbank", "frost.flurry"],
    );
}
#[test]
fn ash_lies_in_the_lee_of_rock() {
    lee_family(Zone::Fire, &["fire.ash", "fire.ashheap"]);
}

/// Tall things stand in groves: of all tall scenery of a region at least 90% has two more of its family within four tiles,
/// and three deals of four put tall scenery into the region at all (six maps of eight, as before).
///
/// Until 2026-12-24 every region of eight maps had to reach 70% in its one deal. Fire gets one to six tall things a deal, so
/// one that stands alone decided: 7 or 8 of 80 sets of eight maps failed, before and after a change alike. Measured over all
/// deals: 97% (Holy) to 100%. With the same things scattered 26% to 80% still stand so, more than the old limit in two regions.
#[test]
fn tall_things_stand_in_groves() {
    // A group is one leading kind and at most one accent kind: these pairs count as one family.
    let families: Vec<Vec<u8>> = [
        &["fire.spire", "fire.basalt"][..],
        &["sent.deadtree", "sent.stump"],
        &["plague.tree", "plague.bush"],
        &["plague.column", "plague.rubble"],
        &["frost.pine", "frost.pine2"],
        &["frost.spire"],
        &["holy.palm", "holy.shrub"],
        &["holy.pillar", "holy.paver"],
    ]
    .iter()
    .map(|f| codes(f))
    .collect();
    let (mut tall, mut grouped, mut present) = ([0usize; 5], [0usize; 5], [0usize; 5]);
    for n in deals() {
        let all = placed(n);
        let mut seen = [false; 5];
        for p in all.iter().filter(|p| p.scenery && p.tall) {
            let z = usize::from(p.zone.expect("scenery has a region").code() - 1);
            let family = families.iter().find(|f| f.contains(&p.kind));
            let near = all
                .iter()
                .filter(|q| {
                    d2(p, q) <= 16.0 && family.map_or(q.kind == p.kind, |f| f.contains(&q.kind))
                })
                .count();
            tall[z] += 1;
            // The thing itself is among them.
            grouped[z] += usize::from(near >= 3);
            seen[z] = true;
        }
        for z in 0..5 {
            present[z] += usize::from(seen[z]);
        }
    }
    println!("tall scenery by region {tall:?}, in a grove {grouped:?}, deals with any {present:?}");
    for zone in ZONES {
        let z = usize::from(zone.code() - 1);
        assert!(
            grouped[z] * 100 >= tall[z] * 90,
            "{}: {} of {} tall things in a grove (2 more of the family within 4 tiles), wanted 90%",
            name_of(zone),
            grouped[z],
            tall[z]
        );
        assert!(
            present[z] * 4 >= deals().len() * 3,
            "{}: tall scenery in only {} of {} deals",
            name_of(zone),
            present[z],
            deals().len()
        );
    }
}

#[test]
fn wet_plants_stay_at_the_water() {
    let kinds = codes(&["plague.reed", "plague.fern", "plague.sedge"]);
    let mut bad = Vec::new();
    let mut present = 0;
    for n in maps() {
        let wet: Vec<Placed> = placed(n)
            .into_iter()
            .filter(|p| p.scenery && kinds.contains(&p.kind))
            .collect();
        present += usize::from(wet.len() >= 3);
        let ok = wet
            .iter()
            .filter(|p| within(&n.map, p.tile, 2, |j| bog(&n.map, j)))
            .count();
        let share = ok as f64 / wet.len().max(1) as f64;
        if !wet.is_empty() && share < 0.9 {
            bad.push(format!(
                "  seed {} plague: {ok} of {} reeds, ferns and sedge within 2 of bog ({share:.2}, wanted >= 0.90)",
                n.seed,
                wet.len()
            ));
        }
    }
    if present < PRESENT_FLOOR {
        bad.push(format!(
            "  wet plants: at least 3 on only {present} of {SEEDS} maps"
        ));
    }
    report("wet edge", bad);
}

/// Tall kinds never stand in bog or on ice.
#[test]
fn no_tree_stands_on_bog_or_ice() {
    every_region("tall on bog or ice", |n, all, zone| {
        all.iter()
            .find(|p| {
                p.zone == Some(zone) && p.tall && (bog(&n.map, p.tile) || ice(&n.map, p.tile))
            })
            .map(|p| format!("kind {} at ({:.0}, {:.0})", p.kind, p.x, p.y))
    });
}

#[test]
fn the_count_stays_near_todays() {
    let mut bad = Vec::new();
    for n in maps() {
        let ratio = n.out.props.len() as f64 / n.base.props.len() as f64;
        if !(0.6..=1.1).contains(&ratio) || n.out.props.len() > MAX_PROPS {
            bad.push(format!(
                "  seed {}: {} props against {} today ({ratio:.2}, wanted 0.60 to 1.10)",
                n.seed,
                n.out.props.len(),
                n.base.props.len()
            ));
        }
    }
    report("prop count", bad);
}

/// GUARD: the mask of `dress` holds, one rule-placed prop per tile, wire fields unchanged.
#[test]
fn keep_clear_and_the_wire_shape_hold() {
    let mut bad = Vec::new();
    for n in maps() {
        let clear = required_clear(&n.map, rules());
        let mut taken = vec![false; n.map.tiles.len()];
        for p in placed(n) {
            if clear[p.tile] || taken[p.tile] {
                bad.push(format!(
                    "  seed {}: kind {} on a kept-clear or taken tile ({:.0}, {:.0})",
                    n.seed, p.kind, p.x, p.y
                ));
            }
            taken[p.tile] = true;
        }
        for p in &n.out.props {
            let known = rules().kinds.iter().any(|k| k.code == p.kind);
            let flags = if rules().is_tall(p.kind) {
                FLAG_TALL
            } else {
                0
            };
            if !known || p.variant > 3 || p.flags != flags {
                bad.push(format!("  seed {}: bad wire fields {p:?}", n.seed));
            }
        }
    }
    report("keep clear", bad);
}

/// A tall prop keeps 3 tiles from every camp disc and from every tile of a camp-to-gate corridor.
#[test]
fn tall_things_keep_off_camps_and_routes() {
    let mut bad = Vec::new();
    for n in maps() {
        let corridor = tall_corridor(&n.map, rules());
        for p in placed(n).into_iter().filter(|p| p.tall) {
            let w = n.map.w as usize;
            let (cx, cy) = (
                (p.tile % w) as f64 * 32.0 + 16.0,
                (p.tile / w) as f64 * 32.0 + 16.0,
            );
            let camp = n.map.camps.iter().any(|c| {
                (cx - c.x) * (cx - c.x) + (cy - c.y) * (cy - c.y) < (c.r + 96.0) * (c.r + 96.0)
            });
            let route = (-2i64..=2).any(|dy| {
                (-2i64..=2).any(|dx| {
                    dx * dx + dy * dy < 9
                        && offset(&n.map, p.tile, dx, dy).is_some_and(|j| corridor[j])
                })
            });
            if camp || route {
                bad.push(format!(
                    "  seed {}: tall kind {} at ({:.0}, {:.0}) within 3 of {}",
                    n.seed,
                    p.kind,
                    p.x,
                    p.y,
                    if camp { "a camp" } else { "a route" }
                ));
            }
        }
    }
    let shown = bad.len().min(12);
    assert!(
        bad.is_empty(),
        "tall keep-off: {} failure(s), first {shown}\n{}",
        bad.len(),
        bad[..shown].join("\n")
    );
}

/// Scenery on the first plain floor tile beside lava, ember, bog or ice is flat, so the harmful edge stays readable.
#[test]
fn only_flat_things_lie_at_a_harmful_edge() {
    let flat = codes(&[
        "fire.ash",
        "fire.ashheap",
        "fire.crust",
        "fire.vent",
        "sent.deadgrass",
        "plague.reed",
        "plague.sedge",
        "plague.fern",
        "plague.mushroom",
        "plague.root",
        "plague.fungus",
        "frost.drift",
        "frost.snowbank",
        "frost.flurry",
        "frost.shards",
        "frost.shelf",
        "holy.grass",
        "holy.flowers",
        "holy.turf",
        "holy.paver",
    ]);
    every_region("standing things at a harmful edge", |n, all, zone| {
        let count = all
            .iter()
            .filter(|p| {
                p.zone == Some(zone)
                    && p.scenery
                    && !flat.contains(&p.kind)
                    && n.map.terrain[p.tile] == 0
                    && within(&n.map, p.tile, 1, |j| hazard(&n.map, j))
            })
            .count();
        (count > 0).then(|| format!("{count} prop(s)"))
    });
}

/// GUARD: ground variants are those of `dress`, and every core and near band landmark ring prop is untouched.
#[test]
fn landmark_rings_and_ground_stay_as_they_are() {
    let key = |p: &DressProp| (p.kind, p.x, p.y, p.variant, p.flags);
    for n in maps() {
        assert!(
            n.out.ground_variants == n.base.ground_variants,
            "seed {}: ground variants changed",
            n.seed
        );
        let mut new: Vec<_> = n.out.props.iter().map(key).collect();
        new.sort_unstable();
        let mut checked = 0;
        for p in n.base.props.iter().filter(|p| p.flags & FLAG_LEGACY == 0) {
            let tile = idx(&n.map, p.x as usize / 32, p.y as usize / 32);
            let Some(zone) = ZONES
                .iter()
                .copied()
                .find(|z| z.code() == n.map.region_grid[tile])
            else {
                continue;
            };
            let band = band_at(&n.map, zone, tile);
            if !matches!(band, Band::Core | Band::Near) {
                continue;
            }
            let landmark = rules().zone(zone).and_then(|z| z.landmark.as_ref());
            let ring_kind = landmark.is_some_and(|l| {
                l.rings.iter().any(|r| {
                    matches!(r.band, Band::Core | Band::Near)
                        && r.props.iter().any(|q| q.kind == p.kind)
                })
            });
            if !ring_kind {
                continue;
            }
            checked += 1;
            assert!(
                new.binary_search(&key(p)).is_ok(),
                "seed {}: landmark ring prop {p:?} moved or vanished",
                n.seed
            );
        }
        assert!(checked > 100, "seed {}: only {checked} ring props", n.seed);
    }
}

/// GUARD: the same map gives the same bytes.
#[test]
fn dressing_a_natural_map_is_deterministic() {
    for n in maps() {
        let again = dress_natural(&n.map, n.hash, rules());
        assert_eq!(bytes(&again), bytes(&n.out), "seed {}", n.seed);
    }
}
