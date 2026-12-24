//! P-MAP-COLISEUM-2: the round arena, 40 x 40 tiles with an obelisk in the exact middle. The layout and every finished map
//! follow the drawing (`fixtures/round_arena_plan.txt`); walks use a floor tile inside the arena, because the middle is
//! stone; maps made before keep their own arena and its rules.
use rh_sim::constants::{MASK_MOVE, PLAYER_RADIUS, TILE};
use rh_sim::geometry::{circle_clear, segment_clear};
use rh_sim::map::{TILE_FLOOR, TILE_WALL};
use rh_sim::mapdata::{GameMapData, MapExport, WorldPt};
use rh_sim::mapgen::coliseum::{self, FixedLayout, H, W};
use rh_sim::mapgen::{certify, map_hash, pipeline};
use rh_sim::pathfind::Pathfinder;
use rh_sim::{
    Arena, Container, ContainerKind, FactionId, Placement, Secrets, Sim, SimConfig, Vec2,
};
use std::sync::{Arc, OnceLock};

const PLAN: &str = include_str!("fixtures/round_arena_plan.txt");
/// The plan's first column and row on the map.
const LEFT: usize = 60;
const SIDE: usize = 40;
const SEEDS: std::ops::RangeInclusive<i64> = 1..=8;
/// The pickups, in tiles: north, east, south, west.
const PICKUPS: [(f64, f64); 4] = [(80., 75.5), (84.5, 80.), (80., 84.5), (75.5, 80.)];
const SPAWNS: [(i32, i32); 8] = [
    (93, 80),
    (89, 89),
    (80, 93),
    (70, 89),
    (66, 80),
    (70, 70),
    (80, 66),
    (89, 70),
];

/// The drawing's character on map tile `i`; `-` (outside) off the drawing.
fn drawn(i: usize) -> char {
    let (x, y) = (i % W, i / W);
    if !(LEFT..LEFT + SIDE).contains(&x) || !(LEFT..LEFT + SIDE).contains(&y) {
        return '-';
    }
    char::from(PLAN.lines().nth(y - LEFT).expect("a row").as_bytes()[x - LEFT])
}

fn all_drawn() -> Vec<char> {
    (0..W * H).map(drawn).collect()
}

fn at(x: i32, y: i32) -> usize {
    y as usize * W + x as usize
}

fn name(i: usize) -> String {
    format!("({}, {})", i % W, i / W)
}

/// Every tile where `bad` holds, by name.
fn tiles(bad: impl Fn(usize) -> bool) -> Vec<String> {
    (0..W * H).filter(|&i| bad(i)).map(name).collect()
}

fn options() -> pipeline::Options {
    pipeline::Options {
        decor: false,
        signature: true,
        ..pipeline::Options::default()
    }
}

/// Maps as the server's natural maker makes them, one per seed.
fn maps() -> &'static [GameMapData] {
    static MAPS: OnceLock<Vec<GameMapData>> = OnceLock::new();
    MAPS.get_or_init(|| {
        std::thread::scope(|scope| {
            let work: Vec<_> = SEEDS
                .map(|seed| {
                    scope.spawn(move || {
                        let layout = coliseum::round_layout();
                        pipeline::Pipeline::new(&layout)
                            .with_natural_geography()
                            .certified_styled(seed, options())
                            .expect("the generator runs")
                            .unwrap_or_else(|| panic!("seed {seed}: no certified map"))
                    })
                })
                .collect();
            work.into_iter().map(|w| w.join().expect("a map")).collect()
        })
    })
}

fn export(map: GameMapData) -> MapExport {
    MapExport {
        format: "rh-map/2".into(),
        legacy_map_hash_u32: u32::from_str_radix(&map_hash::map_hash(&map), 16).expect("a hash"),
        map,
    }
}

fn arena(map: GameMapData) -> Arena {
    export(map)
        .validate()
        .expect("an admitted map")
        .into_arena()
        .expect("an arena")
}

/// A map in a file, its tiles re-hashed after `change`.
fn changed(map: &GameMapData, change: impl FnOnce(&mut GameMapData)) -> Result<(), String> {
    let mut map = map.clone();
    change(&mut map);
    export(map)
        .validate()
        .map(|_| ())
        .map_err(|e| e.to_string())
}

fn world((x, y): (f64, f64)) -> Vec2 {
    Vec2::new(x * TILE, y * TILE)
}

fn tile_of(p: WorldPt) -> (i32, i32) {
    ((p.x / TILE).floor() as i32, (p.y / TILE).floor() as i32)
}

/// The walls the generator starts a map with (`attempt`): the ring and the pillars, with the gates opened.
fn walls(f: &FixedLayout, variant: usize) -> Vec<bool> {
    let mut out: Vec<bool> = (0..W * H)
        .map(|i| f.wall_ring[i] != 0 || f.pillars[variant][i] != 0)
        .collect();
    for t in f.gates.iter().flat_map(|g| &g.tiles) {
        out[at(t.x, t.y)] = false;
    }
    out
}

#[test]
fn the_layout_is_the_drawing() {
    let f = coliseum::round_layout();
    let r = f.co_rect;
    assert_eq!((r.x, r.y, r.w, r.h), (60, 60, 40, 40), "the rectangle");
    let plan = all_drawn();
    let footprint = tiles(|i| (f.fp[i] != 0) != (plan[i] != '-'));
    assert!(footprint.is_empty(), "footprint differs at {footprint:?}");
    assert!(!f.pillars.is_empty());
    for variant in 0..f.pillars.len() {
        let walls = walls(&f, variant);
        let wrong = tiles(|i| plan[i] != '-' && walls[i] != matches!(plan[i], '#' | 'O'));
        assert!(
            wrong.is_empty(),
            "variant {variant}: wall and floor differ from the drawing at {wrong:?}"
        );
    }
}

/// The gates lie on the edge of the rectangle, 4 wide on the axes. Three rows behind each are floor, and three rows
/// before each are kept open one tile wider on both sides. The road is the three tiles round the building.
#[test]
fn gates_lanes_and_road_follow_the_building() {
    let f = coliseum::round_layout();
    let plan = all_drawn();
    let gates: Vec<Vec<(i32, i32)>> = f
        .gates
        .iter()
        .map(|g| g.tiles.iter().map(|t| (t.x, t.y)).collect())
        .collect();
    let row = |y: i32| (78..=81).map(|x| (x, y)).collect::<Vec<_>>();
    let column = |x: i32| (78..=81).map(|y| (x, y)).collect::<Vec<_>>();
    assert_eq!(gates, [row(60), column(99), row(99), column(60)], "n e s w");

    let inward = tiles(|i| f.lane_in[i] != 0);
    assert_eq!(inward.len(), 4 * 4 * 3, "lanes inside");
    let blocked = tiles(|i| f.lane_in[i] != 0 && plan[i] != '.');
    assert!(blocked.is_empty(), "lanes inside on no floor: {blocked:?}");

    assert_eq!(f.lane_out.len(), 4 * 6 * 3, "lanes outside");
    for t in &f.lane_out {
        assert_eq!(plan[at(t.x, t.y)], '-', "lane tile ({}, {})", t.x, t.y);
        let off = [60 - t.x, t.x - 99, 60 - t.y, t.y - 99];
        assert!((1..=3).contains(off.iter().max().unwrap()));
    }

    let near = |i: usize| {
        let (x, y) = ((i % W) as i32, (i / W) as i32);
        (-3..=3).any(|dy| {
            (-3..=3).any(|dx| {
                let (x, y) = (x + dx, y + dy);
                (0..W as i32).contains(&x) && (0..H as i32).contains(&y) && plan[at(x, y)] != '-'
            })
        })
    };
    let road = tiles(|i| (f.ring[i] != 0) != (plan[i] == '-' && near(i)));
    assert!(road.is_empty(), "the road differs at {road:?}");
}

/// Every map of the sweep: the ground is the drawing's, the certifier has nothing to say, and the map loads.
#[test]
fn finished_maps_hold_the_drawing_and_certify() {
    let plan = all_drawn();
    for m in maps() {
        let seed = m.seed;
        let r = m.coliseum.rect;
        assert_eq!((r.x, r.y, r.w, r.h), (60, 60, 40, 40), "seed {seed}");
        let region = tiles(|i| (m.region_grid[i] == 6) != (plan[i] != '-'));
        assert!(region.is_empty(), "seed {seed}: arena ground {region:?}");
        let wrong = tiles(|i| {
            let want = match plan[i] {
                '-' => return false,
                '#' | 'O' => TILE_WALL,
                _ => TILE_FLOOR,
            };
            m.tiles[i] != want
        });
        assert!(wrong.is_empty(), "seed {seed}: not as drawn at {wrong:?}");
        assert_eq!(tile_of(m.coliseum.centre), (80, 80), "the centre stays");
        let certificate = certify::certify(
            m,
            &certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            },
        )
        .expect("the certifier runs");
        assert!(
            certificate.failures.is_empty(),
            "seed {seed}: {:?}",
            certificate.failures
        );
        arena(m.clone());
    }
}

/// The tile for walks is open floor for a body, off the gates and inside the rectangle; from it a body two tiles wide
/// reaches every free tile of the arena, all eight spawns and all four gates.
#[test]
fn a_wide_body_gets_everywhere_from_the_tile_inside() {
    let layout = coliseum::round_layout();
    for m in maps() {
        let seed = m.seed;
        let start = tile_of(m.coliseum.inside());
        let tile = layout.inside();
        assert_eq!((tile.x, tile.y), start, "layout and map name one tile");
        let open = |x: i32, y: i32| {
            (60..100).contains(&x) && (60..100).contains(&y) && {
                let i = at(x, y);
                m.region_grid[i] == 6 && m.tiles[i] == TILE_FLOOR
            }
        };
        assert!(
            (-1..=1).all(|dy| (-1..=1).all(|dx| open(start.0 + dx, start.1 + dy))),
            "seed {seed}: no free floor round the tile inside, {start:?}"
        );
        let block = |x: i32, y: i32| [(0, 0), (1, 0), (0, 1), (1, 1)].map(|(a, b)| (x + a, y + b));
        let fits = |x: i32, y: i32| block(x, y).iter().all(|&(x, y)| open(x, y));
        let mut stood = vec![false; W * H];
        let mut covered = vec![false; W * H];
        let mut queue = vec![start];
        stood[at(start.0, start.1)] = true;
        while let Some((x, y)) = queue.pop() {
            for (x, y) in block(x, y) {
                covered[at(x, y)] = true;
            }
            for (x, y) in [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)] {
                if fits(x, y) && !stood[at(x, y)] {
                    stood[at(x, y)] = true;
                    queue.push((x, y));
                }
            }
        }
        let missed = tiles(|i| m.region_grid[i] == 6 && m.tiles[i] == TILE_FLOOR && !covered[i]);
        assert!(missed.is_empty(), "seed {seed}: too narrow at {missed:?}");
        let gates = m.coliseum.gates.iter().flat_map(|g| &g.tiles);
        assert_eq!(gates.filter(|t| covered[at(t.x, t.y)]).count(), 16);
        let spawns: Vec<_> = m
            .coliseum
            .inner_spawns
            .iter()
            .map(|&p| tile_of(p))
            .collect();
        assert_eq!(spawns, SPAWNS, "seed {seed}");
        for (x, y) in spawns {
            assert!(
                (-1..=1).all(|dy| (-1..=1).all(|dx| covered[at(x + dx, y + dy)])),
                "seed {seed}: spawn ({x}, {y}) is not on free floor"
            );
        }
    }
}

/// The walk from each start on the land to the arena ends on the tile inside, not on whatever floor lies nearest the stone.
#[test]
fn every_start_on_the_land_walks_into_the_arena() {
    let m = &maps()[0];
    let map = arena(m.clone()).map;
    let to = Vec2::new(m.coliseum.inside().x, m.coliseum.inside().y);
    let mut finder = Pathfinder::default();
    for s in &m.spawn_pool {
        let path = finder.find_path(&map, Vec2::new(s.x, s.y), to, PLAYER_RADIUS);
        let end = path.last().expect("a way in");
        assert_eq!((end.x, end.y), (to.x, to.y));
    }
}

/// Between any two of the spawns and pickups there is a walk that never touches stone and is not much longer than the
/// straight line: at most 1.3 times between pickups (round the obelisk), 1.6 times with a spawn (round a corner wall).
#[test]
fn walks_go_round_the_obelisk() {
    let map = arena(maps()[0].clone()).map;
    let spawns = SPAWNS.map(|(x, y)| world((f64::from(x) + 0.5, f64::from(y) + 0.5)));
    let points: Vec<Vec2> = PICKUPS.map(world).into_iter().chain(spawns).collect();
    let mut finder = Pathfinder::default();
    for (i, &from) in points.iter().enumerate() {
        assert!(
            circle_clear(&map, from, PLAYER_RADIUS, MASK_MOVE),
            "point {i} is in stone"
        );
        for (j, &to) in points.iter().enumerate().filter(|&(j, _)| j != i) {
            let path = finder.find_path(&map, from, to, PLAYER_RADIUS);
            let end = *path.last().unwrap_or_else(|| panic!("no walk {i} to {j}"));
            assert_eq!((end.x, end.y), (to.x, to.y), "walk {i} to {j}");
            let mut length = 0.;
            let mut a = from;
            for b in path {
                assert!(
                    segment_clear(&map, a, b, PLAYER_RADIUS, MASK_MOVE),
                    "walk {i} to {j} touches stone"
                );
                length += rh_sim::math::hypot(b.x - a.x, b.y - a.y);
                a = b;
            }
            let straight = rh_sim::math::hypot(to.x - from.x, to.y - from.y);
            let most = if i < 4 && j < 4 { 1.3 } else { 1.6 };
            assert!(
                length <= straight * most,
                "walk {i} to {j}: {:.2} times the straight line",
                length / straight
            );
        }
    }
    let (north, south) = (world((80., 72.5)), world((80., 87.5)));
    assert!(
        !segment_clear(&map, north, south, 0., MASK_MOVE),
        "the obelisk stops nothing"
    );
}

fn pickups(sim: &Sim) -> Vec<Container> {
    let all = sim.containers().iter();
    all.filter(|c| c.kind == ContainerKind::Heal)
        .cloned()
        .collect()
}

fn hurt(at: Vec2) -> Placement {
    Placement {
        profile: "hurt".into(),
        faction: FactionId::Fire,
        bot: false,
        at,
        hp: Some(1.),
        weapon0: None,
        weapon1: None,
    }
}

/// One pickup toward each gate. A hurt body standing on one takes that one and no other, and the world saves and loads.
#[test]
fn the_pickups_stand_toward_the_gates() {
    let arena = Arc::new(arena(maps()[0].clone()));
    for (k, spot) in PICKUPS.into_iter().enumerate() {
        let secrets = Secrets::from_seed(k as u64);
        let mut sim = Sim::reset_active(
            SimConfig::default(),
            arena.clone(),
            secrets,
            &[hurt(world(spot))],
        );
        let places: Vec<(f64, f64)> = pickups(&sim)
            .iter()
            .map(|c| (c.at.x / TILE, c.at.y / TILE))
            .collect();
        assert_eq!(places, PICKUPS, "north, east, south, west");
        for _ in 0..4 {
            sim.step();
        }
        let taken: Vec<bool> = pickups(&sim).iter().map(|c| c.ready_at > 0.).collect();
        let want: Vec<bool> = (0..4).map(|j| j == k).collect();
        assert_eq!(taken, want, "a body on pickup {k}");
        let saved = serde_json::to_value(&sim).unwrap();
        let back = Sim::restore(&saved).expect("a world on the round arena restores");
        assert_eq!(back.state_hash(), sim.state_hash());
    }
}

fn fnv(bytes: &[u8]) -> u64 {
    bytes.iter().fold(0xcbf2_9ce4_8422_2325, |h, b| {
        (h ^ u64::from(*b)).wrapping_mul(0x0100_0000_01b3)
    })
}

/// Guard, green today: maps in files keep the arena they were made with, so both older layouts stay byte for byte, and
/// their centre is floor and is the tile walks use.
#[test]
fn the_older_arenas_do_not_change() {
    for (layout, digest) in [
        (coliseum::fixed_layout(), 0x9c5f_d97d_3883_c908_u64),
        (coliseum::grand_layout(), GRAND_DIGEST),
    ] {
        let got = fnv(&serde_json::to_vec(&layout).unwrap());
        assert_eq!(got, digest, "layout digest is now {got:#x}");
        let t = layout.inside();
        assert_eq!((t.x, t.y), (80, 80));
    }
    let file: MapExport =
        serde_json::from_str(include_str!("../src/mapdata/fixtures/seed1.map.json")).unwrap();
    assert_eq!(file.map.coliseum.inside(), file.map.coliseum.centre);
    file.validate().expect("an old map loads");
}
/// `grand_layout()` on the base of this packet.
const GRAND_DIGEST: u64 = 0xd457_bcef_168d_cbd7;

/// The rule that a map's middle must be reachable moves to the tile inside; it is not dropped, for the new arena or the old.
#[test]
fn a_map_whose_tile_inside_is_stone_is_refused() {
    let stone = |m: &mut GameMapData, (x, y): (i32, i32)| m.tiles[at(x, y)] = TILE_WALL;
    let round = &maps()[0];
    assert_eq!(round.tiles[at(80, 80)], TILE_WALL, "the middle is stone");
    assert_eq!(changed(round, |_| ()), Ok(()));
    assert!(changed(round, |m| stone(m, tile_of(m.coliseum.inside()))).is_err());
    let old: MapExport =
        serde_json::from_str(include_str!("../src/mapdata/fixtures/seed1.map.json")).unwrap();
    assert_eq!(changed(&old.map, |_| ()), Ok(()));
    assert!(changed(&old.map, |m| stone(m, (80, 80))).is_err());
}

/// Repair fills a pocket nobody can enter, on the round arena as on the older one. It decides that by counting the floor it
/// reaches from the arena's middle, so a start in stone fills nothing, without a word, and refuses the attempt instead.
#[test]
fn repair_still_fills_a_sealed_pocket() {
    use rh_sim::mapdata::Zone;
    use rh_sim::mapgen::zones::camps::CampSite;
    use rh_sim::mapgen::{repair, spawns, zones};
    let pocket = at(16, 40);
    for layout in [coliseum::grand_layout(), coliseum::round_layout()] {
        let mut tiles: Vec<u8> = walls(&layout, 0)
            .iter()
            .zip(&layout.border)
            .map(|(&wall, &edge)| {
                if wall || edge != 0 {
                    TILE_WALL
                } else {
                    TILE_FLOOR
                }
            })
            .collect();
        for dy in -1..=1 {
            for dx in -1..=1 {
                tiles[at(16 + dx, 40 + dy)] = TILE_WALL;
            }
        }
        tiles[pocket] = TILE_FLOOR;
        // Three bands across the map; the middle one is split at the arena into a northern and a southern zone.
        let zone: Vec<u8> = (0..W * H)
            .map(|i| match (i % W, i / W) {
                _ if layout.painted_mask[i] == 0 => 0,
                (0..=31, _) => 1,
                (32..=55, _) => 2,
                (56..=103, 0..=79) => 3,
                (56..=103, _) => 4,
                _ => 5,
            })
            .collect();
        let camps: Vec<CampSite> = [(16, 80), (44, 80), (80, 30), (80, 130), (130, 80)]
            .iter()
            .zip(1..)
            .map(|(&(x, y), zone)| CampSite {
                zone,
                site: at(x, y),
                elite: false,
                spots: Vec::new(),
            })
            .collect();
        let mut territory_grid = vec![0; W * H];
        for (camp, id) in camps.iter().zip(1..) {
            territory_grid[camp.site] = id;
        }
        let blank = vec![0u8; W * H];
        let mut state = repair::State {
            tiles: tiles.clone(),
            terrain: blank.clone(),
            zone,
            territory_grid,
            region_grid: blank.clone(),
            feature_owner: vec![0; W * H],
            features: Vec::new(),
        };
        let input = repair::Input {
            styled: false,
            order: &[
                Zone::Fire,
                Zone::Sentenced,
                Zone::Plague,
                Zone::Frost,
                Zone::Holy,
            ],
            camps: &camps,
            clearing: &[],
            pool: &[],
            protect: &blank,
            landmark_box: &blank,
            crates_by_zone: &vec![Vec::new(); 5],
            buildings: &[],
        };
        let shared = repair::SharedDefinitions {
            zones: &zones::default_definition(),
            camps: &zones::camps::default_definition(),
            spawns: &spawns::DEFAULT_DEFINITION,
        };
        let mut trace = Vec::new();
        // Whatever the later checks say of so plain a map, the pocket is dealt with first.
        let _ = repair::post_repair_with_trace(
            &repair::default_definition(&[TILE_FLOOR]),
            &shared,
            &layout,
            &mut state,
            &input,
            &repair::Nets { before_nets: tiles },
            &mut trace,
        )
        .expect("a well-formed state");
        let width = layout.co_rect.w;
        let filled: Vec<&[usize]> = trace
            .iter()
            .filter(|t| t.phase == "wall-stray")
            .map(|t| t.cells.as_slice())
            .collect();
        assert_eq!(filled, [[pocket].as_slice()], "arena {width} wide");
        assert_eq!(state.tiles[pocket], TILE_WALL, "arena {width} wide");
    }
}
