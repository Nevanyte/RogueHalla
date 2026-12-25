//! Oracle of P-MAP-ICEHALL-1: no scenery stands in the marker's place beside the ice hall (`Turn::place` in the support
//! file, shared with rh-sim's oracle). Natural maps as `rh-server`'s `NaturalMaker` makes them. Brief:
//! `docs/backlog/packets/P-MAP-ICEHALL-1.md`.
#[path = "../../rh-sim/tests/support/ice_hall.rs"]
mod ice_hall;
use ice_hall::{corner, turn_of, Cell};
use rh_mapdress::{dress_natural, Rules};
use rh_sim::mapgen::landmarks::signature::DEFAULT_DEFINITION;
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use std::collections::BTreeSet;

#[test]
fn no_scenery_stands_in_the_markers_place() {
    let layout = coliseum::round_layout();
    let generator = pipeline::Pipeline::new(&layout).with_natural_geography();
    let options = pipeline::Options {
        signature: true,
        decor: false,
        ..pipeline::Options::default()
    };
    let rules = Rules::starter();
    let mut dressed = 0;
    for seed in 1..=16 {
        let Some(map) = generator
            .certified_styled(seed, options)
            .expect("generator runs")
        else {
            continue;
        };
        dressed += 1;
        let hash = u64::from_str_radix(&map_hash::map_hash(&map), 16).expect("hex hash");
        let turn = turn_of(&map, DEFAULT_DEFINITION.ice)
            .unwrap_or_else(|| panic!("seed {seed}: the ice hall is not the plan"));
        let c = corner(&map);
        let place: BTreeSet<Cell> = turn
            .place()
            .iter()
            .map(|p| (c.0 + p.0, c.1 + p.1))
            .collect();
        let on: Vec<(u8, Cell)> = dress_natural(&map, hash, &rules)
            .props
            .iter()
            .map(|p| (p.kind, (i32::from(p.x) / 32, i32::from(p.y) / 32)))
            .filter(|(_, c)| place.contains(c))
            .collect();
        assert!(
            on.is_empty(),
            "seed {seed}: (kind, tile) in the place {on:?}"
        );
    }
    assert!(dressed >= 15, "{dressed} of 16 seeds gave a map");
}
