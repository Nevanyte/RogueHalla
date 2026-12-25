//! Verify the selected map against a fresh generation, including decoration and repaired metadata.
use super::*;
use rh_protocol::{GroundMode, Writer};
use rh_sim::{mapdata::ZoneAnchor, Secrets};
use std::time::Instant;

fn encoded(map: &MapAssets) -> Vec<u8> {
    let mut out = Writer::with_capacity(map.welcome_map.encoded_len_for_mode(GroundMode::All));
    map.welcome_map.write_with_mode(&mut out, GroundMode::All);
    out.finish()
}

fn check_source(base: &MapAssets, anchors: Vec<ZoneAnchor>, seed: u32) {
    assert_eq!(anchors.len(), 5);
    let mut original = base
        .arena
        .map
        .layers()
        .unwrap()
        .to_export(&base.arena.map.tiles)
        .unwrap();
    original.map.anchors = anchors;
    let style = NaturalMaker.quest_map_style();
    let fresh = style.generate(seed, true).unwrap().unwrap();
    assert!(
        original == fresh,
        "incorrect recovered source map on seed {seed}"
    );
}

#[test]
fn queued_candidate_carries_its_own_five_anchors() {
    let other = admit_made(NaturalMaker.make_dressed(5).unwrap().unwrap()).unwrap();
    let pool = MapPool::with(
        other,
        Arc::new(NaturalMaker),
        Box::new(|| 1),
        MapPoolOptions {
            target: 1,
            refill_at: 0,
            hang: Duration::from_secs(45),
            ..Default::default()
        },
    );
    let start = Instant::now();
    while pool.size() == 0 {
        assert!(start.elapsed() < Duration::from_secs(40));
        thread::sleep(Duration::from_millis(25));
    }
    let (map, id, anchors) = pool.take_selected();
    assert_eq!(id.seed, Some(1));
    check_source(&map, anchors, 1);
}

#[test]
fn fixed_map_preparation_matches_regeneration_without_contaminating_later_rooms() {
    let mut changed = 0;
    for seed in [1, 5] {
        let pool = MapPool::start_natural(Some(seed)).unwrap();
        let (base, id, anchors) = pool.take_selected();
        check_source(&base, anchors, seed);
        let original = encoded(&base);
        for k in [0, 1, 2, 3] {
            let input = Secrets::from_seed(k);
            // Compare the fresh 0..24 search at the same original draw.
            let expected =
                prepare_board(base.clone(), input, NaturalMaker.quest_map_style(), true).unwrap();
            let (actual, selected) = pool.take_for_board(input).unwrap();
            assert_eq!(selected, id);
            assert!(expected.arena.map.tiles == actual.arena.map.tiles);
            assert!(expected.arena.map.layers() == actual.arena.map.layers());
            assert_eq!(expected.arena.spawns, actual.arena.spawns);
            assert!(encoded(&expected) == encoded(&actual));
            changed += usize::from(actual.arena.map.layers() != base.arena.map.layers());
            let next = pool.take();
            assert!(Arc::ptr_eq(&base.arena, &next.arena));
            assert!(encoded(&next) == original);
        }
    }
    assert!(changed > 0);
}
