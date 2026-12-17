//! WALL-01 oracle: the per-cell detail table and its point rule (docs/backlog/packets/WALL-01.md).
//!
//! Every map is 7 x 7 with a WALL border and FLOOR inside; the owner cell is (3,3), index 24, world origin (96,96).
//! Maps are built by `TileMap::new` (production shape check and derived tables), carry terrain through the test
//! constructor `TileMap::source_terrain_fixture`, and must pass production's per-cell tile/terrain agreement
//! (`MapLayers::validate_for_tiles`, see `admitted`). Expectations were derived from the geometry by hand; the nine
//! point checks are the planning file's `wall_01_point_checks`, re-derived and transcribed.
use super::detail::{point_blocked, DetailError, DetailSet, Template};
use crate::{
    map::{MASK_MELEE, MASK_MOVE, MASK_SIGHT, TILE_FLOOR, TILE_LOW, TILE_WALL},
    TileMap, Vec2,
};

const W: u32 = 7;
const OWNER: u32 = 24;
const ORIGIN: f64 = 96.0;

/// A 7 x 7 admitted map: WALL border, FLOOR inside, then `cells` overridden as (index, tile class, terrain code).
fn admitted(cells: &[(u32, u8, u8)]) -> TileMap {
    let n = (W * W) as usize;
    let mut tiles = vec![TILE_FLOOR; n];
    let mut terrain = vec![0u8; n];
    for (i, tile) in tiles.iter_mut().enumerate() {
        let (x, y) = (i as u32 % W, i as u32 / W);
        if x == 0 || y == 0 || x == W - 1 || y == W - 1 {
            *tile = TILE_WALL;
        }
    }
    for &(i, class, code) in cells {
        tiles[i as usize] = class;
        terrain[i as usize] = code;
    }
    let map = TileMap::new(W, W, tiles)
        .expect("fixture shape")
        .source_terrain_fixture(terrain);
    // Production's tile/terrain agreement (`validate::collision`) judges every cell (class, border ring, terrain on its
    // class) before the coliseum centre. A 7 x 7 map cannot hold a full coliseum and five regions, so the only refusal
    // a fixture may draw is the centre's; any per-cell refusal means the fixture is a map production would not admit.
    let refusal = map
        .layers()
        .expect("fixture layers")
        .validate_for_tiles(&map.tiles)
        .expect_err("the fixture's empty coliseum has its centre on the border wall");
    assert_eq!(
        (refusal.path.as_str(), refusal.reason),
        ("coliseum.centre", "gameplay destination must be floor"),
        "the fixture's tiles and terrain pass every per-cell admission rule"
    );
    map
}

/// `plain_low` / `rail_east_west`: the owner is LOW with fence terrain (2).
fn rail_map() -> TileMap {
    admitted(&[(OWNER, TILE_LOW, 2)])
}

/// The owner is an interior WALL with plain terrain: where the bevels 3..=6 fit.
fn bevel_map() -> TileMap {
    admitted(&[(OWNER, TILE_WALL, 0)])
}

/// `sealed`: interior row 3 (cells 22..=26) LOW fence.
fn sealed_map() -> TileMap {
    admitted(&[
        (22, TILE_LOW, 2),
        (23, TILE_LOW, 2),
        (24, TILE_LOW, 2),
        (25, TILE_LOW, 2),
        (26, TILE_LOW, 2),
    ])
}

/// `post_test_only`: every interior cell plain FLOOR.
fn post_map() -> TileMap {
    admitted(&[])
}

fn set(map: &TileMap, rows: &[(u32, u8)]) -> DetailSet {
    DetailSet::checked(map, rows).expect("rows admitted")
}

fn world(x: f64, y: f64) -> Vec2 {
    Vec2::new(x, y)
}

/// A point local to the owner cell.
fn local(x: f64, y: f64) -> Vec2 {
    Vec2::new(ORIGIN + x, ORIGIN + y)
}

fn whole_tile(map: &TileMap, p: Vec2, mask: u8) -> bool {
    map.blocked(
        crate::map::world_to_tile(p.x),
        crate::map::world_to_tile(p.y),
        mask,
    )
}

/// Every point of the map and one tile beyond it on a 4-unit lattice, on and off the lattice lines.
fn sweep() -> impl Iterator<Item = Vec2> {
    let coords = || (-8..=58).flat_map(|k| [k as f64 * 4.0, k as f64 * 4.0 + 1.5]);
    coords().flat_map(move |y| coords().map(move |x| Vec2::new(x, y)))
}

#[test]
fn control_without_detail_the_whole_low_cell_blocks_112_100() {
    let map = rail_map();
    let none = set(&map, &[]);
    assert!(
        point_blocked(&map, &none, world(112.0, 100.0), MASK_MOVE),
        "control: with no detail row the LOW owner cell blocks movement at (112,100)"
    );
}

#[test]
fn a_horizontal_rail_releases_its_north_shoulder_at_112_100() {
    let map = rail_map();
    let p = world(112.0, 100.0);
    assert!(
        point_blocked(&map, &set(&map, &[]), p, MASK_MOVE),
        "control first: without the row the whole cell blocks"
    );
    let rail = set(&map, &[(OWNER, 1)]);
    assert!(
        !point_blocked(&map, &rail, p, MASK_MOVE),
        "with the row (24,1) the strip is local y 12..20 (world 108..116): (112,100) is local y 4, clear for movement"
    );
}

#[test]
fn the_rail_centre_blocks_movement_and_melee_and_passes_sight_at_112_112() {
    let map = rail_map();
    let p = world(112.0, 112.0);
    for (what, rows) in [("no detail", &[][..]), ("rail", &[(OWNER, 1)][..])] {
        let details = set(&map, rows);
        assert!(
            point_blocked(&map, &details, p, MASK_MOVE),
            "{what}: movement blocks"
        );
        assert!(
            point_blocked(&map, &details, p, MASK_MELEE),
            "{what}: melee blocks"
        );
        assert!(
            !point_blocked(&map, &details, p, MASK_SIGHT),
            "{what}: LOW passes sight"
        );
    }
}

#[test]
fn the_rail_edges_are_closed_at_y_108_and_y_116() {
    let map = rail_map();
    let rail = set(&map, &[(OWNER, 1)]);
    for y in [108.0, 116.0] {
        assert!(
            point_blocked(&map, &rail, world(112.0, y), MASK_MOVE),
            "the closed strip touches y = {y}"
        );
    }
    for x in [96.0, 127.5] {
        assert!(
            point_blocked(&map, &rail, world(x, 112.0), MASK_MOVE),
            "the rail keeps its full length: x = {x}"
        );
    }
}

#[test]
fn the_rail_releases_both_shoulders_beside_the_strip() {
    let map = rail_map();
    let rail = set(&map, &[(OWNER, 1)]);
    for y in [96.0, 100.0, 107.5, 116.5, 117.0, 124.0, 127.5] {
        for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT] {
            assert!(
                !point_blocked(&map, &rail, world(112.0, y), mask),
                "(112,{y}) lies outside the strip: clear for mask {mask:#x}"
            );
        }
    }
}

#[test]
fn geometry_cases_wall_01_point_checks() {
    let plain = rail_map();
    let none = set(&plain, &[]);
    let rail = set(&plain, &[(OWNER, 1)]);
    // (map, x, y, mask, blocked), transcribed from Geometry-cases.json `wall_01_point_checks`.
    let cases: [(&str, f64, f64, u8, bool); 9] = [
        ("plain_low", 112.0, 100.0, MASK_MOVE, true),
        ("rail_east_west", 112.0, 100.0, MASK_MOVE, false),
        ("rail_east_west", 112.0, 112.0, MASK_MOVE, true),
        ("rail_east_west", 112.0, 112.0, MASK_MELEE, true),
        ("rail_east_west", 112.0, 112.0, MASK_SIGHT, false),
        ("rail_east_west", 112.0, 108.0, MASK_MOVE, true),
        ("rail_east_west", 112.0, 116.0, MASK_MOVE, true),
        ("rail_east_west", 112.0, 117.0, MASK_MOVE, false),
        ("rail_east_west", 112.0, 92.0, MASK_MOVE, false),
    ];
    for (name, x, y, mask, blocked) in cases {
        let details = if name == "plain_low" { &none } else { &rail };
        assert_eq!(
            point_blocked(&plain, details, world(x, y), mask),
            blocked,
            "{name} ({x},{y}) mask {mask:#x}"
        );
    }
}

#[test]
fn an_empty_list_keeps_every_base_tile() {
    for map in [rail_map(), bevel_map(), sealed_map(), post_map()] {
        let none = set(&map, &[]);
        for p in sweep() {
            for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT] {
                assert_eq!(
                    point_blocked(&map, &none, p, mask),
                    whole_tile(&map, p, mask),
                    "({},{}) mask {mask:#x}",
                    p.x,
                    p.y
                );
            }
        }
    }
}

#[test]
fn cells_outside_the_owner_keep_their_base_tile() {
    let map = rail_map();
    let rail = set(&map, &[(OWNER, 1)]);
    for p in sweep() {
        let in_owner = (96.0..128.0).contains(&p.x) && (96.0..128.0).contains(&p.y);
        if in_owner {
            continue;
        }
        for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT] {
            assert_eq!(
                point_blocked(&map, &rail, p, mask),
                whole_tile(&map, p, mask),
                "({},{}) mask {mask:#x}",
                p.x,
                p.y
            );
        }
    }
}

#[test]
fn shape_at_names_exactly_the_admitted_rows() {
    let map = rail_map();
    let rail = set(&map, &[(OWNER, 1)]);
    assert_eq!(rail.shape_at(OWNER), Some(Template::HorizontalRail));
    for cell in [0, 23, 25, 48, 49, u32::MAX] {
        assert_eq!(rail.shape_at(cell), None, "cell {cell} has no row");
    }
    assert_eq!(set(&map, &[]).shape_at(OWNER), None);

    let sealed = sealed_map();
    let rows = [(22, 1), (23, 1), (24, 1), (25, 1), (26, 1)];
    let row = set(&sealed, &rows);
    for (cell, _) in rows {
        assert_eq!(
            row.shape_at(cell),
            Some(Template::HorizontalRail),
            "cell {cell}"
        );
    }
    assert_eq!(row.shape_at(21), None);
    assert_eq!(row.shape_at(27), None);
}

/// A point local to the owner and whether it blocks [move, melee, sight].
type Probe = (f64, f64, [bool; 3]);

/// One template on the owner, probed at local points.
fn check_template(map: &TileMap, details: &DetailSet, name: &str, points: &[Probe]) {
    for &(x, y, expected) in points {
        let p = local(x, y);
        let got =
            [MASK_MOVE, MASK_MELEE, MASK_SIGHT].map(|mask| point_blocked(map, details, p, mask));
        assert_eq!(
            got, expected,
            "{name} at local ({x},{y}): [move, melee, sight]"
        );
    }
}

#[test]
fn each_template_answers_its_own_closed_half_planes_with_its_class_masks() {
    const LOW_IN: [bool; 3] = [true, true, false];
    const WALL_IN: [bool; 3] = [true, true, true];
    const OUT: [bool; 3] = [false, false, false];

    let rail = rail_map();
    let vertical = set(&rail, &[(OWNER, 2)]);
    assert_eq!(vertical.shape_at(OWNER), Some(Template::VerticalRail));
    check_template(
        &rail,
        &vertical,
        "vertical rail",
        &[
            (4.0, 16.0, OUT),
            (11.5, 16.0, OUT),
            (12.0, 16.0, LOW_IN),
            (20.0, 16.0, LOW_IN),
            (20.5, 16.0, OUT),
            (16.0, 0.0, LOW_IN),
            (16.0, 31.5, LOW_IN),
        ],
    );

    let wall = bevel_map();
    let bevels: [(u8, Template, &str, [Probe; 4]); 4] = [
        (
            3,
            Template::BevelNw,
            "NW bevel",
            [
                (2.0, 2.0, OUT),
                (5.5, 6.0, OUT),
                (6.0, 6.0, WALL_IN),
                (31.0, 31.0, WALL_IN),
            ],
        ),
        (
            4,
            Template::BevelNe,
            "NE bevel",
            [
                (30.0, 2.0, OUT),
                (26.5, 6.0, OUT),
                (26.0, 6.0, WALL_IN),
                (1.0, 31.0, WALL_IN),
            ],
        ),
        (
            5,
            Template::BevelSe,
            "SE bevel",
            [
                (30.0, 30.0, OUT),
                (26.5, 26.0, OUT),
                (26.0, 26.0, WALL_IN),
                (1.0, 1.0, WALL_IN),
            ],
        ),
        (
            6,
            Template::BevelSw,
            "SW bevel",
            [
                (2.0, 30.0, OUT),
                (5.5, 26.0, OUT),
                (6.0, 26.0, WALL_IN),
                (31.0, 1.0, WALL_IN),
            ],
        ),
    ];
    for (id, template, name, points) in bevels {
        let details = set(&wall, &[(OWNER, id)]);
        assert_eq!(details.shape_at(OWNER), Some(template), "{name}");
        check_template(&wall, &details, name, &points);
    }

    let floor = post_map();
    let post = DetailSet::checked_experimental(&floor, &[(OWNER, 7)])
        .expect("the post fits plain floor in tests");
    assert_eq!(post.shape_at(OWNER), Some(Template::Post));
    check_template(
        &floor,
        &post,
        "post",
        &[
            (16.0, 16.0, LOW_IN),
            (12.0, 12.0, LOW_IN),
            (20.0, 20.0, LOW_IN),
            (11.5, 16.0, OUT),
            (20.5, 16.0, OUT),
            (16.0, 4.0, OUT),
            (16.0, 20.5, OUT),
        ],
    );
}

fn refused(map: &TileMap, rows: &[(u32, u8)]) -> Option<DetailError> {
    DetailSet::checked(map, rows).err()
}

#[test]
fn zero_and_unknown_template_ids_are_refused() {
    let map = rail_map();
    assert_eq!(
        refused(&map, &[(OWNER, 0)]),
        Some(DetailError::UnknownTemplate { row: 0 }),
        "explicit zero"
    );
    assert_eq!(
        refused(&map, &[(OWNER, 255)]),
        Some(DetailError::UnknownTemplate { row: 0 }),
        "unsupported id"
    );
    assert_eq!(
        refused(&map, &[(OWNER, 8)]),
        Some(DetailError::UnknownTemplate { row: 0 }),
        "first id past the dictionary"
    );
}

#[test]
fn a_template_on_the_wrong_class_or_terrain_is_refused() {
    // Two faults (LOW, not WALL; terrain 2, not 0): the class is judged first.
    assert_eq!(
        refused(&rail_map(), &[(OWNER, 3)]),
        Some(DetailError::WrongClass { row: 0 }),
        "bevel on the fence cell"
    );
    assert_eq!(
        refused(&post_map(), &[(OWNER, 3)]),
        Some(DetailError::WrongClass { row: 0 }),
        "bevel on floor"
    );
    assert_eq!(
        refused(&bevel_map(), &[(OWNER, 1)]),
        Some(DetailError::WrongClass { row: 0 }),
        "rail on a wall"
    );
    assert_eq!(
        DetailSet::checked_experimental(&rail_map(), &[(OWNER, 7)]).err(),
        Some(DetailError::WrongClass { row: 0 }),
        "post on LOW"
    );

    let no_fence = admitted(&[(OWNER, TILE_LOW, 0)]);
    assert_eq!(
        refused(&no_fence, &[(OWNER, 1)]),
        Some(DetailError::WrongTerrain { row: 0 }),
        "missing fence terrain"
    );
    let lava = admitted(&[(OWNER, TILE_LOW, 1)]);
    assert_eq!(
        refused(&lava, &[(OWNER, 1)]),
        Some(DetailError::WrongTerrain { row: 0 }),
        "rail on lava"
    );
    let pillar = admitted(&[(OWNER, TILE_WALL, 2)]);
    assert_eq!(
        refused(&pillar, &[(OWNER, 3)]),
        Some(DetailError::WrongTerrain { row: 0 }),
        "bevel on a fence pillar"
    );
    let bog = admitted(&[(OWNER, TILE_FLOOR, 5)]);
    assert_eq!(
        DetailSet::checked_experimental(&bog, &[(OWNER, 7)]).err(),
        Some(DetailError::WrongTerrain { row: 0 }),
        "post on bog"
    );
}

#[test]
fn out_of_range_and_perimeter_cells_are_refused() {
    let map = rail_map();
    assert_eq!(
        refused(&map, &[(49, 1)]),
        Some(DetailError::OutOfRange { row: 0 }),
        "cell outside 7 by 7"
    );
    assert_eq!(
        refused(&map, &[(u32::MAX, 1)]),
        Some(DetailError::OutOfRange { row: 0 }),
        "u32::MAX"
    );
    assert_eq!(
        refused(&map, &[(0, 3)]),
        Some(DetailError::Perimeter { row: 0 }),
        "border corner"
    );
    assert_eq!(
        refused(&map, &[(3, 3)]),
        Some(DetailError::Perimeter { row: 0 }),
        "north border"
    );
    assert_eq!(
        refused(&map, &[(27, 6)]),
        Some(DetailError::Perimeter { row: 0 }),
        "east border"
    );
}

#[test]
fn duplicate_and_descending_rows_are_refused() {
    assert_eq!(
        refused(&rail_map(), &[(OWNER, 1), (OWNER, 1)]),
        Some(DetailError::Duplicate { row: 1 })
    );
    assert_eq!(
        refused(&sealed_map(), &[(24, 1), (23, 1)]),
        Some(DetailError::Descending { row: 1 })
    );
    assert_eq!(
        refused(&sealed_map(), &[(22, 1), (24, 1), (23, 1)]),
        Some(DetailError::Descending { row: 2 })
    );
}

#[test]
fn more_rows_than_cells_are_refused_before_any_row_is_read() {
    let sealed = sealed_map();
    // 50 rows on a 49-cell map; the first row is a perimeter cell, so a per-row check would answer differently.
    let fifty: Vec<(u32, u8)> = (0..50).map(|c| (c, 1)).collect();
    assert_eq!(
        refused(&sealed, &fifty),
        Some(DetailError::TooManyRows { count: 50 })
    );
    let flood = vec![(OWNER, 1u8); 100_000];
    assert_eq!(
        refused(&sealed, &flood),
        Some(DetailError::TooManyRows { count: 100_000 })
    );
}

#[test]
fn production_admission_refuses_the_experimental_post() {
    let floor = post_map();
    assert_eq!(
        refused(&floor, &[(OWNER, 7)]),
        Some(DetailError::Experimental { row: 0 })
    );
    assert_eq!(
        DetailSet::checked_experimental(&floor, &[(OWNER, 7)]).map(|s| s.shape_at(OWNER)),
        Ok(Some(Template::Post)),
        "the test-only door admits it"
    );
}

#[test]
fn every_single_row_is_admitted_exactly_where_its_template_fits() {
    let cells: Vec<u32> = (0..=60).chain([1 << 31, u32::MAX]).collect();
    let interior_floor = |c: u32| {
        let (x, y) = (c % W, c / W);
        c < W * W && (1..W - 1).contains(&x) && (1..W - 1).contains(&y) && c != OWNER
    };
    for (name, map, fits) in [
        ("rail map", rail_map(), [1u8, 2].as_slice()),
        ("bevel map", bevel_map(), [3u8, 4, 5, 6].as_slice()),
    ] {
        for &cell in &cells {
            for id in 0..=255u8 {
                let expect = cell == OWNER && fits.contains(&id);
                assert_eq!(
                    DetailSet::checked(&map, &[(cell, id)]).is_ok(),
                    expect,
                    "{name}: checked ({cell},{id})"
                );
                let expect_test = expect || (id == 7 && interior_floor(cell));
                assert_eq!(
                    DetailSet::checked_experimental(&map, &[(cell, id)]).is_ok(),
                    expect_test,
                    "{name}: checked_experimental ({cell},{id})"
                );
            }
        }
    }
}

#[test]
fn a_map_without_layers_reads_terrain_zero() {
    let rows = [
        "#######", "#.....#", "#.....#", "#..~..#", "#.....#", "#.....#", "#######",
    ];
    let bare_low = TileMap::from_rows(&rows).expect("rows");
    assert_eq!(
        refused(&bare_low, &[(OWNER, 1)]),
        Some(DetailError::WrongTerrain { row: 0 })
    );
    let rows = [
        "#######", "#.....#", "#.....#", "#..#..#", "#.....#", "#.....#", "#######",
    ];
    let bare_wall = TileMap::from_rows(&rows).expect("rows");
    assert_eq!(
        DetailSet::checked(&bare_wall, &[(OWNER, 3)]).map(|s| s.shape_at(OWNER)),
        Ok(Some(Template::BevelNw))
    );
}

/// WALL-01-fix. The test constructor attaches a terrain list of any length (production admission refuses a wrong
/// length). A cell past the end reads terrain 0, as a map without layers does, and no row panics.
#[test]
fn a_terrain_layer_shorter_than_the_grid_reads_zero_beyond_its_end() {
    let low = [
        "#######", "#.....#", "#.....#", "#..~..#", "#.....#", "#.....#", "#######",
    ];
    let wall = [
        "#######", "#.....#", "#.....#", "#..#..#", "#.....#", "#.....#", "#######",
    ];
    let with_terrain = |rows: &[&str; 7], terrain: Vec<u8>| {
        TileMap::from_rows(rows)
            .expect("rows")
            .source_terrain_fixture(terrain)
    };
    for len in [0usize, 3, 24] {
        assert_eq!(
            refused(&with_terrain(&low, vec![2; len]), &[(OWNER, 1)]),
            Some(DetailError::WrongTerrain { row: 0 }),
            "{len} terrain codes do not cover cell 24: the rail's cell reads 0, not fence"
        );
        assert_eq!(
            DetailSet::checked(&with_terrain(&wall, vec![2; len]), &[(OWNER, 3)])
                .map(|s| s.shape_at(OWNER)),
            Ok(Some(Template::BevelNw)),
            "{len} terrain codes do not cover cell 24: the bevel's cell reads 0"
        );
    }
    // 25 codes cover cell 24: the list is read where it reaches.
    assert_eq!(
        DetailSet::checked(&with_terrain(&low, vec![2; 25]), &[(OWNER, 1)])
            .map(|s| s.shape_at(OWNER)),
        Ok(Some(Template::HorizontalRail))
    );
    assert_eq!(
        refused(&with_terrain(&wall, vec![2; 25]), &[(OWNER, 3)]),
        Some(DetailError::WrongTerrain { row: 0 })
    );
    // No single row panics on a map with an empty terrain list, through either door.
    for map in [with_terrain(&low, vec![]), with_terrain(&wall, vec![])] {
        for cell in 0..=60 {
            for id in 0..=8u8 {
                let _ = DetailSet::checked(&map, &[(cell, id)]);
                let _ = DetailSet::checked_experimental(&map, &[(cell, id)]);
            }
        }
    }
}
