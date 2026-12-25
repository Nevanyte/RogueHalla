// Whether a finished map holds the places its quests visit: the quest rules themselves are asked (`placement::plan`). Used by
// the P-MAP-QUEST-LAND-1 oracle and by the rates over 200 natural maps.
use rh_sim::mapdata::{GameMapData, MapExport};
use rh_sim::mapgen::map_hash::map_hash;
use rh_sim::quests::board::placement;
use std::collections::BTreeMap;

/// What refuses the map, over twenty boards that deal every ordered pair of every region's five quests. Two watchtowers
/// are not asked here.
pub fn refusals(map: &GameMapData) -> Vec<String> {
    let arena = MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&map_hash(map), 16).unwrap(),
        map: map.clone(),
    }
    .validate()
    .expect("valid map")
    .into_arena()
    .expect("arena");
    let mut out: Vec<String> = (0..20)
        .filter_map(|pair| {
            let words = [f64::from(pair / 4) + 0.5, f64::from(pair % 4) + 0.5];
            let mut n = 0;
            placement::plan(&arena.map, &mut || {
                n += 1;
                if n % 2 == 1 {
                    words[0] / 5.0
                } else {
                    words[1] / 4.0
                }
            })
            .err()
        })
        .filter(|why| !why.contains("Watchtowers"))
        .collect();
    out.sort();
    out.dedup();
    out
}

/// How many maps take every board, and what refuses the others, by seed.
pub fn accepted(maps: &[GameMapData]) -> (usize, BTreeMap<String, Vec<i64>>) {
    let mut why: BTreeMap<String, Vec<i64>> = BTreeMap::new();
    let mut good = 0;
    for m in maps {
        let refused = refusals(m);
        good += usize::from(refused.is_empty());
        for r in refused {
            why.entry(r).or_default().push(m.seed);
        }
    }
    (good, why)
}
