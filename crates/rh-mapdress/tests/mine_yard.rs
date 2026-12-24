//! Oracle of P-MAP-LAVA-3: no scenery stands in the yard before the volcano's mine front. Which tiles
//! these are depends on the way the volcano lies (`Turn::yard` in the support file, shared with rh-sim's oracle). Natural maps as `rh-server`'s `NaturalMaker` makes them. Brief:
//! `docs/backlog/packets/P-MAP-LAVA-3.md`.
#[path = "../../rh-sim/tests/support/mine_yard.rs"]
mod mine_yard;
use mine_yard::{corner, turn_of, Cell};
use rh_mapdress::{dress_natural, Rules};
use rh_sim::mapgen::landmarks::signature::DEFAULT_DEFINITION;
use rh_sim::mapgen::{coliseum, map_hash, pipeline};
use std::collections::BTreeSet;

#[test]
fn no_scenery_stands_in_the_mines_yard() {
    let layout = coliseum::grand_layout();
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
        let turn = turn_of(&map, DEFAULT_DEFINITION.lava)
            .unwrap_or_else(|| panic!("seed {seed}: the volcano is not the approved plan"));
        let c = corner(&map);
        let yard: BTreeSet<Cell> = turn.yard().iter().map(|p| (c.0 + p.0, c.1 + p.1)).collect();
        let on: Vec<(u8, Cell)> = dress_natural(&map, hash, &rules)
            .props
            .iter()
            .map(|p| (p.kind, (i32::from(p.x) / 32, i32::from(p.y) / 32)))
            .filter(|(_, c)| yard.contains(c))
            .collect();
        assert!(
            on.is_empty(),
            "seed {seed}: (kind, tile) in the yard {on:?}"
        );
    }
    assert!(dressed >= 15, "{dressed} of 16 seeds gave a map");
}
