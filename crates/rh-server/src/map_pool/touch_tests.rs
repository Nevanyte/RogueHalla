//! P-MAP-ATLAS-2 oracle: hand touch-ups (docs/backlog/packets/P-MAP-ATLAS-2.md). Candidate tiles are chosen from the
//! live map, so the tests adapt to a generator change.
use super::atlas::{content_hash, Atlas};
use super::touch::{check, TouchUp, MAX_CHANGED_TILES, MAX_MOVE};
use super::*;
use rh_protocol::{GroundMode, Writer};
use rh_sim::{
    map::{TILE_FLOOR, TILE_LOW, TILE_WALL},
    mapdata::{FeatureKind, GameMapData, MapExport, TileRect, WorldPt, Zone},
    mapgen::{
        certify, coliseum,
        landmarks::signature::{self, frame::LandmarkFrame, SignatureContext},
        map_hash, style_zones, tail, terrain_gate,
    },
    quests::board::map_admission,
    Secrets,
};
use std::collections::BTreeSet;
use std::path::{Path, PathBuf};
use std::sync::OnceLock;

const BOARDS: u64 = 16;
/// Terrain codes (the generator's catalogue).
const FENCE: u8 = 2;
const BOG: u8 = 5;
const ICE: u8 = 6;
const ZONE_NAMES: [&str; 5] = ["fire", "sentenced", "plague", "frost", "holy"];
/// Candidates tried before a kind of change counts as impossible.
const TRIES: usize = 60;
/// Where [`seed`] looks. Above the seeds the tests name for other maps.
const SEEDS: std::ops::RangeInclusive<u32> = 14..=60;

/// The first of [`SEEDS`] whose untouched map passes every check, quest boards included, and has a chest near a bush, for
/// the test that moves one there. Which seed that is depends on the generator. Looked for once per run.
pub(super) fn seed() -> u32 {
    static FOUND: OnceLock<u32> = OnceLock::new();
    *FOUND.get_or_init(|| {
        let style = NaturalMaker.quest_map_style();
        let good = |&seed: &u32| {
            let map = style.generate(seed, true).unwrap();
            map.is_some_and(|m| chest_near_bush(&m.map) && check(&m).is_empty())
        };
        SEEDS
            .into_iter()
            .find(good)
            .expect("a seed whose map takes its boards")
    })
}

/// Whether a chest has a bush of its region within the reach of a move.
fn chest_near_bush(m: &GameMapData) -> bool {
    let reach = MAX_MOVE as i32;
    m.crate_spots.iter().any(|&p| {
        let chest = index(m, p);
        let (x, y) = xy(m, chest);
        (0..m.tiles.len()).any(|i| {
            let (bx, by) = xy(m, i);
            (bx - x).abs().max((by - y).abs()) <= reach
                && m.region_grid[i] == m.region_grid[chest]
                && owner(m, i).is_some_and(|k| m.features[k].kind == FeatureKind::Bush)
        })
    })
}

fn live(seed: u32) -> MapExport {
    let style = NaturalMaker.quest_map_style();
    style.generate(seed, true).unwrap().unwrap()
}

fn bytes(map: &MapAssets) -> Vec<u8> {
    let mut out = Writer::with_capacity(map.welcome_map.encoded_len_for_mode(GroundMode::All));
    map.welcome_map.write_with_mode(&mut out, GroundMode::All);
    out.finish()
}

fn file(map: &MapExport, changes: &[String]) -> String {
    let hash = content_hash(map).unwrap();
    let mut text = format!("map {} {}\n# a comment\n", map.map.seed, &hash[..16]);
    for change in changes {
        text += change;
        text.push('\n');
    }
    text
}

fn apply(map: &MapExport, changes: &[String]) -> Result<MapExport, String> {
    TouchUp::parse(&file(map, changes))?.apply(map)
}

/// The error of a touch-up that must be refused, checked to hold every one of `says` (lower case).
fn refused(map: &MapExport, changes: &[String], says: &[&str]) {
    let Err(error) = apply(map, changes) else {
        panic!("accepted: {changes:?}");
    };
    let lower = error.to_lowercase();
    for word in says {
        assert!(lower.contains(word), "{error:?} does not say {word:?}");
    }
}

/// Everything an untouched natural map passes.
fn sound(export: &MapExport) {
    let m = &export.map;
    assert_eq!(
        format!("{:08x}", export.legacy_map_hash_u32),
        map_hash::map_hash(m),
        "the hash is not recomputed"
    );
    let arena = into_arena(export.clone()).expect("validate");
    let all = certify::Options {
        styled: true,
        zone: true,
        strict: certify::Strict::All,
    };
    let failures = certify::certify(m, &all).unwrap().failures;
    assert!(failures.is_empty(), "{failures:?}");
    let gate = terrain_gate::Options {
        styled: true,
        prop_kinds: None,
    };
    let problems = terrain_gate::validate(m, &gate).unwrap();
    assert!(problems.is_empty(), "{problems:?}");
    let zone: Vec<u8> = m
        .region_grid
        .iter()
        .map(|&r| if r <= 5 { r } else { 0 })
        .collect();
    let shape = tail::shape_gate(&tail::DEFAULT_DEFINITION, &m.tiles, &m.feature_grid, &zone);
    assert_eq!(shape, Ok(None));
    assert!(SignatureContext::new(&coliseum::grand_layout()).intact(m));
    for anchor in &m.anchors {
        let frame = LandmarkFrame {
            anchor: anchor.clone(),
            landing: None,
            marks: Vec::new(),
            features: Vec::new(),
            cells: Vec::new(),
        };
        for g in style_zones::guarantees(anchor.zone) {
            assert!((g.check)(m, &frame), "{}", g.rule);
        }
    }
    for k in 0..BOARDS {
        let secrets = Secrets::from_seed(k);
        let takes = match map_admission::needs_repair(&arena, secrets) {
            Ok(false) => true,
            Ok(true) => map_admission::prepare(export.clone(), secrets).is_ok(),
            Err(_) => false,
        };
        assert!(takes, "board {k} refused");
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Choosing candidates, with margins wider than what is protected.
// ---------------------------------------------------------------------------------------------------------------------

fn xy(m: &GameMapData, i: usize) -> (i32, i32) {
    ((i % m.w as usize) as i32, (i / m.w as usize) as i32)
}

fn index(m: &GameMapData, p: WorldPt) -> usize {
    (p.y / 32.0) as usize * m.w as usize + (p.x / 32.0) as usize
}

fn place(m: &GameMapData, i: usize) -> String {
    let (x, y) = xy(m, i);
    format!("{x},{y}")
}

fn sides(m: &GameMapData, i: usize) -> [usize; 4] {
    let w = m.w as usize;
    [i - 1, i + 1, i - w, i + w]
}

fn owner(m: &GameMapData, i: usize) -> Option<usize> {
    usize::from(m.feature_grid[i]).checked_sub(1)
}

fn near(r: TileRect, (x, y): (i32, i32), margin: i32) -> bool {
    x >= r.x - margin
        && y >= r.y - margin
        && x < r.x + r.w as i32 + margin
        && y < r.y + r.h as i32 + margin
}

/// Well inside a region and far from everything a touch-up may not change.
fn open_land(m: &GameMapData, i: usize) -> bool {
    let w = m.w as usize;
    let at = xy(m, i);
    i > 2 * w
        && i + 2 * w < m.tiles.len()
        && (1..=5).contains(&m.region_grid[i])
        && !near(m.coliseum.rect, at, 6)
        && m.anchors.iter().all(|a| {
            !near(a.footprint, at, 5)
                && a.entrance
                    .iter()
                    .all(|p| (p.x - at.0).abs().max((p.y - at.1).abs()) > 6)
        })
        && owner(m, i).is_none_or(|k| {
            let kind = m.features[k].kind;
            !signature::landmark_kind(kind) && kind != FeatureKind::Hall
        })
}

fn plain(m: &GameMapData, i: usize) -> bool {
    m.tiles[i] == TILE_FLOOR && m.terrain[i] == 0 && owner(m, i).is_none()
}

/// Every `n`th tile of those `keep` accepts, so candidates lie apart.
fn spread(m: &GameMapData, n: usize, keep: impl Fn(usize) -> bool) -> Vec<usize> {
    (0..m.tiles.len())
        .filter(|&i| open_land(m, i) && keep(i))
        .step_by(n)
        .collect()
}

/// Plain floor with rock of its own region beside it: a wall there widens that rock.
fn beside_rock(m: &GameMapData) -> Vec<usize> {
    spread(m, 7, |i| {
        plain(m, i)
            && sides(m, i)
                .iter()
                .any(|&j| m.tiles[j] == TILE_WALL && m.region_grid[j] == m.region_grid[i])
    })
}

/// The first change that is accepted.
fn first_ok(map: &MapExport, what: &str, changes: Vec<String>) -> (String, MapExport) {
    assert!(!changes.is_empty(), "{what}: the map offers no candidate");
    let mut last = String::new();
    for change in changes.iter().take(TRIES) {
        match apply(map, std::slice::from_ref(change)) {
            Ok(touched) => return (change.clone(), touched),
            Err(e) => last = e,
        }
    }
    panic!("{what}: none accepted; the last: {last}");
}

fn differing(a: &[u8], b: &[u8]) -> Vec<usize> {
    assert_eq!(a.len(), b.len());
    (0..a.len()).filter(|&i| a[i] != b[i]).collect()
}

fn one_wall(map: &MapExport) -> (usize, String, MapExport) {
    let m = &map.map;
    let changes = beside_rock(m)
        .into_iter()
        .map(|i| format!("wall {} : test wall", place(m, i)))
        .collect();
    let (change, touched) = first_ok(map, "wall", changes);
    let walls = differing(&m.tiles, &touched.map.tiles);
    assert_eq!(walls.len(), 1, "{change}: {walls:?}");
    (walls[0], change, touched)
}

// ---------------------------------------------------------------------------------------------------------------------
// Folders.
// ---------------------------------------------------------------------------------------------------------------------

struct Folder(PathBuf);

impl Folder {
    fn new(name: &str) -> Self {
        let path = std::env::temp_dir().join(format!("rh-touch-{}-{name}", std::process::id()));
        let _ = std::fs::remove_dir_all(&path);
        std::fs::create_dir_all(&path).unwrap();
        Self(path)
    }

    fn touch(&self, map: &MapExport, changes: &[String]) -> PathBuf {
        let path = self.0.join(format!("{}.touch", map.map.seed));
        std::fs::write(&path, file(map, changes)).unwrap();
        path
    }

    fn save(&self, commit: &str, maps: &[MapExport]) -> Atlas {
        Atlas::save(&self.0, commit, maps).unwrap();
        Atlas::open(&self.0).unwrap()
    }

    /// Every file but the `.touch` ones, by name.
    fn contents(&self) -> Vec<(String, Vec<u8>)> {
        let mut out: Vec<_> = std::fs::read_dir(&self.0)
            .unwrap()
            .map(|e| e.unwrap().path())
            .filter(|p| p.extension().is_none_or(|x| x != "touch"))
            .map(|p| {
                let name = p.file_name().unwrap().to_string_lossy().into_owned();
                (name, std::fs::read(&p).unwrap())
            })
            .collect();
        out.sort();
        out
    }

    fn rows(&self) -> Vec<serde_json::Value> {
        let text = std::fs::read(self.0.join("manifest.json")).unwrap();
        let manifest: serde_json::Value = serde_json::from_slice(&text).unwrap();
        assert_eq!(manifest["format"], 1, "no format break");
        manifest["maps"].as_array().unwrap().clone()
    }

    fn path(&self) -> &Path {
        &self.0
    }
}

impl Drop for Folder {
    fn drop(&mut self) {
        let _ = std::fs::remove_dir_all(&self.0);
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Tests.
// ---------------------------------------------------------------------------------------------------------------------

#[test]
fn a_file_without_changes_gives_the_same_bytes() {
    let map = live(seed());
    assert!(apply(&map, &[]).unwrap_or_else(|e| panic!("{e}")) == map);
    let folder = Folder::new("noop");
    folder.save("abc1234", std::slice::from_ref(&map));
    let before = folder.contents();
    folder.touch(&map, &[]);
    let atlas = folder.save("abc1234", std::slice::from_ref(&map));
    assert!(
        folder.contents() == before,
        "a no-op file changed the folder"
    );
    assert_eq!(atlas.maps[0].touched, 0);
    assert!(folder.rows()[0].get("touched").is_none());
}

/// Props as comparable values.
fn props(d: &rh_mapdress::Dressing) -> BTreeSet<(u16, u16, u8, u8, u8)> {
    d.props
        .iter()
        .map(|p| (p.x, p.y, p.kind, p.variant, p.flags))
        .collect()
}

/// Whether some prop that differs lies farther than 1 tile from every one of `changed`.
fn differs_away_from(
    m: &GameMapData,
    a: &rh_mapdress::Dressing,
    b: &rh_mapdress::Dressing,
    changed: &[usize],
) -> bool {
    props(a).symmetric_difference(&props(b)).any(|p| {
        let at = (i32::from(p.0) / 32, i32::from(p.1) / 32);
        changed.iter().all(|&i| {
            let c = xy(m, i);
            (c.0 - at.0).abs().max((c.1 - at.1).abs()) > 1
        })
    })
}

/// A wall whose plain re-dressing, with the untouched map's hash as seed, would move props far from it (measured: some
/// walls do, most do not), and which is accepted.
fn reshuffling_wall() -> (MapExport, usize, String, MapExport) {
    let rules = crate::runtime::shipped_dress_rules().unwrap();
    for seed in [4u32, 5, 8, 10, 11, 13] {
        let map = live(seed);
        let m = &map.map;
        let hash = u64::from(map.legacy_map_hash_u32);
        let before = rh_mapdress::dress_natural(m, hash, rules);
        for i in beside_rock(m).into_iter().take(120) {
            let mut walled = m.clone();
            walled.tiles[i] = TILE_WALL;
            let after = rh_mapdress::dress_natural(&walled, hash, rules);
            if !differs_away_from(m, &before, &after, &[i]) {
                continue;
            }
            let change = format!("wall {} : reshuffles", place(m, i));
            if let Ok(touched) = apply(&map, std::slice::from_ref(&change)) {
                return (map, i, change, touched);
            }
        }
    }
    panic!("no accepted wall that would move far props");
}

#[test]
fn one_wall_tile_changes_that_tile_and_only_the_decoration_beside_it() {
    // Accepted at all, so that a failure to apply is reported as that.
    one_wall(&live(seed()));
    let (map, at, change, touched) = reshuffling_wall();
    let (a, b) = (&map.map, &touched.map);
    sound(&touched);
    assert_eq!(differing(&a.tiles, &b.tiles), [at]);
    assert_eq!((a.tiles[at], b.tiles[at]), (TILE_FLOOR, TILE_WALL));
    assert!(a.terrain == b.terrain && a.region_grid == b.region_grid);
    assert!(a.territory_grid == b.territory_grid);
    assert_eq!(differing(&a.feature_grid, &b.feature_grid), [at]);
    let zone_owner = &b.features[owner(b, at).unwrap()];
    assert_eq!(zone_owner.kind, FeatureKind::Infill);
    assert_eq!(zone_owner.zone.code(), a.region_grid[at]);
    assert!(a.spawn_pool == b.spawn_pool && a.crate_spots == b.crate_spots);
    let camp = usize::from(a.territory_grid[at]) - 1;
    for (i, (x, y)) in a.camps.iter().zip(&b.camps).enumerate() {
        assert_eq!(x.area - u32::from(i == camp), y.area, "camp {i}");
        assert!(x.x == y.x && x.y == y.y && x.spots == y.spots);
    }

    let folder = Folder::new("wall");
    let plain_atlas = folder.save("abc1234", std::slice::from_ref(&map));
    folder.touch(&map, &[change]);
    let atlas = folder.save("abc1234", std::slice::from_ref(&map));
    let saved = &atlas.maps[0];
    assert!(saved.export == touched, "save replays the file");
    assert_eq!(saved.touched, 1);
    let row = &folder.rows()[0];
    assert_eq!(row["touched"], 1);
    assert_eq!(
        row["decorationSeed"],
        format!("{:08x}", map.legacy_map_hash_u32)
    );
    assert_eq!(row["mapHash"], map_hash::map_hash(b));

    let before = plain_atlas.maps[0].dressing().unwrap();
    let after = saved.dressing().unwrap();
    assert!(
        !differs_away_from(a, &before, &after, &[at]),
        "props moved away from the changed tile"
    );
    // Beside the change it is the touched map's own dressing: nothing is left standing in the new wall.
    let rules = crate::runtime::shipped_dress_rules().unwrap();
    let fresh = rh_mapdress::dress_natural(b, u64::from(map.legacy_map_hash_u32), rules);
    let beside = |d: &rh_mapdress::Dressing| {
        let c = xy(a, at);
        props(d)
            .into_iter()
            .filter(|p| {
                let (x, y) = (i32::from(p.0) / 32, i32::from(p.1) / 32);
                (c.0 - x).abs().max((c.1 - y).abs()) <= 1
            })
            .collect::<Vec<_>>()
    };
    assert_eq!(beside(&after), beside(&fresh));
    for i in differing(&before.ground_variants, &after.ground_variants) {
        let (c, p) = (xy(a, at), xy(a, i));
        assert!(
            (c.0 - p.0).abs().max((c.1 - p.1).abs()) <= 1,
            "ground {p:?}"
        );
    }
    // What a client is sent is that dressing.
    let assets = saved.assets().unwrap();
    let arena = into_arena(saved.export.clone()).unwrap();
    let expected = MapAssets::landmarked(arena, Some(&after), &saved.export.map.anchors).unwrap();
    assert!(bytes(&assets) == bytes(&expected));
}

/// The four walls of a square ring round camp `c`, outside its clearing; `None` where the ring is not open land.
fn ring(m: &GameMapData, c: usize) -> Option<[String; 4]> {
    let w = m.w as i32;
    let (cx, cy) = xy(
        m,
        index(
            m,
            WorldPt {
                x: m.camps[c].x,
                y: m.camps[c].y,
            },
        ),
    );
    let clear = (-4i32..=4)
        .flat_map(|dy| (-4i32..=4).map(move |dx| (dx, dy)))
        .filter(|(dx, dy)| dx.abs() == 4 || dy.abs() == 4)
        .all(|(dx, dy)| {
            let (x, y) = (cx + dx, cy + dy);
            let i = (y * w + x) as usize;
            x > 1
                && y > 1
                && x < w - 2
                && y < m.h as i32 - 2
                && open_land(m, i)
                && (plain(m, i) || m.tiles[i] == TILE_WALL)
        });
    clear.then(|| {
        [
            format!("wall {},{} 9x1 : north", cx - 4, cy - 4),
            format!("wall {},{} 9x1 : south", cx - 4, cy + 4),
            format!("wall {},{} 1x7 : west", cx - 4, cy - 3),
            format!("wall {},{} 1x7 : east, sealing the camp", cx + 4, cy - 3),
        ]
    })
}

#[test]
fn a_change_that_seals_a_camp_is_refused_and_named() {
    let map = live(seed());
    let (_, harmless, _) = one_wall(&map);
    let sealed = (0..map.map.camps.len())
        .filter_map(|c| ring(&map.map, c))
        .find_map(|ring| {
            let mut changes = vec![harmless.clone()];
            changes.extend_from_slice(&ring[..3]);
            apply(&map, &changes).ok()?;
            changes.push(ring[3].clone());
            Some(changes)
        })
        .expect("a camp with open land round it");
    // Line 1 is `map`, line 2 a comment, line 3 the harmless wall, lines 4 to 7 the ring.
    refused(&map, &sealed, &["line 7", "connectivity"]);

    let folder = Folder::new("sealed");
    folder.save("abc1234", std::slice::from_ref(&map));
    let before = folder.contents();
    folder.touch(&map, &sealed);
    let error = Atlas::save(&folder.0, "abc1234", std::slice::from_ref(&map)).unwrap_err();
    assert!(
        error.contains("line 7") && error.contains(".touch"),
        "{error}"
    );
    assert!(folder.contents() == before, "a refused save wrote");
}

#[test]
fn a_touch_up_of_another_version_of_the_map_is_refused() {
    let (map, other) = (live(seed()), live(5));
    // The same seed, one tile different: as a generator change would leave it.
    let (_, change, changed) = one_wall(&map);
    let stale = TouchUp::parse(&file(&map, std::slice::from_ref(&change))).unwrap();
    assert!(stale.apply(&changed).is_err(), "applied to a changed map");
    assert!(stale.apply(&other).is_err(), "applied to another seed");

    let folder = Folder::new("stale");
    folder.save("abc1234", std::slice::from_ref(&map));
    let before = folder.contents();
    let mut text = file(&changed, std::slice::from_ref(&change));
    std::fs::write(folder.path().join(format!("{}.touch", seed())), &text).unwrap();
    assert!(Atlas::save(&folder.0, "abc1234", std::slice::from_ref(&map)).is_err());
    assert!(folder.contents() == before, "a refused save wrote");
    text = file(&map, &[change]);
    std::fs::write(folder.path().join(format!("{}.touch", seed())), text).unwrap();
    assert_eq!(folder.save("abc1234", &[map]).maps[0].touched, 1);
}

#[test]
fn saving_again_keeps_the_touch_up_and_each_rows_commit() {
    let maps = [live(seed()), live(5)];
    let (_, change, touched) = one_wall(&maps[0]);
    let folder = Folder::new("again");
    let path = folder.touch(&maps[0], std::slice::from_ref(&change));
    let text = std::fs::read(&path).unwrap();
    folder.save("abc1234", &maps[..1]);
    let first = folder.contents();
    folder.save("abc1234", &maps[..1]);
    assert!(folder.contents() == first, "a second save differs");

    let atlas = folder.save("def5678", &maps);
    assert!(atlas.maps[0].export == touched);
    assert_eq!(atlas.maps[0].touched, 1);
    assert_eq!(
        atlas.maps[0].commit, "abc1234",
        "an unchanged map keeps its commit"
    );
    assert_eq!(atlas.maps[1].commit, "def5678");
    assert_eq!(atlas.maps[1].touched, 0);
    assert!(folder.rows()[1].get("touched").is_none());
    assert!(
        std::fs::read(&path).unwrap() == text,
        "save rewrote the file"
    );

    // Regenerate and replay is what a stale map is measured against.
    assert_eq!(atlas.stale(folder.path()), Ok(Vec::new()));
    std::fs::remove_file(&path).unwrap();
    assert_eq!(atlas.stale(folder.path()), Ok(vec![1]));
}

#[test]
fn the_server_serves_the_touched_map() {
    let map = live(seed());
    let (at, change, touched) = one_wall(&map);
    let folder = Folder::new("served");
    folder.touch(&map, &[change]);
    let atlas = folder.save("abc1234", std::slice::from_ref(&map));
    let saved = atlas.maps[0].clone();
    let pool = MapPool::start_atlas(atlas, Box::new(|| 0)).unwrap();
    let (assets, served) = pool.take_served();
    assert_eq!(served.seed, Some(seed()));
    assert_eq!(served.hash, Some(touched.legacy_map_hash_u32));
    assert_eq!(assets.arena.map.tiles[at], TILE_WALL);
    assert!(bytes(&assets) == bytes(&saved.assets().unwrap()));
    for k in 0..4 {
        let (assets, _) = pool.take_for_board(Secrets::from_seed(k)).unwrap();
        assert_eq!(assets.arena.map.tiles[at], TILE_WALL, "board {k}");
    }
}

#[test]
fn what_a_touch_up_may_not_do_is_refused_with_its_line() {
    let map = live(seed());
    let m = &map.map;
    let r = m.coliseum.rect;
    refused(
        &map,
        &[format!(
            "floor {},{} : arena",
            r.x + r.w as i32 / 2,
            r.y + 1
        )],
        &["line 3", "coliseum"],
    );
    let hall = m.anchors.iter().find(|a| a.zone == Zone::Holy).unwrap();
    let door = m.anchors.iter().flat_map(|a| &a.entrance).next().unwrap();
    for (x, y) in [(hall.centre.x, hall.centre.y), (door.x, door.y)] {
        refused(
            &map,
            &[format!("wall {x},{y} : hall")],
            &["line 3", "landmark"],
        );
    }

    assert_eq!(MAX_CHANGED_TILES, 40);
    let many: Vec<String> = spread(m, 11, |i| plain(m, i))
        .into_iter()
        .take(MAX_CHANGED_TILES + 1)
        .map(|i| place(m, i))
        .collect();
    assert_eq!(many.len(), MAX_CHANGED_TILES + 1);
    refused(
        &map,
        &[format!("wall {} : too much", many.join(" "))],
        &["40"],
    );

    assert_eq!(MAX_MOVE, 4);
    let chest = index(m, m.crate_spots[0]);
    let (x, y) = xy(m, chest);
    refused(
        &map,
        &[format!("move chest {x},{y} to {},{y} : far", x + 5)],
        &["line 3", "move"],
    );

    let at = place(m, spread(m, 1, |i| plain(m, i))[0]);
    refused(&map, &[format!("lava {at} : hot")], &["line 3", "lava"]);
    refused(&map, &[format!("paint {at} : what")], &["line 3"]);
    // A reason is required.
    refused(&map, &[format!("wall {at}")], &["line 3"]);
}

/// Where camp, chest and spawn moves may go: 1 or 2 tiles along.
const STEPS: [(i32, i32); 6] = [(1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (0, 2)];

fn moves(m: &GameMapData, what: &str, from: &[usize]) -> Vec<(usize, usize, String)> {
    let mut out = Vec::new();
    for (k, &i) in from.iter().enumerate() {
        let (dx, dy) = STEPS[k % STEPS.len()];
        let to = (i as i32 + dy * m.w as i32 + dx) as usize;
        if open_land(m, i) && open_land(m, to) && plain(m, to) {
            let change = format!("move {what} {} to {} : test", place(m, i), place(m, to));
            out.push((i, to, change));
        }
    }
    out
}

/// The first accepted of `candidates`, sound, with no grid changed.
fn moved(
    map: &MapExport,
    what: &str,
    candidates: &[(usize, usize, String)],
) -> (usize, usize, MapExport) {
    let changes = candidates.iter().map(|c| c.2.clone()).collect();
    let (change, touched) = first_ok(map, what, changes);
    let (from, to, _) = *candidates.iter().find(|c| c.2 == change).unwrap();
    sound(&touched);
    assert!(touched.map.tiles == map.map.tiles && touched.map.terrain == map.map.terrain);
    (from, to, touched)
}

#[test]
fn chests_spawns_and_camps_move_a_few_tiles() {
    let map = live(seed());
    let m = &map.map;

    let chests: Vec<usize> = m.crate_spots.iter().map(|&p| index(m, p)).collect();
    let (from, to, touched) = moved(&map, "chest", &moves(m, "chest", &chests));
    let after: Vec<usize> = touched
        .map
        .crate_spots
        .iter()
        .map(|&p| index(m, p))
        .collect();
    let expected: Vec<usize> = chests
        .iter()
        .map(|&i| if i == from { to } else { i })
        .collect();
    assert_eq!(after, expected);

    let spawns: Vec<usize> = m
        .spawn_pool
        .iter()
        .map(|s| index(m, WorldPt { x: s.x, y: s.y }))
        .collect();
    let (from, to, touched) = moved(&map, "spawn", &moves(m, "spawn", &spawns));
    let after: Vec<usize> = touched
        .map
        .spawn_pool
        .iter()
        .map(|s| index(m, WorldPt { x: s.x, y: s.y }))
        .collect();
    let expected: Vec<usize> = spawns
        .iter()
        .map(|&i| if i == from { to } else { i })
        .collect();
    assert_eq!(after, expected);

    let camps: Vec<(usize, usize, String)> = (0..m.camps.len() * STEPS.len())
        .filter_map(|k| {
            let camp = &m.camps[k % m.camps.len()];
            let i = index(
                m,
                WorldPt {
                    x: camp.x,
                    y: camp.y,
                },
            );
            let (dx, dy) = STEPS[(k / m.camps.len() + k) % STEPS.len()];
            let to = (i as i32 + dy * m.w as i32 + dx) as usize;
            let change = format!("move camp {} to {} : test", camp.id, place(m, to));
            (open_land(m, i) && camp.zone != Zone::Fire).then_some((k % m.camps.len(), to, change))
        })
        .collect();
    let (camp, to, touched) = moved(&map, "camp", &camps);
    let (old, new) = (&m.camps[camp], &touched.map.camps[camp]);
    assert_eq!(index(m, WorldPt { x: new.x, y: new.y }), to);
    let (dx, dy) = (new.x - old.x, new.y - old.y);
    let shifted: Vec<WorldPt> = old
        .spots
        .iter()
        .map(|p| WorldPt {
            x: p.x + dx,
            y: p.y + dy,
        })
        .collect();
    assert_eq!(new.spots, shifted, "the mob spots go with the camp");
}

/// Ground of one kind: what may be grown beside itself and cleared again.
fn patch(map: &MapExport, verb: &str, tile: u8, terrain: u8) {
    let m = &map.map;
    let kin = |i: usize, j: usize| {
        m.tiles[j] == tile
            && m.terrain[j] == terrain
            && m.region_grid[j] == m.region_grid[i]
            && owner(m, j).is_some()
            && open_land(m, j)
    };
    let grow = spread(m, 3, |i| {
        plain(m, i) && sides(m, i).iter().any(|&j| kin(i, j))
    })
    .into_iter()
    .map(|i| format!("{verb} {} : grow", place(m, i)))
    .collect();
    let (change, touched) = first_ok(map, &format!("grow {verb}"), grow);
    sound(&touched);
    let at = differing(&m.terrain, &touched.map.terrain);
    assert_eq!(at.len(), 1, "{change}");
    assert_eq!(
        (touched.map.tiles[at[0]], touched.map.terrain[at[0]]),
        (tile, terrain),
        "{change}"
    );

    let clear = spread(m, 3, |i| {
        m.tiles[i] == tile && m.terrain[i] == terrain && sides(m, i).iter().any(|&j| plain(m, j))
    })
    .into_iter()
    .map(|i| format!("floor {} : clear", place(m, i)))
    .collect();
    let (change, touched) = first_ok(map, &format!("clear {verb}"), clear);
    sound(&touched);
    let at = differing(&m.terrain, &touched.map.terrain);
    assert_eq!(at.len(), 1, "{change}");
    assert_eq!(
        (touched.map.tiles[at[0]], touched.map.terrain[at[0]]),
        (TILE_FLOOR, 0),
        "{change}"
    );
}

#[test]
fn ground_grows_and_clears_walls_open_and_borders_move() {
    let map = live(seed());
    let m = &map.map;

    patch(&map, "bog", TILE_FLOOR, BOG);
    patch(&map, "ice", TILE_FLOOR, ICE);
    patch(&map, "fence", TILE_LOW, FENCE);

    let open = spread(m, 7, |i| {
        m.tiles[i] == TILE_WALL && sides(m, i).iter().any(|&j| plain(m, j))
    })
    .into_iter()
    .map(|i| format!("floor {} : open", place(m, i)))
    .collect();
    let (change, touched) = first_ok(&map, "floor", open);
    sound(&touched);
    let at = differing(&m.tiles, &touched.map.tiles);
    assert_eq!(at.len(), 1, "{change}");
    assert_eq!(touched.map.tiles[at[0]], TILE_FLOOR);
    assert_eq!(touched.map.feature_grid[at[0]], 0);

    let other = |i: usize| {
        sides(m, i)
            .into_iter()
            .map(|j| m.region_grid[j])
            .find(|&r| r != m.region_grid[i] && (1..=5).contains(&r))
    };
    let borders = spread(m, 3, |i| plain(m, i) && other(i).is_some())
        .into_iter()
        .map(|i| {
            let name = ZONE_NAMES[usize::from(other(i).unwrap()) - 1];
            format!("region {} {name} : border", place(m, i))
        })
        .collect();
    let (change, touched) = first_ok(&map, "region", borders);
    sound(&touched);
    let at = differing(&m.region_grid, &touched.map.region_grid);
    assert_eq!(at.len(), 1, "{change}");
    assert!(touched.map.tiles == m.tiles);

    // A list is one change.
    let list = beside_rock(m);
    let text = format!("wall {} {} : two", place(m, list[0]), place(m, list[1]));
    assert_eq!(
        TouchUp::parse(&file(&map, &[text])).map(|t| t.changes()),
        Ok(1)
    );
}
