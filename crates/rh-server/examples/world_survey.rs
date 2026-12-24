//! Certify natural maps, walk every start to the arena and admit them as the server does. Counts are over public map data.
//! cargo run --locked --release -p rh-server --example world_survey -- round 1 300
use rh_protocol::{map::MapBlob, GroundMode, Reader, Writer};
use rh_server::{
    map_pool::{admit_made, MadeMap},
    runtime::shipped_dress_rules,
};
use rh_sim::{
    archetype::ArchetypeId,
    constants::PLAYER_RADIUS,
    geometry::Footprint,
    map::{TileMap, MASK_MOVE},
    mapdata::{GameMapData as Map, MapExport},
    mapgen::{
        certify,
        coliseum::{self, H, W},
        map_hash,
        pipeline::{Options, Pipeline},
    },
    pathfind::Pathfinder,
    Vec2,
};
use serde::Serialize;

#[derive(Default, Serialize)]
struct Survey {
    maps: usize,
    discarded: Vec<u32>,
    maximum_attempt: u64,
    // Row and column order is fire, sentenced, plague, frost and holy.
    maps_sharing_an_edge: [[usize; 5]; 5],
    walks_by_footprint: [usize; 2],
    max_public_bytes: usize,
    total_props: usize,
    /// What `dress` would place on the same maps, against `total_props` of the natural dressing.
    plain_props: usize,
}

impl Survey {
    fn contacts(&mut self, m: &Map) {
        let mut seen = [[false; 5]; 5];
        for row in 0..H - 1 {
            for col in 0..W - 1 {
                let i = row * W + col;
                for q in [i + 1, i + W] {
                    let (a, b) = (m.region_grid[i], m.region_grid[q]);
                    if a == b || !(1..=5).contains(&a) || !(1..=5).contains(&b) {
                        continue;
                    }
                    let (a, b) = (usize::from(a - 1), usize::from(b - 1));
                    if !seen[a][b] {
                        seen[a][b] = true;
                        seen[b][a] = true;
                        self.maps_sharing_an_edge[a][b] += 1;
                        self.maps_sharing_an_edge[b][a] += 1;
                    }
                }
            }
        }
    }

    fn walks(&mut self, m: &Map, map: &TileMap) {
        let p = m.coliseum.inside();
        let target = Vec2::new(p.x, p.y);
        let mut finder = Pathfinder::default();
        for (k, foot) in [
            Footprint::from(PLAYER_RADIUS),
            ArchetypeId::KNIGHT.row().foot(),
        ]
        .into_iter()
        .enumerate()
        {
            for slot in &m.spawn_pool {
                let mut at = Vec2::new(slot.x, slot.y);
                let route = finder.find_path(map, at, target, foot);
                for to in route {
                    assert!(
                        foot.segment_clear(map, at, to, MASK_MOVE),
                        "seed {} from {at:?} to {to:?}",
                        m.seed
                    );
                    at = to;
                }
                assert_eq!(at, target, "unreached centre for seed {}", m.seed);
                self.walks_by_footprint[k] += 1;
            }
        }
    }

    fn check(&mut self, m: Map) {
        let hard = certify::certify(
            &m,
            &certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            },
        )
        .unwrap();
        assert!(
            hard.failures.is_empty(),
            "seed {} {:?}",
            m.seed,
            hard.failures
        );
        assert_eq!(
            (m.w, m.h, m.anchors.len(), m.camps.len()),
            (160, 160, 5, 50)
        );
        self.maps += 1;
        self.maximum_attempt = self.maximum_attempt.max(m.attempt);
        self.contacts(&m);
        let hash = u32::from_str_radix(&map_hash::map_hash(&m), 16).unwrap();
        let rules = shipped_dress_rules().unwrap();
        let a = rh_mapdress::dress(&m, hash.into(), rules);
        let b = rh_mapdress::dress_natural(&m, hash.into(), rules);
        assert!(a.ground_variants == b.ground_variants);
        self.total_props += b.props.len();
        self.plain_props += a.props.len();
        let export = MapExport {
            format: "rh-map/2".into(),
            legacy_map_hash_u32: hash,
            map: m,
        };
        let arena = export.clone().validate().unwrap().into_arena().unwrap();
        self.walks(&export.map, &arena.map);
        let assets = admit_made(MadeMap {
            arena,
            dressing: Some(b),
            anchors: export.map.anchors,
        })
        .unwrap();
        let map = &assets.welcome_map;
        for mode in [GroundMode::Map, GroundMode::All] {
            let mut w = Writer::with_capacity(map.encoded_len_for_mode(mode));
            map.write_with_mode(&mut w, mode);
            let bytes = w.finish();
            self.max_public_bytes = self.max_public_bytes.max(bytes.len());
            let decoded = MapBlob::read(&mut Reader::new(&bytes)).unwrap();
            assert!(decoded.tiles == export.map.tiles);
            assert_eq!(decoded.public.anchors.len(), 5);
        }
    }
}

fn main() -> Result<(), Box<dyn std::error::Error>> {
    let mut args = std::env::args().skip(1);
    let layout = match args.next().as_deref() {
        Some("round") => coliseum::round_layout(),
        Some("grand") => coliseum::grand_layout(),
        Some("classic") => coliseum::fixed_layout(),
        _ => return Err("expected round, grand or classic, first seed, count".into()),
    };
    let first: u32 = args.next().ok_or("missing first seed")?.parse()?;
    let count: u32 = args.next().ok_or("missing count")?.parse()?;
    if count == 0 || args.next().is_some() {
        return Err("expected a positive count and no further arguments".into());
    }
    let last = first.checked_add(count - 1).ok_or("seed overflow")?;
    let natural = Pipeline::new(&layout).with_natural_geography();
    let opts = Options {
        signature: true,
        decor: false,
        ..Options::default()
    };
    let mut results = Survey::default();
    for seed in first..=last {
        let Some(m) = natural.certified_styled(i64::from(seed), opts).unwrap() else {
            results.discarded.push(seed);
            continue;
        };
        results.check(m);
    }
    println!("{}", serde_json::to_string_pretty(&results)?);
    if results.maps == 0 {
        return Err("no maps".into());
    }
    Ok(())
}
