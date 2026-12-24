//! P-MAP-COLISEUM-2 (server): newly made grand maps carry the round arena; saved maps with the older one still load, are
//! served as they are and keep their pickups where they were.
use rh_server::map_pool::{admit_made, atlas::Atlas, MapMaker, NaturalMaker, StyledMaker};
use rh_sim::constants::TILE;
use rh_sim::{Arena, ContainerKind, Secrets, Sim, SimConfig};

const ROUND: (i32, i32, u32, u32) = (60, 60, 40, 40);
const OCTAGON: (i32, i32, u32, u32) = (62, 62, 36, 36);
const LEGACY: (i32, i32, u32, u32) = (71, 71, 18, 18);

fn rect(arena: &Arena) -> (i32, i32, u32, u32) {
    let r = arena.map.layers().expect("layers").coliseum().rect;
    (r.x, r.y, r.w, r.h)
}

/// The healing pickups of a new world on `arena`, in tiles.
fn pickups(arena: &Arena) -> Vec<(f64, f64)> {
    let sim = Sim::new(SimConfig::default(), arena.clone(), Secrets::from_seed(3));
    let all = sim.containers().iter();
    all.filter(|c| c.kind == ContainerKind::Heal)
        .map(|c| (c.at.x / TILE, c.at.y / TILE))
        .collect()
}

#[test]
fn new_maps_carry_the_round_arena() {
    let made = (1..=4)
        .find_map(|seed| NaturalMaker.make_dressed(seed).expect("the maker runs"))
        .expect("a natural map");
    assert_eq!(rect(&made.arena), ROUND, "natural maps");
    assert_eq!(
        pickups(&made.arena),
        [(80., 75.5), (84.5, 80.), (80., 84.5), (75.5, 80.)]
    );
    let served = admit_made(made).expect("a room takes it");
    assert_eq!(rect(&served.arena), ROUND);

    for (grand_coliseum, want) in [(true, ROUND), (false, LEGACY)] {
        let maker = StyledMaker {
            signature: false,
            grand_coliseum,
        };
        let arena = (1..=4)
            .find_map(|seed| maker.make(seed).expect("the maker runs"))
            .expect("a styled map");
        assert_eq!(rect(&arena), want, "grand_coliseum {grand_coliseum}");
    }
}

/// Every map in `maps/natural` is one of the two grand arenas and has its own pickups; a saved map is not remade.
#[test]
fn saved_maps_keep_the_arena_they_were_made_with() {
    let atlas = Atlas::embedded().expect("the saved maps load");
    assert!(!atlas.maps.is_empty());
    for saved in &atlas.maps {
        let assets = saved
            .assets()
            .unwrap_or_else(|e| panic!("{}: {e}", saved.file));
        let file = saved.export.map.coliseum.rect;
        assert_eq!(rect(&assets.arena), (file.x, file.y, file.w, file.h));
        let want = match rect(&assets.arena) {
            OCTAGON => [(79.5, 79.5), (80.5, 79.5), (79.5, 80.5), (80.5, 80.5)],
            ROUND => [(80., 75.5), (84.5, 80.), (80., 84.5), (75.5, 80.)],
            other => panic!("{}: arena {other:?}", saved.file),
        };
        assert_eq!(pickups(&assets.arena), want, "{}", saved.file);
    }
}
