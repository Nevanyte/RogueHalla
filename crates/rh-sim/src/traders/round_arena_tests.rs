//! P-MAP-COLISEUM-2: on a map without a free place a trader starts inside the arena, on floor also where the middle is stone.
use super::runtime::inside_arena;
use crate::constants::{MASK_MOVE, PLAYER_RADIUS};
use crate::mapgen::{coliseum, map_hash, pipeline};
use crate::{Secrets, Sim, SimConfig};

#[test]
fn a_trader_without_a_place_starts_on_floor_inside_the_arena() {
    for (layout, stone) in [
        (coliseum::grand_layout(), false),
        (coliseum::round_layout(), true),
    ] {
        let options = pipeline::Options {
            decor: false,
            ..pipeline::Options::default()
        };
        let map = (1..=4)
            .find_map(|seed| {
                pipeline::Pipeline::new(&layout)
                    .certified_styled(seed, options)
                    .expect("the generator runs")
            })
            .expect("a certified map");
        let hash = map_hash::map_hash(&map);
        let file = crate::mapdata::MapExport {
            format: "rh-map/2".into(),
            legacy_map_hash_u32: u32::from_str_radix(&hash, 16).expect("a hash"),
            map,
        };
        let admitted = file.validate().expect("an admitted map");
        let arena = admitted.into_arena().expect("an arena");
        assert_eq!(!arena.map.is_floor(80, 80), stone, "stone in the middle");
        let sim = Sim::new(SimConfig::default(), arena, Secrets::from_seed(1));
        let map = &sim.k.arena.map;
        let at = inside_arena(&sim.k).expect("the map has an arena");
        assert!(
            crate::geometry::circle_clear(map, at, PLAYER_RADIUS, MASK_MOVE),
            "a trader would start in stone at {at:?}"
        );
        assert!(map.layers().unwrap().is_coliseum_at_world(at.x, at.y));
    }
}
