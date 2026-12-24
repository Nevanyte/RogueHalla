//! P-MAP-ATLAS-2 review notes: a touch-up cannot vanish or go stale without a word, bushes count and keep chests,
//! spawns and camps off them, and the Fire lava rule is judged. The seed is `touch_tests`'s.
use super::atlas::{content_hash, Atlas};
use super::touch::{check, TouchUp, MAX_MOVE, MAX_MOVES};
use super::touch_tests::seed;
use super::*;
use rh_sim::{
    map::{TILE_FLOOR, TILE_LOW},
    mapdata::{FeatureKind, GameMapData, MapExport, Zone},
    mapgen::map_hash,
};
use std::path::{Path, PathBuf};

/// The terrain code of lava.
const LAVA: u8 = 1;

fn live(seed: u32) -> MapExport {
    let style = NaturalMaker.quest_map_style();
    style.generate(seed, true).unwrap().unwrap()
}

fn file(map: &MapExport, changes: &[String]) -> String {
    let hash = content_hash(map).unwrap();
    let mut text = format!("map {} {}\n", map.map.seed, &hash[..16]);
    for change in changes {
        text += change;
        text.push('\n');
    }
    text
}

fn apply(map: &MapExport, changes: &[String]) -> Result<MapExport, String> {
    TouchUp::parse(&file(map, changes))?.apply(map)
}

fn refused(map: &MapExport, changes: &[String], says: &str) {
    let Err(error) = apply(map, changes) else {
        panic!("accepted: {changes:?}");
    };
    assert!(error.contains(says), "{error:?} does not say {says:?}");
}

struct Folder(PathBuf);

impl Folder {
    fn new(name: &str) -> Self {
        let path = std::env::temp_dir().join(format!("rh-guard-{}-{name}", std::process::id()));
        let _ = std::fs::remove_dir_all(&path);
        std::fs::create_dir_all(&path).unwrap();
        Self(path)
    }

    fn write(&self, name: &str, text: &str) {
        std::fs::write(self.0.join(name), text).unwrap();
    }

    fn manifest(&self) -> Vec<u8> {
        std::fs::read(self.0.join("manifest.json")).unwrap()
    }
}

impl Drop for Folder {
    fn drop(&mut self) {
        let _ = std::fs::remove_dir_all(&self.0);
    }
}

/// The touch file's name.
fn name() -> String {
    format!("{}.touch", seed())
}

fn xy(m: &GameMapData, i: usize) -> String {
    format!("{},{}", i % m.w as usize, i / m.w as usize)
}

/// Two different one-wall changes the map accepts.
fn walls(map: &MapExport) -> [String; 2] {
    let m = &map.map;
    let w = m.w as usize;
    let mut found = (w..m.tiles.len() - w)
        .filter(|&i| m.tiles[i] == TILE_FLOOR && m.terrain[i] == 0 && m.feature_grid[i] == 0)
        .filter(|&i| m.tiles[i - 1] == 1 && m.region_grid[i - 1] == m.region_grid[i])
        .step_by(9)
        .map(|i| format!("wall {} : test", xy(m, i)))
        .filter(|c| apply(map, std::slice::from_ref(c)).is_ok());
    [found.next().unwrap(), found.next().unwrap()]
}

#[test]
fn save_refuses_to_lose_a_touch_up_unless_told_to() {
    let map = live(seed());
    let [wall, _] = walls(&map);
    let maps = std::slice::from_ref(&map);
    let folder = Folder::new("gone");
    let touch = name();
    folder.write(&touch, &file(&map, &[wall]));
    Atlas::save(&folder.0, "abc1234", maps).unwrap();
    let before = folder.manifest();
    for empty in [None, Some(file(&map, &[]))] {
        match &empty {
            Some(text) => folder.write(&touch, text),
            None => std::fs::remove_file(folder.0.join(&touch)).unwrap(),
        }
        let error = Atlas::save(&folder.0, "abc1234", maps).unwrap_err();
        assert!(error.contains(&touch), "{error}");
        assert!(folder.manifest() == before, "a refused save wrote");
    }
    // Leaving the touched seed out of the list loses it too.
    let error = Atlas::save(&folder.0, "abc1234", &[]).unwrap_err();
    assert!(error.contains(&seed().to_string()), "{error}");
    Atlas::save_dropping(&folder.0, "abc1234", maps, &[i64::from(seed())]).unwrap();
    assert_eq!(Atlas::open(&folder.0).unwrap().maps[0].touched, 0);
}

#[test]
fn save_refuses_a_touch_file_it_would_not_replay() {
    let map = live(seed());
    let maps = std::slice::from_ref(&map);
    let at = seed();
    for name in [
        format!("0{at}.touch"),
        "99.touch".into(),
        format!("{at}.TOUCH"),
        format!("seed-{at}.touch"),
    ] {
        let folder = Folder::new("stray");
        folder.write(&name, &file(&map, &[]));
        let Err(error) = Atlas::save(&folder.0, "abc1234", maps) else {
            panic!("saved beside {name}");
        };
        assert!(error.contains(&name), "{error}");
        assert!(!folder.0.join("manifest.json").exists(), "{name}: wrote");
    }
}

#[test]
fn check_requires_the_saved_map_to_be_the_replay_of_its_file() {
    let map = live(seed());
    let [wall, other] = walls(&map);
    let maps = std::slice::from_ref(&map);
    let folder = Folder::new("check");
    let check = |folder: &Folder| Atlas::open(&folder.0).unwrap().check_touches(&folder.0);

    Atlas::save(&folder.0, "abc1234", maps).unwrap();
    assert_eq!(check(&folder), Ok(vec![(1, 0)]));
    folder.write(&name(), &file(&map, std::slice::from_ref(&wall)));
    assert!(check(&folder).is_err(), "a file that was never saved");
    Atlas::save(&folder.0, "abc1234", maps).unwrap();
    assert_eq!(check(&folder), Ok(vec![(1, 1)]));
    folder.write(&name(), &file(&map, &[wall.clone(), other]));
    assert!(check(&folder).is_err(), "edited after saving");
    folder.write(&name(), &file(&map, &[]));
    assert!(check(&folder).is_err(), "emptied after saving");
    std::fs::remove_file(folder.0.join(name())).unwrap();
    assert!(check(&folder).is_err(), "deleted after saving");
    folder.write(&name(), &file(&map, &[wall]));
    folder.write(&format!("0{}", name()), &file(&map, &[]));
    assert!(check(&folder).is_err(), "a stray file");
}

#[test]
fn the_shipped_folder_is_the_replay_of_its_touch_files() {
    let dir = Path::new(env!("CARGO_MANIFEST_DIR")).join("maps/natural");
    let atlas = Atlas::embedded().unwrap();
    let lines = atlas.check_touches(&dir).unwrap();
    assert_eq!(lines.len(), atlas.maps.len());
}

fn bush_tiles(m: &GameMapData) -> Vec<usize> {
    (0..m.tiles.len())
        .filter(|&i| {
            usize::from(m.feature_grid[i])
                .checked_sub(1)
                .is_some_and(|k| m.features[k].kind == FeatureKind::Bush)
        })
        .collect()
}

#[test]
fn a_bush_taken_away_counts_toward_the_limit() {
    let map = live(seed());
    let m = &map.map;
    let free: Vec<String> = bush_tiles(m)
        .into_iter()
        .map(|i| xy(m, i))
        .filter(|at| {
            let up = TouchUp::parse(&file(&map, &[format!("floor {at} : one")])).unwrap();
            up.draft(&map).unwrap().error.is_none()
        })
        .take(41)
        .collect();
    assert_eq!(free.len(), 41);
    refused(
        &map,
        &[format!("floor {} : mow", free.join(" "))],
        "at most 40",
    );
}

/// Every chest and every camp of a map moved onto every bush tile within a move's reach, and the twelve closest pairs in any
/// case: how many of these moves the bush rule itself refuses. None may be let through. Another rule may speak first, as on
/// ground that may not change or across a border. The lines are only drafted: the checks of the whole map come after them.
fn refused_for_the_bush(map: &MapExport) -> [usize; 2] {
    let m = &map.map;
    let w = m.w as i32;
    let bushes: Vec<(i32, i32)> = bush_tiles(m)
        .into_iter()
        .map(|i| (i as i32 % w, i as i32 / w))
        .collect();
    let tile = |x: f64, y: f64| ((x / 32.0) as i32, (y / 32.0) as i32);
    let chests = m.crate_spots.iter().map(|p| {
        let (x, y) = tile(p.x, p.y);
        (format!("chest {x},{y}"), (x, y))
    });
    let camps = m
        .camps
        .iter()
        .map(|c| (format!("camp {}", c.id), tile(c.x, c.y)));
    [chests.collect::<Vec<_>>(), camps.collect()].map(|things| {
        let mut pairs: Vec<_> = things
            .iter()
            .flat_map(|(name, at)| bushes.iter().map(move |to| (name, at, to)))
            .collect();
        pairs.sort_by_key(|(_, at, to)| (at.0 - to.0).pow(2) + (at.1 - to.1).pow(2));
        let in_reach = |at: &(i32, i32), to: &(i32, i32)| {
            at.0.abs_diff(to.0).max(at.1.abs_diff(to.1)) <= MAX_MOVE
        };
        let mut named = 0;
        for (k, (name, at, (x, y))) in pairs.into_iter().enumerate() {
            if k >= 12 && !in_reach(at, &(*x, *y)) {
                continue;
            }
            let line = format!("move {name} to {x},{y} : hide");
            let up = TouchUp::parse(&file(map, &[line])).unwrap();
            match up.draft(map).unwrap().error {
                None => panic!("seed {}: {name} moved onto the bush at {x},{y}", m.seed),
                Some(error) => named += usize::from(error.contains("is in a bush")),
            }
        }
        named
    })
}

/// On one map another rule may speak first on every pair of a kind, so further maps are asked until the bush rule has
/// spoken for a chest and for a camp.
#[test]
fn a_chest_spawn_or_camp_may_not_move_onto_a_bush() {
    let mut named = [0; 2];
    for at in seed()..seed() + 12 {
        let style = NaturalMaker.quest_map_style();
        let Some(map) = style.generate(at, true).unwrap() else {
            continue;
        };
        let more = refused_for_the_bush(&map);
        println!("seed {at}: refused for the bush: {more:?} moves of chests and of camps");
        named = [named[0] + more[0], named[1] + more[1]];
        if named.iter().all(|&n| n > 0) {
            return;
        }
    }
    panic!("on twelve maps the bush rule refused {named:?} moves of chests and of camps, at least one each");
}

#[test]
fn a_fire_crater_beside_stream_lava_is_refused() {
    for seed in [2, seed(), 13] {
        let failed = check(&live(seed));
        assert!(
            !failed.iter().any(|f| f == "crater-clear-of-lava"),
            "seed {seed}: {failed:?}"
        );
    }
    assert_eq!(check(&live(seed())), Vec::<String>::new());
    let mut map = live(seed());
    let m = &mut map.map;
    let w = m.w as usize;
    let crater = m
        .features
        .iter()
        .find(|f| f.kind == FeatureKind::Crater && f.zone == Zone::Fire)
        .expect("a Fire crater")
        .clone();
    // Lava one tile beside the crater's centre, inside its disc.
    let i = crater.ay as usize * w + crater.ax as usize + 1;
    (m.tiles[i], m.terrain[i]) = (TILE_LOW, LAVA);
    map.legacy_map_hash_u32 = u32::from_str_radix(&map_hash::map_hash(m), 16).unwrap();
    let failed = check(&map);
    assert!(
        failed.iter().any(|f| f == "crater-clear-of-lava"),
        "{failed:?}"
    );
}

#[test]
fn a_file_moves_at_most_twelve_things() {
    let map = live(seed());
    let m = &map.map;
    let w = m.w as usize;
    let back_and_forth = m
        .crate_spots
        .iter()
        .find_map(|p| {
            let (x, y) = ((p.x / 32.0) as usize, (p.y / 32.0) as usize);
            let to = (m.tiles[y * w + x + 1] == TILE_FLOOR).then_some(x + 1)?;
            let pair = [
                format!("move chest {x},{y} to {to},{y} : there"),
                format!("move chest {to},{y} to {x},{y} : back"),
            ];
            apply(&map, &pair[..1]).ok().map(|_| pair)
        })
        .expect("a chest with room beside it");
    assert_eq!(MAX_MOVES, 12);
    let moves =
        |n: usize| -> Vec<String> { (0..n).map(|k| back_and_forth[k % 2].clone()).collect() };
    assert!(apply(&map, &moves(12)).is_ok());
    // Line 1 is `map`, so the thirteenth move is on line 14.
    refused(&map, &moves(13), "line 14");
}

#[test]
fn a_stale_report_keeps_why_a_touch_up_was_refused() {
    let map = live(seed());
    let [wall, _] = walls(&map);
    let folder = Folder::new("why");
    folder.write(&name(), &file(&map, std::slice::from_ref(&wall)));
    Atlas::save(&folder.0, "abc1234", std::slice::from_ref(&map)).unwrap();
    let atlas = Atlas::open(&folder.0).unwrap();
    folder.write(
        &name(),
        &format!("map {} 0123456789abcdef\n{wall}\n", seed()),
    );
    let why = atlas.stale(&folder.0).unwrap_err();
    assert!(why.contains("another version"), "{why}");
}
