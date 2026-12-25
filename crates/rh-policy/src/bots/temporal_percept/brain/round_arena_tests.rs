//! P-MAP-COLISEUM-2: what a bot's map says of the round arena. Its walks to the arena end on open floor, not in the obelisk;
//! on an older arena they end where they always did.
use super::compose14::brain_map;
use rh_sim::constants::{MASK_MOVE, PLAYER_RADIUS};
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use rh_sim::{Arena, Vec2};

fn arena(layout: &coliseum::FixedLayout) -> Arena {
    let options = pipeline::Options {
        decor: false,
        ..pipeline::Options::default()
    };
    let map = (1..=4)
        .find_map(|seed| {
            pipeline::Pipeline::new(layout)
                .certified_styled(seed, options)
                .expect("the generator runs")
        })
        .expect("a certified map");
    let hash = map_hash::map_hash(&map);
    let file = rh_sim::mapdata::MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&hash, 16).expect("a hash"),
        map,
    };
    file.validate()
        .expect("an admitted map")
        .into_arena()
        .expect("an arena")
}

#[test]
fn a_bots_way_to_the_arena_ends_on_open_floor() {
    let round = arena(&coliseum::round_layout());
    assert!(!round.map.is_floor(80, 80), "no obelisk in the middle");
    let map = brain_map(&round).strategy;
    let middle = |p: Vec2| (p.x / 32., p.y / 32.);
    assert_eq!(middle(map.coliseum.centre), (80.5, 80.5), "for directions");
    for (what, to) in [
        ("arena", map.coliseum.inside),
        ("map's middle", map.centre()),
    ] {
        assert!(
            rh_sim::geometry::circle_clear(&round.map, to, PLAYER_RADIUS, MASK_MOVE),
            "the walk to the {what} ends in stone at {:?}",
            middle(to)
        );
    }

    let older = brain_map(&arena(&coliseum::grand_layout())).strategy;
    assert_eq!(older.coliseum.inside, older.coliseum.centre);
    assert_eq!(middle(older.centre()), (80., 80.));
}
