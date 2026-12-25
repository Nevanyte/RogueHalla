//! The server, including its cold start, must actually select the opted-in geography.
use rh_protocol::{GroundMode, Writer};
use rh_server::{
    map_pool::{admit_made, atlas::Atlas, MapMaker, MapPool, NaturalMaker},
    room::MapAssets,
    runtime::{shipped_dress_rules, Settings},
};
use rh_sim::mapgen::{coliseum, map_hash, pipeline::Pipeline};
use std::sync::Arc;

fn parse(s: &str) -> Result<Option<Settings>, String> {
    Settings::from_args(&s.split_whitespace().map(str::to_owned).collect::<Vec<_>>())
}

#[test]
fn explicit_grand_signature_flag_with_separate_optional_public_seed() {
    let base = "--runtime source-arena --map x --map-pool --signature-landmarks";
    let natural = format!("{base} --natural-geography");
    let legacy = parse(base).unwrap().unwrap();
    assert!(!legacy.natural_geography && legacy.natural_seed.is_none());
    let random = parse(&natural).unwrap().unwrap();
    assert!(random.natural_geography && random.natural_seed.is_none());
    let fixed = parse(&format!("{natural} --natural-seed 0"))
        .unwrap()
        .unwrap();
    assert!(fixed.natural_geography && fixed.natural_seed == Some(0));
    for bad in [
        "--natural-geography",
        "--runtime core --natural-geography",
        "--runtime training --natural-geography",
        "--runtime source-arena --map x --natural-geography",
        "--runtime source-arena --map x --map-pool --natural-geography",
    ] {
        assert!(parse(bad).is_err(), "{bad}");
    }
    for extra in [
        "--legacy-coliseum",
        "--natural-geography",
        "--natural-seed",
        "--natural-seed -1",
        "--natural-seed 4294967296",
        "--natural-seed 1 --natural-seed 2",
        "--natural-seed=1",
    ] {
        assert!(parse(&format!("{natural} {extra}")).is_err(), "{extra}");
    }
    assert!(parse(&format!("{base} --natural-seed 1")).is_err());
}

fn encode(a: &MapAssets) -> Vec<u8> {
    let m = &a.welcome_map;
    let mut w = Writer::with_capacity(m.encoded_len_for_mode(GroundMode::All));
    m.write_with_mode(&mut w, GroundMode::All);
    w.finish()
}

#[test]
fn fixed_takes_are_cached_and_random_start_never_drops_back_to_a_plain_map() {
    let pool = MapPool::start_natural(Some(1)).unwrap();
    let (a, first) = pool.take_served();
    let (b, second) = pool.take_served();
    assert!(Arc::ptr_eq(&a.welcome_map, &b.welcome_map));
    assert_eq!(first, second);
    assert_eq!(first.seed, Some(1));
    assert!(first.hash.is_some() && !first.configured);
    assert_eq!(a.welcome_map.anchor_count(), 5);
    let actual = admit_made(NaturalMaker.make_dressed(1).unwrap().unwrap()).unwrap();
    assert!(encode(&a) == encode(&actual));
    // P-MAP-ATLAS-1: a random start serves a saved map, which a later generator need not reproduce.
    let fresh = MapPool::start_natural(None).unwrap().take();
    assert_eq!(fresh.welcome_map.anchor_count(), 5);
    let seed = fresh.arena.map.layers().unwrap().data().seed;
    let atlas = Atlas::embedded().unwrap();
    let saved = atlas.maps.iter().find(|m| m.export.map.seed == seed);
    let again = saved.expect("a saved map").assets().unwrap();
    assert!(encode(&fresh) == encode(&again));
}

// P-MAP-SCENERY-1 replaced WORLD-03's even border scatter with groups that have a cause; how they group is measured in
// rh-mapdress/tests/natural_scenery.rs. Here: the shipped map keeps its ground, and props stand on open floor inside it.
#[test]
fn actual_natural_maps_keep_their_terrain_and_dress_open_floor() {
    let fixed = coliseum::round_layout();
    let options = NaturalMaker.quest_map_style().options();
    let generator = Pipeline::new(&fixed).with_natural_geography();
    for seed in 1..=4 {
        let m = generator.certified_styled(seed, options).unwrap().unwrap();
        let made = NaturalMaker.make_dressed(seed as u32).unwrap().unwrap();
        assert!(made.arena.map.tiles == m.tiles);
        assert_eq!(made.anchors, m.anchors);
        let hash = u64::from_str_radix(&map_hash::map_hash(&m), 16).unwrap();
        let before = rh_mapdress::dress(&m, hash, shipped_dress_rules().unwrap());
        let after = made.dressing.as_ref().unwrap();
        assert!(before.ground_variants == after.ground_variants);
        assert!(!after.props.is_empty());
        for p in &after.props {
            let (x, y) = (usize::from(p.x) / 32, usize::from(p.y) / 32);
            assert_eq!(
                m.tiles[y * 160 + x],
                0,
                "seed {seed}: prop {p:?} at {x}, {y}"
            );
        }
        assert!(admit_made(made).is_ok());
    }
}
