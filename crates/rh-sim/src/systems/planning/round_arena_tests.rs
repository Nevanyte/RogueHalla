//! P-MAP-COLISEUM-2: starts are dealt by the length of their walk to the arena. Where the middle is stone that walk ends on
//! the tile inside; a goal in stone would end on the nearest floor and favour one side without a word.
use super::deal::spawn_walks;
use crate::constants::PLAYER_RADIUS;
use crate::mapgen::{coliseum, map_hash, pipeline};
use crate::{pathfind::Pathfinder, Vec2};

#[test]
fn starts_are_dealt_by_the_walk_to_the_tile_inside() {
    let layout = coliseum::round_layout();
    let options = pipeline::Options {
        decor: false,
        ..pipeline::Options::default()
    };
    let native = (1..=4)
        .find_map(|seed| {
            pipeline::Pipeline::new(&layout)
                .certified_styled(seed, options)
                .expect("the generator runs")
        })
        .expect("a certified map");
    let inside = native.coliseum.inside();
    let hash = map_hash::map_hash(&native);
    let file = crate::mapdata::MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&hash, 16).expect("a hash"),
        map: native,
    };
    let admitted = file.validate().expect("an admitted map");
    let map = admitted.into_arena().expect("an arena").map;
    assert!(!map.is_floor(80, 80), "no obelisk in the middle");
    let mut finder = Pathfinder::default();
    let starts = &map.layers().unwrap().data().spawn_pool;
    let want: Vec<Option<f64>> = starts
        .iter()
        .map(|s| {
            let mut at = Vec2::new(s.x, s.y);
            let to = Vec2::new(inside.x, inside.y);
            let mut length = 0.;
            for next in finder.find_path(&map, at, to, PLAYER_RADIUS) {
                let (dx, dy) = (next.x - at.x, next.y - at.y);
                length += crate::math::sqrt(dx * dx + dy * dy);
                at = next;
            }
            Some(length)
        })
        .collect();
    assert_eq!(spawn_walks(&map), want);
}
