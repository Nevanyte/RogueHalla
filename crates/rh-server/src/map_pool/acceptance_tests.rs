//! P-MAP-ACCEPT-1 oracle: touch-ups, the candidate table and the saved maps ask the shared judgement
//! (docs/backlog/packets/P-MAP-ACCEPT-1.md). Tiles are chosen from the live maps, so a generator change moves them.
use super::atlas::{content_hash, Atlas};
use super::touch::{check, TouchUp};
use super::{review, NaturalMaker};
use rh_sim::map::{TILE_FLOOR, TILE_WALL};
use rh_sim::mapdata::{GameMapData, MapExport};
use rh_sim::mapgen::acceptance::{self, dial_marks, Rule};
use rh_sim::mapgen::map_hash;

const BOG: u8 = 5;

fn live(seed: u32) -> MapExport {
    NaturalMaker.export(seed).unwrap().unwrap()
}

fn rehash(mut map: MapExport) -> MapExport {
    map.legacy_map_hash_u32 = u32::from_str_radix(&map_hash::map_hash(&map.map), 16).unwrap();
    map
}

fn apply(map: &MapExport, change: &str) -> Result<MapExport, String> {
    let hash = content_hash(map).unwrap();
    TouchUp::parse(&format!("map {} {}\n{change}\n", map.map.seed, &hash[..16]))?.apply(map)
}

/// The first seed from `first` whose map breaks no rule that must hold: what a touch-up may start from.
fn playable(first: u32) -> MapExport {
    (first..first + 24)
        .map(live)
        .find(|m| check(m).is_empty())
        .expect("a playable map among 24 seeds")
}

/// The hole of the kept-by-hand copy: a start whose way crosses too much hazard passed `check`.
#[test]
fn a_touched_map_is_asked_about_the_ways_from_its_starts() {
    let map = playable(1);
    let w = map.map.w as usize;
    let start = &map.map.spawn_pool[0];
    let (x0, y0) = ((start.x / 32.0) as usize, (start.y / 32.0) as usize);
    let mut wet = map.clone();
    for y in y0.saturating_sub(14).max(1)..=(y0 + 14).min(w - 2) {
        for x in x0.saturating_sub(14).max(1)..=(x0 + 14).min(w - 2) {
            if wet.map.tiles[y * w + x] == TILE_FLOOR {
                wet.map.terrain[y * w + x] = BOG;
            }
        }
    }
    let failed = check(&rehash(wet));
    assert!(failed.iter().any(|f| f == "spawn-walks"), "{failed:?}");
}

/// `check` is the shared answer's hard part, by name, and the tool's answer adds only what the server asks.
#[test]
fn check_and_the_tool_give_the_shared_answer() {
    let mut told = 0;
    for seed in 1..=6 {
        let map = live(seed);
        let report = review::judge(&map);
        // The server adds what only it can ask: whether the map can be sent, and its props.
        let mut shared = report.clone();
        shared.problems.retain(|p| p.rule != Rule::CalmGround);
        assert_eq!(shared, acceptance::judge(&map), "seed {seed}");
        let mut hard: Vec<&str> = report
            .problems
            .iter()
            .filter(|p| p.rule.must_hold())
            .map(|p| p.name.as_str())
            .collect();
        hard.dedup();
        assert_eq!(check(&map), hard, "seed {seed}");
        let (verdict, reasons) = (review::verdict(&report), review::reasons(&report));
        let want = match (report.accepted(), report.touchable()) {
            (true, _) => "ok",
            (_, true) => "touch",
            _ => "rejected",
        };
        assert_eq!(verdict, want, "seed {seed}");
        // One field of the table, with every problem in it.
        assert!(!reasons.contains([',', '\n', '\r', '"']), "{reasons}");
        assert_eq!(reasons.is_empty(), report.accepted());
        for p in &report.problems {
            assert!(reasons.contains(&p.name), "{} is not in {reasons}", p.name);
            told += 1;
        }
    }
    assert!(told > 0, "six maps and nothing wrong: choose other seeds");
    // A map the server cannot send is no good, whatever the sim says.
    let mut few = live(1);
    few.map.spawns.truncate(1);
    few.map.spawn_pool.truncate(1);
    let report = review::judge(&rehash(few));
    assert!(!report.accepted() && !report.holds(Rule::Loads));
}

/// The regions `report` finds too full, by its calm-ground problems.
fn full(report: &acceptance::Report) -> Vec<String> {
    let calm = report
        .problems
        .iter()
        .filter(|p| p.rule == Rule::CalmGround);
    calm.map(|p| {
        // No change of a few tiles gives a region its calm back.
        assert!(!p.small() && !p.what.is_empty(), "{p}");
        p.name.strip_prefix("calm-").expect("its name").to_owned()
    })
    .collect()
}

/// Of the generator calm ground is an average (`rh-mapdress`, `every_region_has_calm_ground`): one region in twenty-three
/// falls short in its one deal. A saved map keeps 0.22 in every region, with the props it is served with.
#[test]
fn every_region_of_a_saved_map_keeps_its_calm_ground() {
    use rh_mapdress::{calm_ground, dress_natural, CALM_MIN};
    assert!(!Rule::CalmGround.must_hold());
    let rules = crate::runtime::shipped_dress_rules().unwrap();
    for seed in 1..=8 {
        let map = live(seed);
        let served = dress_natural(&map.map, u64::from(map.legacy_map_hash_u32), rules);
        let short = |d: &rh_mapdress::Dressing| -> Vec<String> {
            let shares = calm_ground(&map.map, d).into_iter();
            shares
                .filter(|s| s.1 < CALM_MIN)
                .map(|s| s.0.as_str().to_owned())
                .collect()
        };
        let report = review::judge(&map);
        assert_eq!(full(&report), short(&served), "seed {seed}");
        assert_eq!(report, review::judge_served(&map, &served), "seed {seed}");

        // The same map with nothing on it, and with one region strewn full.
        let bare = review::judge_served(&map, &rh_mapdress::Dressing::default());
        assert_eq!(full(&bare), Vec::<String>::new(), "seed {seed}");
        let mut strewn = rh_mapdress::Dressing::default();
        let w = map.map.w as usize;
        for i in (0..map.map.tiles.len()).filter(|i| i % w % 6 == 0 && i / w % 6 == 0) {
            if map.map.region_grid[i] == rh_sim::mapdata::Zone::Frost.code() {
                let mut prop = served.props[0];
                (prop.x, prop.y) = ((i % w * 32 + 16) as u16, (i / w * 32 + 16) as u16);
                strewn.props.push(prop);
            }
        }
        assert_eq!(
            short(&strewn),
            ["frost"],
            "seed {seed}: the test's own strewn map"
        );
        let report = review::judge_served(&map, &strewn);
        assert_eq!(full(&report), ["frost"], "seed {seed}");
        assert!(!report.accepted() && review::reasons(&report).contains("calm-frost"));
    }
}

/// A touched-up map is judged by the props it is served with, which are not those of a fresh map of the same tiles.
#[test]
fn a_saved_map_is_judged_with_the_props_it_is_served_with() {
    for saved in &Atlas::embedded().unwrap().maps {
        let served = saved.dressing().unwrap();
        let report = review::judge_served(&saved.export, &served);
        let shares = rh_mapdress::calm_ground(&saved.export.map, &served);
        let short: Vec<&str> = shares
            .iter()
            .filter(|s| s.1 < rh_mapdress::CALM_MIN)
            .map(|s| s.0.as_str())
            .collect();
        assert_eq!(full(&report), short, "map {}", saved.export.map.seed);
    }
}

/// A touch-up may not spoil what was good enough before, and is told which rule it spoiled.
#[test]
fn a_touch_up_may_not_block_a_dial() {
    let mut tried = Vec::new();
    for map in [playable(1), playable(26)] {
        for mark in dial_marks(&map.map).0 {
            // A block of rock across every place the mark may take: up to 4 tiles back along the shadow.
            let m = &map.map;
            let w = m.w as usize;
            for (dx, dy) in (-3..=1).flat_map(|dy| (-3..=1).map(move |dx| (dx, dy))) {
                let (x, y) = (mark.tile.x + dx, mark.tile.y + dy);
                let all = |ok: &dyn Fn(usize) -> bool| {
                    (0..3).all(|b| (0..3).all(|a| ok((y + b) as usize * w + (x + a) as usize)))
                };
                if x < 2 || y < 2 || !all(&|i| plain(m, i)) {
                    continue;
                }
                let mut blocked = map.clone();
                for b in 0..3 {
                    for a in 0..3 {
                        blocked.map.tiles[(y + b) as usize * w + (x + a) as usize] = TILE_WALL;
                    }
                }
                let name = format!("dial-{}", mark.zone.as_str());
                if dial_marks(&blocked.map).1.iter().all(|p| p.name != name) {
                    continue;
                }
                let change = format!("wall {x},{y} 3x3 : a rock in the wrong place");
                match apply(&map, &change) {
                    Ok(_) => panic!("seed {}: accepted {change:?}, which blocks {name}", m.seed),
                    Err(e) if e.contains(&name) && e.contains("line 2") => return,
                    Err(e) => tried.push(format!("{change}: {e}")),
                }
            }
        }
    }
    panic!("no block of rock was refused for the dial: {tried:#?}");
}

fn plain(m: &GameMapData, i: usize) -> bool {
    m.tiles.get(i) == Some(&TILE_FLOOR) && m.terrain[i] == 0 && m.feature_grid[i] == 0
}

/// A saved map leaves the folder as the file `balance_lab --map` reads, unchanged.
#[test]
fn a_saved_map_is_exported_for_a_bot_match() {
    let atlas = Atlas::embedded().unwrap();
    let saved = &atlas.maps[0];
    let file = saved.rh_map();
    assert!(file.is_ok(), "no rh-map/2 file: {file:?}");
    let text = String::from_utf8(file.unwrap()).unwrap();
    let back: MapExport = serde_json::from_str(&text).unwrap();
    assert_eq!(back, saved.export);
    let arena = rh_headless::arena_from_text(&text, "saved.map.json").unwrap();
    let ours = saved.export.clone().validate().unwrap().into_arena();
    assert_eq!(arena.map.tiles, ours.unwrap().map.tiles);
    assert!(arena.map.layers().is_some(), "the quest board needs layers");
}
