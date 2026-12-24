//! P-MAP-ACCEPT-1 oracle: `acceptance::judge` names everything that is wrong with a finished map
//! (docs/backlog/packets/P-MAP-ACCEPT-1.md). Faults are made by hand on live natural maps chosen by what holds on them, so
//! the tests outlive a generator change; the dials are asked on bare ground.
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, MapExport, TilePt, TileRect, Zone, ZoneAnchor};
use rh_sim::mapgen::acceptance::{
    dial_marks, dial_marks_by, judge, limits, pointers, Problem, Report, Rule,
};
use rh_sim::mapgen::{certify, coliseum, map_hash, pipeline};
use rh_sim::quests::board::map_admission;
use rh_sim::Secrets;
use std::sync::OnceLock;
#[path = "support/natural_shape.rs"]
mod shape;

const SEEDS: u32 = 16;
const W: usize = 160;
const BOG: u8 = 5;
const ICE: u8 = 6;

fn export(map: GameMapData) -> MapExport {
    MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&map_hash::map_hash(&map), 16).unwrap(),
        map,
    }
}

/// The natural maps of seeds 1 to `SEEDS`, each with its report; round the round arena on even seeds, as new maps are made,
/// and round the older one on odd seeds, as in the maps saved before.
fn maps() -> &'static [(MapExport, Report)] {
    static MAPS: OnceLock<Vec<(MapExport, Report)>> = OnceLock::new();
    MAPS.get_or_init(|| {
        std::thread::scope(|s| {
            let hands: Vec<_> = (0..4)
                .map(|hand| {
                    s.spawn(move || {
                        let layouts = [coliseum::round_layout(), coliseum::grand_layout()];
                        let options = pipeline::Options {
                            decor: false,
                            signature: true,
                            ..Default::default()
                        };
                        (1..=SEEDS)
                            .filter(|n| n % 4 == hand)
                            .map(|n| {
                                let fixed = &layouts[(n % 2) as usize];
                                let natural =
                                    pipeline::Pipeline::new(fixed).with_natural_geography();
                                let map = natural.certified_styled(n.into(), options).unwrap();
                                let map = export(map.expect("a certified map"));
                                let report = judge(&map);
                                (map, report)
                            })
                            .collect::<Vec<_>>()
                    })
                })
                .collect();
            let mut all: Vec<_> = hands.into_iter().flat_map(|h| h.join().unwrap()).collect();
            all.sort_by_key(|(m, _)| m.map.seed);
            all
        })
    })
}

/// The first map on which `rule` holds.
fn with(rule: Rule) -> (GameMapData, Report) {
    let (map, report) = maps()
        .iter()
        .find(|(_, r)| r.holds(rule))
        .unwrap_or_else(|| panic!("{rule:?} holds on none of {SEEDS} seeds"));
    (map.map.clone(), report.clone())
}

fn names(report: &Report) -> Vec<&str> {
    report.problems.iter().map(|p| p.name.as_str()).collect()
}

#[track_caller]
fn named<'a>(report: &'a Report, rule: Rule, name: &str) -> &'a Problem {
    let found = report.problems.iter().find(|p| p.name == name);
    let p = found.unwrap_or_else(|| panic!("{name} is not among {:?}", names(report)));
    assert_eq!(p.rule, rule, "{name}");
    assert!(!p.what.is_empty(), "{name} says nothing");
    p
}

fn tile(x: f64, y: f64) -> usize {
    (y / 32.0) as usize * W + (x / 32.0) as usize
}

fn at(p: &TilePt) -> usize {
    p.y as usize * W + p.x as usize
}

/// The starts whose walk natural rock makes more than 1080 permille of what it was, by the measure the generator is held
/// to (`world_natural_formations.rs`).
fn walks_round(m: &GameMapData) -> Vec<usize> {
    let starts = m.spawn_pool.iter().map(|s| tile(s.x, s.y));
    let walks = shape::stretch(m);
    let mut long: Vec<usize> = starts
        .zip(walks)
        .filter(|&(_, s)| s > 1080)
        .map(|(t, _)| t)
        .collect();
    long.sort_unstable();
    long
}

/// What the generator lets through keeps every promise of the generator and loads; the measures are taken; a report is
/// empty exactly when it accepts.
#[test]
fn what_the_generator_makes_keeps_its_promises() {
    for (map, r) in maps() {
        let seed = map.map.seed;
        assert!(r.holds(Rule::Loads), "seed {seed}: {:?}", r.problems);
        assert!(r.holds(Rule::Generator), "seed {seed}: {:?}", r.problems);
        assert_eq!(r.accepted(), r.problems.is_empty());
        assert!(r.lava_way.is_some_and(|n| n > 0), "seed {seed}: no walk");
        assert!(
            r.borders.longest > 0 && r.borders.share() > 0.0,
            "seed {seed}: no border measured"
        );
        assert_eq!(
            r.holds(Rule::LavaWay),
            r.lava_way.is_some_and(|n| n <= limits().lava_way)
        );
        assert_eq!(
            r.holds(Rule::Borders),
            r.borders.share() <= limits().straight_share
                && r.borders.longest <= limits().straight_run,
            "seed {seed}"
        );
        // A problem that a few tiles make has its tiles; the order is the order of the rules.
        assert!(r.problems.is_sorted_by_key(|p| p.rule), "{:?}", names(r));
        assert_eq!(
            r.touchable(),
            !r.accepted() && r.problems.iter().all(Problem::small)
        );
    }
    let limit = limits();
    assert_eq!((limit.lava_way, limit.straight_run), (50, 16));
    assert_eq!(limit.straight_share, 42.0);
}

/// The Frost lake rule is `style_rime`'s own.
#[test]
fn the_lake_rule_is_the_generators_measure() {
    use rh_sim::mapgen::landmarks::signature::frame::LandmarkFrame;
    use rh_sim::mapgen::style_rime::{dry_way_holds, mouth_lake_holds, second_lake_holds};
    let mut broken = 0;
    for (map, r) in maps() {
        let m = &map.map;
        let frost = m.anchors.iter().find(|a| a.zone == Zone::Frost).unwrap();
        let frame = LandmarkFrame {
            anchor: frost.clone(),
            landing: None,
            marks: Vec::new(),
            features: Vec::new(),
            cells: Vec::new(),
        };
        let has = |names_: &[&str]| names(r).iter().any(|n| names_.contains(n));
        let mouth = ["lake-size", "lake-gap", "lake-line"];
        assert_eq!(has(&mouth), !mouth_lake_holds(m, &frame), "seed {}", m.seed);
        assert_eq!(has(&["lake-way"]), !dry_way_holds(m, &frame));
        assert_eq!(has(&["lake-second"]), !second_lake_holds(m, &frame));
        broken += usize::from(!r.holds(Rule::FrostLake));
    }
    // On this base nearly every map breaks it; the generator packet for the lake turns that round.
    println!("{broken} of {SEEDS} maps break the lake rule");
}

/// Every board a room can draw: a map the rule passes takes the 64 seeds; where one of them is refused, the rule says so
/// and names the quest.
#[test]
fn a_map_that_passes_takes_every_board() {
    let takes = |map: &MapExport, k: u64| {
        let arena = map.clone().validate().unwrap().into_arena().unwrap();
        match map_admission::needs_repair(&arena, Secrets::from_seed(k)) {
            Ok(false) => true,
            Ok(true) => map_admission::prepare(map.clone(), Secrets::from_seed(k)).is_ok(),
            Err(_) => false,
        }
    };
    let (mut good, mut bad) = (0, 0);
    for (map, r) in maps() {
        let seed = map.map.seed;
        if r.holds(Rule::Quests) {
            good += 1;
            if good <= 3 {
                let refused = (0..64).find(|&k| !takes(map, k));
                assert_eq!(refused, None, "seed {seed} passes and refuses a board");
            }
        } else {
            bad += 1;
            let refused = (0..64).find(|&k| !takes(map, k));
            assert!(refused.is_some(), "seed {seed}: {:?}", names(r));
            let quest = |p: &&Problem| p.rule == Rule::Quests && p.name.starts_with("quest-");
            assert!(
                r.problems.iter().any(|p| quest(&p)),
                "seed {seed}: no quest is named in {:?}",
                names(r)
            );
        }
    }
    assert!(good >= 2, "only {good} of {SEEDS} maps pass, {bad} do not");
    // A quest whose places are gone is named, whatever else is wrong. Barrow Run asks for two open mounds.
    let (mut map, _) = with(Rule::Quests);
    for f in &mut map.features {
        if f.kind == FeatureKind::Barrow {
            f.p[1] = 1;
        }
    }
    let r = judge(&export(map));
    named(&r, Rule::Quests, "quest-BarrowRun");
    assert!(!r.accepted() && !r.touchable());
}

/// The hole in today's touch-up checks: the ways from the starts are judged on the finished map.
#[test]
fn a_start_whose_way_got_worse_is_named_with_its_tile() {
    let (map, _) = with(Rule::Generator);
    let start = map.spawn_pool[0];
    let from = tile(start.x, start.y);
    // Bog all round a start: whichever way it leaves, it wades through more than 8 tiles.
    let mut wet = map.clone();
    let (x0, y0) = ((from % W) as i32, (from / W) as i32);
    for y in y0 - 14..=y0 + 14 {
        for x in x0 - 14..=x0 + 14 {
            let on = (1..W as i32 - 1).contains(&x) && (1..W as i32 - 1).contains(&y);
            let i = (y * W as i32 + x) as usize;
            if on && wet.tiles[i] == TILE_FLOOR && wet.region_grid[i] <= 5 {
                wet.terrain[i] = BOG;
            }
        }
    }
    let r = judge(&export(wet));
    let all: Vec<&Problem> = r
        .problems
        .iter()
        .filter(|p| p.name == "spawn-walks")
        .collect();
    assert!(!all.is_empty(), "{:?}", names(&r));
    assert!(all.iter().all(|p| p.rule == Rule::Generator));
    assert!(
        all.iter().any(|p| p.tiles.iter().any(|t| at(t) == from)),
        "the start at {x0},{y0} is not named: {all:?}"
    );
    // A start walled in has no way at all.
    let mut shut = map;
    for d in [1, W] {
        for i in [from - d, from + d] {
            shut.tiles[i] = TILE_WALL;
            shut.terrain[i] = 0;
        }
    }
    let r = judge(&export(shut));
    let p = named(&r, Rule::Generator, "spawn-walks");
    assert!(p.tiles.iter().any(|t| at(t) == from), "{p:?}");
}

/// The generator's gates one by one, all of them together: nothing stops at the first fault.
#[test]
fn every_fault_is_listed_not_only_the_first() {
    let (mut map, _) = with(Rule::Generator);
    // A tile of the tree's trunk turns to floor.
    let tree = map
        .features
        .iter()
        .position(|f| f.kind == FeatureKind::BogTree)
        .expect("the tree");
    let trunk = (0..W * W)
        .find(|&i| usize::from(map.feature_grid[i]) == tree + 1 && map.tiles[i] == TILE_WALL)
        .unwrap();
    map.tiles[trunk] = TILE_FLOOR;
    // A pool nobody owns, on open ground.
    let pool = (0..W * W)
        .find(|&i| {
            [0, 1, W, W + 1].iter().all(|d| {
                map.tiles[i + d] == TILE_FLOOR
                    && map.terrain[i + d] == 0
                    && map.feature_grid[i + d] == 0
                    && map.region_grid[i + d] == Zone::Holy.code()
            })
        })
        .unwrap();
    for d in [0, 1, W, W + 1] {
        map.terrain[pool + d] = BOG;
    }
    let map = export(map);
    let strict = certify::Options {
        styled: true,
        zone: true,
        strict: certify::Strict::All,
    };
    let failures = certify::certify(&map.map, &strict).unwrap().failures;
    assert!(!failures.is_empty());
    let r = judge(&map);
    named(&r, Rule::Generator, "signature-intact");
    for f in failures {
        named(&r, Rule::Generator, f.rule);
    }
    // What was not good enough before is still told beside it.
    let before = &maps().iter().find(|(m, _)| m.map.seed == map.map.seed);
    let soft = |p: &&Problem| !p.rule.must_hold();
    for p in before.unwrap().1.problems.iter().filter(soft) {
        assert!(names(&r).contains(&p.name.as_str()), "{} is lost", p.name);
    }
}

/// A map that does not load says so and nothing breaks.
#[test]
fn a_broken_file_is_a_problem_not_a_crash() {
    let mut map = maps()[0].0.clone();
    map.map.terrain.pop();
    let r = judge(&map);
    assert!(!r.accepted() && !r.touchable() && !r.holds(Rule::Loads));
    let mut map = maps()[0].0.clone();
    map.map.spawn_pool.clear();
    assert!(!judge(&map).accepted());
}

/// Ice melted off the lake and a straight border drawn by hand: each is named with the tiles that are the trouble.
#[test]
fn small_faults_name_their_tiles() {
    // Two regions meet along a straight line of 24 tiles.
    let (map, before) = with(Rule::Borders);
    let (x, y) = (3..W - 30)
        .flat_map(|y| (3..W - 30).map(move |x| (x, y)))
        .find(|&(x, y)| {
            (y - 2..y + 6)
                .all(|y| (x - 2..x + 26).all(|x| map.region_grid[y * W + x] == Zone::Holy.code()))
        })
        .expect("Holy ground 28 by 8");
    let mut ruled = map;
    for y in y..y + 4 {
        for x in x..x + 24 {
            ruled.region_grid[y * W + x] = Zone::Fire.code();
        }
    }
    let r = judge(&export(ruled));
    assert!(before.borders.longest <= 16);
    assert_eq!(r.borders.longest, 24);
    let p = named(&r, Rule::Borders, "border-run");
    assert!(p.small() && p.tiles.len() == 24, "{p:?}");
    let beside = |t: &TilePt| {
        let (tx, ty) = (t.x as usize, t.y as usize);
        (x..x + 24).contains(&tx) && [y - 1, y, y + 3, y + 4].contains(&ty)
    };
    assert!(p.tiles.iter().all(beside), "{p:?}");

    // All ice gone: no lake.
    let mut dry = maps()[0].0.map.clone();
    let cave = dry
        .features
        .iter()
        .position(|f| f.kind == FeatureKind::Cave);
    for i in 0..W * W {
        if dry.terrain[i] == ICE && Some(usize::from(dry.feature_grid[i])) != cave.map(|k| k + 1) {
            dry.terrain[i] = 0;
        }
    }
    let r = judge(&export(dry));
    assert!(!named(&r, Rule::FrostLake, "lake-size").small());
}

/// Of the generator 1080 permille is a rate: it breaks it on two maps in a hundred. A saved map keeps it for every start.
#[test]
fn rock_that_makes_a_start_walk_round_is_named() {
    assert_eq!(limits().rock_way, 1080);
    let named_starts = |r: &Report| -> Vec<usize> {
        let mut tiles: Vec<usize> = r
            .problems
            .iter()
            .filter(|p| p.rule == Rule::RockWay)
            .map(|p| {
                assert!(p.name == "rock-way" && p.small(), "{p}");
                at(&p.tiles[0])
            })
            .collect();
        tiles.sort_unstable();
        tiles
    };
    for (map, r) in maps() {
        let m = &map.map;
        let longest = shape::stretch(m).into_iter().max().unwrap();
        assert_eq!(r.rock_way, Some(longest as u32), "seed {}", m.seed);
        assert_eq!(named_starts(r), walks_round(m), "seed {}", m.seed);
    }

    // A ridge across the way of a start, longer until some start walks round it.
    let (whole, _) = with(Rule::RockWay);
    let rock = 1 + whole
        .features
        .iter()
        .position(|f| f.kind == FeatureKind::Infill)
        .expect("natural rock");
    let open = |m: &GameMapData| {
        let mut seen = vec![false; W * W];
        let inside = m.coliseum.inside();
        let mut left = vec![tile(inside.x, inside.y)];
        while let Some(t) = left.pop() {
            if m.tiles[t] == TILE_FLOOR && !std::mem::replace(&mut seen[t], true) {
                left.extend([t - 1, t + 1, t - W, t + W]);
            }
        }
        m.spawn_pool.iter().all(|s| seen[tile(s.x, s.y)])
    };
    let ridge = |start: usize, half: i32| {
        let mut m = whole.clone();
        let (x, y) = ((start % W) as f64, (start / W) as f64);
        let (dx, dy) = (80.0 - x, 80.0 - y);
        let n = (dx * dx + dy * dy).sqrt();
        for k in -2 * half..=2 * half {
            let k = f64::from(k) / 2.0;
            for deep in [7.0, 7.7, 8.4] {
                let (a, b) = (x + (dx * deep - dy * k) / n, y + (dy * deep + dx * k) / n);
                let inside = (2.0..158.0).contains(&a) && (2.0..158.0).contains(&b);
                let t = if inside {
                    b.round() as usize * W + a.round() as usize
                } else {
                    0
                };
                if m.tiles[t] == TILE_FLOOR && m.terrain[t] == 0 && m.feature_grid[t] == 0 {
                    m.tiles[t] = TILE_WALL;
                    m.feature_grid[t] = rock as u8;
                }
            }
        }
        m
    };
    let map = whole
        .spawn_pool
        .iter()
        .flat_map(|s| (4..24).step_by(2).map(move |half| (tile(s.x, s.y), half)))
        .map(|(start, half)| ridge(start, half))
        .find(|m| open(m) && !walks_round(m).is_empty())
        .expect("a ridge that a start walks round");
    let long = walks_round(&map);
    let r = judge(&export(map));
    assert_eq!(named_starts(&r), long);
    assert!(!r.accepted() && r.rock_way.is_some_and(|n| n > 1080));
}

/// The walk round the lava is measured on the finished map: rock that shuts one side of a flow is seen.
#[test]
fn a_bank_of_lava_that_is_cut_off_is_named() {
    let (mut map, before) = with(Rule::LavaWay);
    let flow = |map: &GameMapData, i: usize| {
        let k = usize::from(map.feature_grid[i]);
        map.tiles[i] == TILE_LOW
            && k > 0
            && matches!(
                map.features[k - 1].kind,
                FeatureKind::LavaStream | FeatureKind::LavaPool
            )
    };
    let floor = |map: &GameMapData, i: usize| map.tiles[i] == TILE_FLOOR;
    // A floor tile on one bank of a flow, open floor on the other.
    let bank = (W..W * (W - 9))
        .find(|&i| {
            let wide = (1..=6).take_while(|n| flow(&map, i + n * W)).count();
            floor(&map, i) && wide > 0 && wide < 6 && floor(&map, i + (wide + 1) * W)
        })
        .expect("a flow with floor on both banks");
    for i in [bank - W, bank - 1, bank + 1] {
        if floor(&map, i) {
            map.tiles[i] = TILE_WALL;
            map.terrain[i] = 0;
        }
    }
    let r = judge(&export(map));
    assert!(before.lava_way.is_some_and(|n| n <= 50), "{before:?}");
    assert_eq!(r.lava_way, None);
    named(&r, Rule::LavaWay, "lava-way");
}

// ---------------------------------------------------------------------------------------------------------------------
// Dials.
// ---------------------------------------------------------------------------------------------------------------------

/// The front's index in sixteen directions, east first, then clockwise as the map is drawn.
const EAST: u8 = 0;
const SOUTH: u8 = 4;
const WEST: u8 = 8;
const NORTH: u8 = 12;

/// Where each landmark's mark lies, in tiles east and south of the middle of its box, by the way it faces; the free tiles
/// round it; how far off it may lie when something stands there.
type Dial = (Zone, u8, (f64, f64), i32, f64);
const DIALS: [Dial; 16] = [
    (Zone::Fire, EAST, (11.196, 12.773), 1, 3.5),
    (Zone::Fire, SOUTH, (17.336, 2.291), 1, 4.5),
    (Zone::Fire, WEST, (17.336, 2.291), 1, 4.5),
    (Zone::Fire, NORTH, (17.336, 2.291), 1, 4.5),
    (Zone::Sentenced, EAST, (20.0, 8.0), 3, 1.0),
    (Zone::Sentenced, SOUTH, (24.0, 4.0), 3, 1.0),
    (Zone::Sentenced, WEST, (20.0, 8.0), 3, 1.0),
    (Zone::Sentenced, NORTH, (24.0, 4.0), 3, 1.0),
    (Zone::Plague, EAST, (-12.888, 14.556), 1, 0.0),
    (Zone::Plague, SOUTH, (-12.888, 14.556), 1, 0.0),
    (Zone::Plague, WEST, (-12.888, 14.556), 1, 0.0),
    (Zone::Plague, NORTH, (-12.888, 14.556), 1, 0.0),
    (Zone::Frost, EAST, (12.324, 20.774), 1, 3.5),
    (Zone::Frost, SOUTH, (12.324, 20.774), 1, 3.5),
    (Zone::Frost, WEST, (12.324, 20.774), 1, 3.5),
    (Zone::Frost, NORTH, (19.760, 7.714), 1, 3.5),
];

/// Bare floor of one region with one landmark's anchor, its box `side` tiles wide.
fn bare(zone: Zone, front: u8, side: u32) -> GameMapData {
    let mut map = maps()[0].0.map.clone();
    let n = W * W;
    map.tiles = vec![TILE_FLOOR; n];
    map.terrain = vec![0; n];
    map.region_grid = vec![zone.code(); n];
    map.feature_grid = vec![0; n];
    map.features.clear();
    let old = map.anchors.iter().find(|a| a.zone == zone).unwrap().clone();
    map.anchors = vec![ZoneAnchor {
        front,
        footprint: TileRect {
            x: 10,
            y: 11,
            w: side,
            h: side,
        },
        entrance: Vec::new(),
        ..old
    }];
    map
}

fn end(side: u32, (x, y): (f64, f64)) -> (i32, i32) {
    let half = f64::from(side) / 2.0;
    (
        (10.0 + half + x).floor() as i32,
        (11.0 + half + y).floor() as i32,
    )
}

/// The mark lies where the table says, measured from the middle of the box the map gives. When something stands there it
/// gives way as far as it may; when nothing is free the tiles in the way are named; ground of another region is no small
/// matter.
#[test]
fn a_dials_mark_finds_its_ground_whichever_way_the_landmark_faces() {
    for (zone, front, place, margin, off) in DIALS {
        let say = format!("{} facing {front}", zone.as_str());
        let name = format!("dial-{}", zone.as_str());
        for side in [29, 37] {
            let (marks, problems) = dial_marks(&bare(zone, front, side));
            assert_eq!(problems, Vec::new(), "{say}");
            let [mark] = marks[..] else {
                panic!("{say}: {marks:?} instead of one mark");
            };
            assert_eq!(
                ((mark.tile.x, mark.tile.y), mark.margin, mark.zone),
                (end(side, place), margin, zone),
                "{say}, box of {side}"
            );
        }
        // A rock at the far corner of the place: one step off clears it.
        let mut map = bare(zone, front, 29);
        let (x, y) = end(29, place);
        let rock = (y + margin) as usize * W + (x + margin) as usize;
        map.tiles[rock] = TILE_WALL;
        let (marks, problems) = dial_marks(&map);
        if off > 0.0 {
            assert_eq!(problems, Vec::new(), "{say}");
            let t = marks[0].tile;
            let far = (t.x - x).abs().max((t.y - y).abs());
            assert!((1..=off as i32 + 1).contains(&far), "{say}: {t:?}");
            let gone = (x + margin - t.x).max(y + margin - t.y);
            assert!(gone > margin, "{say}: a rock lies within {margin} of {t:?}");
        } else {
            assert!(marks.is_empty(), "{say}: {marks:?}");
            let named: Vec<usize> = problems[0].tiles.iter().map(at).collect();
            assert_eq!((&*problems[0].name, named), (&*name, vec![rock]), "{say}");
            assert!(problems[0].small());
        }
        // Rock everywhere.
        let mut map = bare(zone, front, 29);
        map.tiles.fill(TILE_WALL);
        let (marks, problems) = dial_marks(&map);
        assert_eq!(marks, Vec::new(), "{say}");
        let [p] = &problems[..] else {
            panic!("{say}: {problems:?}");
        };
        assert_eq!((p.rule, &*p.name), (Rule::Dials, &*name));
        let most = (2 * margin + 1).pow(2) as usize;
        assert!(p.small() && p.tiles.len() == most, "{say}: {p:?}");
        // Another region's ground.
        let mut map = bare(zone, front, 29);
        map.region_grid.fill(Zone::Holy.code());
        let (marks, problems) = dial_marks(&map);
        assert!(marks.is_empty() && problems.len() == 1, "{say}");
        assert!(!problems[0].small(), "{say}: {problems:?}");
    }
}

/// A church so near the map's edge that the mark's place reaches over it is named for that, with the side and the number
/// of tiles that are missing: moving the church is what helps.
#[test]
fn a_landmark_too_near_the_edge_is_named_for_that() {
    let mut map = bare(Zone::Sentenced, WEST, 29);
    // The place reaches to 23.5 tiles east of the middle: with the middle at 139.5, 3 tiles over the edge at 160.
    map.anchors[0].footprint.x = 125;
    let (marks, problems) = dial_marks(&map);
    assert!(marks.is_empty() && problems.len() == 1, "{problems:?}");
    let p = &problems[0];
    assert_eq!((p.rule, &*p.name), (Rule::Dials, "dial-sentenced-edge"));
    assert!(
        !p.small() && p.what.contains("east") && p.what.contains('3'),
        "{p:?}"
    );
    // One tile over is what the step allows for.
    map.anchors[0].footprint.x = 123;
    let (marks, problems) = dial_marks(&map);
    assert!(problems.is_empty(), "{problems:?}");
    assert_eq!(marks[0].tile.x, 156);
}

/// Which ways a landmark may face is a value of the table, open for all four today; a way it leaves out is refused by its
/// own name and no ground helps. The temple asks for no ground. Lava, healing light and the arena are no ground.
#[test]
fn the_ways_a_landmark_may_face_and_what_is_no_ground() {
    let mut table = pointers();
    assert_eq!(table.len(), 5, "one entry for each landmark");
    for p in &mut table {
        for (front, way) in [
            (EAST, (1, 0)),
            (SOUTH, (0, 1)),
            (WEST, (-1, 0)),
            (NORTH, (0, -1)),
        ] {
            assert!(p.faces.contains(&way), "{:?} may not face {way:?}", p.zone);
            let (_, problems) = dial_marks(&bare(p.zone, front, 29));
            assert_eq!(problems, Vec::new(), "{:?} facing {front}", p.zone);
        }
        p.faces = &[(1, 0), (0, 1), (0, -1)];
    }
    for p in &table {
        let name = format!("front-{}", p.zone.as_str());
        let (marks, problems) = dial_marks_by(&bare(p.zone, WEST, 29), &table);
        assert!(marks.is_empty() && problems.len() == 1, "{problems:?}");
        assert_eq!(
            (problems[0].rule, &*problems[0].name),
            (Rule::Dials, &*name)
        );
        assert!(!problems[0].small());
        assert!(dial_marks_by(&bare(p.zone, SOUTH, 29), &table).1.is_empty());
    }
    for front in [EAST, SOUTH, WEST, NORTH] {
        assert_eq!(dial_marks(&bare(Zone::Holy, front, 37)), (vec![], vec![]));
    }
    let light = 7;
    for (tile, terrain) in [(TILE_LOW, 1), (TILE_FLOOR, light)] {
        let mut map = bare(Zone::Plague, SOUTH, 29);
        map.tiles.fill(tile);
        map.terrain.fill(terrain);
        assert!(dial_marks(&map).0.is_empty(), "terrain {terrain}");
    }
    for terrain in [4, BOG, ICE] {
        let mut map = bare(Zone::Plague, SOUTH, 29);
        map.terrain.fill(terrain);
        assert_eq!(dial_marks(&map).0.len(), 1, "terrain {terrain}");
    }
    // The church's mark needs its whole place in its own region, the others only the mark's own tile.
    for (zone, place, lies) in [
        (Zone::Sentenced, (24.0, 4.0), 0),
        (Zone::Plague, (-12.888, 14.556), 1),
    ] {
        let mut map = bare(zone, SOUTH, 29);
        let (x, _) = end(29, place);
        for i in 0..W * W {
            if (i % W) as i32 != x {
                map.region_grid[i] = Zone::Holy.code();
            }
        }
        assert_eq!(dial_marks(&map).0.len(), lies, "{zone:?}");
    }
    let mut map = bare(Zone::Plague, SOUTH, 29);
    map.coliseum.rect = TileRect {
        x: 1,
        y: 1,
        w: 100,
        h: 100,
    };
    assert!(dial_marks(&map).0.is_empty(), "a mark in the arena");
}

/// On real maps the report's marks are `dial_marks`' and each lies on open ground of its region; some maps have all.
#[test]
fn the_report_holds_the_dials_of_real_maps() {
    let mut marked = 0;
    for (map, r) in maps() {
        let (marks, problems) = dial_marks(&map.map);
        assert_eq!(marks, r.dials);
        let told: Vec<_> = r
            .problems
            .iter()
            .filter(|p| p.rule == Rule::Dials)
            .collect();
        assert_eq!(told, problems.iter().collect::<Vec<_>>());
        // Four landmarks ask for ground; each has its mark or its problem.
        assert_eq!(marks.len() + problems.len(), 4, "seed {}", map.map.seed);
        for m in &marks {
            assert_eq!(map.map.region_grid[at(&m.tile)], m.zone.code());
            assert_eq!(map.map.tiles[at(&m.tile)], TILE_FLOOR);
        }
        marked += marks.len();
    }
    assert!(
        marked >= SEEDS as usize * 2,
        "{marked} marks on {SEEDS} maps"
    );
}
