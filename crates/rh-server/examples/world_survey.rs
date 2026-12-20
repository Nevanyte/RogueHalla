//! Compare real signed maps with their original attempts. Counts are over public map data.
//! cargo run --locked --release -p rh-server --example world_survey -- grand 1 300
use rh_protocol::{map::MapBlob, GroundMode, Reader, Writer};
use rh_server::{
    map_pool::{admit_made, MadeMap},
    runtime::shipped_dress_rules,
};
use rh_sim::{
    archetype::ArchetypeId,
    constants::PLAYER_RADIUS,
    geometry::Footprint,
    map::{tile_to_world_center, world_to_tile, TileMap, MASK_MOVE, TILE_FLOOR, TILE_WALL},
    mapdata::{GameMapData as Map, MapExport},
    mapgen::{
        certify,
        coliseum::{self, CX, CY, H, W},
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
    unmatched: Vec<u32>,
    maximum_attempt: u64,
    paired: Pairs,
    // Row and column order is fire, sentenced, plague, frost and holy.
    maps_sharing_an_edge: [[usize; 5]; 5],
    walks_by_footprint: [usize; 2],
    max_public_bytes: usize,
    total_props: usize,
    swapped_at_border: usize,
}

#[derive(Default, Serialize)]
struct Pairs {
    compared: usize,
    ordinary_slots: [usize; 5],
    near_wall_before: [usize; 5],
    near_wall_after: [usize; 5],
    sheltered_packs_before: usize,
    sheltered_packs_after: usize,
    new_rocks: usize,
    rectangular_groups: usize,
    new_wall_cells: usize,
    max_added_per_map: usize,
}

fn backed(m: &Map, x: f64, y: f64) -> bool {
    let (x, y) = (world_to_tile(x) as usize, world_to_tile(y) as usize);
    (y.saturating_sub(3)..=(y + 3).min(H - 1)).any(|r| {
        (x.saturating_sub(3)..=(x + 3).min(W - 1))
            .any(|c| m.tiles[r * W + c] == TILE_WALL && (1..=5).contains(&m.region_grid[r * W + c]))
    })
}

impl Pairs {
    fn compare(&mut self, old: &Map, new: &Map) {
        self.compared += 1;
        assert_eq!(new.anchors, old.anchors);
        assert_eq!(old.camps.len(), new.camps.len());
        for (before, after) in old.camps.iter().zip(&new.camps) {
            assert_eq!(before.id, after.id);
            assert_eq!(before.chest, after.chest);
            assert_eq!(before.elite_spot, after.elite_spot);
            assert_eq!(before.spots.len(), after.spots.len());
            if before.elite_spot >= 0 {
                assert_eq!(before.spots, after.spots);
                continue;
            }
            let z = usize::from(before.zone.code() - 1);
            self.ordinary_slots[z] += before.spots.len();
            let a = before
                .spots
                .iter()
                .filter(|p| backed(old, p.x, p.y))
                .count();
            let b = after.spots.iter().filter(|p| backed(new, p.x, p.y)).count();
            self.near_wall_before[z] += a;
            self.near_wall_after[z] += b;
            self.sheltered_packs_before += usize::from(a > 0);
            self.sheltered_packs_after += usize::from(b > 0);
        }
        let mut added = vec![false; W * H];
        let mut extra = 0;
        for (t, (&a, &b)) in old.tiles.iter().zip(&new.tiles).enumerate() {
            if a == b {
                continue;
            }
            assert_eq!(
                (a, b),
                (TILE_FLOOR, TILE_WALL),
                "seed {} cell {t}",
                new.seed
            );
            assert!((1..=5).contains(&new.region_grid[t]));
            assert_ne!(new.feature_grid[t], 0);
            for q in [t - 1, t + 1, t - W, t + W] {
                assert_eq!(
                    new.region_grid[q], new.region_grid[t],
                    "seed {} contact {t}",
                    new.seed
                );
            }
            added[t] = true;
            extra += 1;
        }
        self.new_wall_cells += extra;
        self.max_added_per_map = self.max_added_per_map.max(extra);
        self.groups(added);
    }

    fn groups(&mut self, mut added: Vec<bool>) {
        let mut queue = Vec::new();
        for t in 0..W * H {
            if !added[t] {
                continue;
            }
            added[t] = false;
            let (mut x0, mut y0, mut x1, mut y1) = (W, H, 0, 0);
            queue.clear();
            queue.push(t);
            let mut i = 0;
            while i < queue.len() {
                let p = queue[i];
                let (x, y) = (p % W, p / W);
                x0 = x0.min(x);
                y0 = y0.min(y);
                x1 = x1.max(x);
                y1 = y1.max(y);
                for q in [p - 1, p + 1, p - W, p + W] {
                    if added[q] {
                        added[q] = false;
                        queue.push(q);
                    }
                }
                i += 1;
            }
            self.new_rocks += 1;
            self.rectangular_groups += usize::from(queue.len() == (1 + x1 - x0) * (1 + y1 - y0));
        }
    }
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
        let target = Vec2::new(
            tile_to_world_center(i64::from(CX)),
            tile_to_world_center(i64::from(CY)),
        );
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
        assert_eq!(a.props.len(), b.props.len());
        assert!(a.ground_variants == b.ground_variants);
        self.total_props += b.props.len();
        self.swapped_at_border += a.props.iter().zip(&b.props).filter(|(a, b)| a != b).count();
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
        Some("grand") => coliseum::grand_layout(),
        Some("classic") => coliseum::fixed_layout(),
        _ => return Err("expected grand or classic, first seed, count".into()),
    };
    let first: u32 = args.next().ok_or("missing first seed")?.parse()?;
    let count: u32 = args.next().ok_or("missing count")?.parse()?;
    if count == 0 || args.next().is_some() {
        return Err("expected a positive count and no further arguments".into());
    }
    let last = first.checked_add(count - 1).ok_or("seed overflow")?;
    let natural = Pipeline::new(&layout).with_natural_geography();
    let original = Pipeline::new(&layout);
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
        if let Some(a) = original
            .styled_attempt(i64::from(seed), m.attempt, opts)
            .unwrap()
        {
            results.paired.compare(&a, &m);
        } else {
            results.unmatched.push(seed);
        }
        results.check(m);
    }
    println!("{}", serde_json::to_string_pretty(&results)?);
    if results.maps == 0
        || results.paired.rectangular_groups > 0
        || results.paired.max_added_per_map > 100
    {
        return Err("no maps, rectangular outcrop, or excessive new walls".into());
    }
    Ok(())
}
