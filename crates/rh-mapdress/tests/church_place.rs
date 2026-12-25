//! Oracle of P-MAP-FAITH-2: no scenery stands in the marker's place beside the church (`church_place` in the support
//! file, shared with rh-sim's oracle). Natural maps as `rh-server`'s `NaturalMaker` makes them. Brief:
//! `docs/backlog/packets/P-MAP-FAITH-2.md`.
#[path = "../../rh-sim/tests/support/temple_church.rs"]
mod temple_church;
use rh_mapdress::{dress_natural, Rules};
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use std::collections::BTreeSet;
use temple_church::{church_front, church_place, Cell};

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
        let front =
            church_front(&map).unwrap_or_else(|| panic!("seed {seed}: the church is not the plan"));
        let place: BTreeSet<Cell> = church_place(&map, front).into_iter().collect();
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
