//! P-MAP-ATLAS-1 oracle: the saved natural maps (docs/backlog/packets/P-MAP-ATLAS-1.md). Every test but the ignored one
//! holds whatever the generator makes today: it compares saved maps with what was saved, not with a fresh generation.
use super::atlas::{Atlas, Deck, SavedMap};
use super::*;
use rh_protocol::{GroundMode, Writer};
use rh_sim::{
    map::{TILE_FLOOR, TILE_WALL},
    mapdata::MapExport,
    mapgen::map_hash,
    quests::board::map_admission,
    Secrets,
};
use std::collections::BTreeSet;
use std::path::{Path, PathBuf};

/// Most maps a room tries before its quest board is refused.
const BOARD_TRIES: usize = 8;
/// A saved map's file (the JSON of a map is about 320 KB).
const MAX_FILE: u64 = 80_000;
/// Boards every shipped map must take.
const BOARDS: u64 = 16;

fn live(seed: u32) -> MapExport {
    let style = NaturalMaker.quest_map_style();
    style.generate(seed, true).unwrap().unwrap()
}

fn bytes(map: &MapAssets) -> Vec<u8> {
    let mut out = Writer::with_capacity(map.welcome_map.encoded_len_for_mode(GroundMode::All));
    map.welcome_map.write_with_mode(&mut out, GroundMode::All);
    out.finish()
}

fn takes_board(map: &MapExport, secrets: Secrets) -> bool {
    let arena = into_arena(map.clone()).unwrap();
    match map_admission::needs_repair(&arena, secrets) {
        Ok(false) => true,
        Ok(true) => map_admission::prepare(map.clone(), secrets).is_ok(),
        Err(_) => false,
    }
}

/// Secrets whose board `map` takes.
fn taken_by(map: &MapExport, count: usize) -> Vec<Secrets> {
    let found: Vec<_> = (0..200)
        .map(Secrets::from_seed)
        .filter(|&s| takes_board(map, s))
        .take(count)
        .collect();
    assert_eq!(found.len(), count, "the map takes too few boards");
    found
}

/// A map that loads and admits but refuses every board: one raid start is walled in.
fn walled_in(map: MapExport) -> MapExport {
    let w = map.map.w as usize;
    // Any start whose ring keeps the map valid (no spawn, chest or camp spot under it).
    for start in &map.map.spawn_pool {
        let (x, y) = ((start.x / 32.0) as usize, (start.y / 32.0) as usize);
        let mut walled = map.clone();
        for dy in 0..5 {
            for dx in 0..5 {
                if dx == 0 || dx == 4 || dy == 0 || dy == 4 {
                    let i = (y + dy - 2) * w + x + dx - 2;
                    if walled.map.tiles[i] == TILE_FLOOR {
                        walled.map.tiles[i] = TILE_WALL;
                    }
                }
            }
        }
        // A camp's recorded area is its territory's floor count.
        for (c, camp) in walled.map.camps.iter_mut().enumerate() {
            camp.area = walled
                .map
                .tiles
                .iter()
                .zip(&walled.map.territory_grid)
                .filter(|&(&t, &owner)| t == TILE_FLOOR && usize::from(owner) == c + 1)
                .count() as u32;
        }
        let refuses = into_arena(walled.clone())
            .is_ok_and(|arena| map_admission::needs_repair(&arena, Secrets::from_seed(0)).is_err());
        if refuses {
            return walled;
        }
    }
    panic!("no start can be walled in");
}

struct Folder(PathBuf);

impl Folder {
    fn new(name: &str) -> Self {
        let path = std::env::temp_dir().join(format!("rh-atlas-{}-{name}", std::process::id()));
        let _ = std::fs::remove_dir_all(&path);
        std::fs::create_dir_all(&path).unwrap();
        Self(path)
    }

    fn saved(name: &str, maps: &[MapExport]) -> (Self, Atlas) {
        let folder = Self::new(name);
        Atlas::save(&folder.0, "abc1234", maps).unwrap();
        let atlas = Atlas::open(&folder.0).unwrap();
        (folder, atlas)
    }
}

impl Drop for Folder {
    fn drop(&mut self) {
        let _ = std::fs::remove_dir_all(&self.0);
    }
}

/// SplitMix64.
fn entropy(seed: u64) -> Box<dyn FnMut() -> u64 + Send> {
    let mut state = seed;
    Box::new(move || {
        state = state.wrapping_add(0x9e37_79b9_7f4a_7c15);
        let mut z = state;
        z = (z ^ (z >> 30)).wrapping_mul(0xbf58_476d_1ce4_e5b9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94d0_49bb_1331_11eb);
        z ^ (z >> 31)
    })
}

#[test]
fn a_saved_map_gives_a_client_the_bytes_the_live_maker_gives() {
    let seeds = [1u32, 5];
    let made: Vec<_> = seeds.iter().map(|&s| live(s)).collect();
    let (folder, atlas) = Folder::saved("bytes", &made);
    assert_eq!(atlas.maps.len(), 2);
    for (i, (saved, seed)) in atlas.maps.iter().zip(seeds).enumerate() {
        assert_eq!(saved.number as usize, i + 1);
        assert_eq!(saved.commit, "abc1234");
        assert!(saved.export == made[i], "seed {seed}: the export changed");
        let len = std::fs::metadata(folder.0.join(&saved.file)).unwrap().len();
        assert!(len <= MAX_FILE, "seed {seed}: {len} bytes");
        let ours = saved.assets().unwrap();
        let theirs = admit_made(NaturalMaker.make_dressed(seed).unwrap().unwrap()).unwrap();
        assert_eq!(ours.welcome_map.anchor_count(), 5);
        assert!(bytes(&ours) == bytes(&theirs), "seed {seed}: Welcome bytes");
        assert!(ours.arena.map.tiles == theirs.arena.map.tiles);
        assert!(ours.arena.map.layers() == theirs.arena.map.layers());
        assert_eq!(ours.arena.spawns, theirs.arena.spawns);
    }
}

#[test]
fn a_missing_or_damaged_folder_is_refused_and_named() {
    let fails = |dir: &Path, names: &str| {
        let error = Atlas::open(dir).expect_err(names);
        assert!(error.contains(names), "{error:?} does not name {names}");
    };
    let made = [live(1)];
    let (folder, atlas) = Folder::saved("damaged", &made);
    let file = folder.0.join(&atlas.maps[0].file);
    let manifest = folder.0.join("manifest.json");
    let good_file = std::fs::read(&file).unwrap();
    let good_manifest = std::fs::read(&manifest).unwrap();

    fails(&folder.0.join("not-here"), "not-here");

    let mut flipped = good_file.clone();
    let middle = flipped.len() / 2;
    flipped[middle] ^= 1;
    std::fs::write(&file, flipped).unwrap();
    fails(&folder.0, &atlas.maps[0].file);
    std::fs::remove_file(&file).unwrap();
    fails(&folder.0, &atlas.maps[0].file);
    std::fs::write(&file, good_file).unwrap();

    let mut json: serde_json::Value = serde_json::from_slice(&good_manifest).unwrap();
    assert_eq!(json["maps"].as_array().map(Vec::len), Some(1));
    json["format"] = 999.into();
    std::fs::write(&manifest, serde_json::to_vec(&json).unwrap()).unwrap();
    fails(&folder.0, "format");
    std::fs::write(&manifest, good_manifest).unwrap();
    assert!(Atlas::open(&folder.0).is_ok());

    assert!(
        MapPool::start_atlas(Atlas { maps: Vec::new() }, entropy(1)).is_err(),
        "a server with no saved maps must not start"
    );
}

#[test]
fn every_map_is_drawn_once_a_round_and_never_twice_in_a_row() {
    for len in [6usize, 7, 50, 200] {
        let mut sources: Vec<Box<dyn FnMut() -> u64 + Send>> =
            vec![Box::new(|| 0), Box::new(|| u64::MAX)];
        sources.extend((0..40).map(entropy));
        for (k, source) in sources.into_iter().enumerate() {
            let mut deck = Deck::new(len, source);
            let drawn: Vec<_> = (0..len * 5).map(|_| deck.draw()).collect();
            for round in drawn.chunks(len) {
                let seen: BTreeSet<_> = round.iter().copied().collect();
                assert_eq!(seen.len(), len, "len {len} source {k}: {round:?}");
                assert!(seen.iter().all(|&i| i < len));
            }
            assert!(
                drawn.windows(2).all(|w| w[0] != w[1]),
                "len {len} source {k}: a map twice in a row"
            );
        }
    }
    // Shuffled by the entropy: forty sources give forty-odd different first rounds, and rounds differ.
    let orders: BTreeSet<Vec<usize>> = (0..40)
        .map(|k| {
            let mut deck = Deck::new(50, entropy(k));
            (0..50).map(|_| deck.draw()).collect()
        })
        .collect();
    assert!(orders.len() >= 39, "{} different orders", orders.len());
    let mut deck = Deck::new(50, entropy(7));
    let first: Vec<_> = (0..50).map(|_| deck.draw()).collect();
    let second: Vec<_> = (0..50).map(|_| deck.draw()).collect();
    assert!(first != second);
    let mut one = Deck::new(1, entropy(1));
    assert_eq!((one.draw(), one.draw()), (0, 0));
}

#[test]
fn a_saved_pool_serves_the_saved_maps_in_the_order_of_its_entropy() {
    let made = [live(1), live(4), live(5)];
    let (_folder, atlas) = Folder::saved("order", &made);
    let run = |source| {
        let pool = MapPool::start_atlas(atlas.clone(), source).unwrap();
        let seeds: Vec<u32> = (0..9)
            .map(|_| {
                let (map, served) = pool.take_served();
                assert!(!served.configured);
                let seed = served.seed.unwrap();
                let saved = atlas
                    .maps
                    .iter()
                    .find(|m| m.export.map.seed == i64::from(seed))
                    .unwrap();
                assert_eq!(served.hash, Some(saved.export.legacy_map_hash_u32));
                assert_eq!(map.welcome_map.anchor_count(), 5);
                assert!(bytes(&map) == bytes(&saved.assets().unwrap()));
                seed
            })
            .collect();
        let stats = pool.stats();
        assert_eq!((stats.served, stats.fallbacks, stats.configured), (9, 0, 0));
        seeds
    };
    let seeds = run(entropy(3));
    for round in seeds.chunks(3) {
        assert_eq!(round.iter().collect::<BTreeSet<_>>().len(), 3, "{seeds:?}");
    }
    assert!(seeds.windows(2).all(|w| w[0] != w[1]), "{seeds:?}");
    assert_eq!(run(entropy(3)), seeds);
    assert!((4..20).any(|k| run(entropy(k)) != seeds));
}

#[test]
fn a_board_is_fitted_on_a_copy_of_the_saved_map() {
    let made = [live(1)];
    let (_folder, atlas) = Folder::saved("copy", &made);
    let pool = MapPool::start_atlas(atlas, entropy(1)).unwrap();
    let original = bytes(&pool.take());
    for secrets in taken_by(&made[0], 4) {
        let (map, served) = pool.take_for_board(secrets).unwrap();
        assert_eq!(served.seed, Some(1));
        assert_eq!(map_admission::needs_repair(&map.arena, secrets), Ok(false));
        assert_eq!(map.welcome_map.anchor_count(), 5);
        assert!(crate::public_ground::matches_static_map(
            &map.welcome_map,
            &map.arena.map
        ));
        assert!(bytes(&pool.take()) == original, "the saved map changed");
    }
}

#[test]
fn a_refused_board_moves_on_to_another_saved_map_and_nothing_is_generated() {
    let good = live(4);
    let bad = walled_in(live(1));
    let boards = taken_by(&good, 4);

    // Five maps that refuse and one that fits: every room finds the one, within the bound.
    let mut maps = vec![bad.clone(); 5];
    maps.push(good.clone());
    assert!(maps.len() <= BOARD_TRIES);
    let (_folder, atlas) = Folder::saved("refused", &maps);
    let pool = MapPool::start_atlas(atlas, entropy(9)).unwrap();
    for (i, &secrets) in boards.iter().cycle().take(12).enumerate() {
        let (map, served) = pool.take_for_board(secrets).expect("the good map");
        assert_eq!(served.seed, Some(4), "room {i}");
        assert_eq!(map_admission::needs_repair(&map.arena, secrets), Ok(false));
    }

    // Nothing saved fits: an error, not a freshly generated map.
    let (_folder, atlas) = Folder::saved("none", &[bad.clone(), bad]);
    let pool = MapPool::start_atlas(atlas, entropy(9)).unwrap();
    assert!(pool.take_for_board(boards[0]).is_err());
}

#[test]
fn the_server_takes_its_natural_maps_from_the_saved_folder() {
    let atlas = Atlas::embedded().unwrap();
    let saved: BTreeSet<u32> = atlas
        .maps
        .iter()
        .map(|m| u32::try_from(m.export.map.seed).unwrap())
        .collect();
    let pool = MapPool::start_natural(None).unwrap();
    let served: BTreeSet<u32> = (0..atlas.maps.len())
        .map(|_| pool.take_served().1.seed.unwrap())
        .collect();
    assert_eq!(served, saved, "each saved map once before any repeats");
    for k in 0..4 {
        let (_, served) = pool.take_for_board(Secrets::from_seed(k)).unwrap();
        assert!(saved.contains(&served.seed.unwrap()));
    }
}

#[test]
fn every_shipped_map_is_sound_and_takes_its_boards() {
    let atlas = Atlas::embedded().unwrap();
    let folder = Path::new(env!("CARGO_MANIFEST_DIR")).join("maps/natural");
    let on_disk = Atlas::open(&folder).unwrap();
    let len = atlas.maps.len();
    assert!((6..=200).contains(&len), "{len} maps");
    assert_eq!(on_disk.maps.len(), len, "rebuild: the folder changed");
    let numbers: BTreeSet<_> = atlas.maps.iter().map(|m| m.number).collect();
    let seeds: BTreeSet<_> = atlas.maps.iter().map(|m| m.export.map.seed).collect();
    assert_eq!((numbers.len(), seeds.len()), (len, len));
    let check = |m: &SavedMap| {
        let name = &m.file;
        let size = std::fs::metadata(folder.join(name)).unwrap().len();
        assert!(size <= MAX_FILE, "{name}: {size} bytes");
        assert!(!m.commit.is_empty(), "{name}: no generator commit");
        assert_eq!(
            format!("{:08x}", m.export.legacy_map_hash_u32),
            map_hash::map_hash(&m.export.map),
            "{name}"
        );
        assert_eq!(m.assets().unwrap().welcome_map.anchor_count(), 5, "{name}");
        let refused = (0..BOARDS)
            .filter(|&k| !takes_board(&m.export, Secrets::from_seed(k)))
            .count();
        assert_eq!(refused, 0, "{name}: refuses {refused} of {BOARDS} boards");
    };
    thread::scope(|scope| {
        for chunk in atlas.maps.chunks(len.div_ceil(4)) {
            scope.spawn(move || chunk.iter().for_each(check));
        }
    });
    for (a, b) in atlas.maps.iter().zip(&on_disk.maps) {
        assert!(a.export == b.export, "rebuild: {} changed", b.file);
    }
}

#[test]
fn the_review_measures_the_land_and_counts_refused_boards() {
    let map = live(1);
    let got = review::measure(&map).unwrap();
    let cells = map.map.tiles.len() as f64;
    let share = |n: usize| n as f64 / cells;
    let floor = map.map.tiles.iter().filter(|&&t| t == TILE_FLOOR).count();
    assert!((got.floor_share - share(floor)).abs() < 1e-9);
    for zone in 0..5u8 {
        let owned = map
            .map
            .region_grid
            .iter()
            .filter(|&&r| r == zone + 1)
            .count();
        assert!((got.region_share[usize::from(zone)] - share(owned)).abs() < 1e-9);
    }
    for spread in [
        got.camp_walk_spread,
        got.chest_walk_spread,
        got.centre_walk_spread,
    ] {
        assert!(spread.is_finite() && spread > 0.0, "{got:?}");
    }
    assert!((1..=map.map.w).contains(&got.longest_border), "{got:?}");

    let bad = walled_in(map.clone());
    assert_eq!(review::board_refusals(&bad, 8), 8);
    let refused = (0..8)
        .filter(|&k| !takes_board(&map, Secrets::from_seed(k)))
        .count() as u64;
    assert_eq!(review::board_refusals(&map, 8), refused);
}

#[test]
fn the_pick_leaves_out_near_copies() {
    let (a, b) = (live(1), live(5));
    let same = review::likeness(&a, &a);
    let other = review::likeness(&a, &b);
    assert!((same - 1.0).abs() < 1e-9, "{same}");
    assert!((0.0..0.99).contains(&other), "{other}");
    assert!((other - review::likeness(&b, &a)).abs() < 1e-9);

    // Candidates 0 and 1 are the same map; 1 scores higher than 2 and 3.
    let scores = [1.0, 0.99, 0.5, 0.4];
    let alike = |i: usize, j: usize| {
        if i == j || i.max(j) == 1 {
            1.0
        } else {
            0.0
        }
    };
    let pick = |want| {
        let mut p = review::pick_spread(&scores, alike, want);
        p.sort_unstable();
        p
    };
    assert_eq!(pick(3), [0, 2, 3]);
    assert_eq!(pick(4), [0, 1, 2, 3]);
    assert_eq!(pick(9), [0, 1, 2, 3]);
    assert_eq!(review::pick_spread(&scores, |_, _| 0.0, 2).len(), 2);
    assert!(review::pick_spread(&scores, |_, _| 0.0, 2).contains(&0));
}

#[test]
fn the_live_generator_is_reachable_only_by_its_own_flag() {
    let parse = |s: &str| {
        let args: Vec<_> = s.split_whitespace().map(str::to_owned).collect();
        crate::runtime::Settings::from_args(&args)
    };
    let base = "--runtime source-arena --map x --map-pool --signature-landmarks";
    let saved = parse(&format!("{base} --natural-geography"))
        .unwrap()
        .unwrap();
    assert!(!saved.natural_live);
    let flagged = parse(&format!("{base} --natural-geography --natural-live"))
        .expect("--natural-live")
        .unwrap();
    assert!(flagged.natural_live && flagged.natural_geography);
    assert!(parse(&format!("{base} --natural-live")).is_err());
}

/// Not part of the gate (a generator change must not be blocked by it). Run after one:
/// `cargo test --release -p rh-server --lib saved_maps_match_the_generator -- --ignored`
#[test]
#[ignore = "reports stale saved maps after a generator change"]
fn saved_maps_match_the_generator() {
    let atlas = Atlas::embedded().unwrap();
    let style = NaturalMaker.quest_map_style();
    let stale: Vec<u32> = thread::scope(|scope| {
        let workers: Vec<_> = atlas
            .maps
            .chunks(atlas.maps.len().div_ceil(6).max(1))
            .map(|chunk| {
                scope.spawn(move || {
                    let differs = |m: &&SavedMap| {
                        let seed = u32::try_from(m.export.map.seed).unwrap();
                        style.generate(seed, true).unwrap().as_ref() != Some(&m.export)
                    };
                    chunk
                        .iter()
                        .filter(differs)
                        .map(|m| m.number)
                        .collect::<Vec<_>>()
                })
            })
            .collect();
        workers
            .into_iter()
            .flat_map(|w| w.join().unwrap())
            .collect()
    });
    assert!(
        stale.is_empty(),
        "{} of {} saved maps (numbers {stale:?}) no longer match the generator. They still serve as saved. To remake: \
         cargo run --release -p rh-server --example map_atlas (see docs/backlog/packets/P-MAP-ATLAS-1.md, \"Remaking the \
         saved maps\"), look at the new sheets, then save the chosen seeds into crates/rh-server/maps/natural.",
        stale.len(),
        atlas.maps.len()
    );
}
