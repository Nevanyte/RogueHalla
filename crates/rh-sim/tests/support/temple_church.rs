// The plans of the temple (`docs/cloud/temple-plan.txt`) and of the church (`docs/cloud/church-plan.txt`), and the place
// beside the church that stays bare for a marker. Read by `mapgen_temple_church.rs` here and by `church_place.rs` in rh-mapdress
// (P-MAP-FAITH-2). It knows nothing of the generator's own table.
#![allow(dead_code)]
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, TileRect, Zone};

pub type Cell = (i32, i32);

/// The temple's plan, row for row; the last row is the front.
pub fn temple() -> [&'static str; 37] {
    [
        "......###...................###......",
        "......###.....#########.....###......",
        "......###.....#.......#.....###......",
        "..............#..LLL..#..............",
        "..............#..LLL..#..............",
        "..............#..LLL..#..............",
        "..............##.....##..............",
        "..............###DDD###..............",
        ".....................................",
        ".....................................",
        "................*...*................",
        ".....................................",
        ".....................................",
        "......###...###.......###...###......",
        "......###...###.......###...###......",
        "......###...###...E...###...###......",
        ".....................................",
        ".....................................",
        ".....................................",
        ".....................................",
        "............###.......###............",
        "............###.*...*.###............",
        "............###.......###............",
        ".....................................",
        ".....................................",
        ".....................................",
        ".....................................",
        "............###...E...###............",
        "............###.......###............",
        "............###.......###............",
        ".....................................",
        ".....................................",
        ".....................................",
        "................*...*................",
        "............###.......###............",
        "............###.......###............",
        "............###.......###............",
    ]
}
/// The church's plan, row for row; the last row is the front, with the main gate.
pub fn church() -> [&'static str; 29] {
    [
        "+++++...+++++...+++++...+++++",
        "+...*...*...*...*...*...*...+",
        "+...........................+",
        "+..##########RRR##########..+",
        "+*.#.....................#.*+",
        "...#.....................#...",
        "...#PP..PP.........PP..PP#...",
        "...#PP..PP....E....PP..PP#...",
        "+*.#PP..PP.........PP..PP#.*+",
        "+..#.....................#..+",
        "+..#.....................#..+",
        "+..#PP..PPbbb...bbbPP..PP#..+",
        "+*.#PP..PPbbb...bbbPP..PP#.*+",
        "...#PP..PPbbb...bbbPP..PP#...",
        "...#.....................#...",
        "...#.....................#...",
        "+*.##########DDD##########.*+",
        "+...........................+",
        "+...........................+",
        "+...........................+",
        "+*.........................*+",
        ".....GG.GG.........GG.GG.....",
        ".....GG.GG.........GG.GG.....",
        ".....GG.GG.........GG.GG.....",
        "+*.........................*+",
        "+...........................+",
        "+...........................+",
        "+...*...*..*.....*..*...*...+",
        "+++++...++++.....++++...+++++",
    ]
}

/// The grid tiles of `plan` whose character is in `of`.
pub fn tiles_of(plan: &[&str], of: &[u8]) -> Vec<Cell> {
    let mut out = Vec::new();
    for (y, row) in plan.iter().enumerate() {
        for (x, c) in row.bytes().enumerate() {
            if of.contains(&c) {
                out.push((x as i32, y as i32));
            }
        }
    }
    out
}

/// The map axes a plan's front row may face. Both plans are mirror symmetric, so these are all the ways they lie in.
pub fn fronts() -> [Cell; 4] {
    [(0, 1), (-1, 0), (0, -1), (1, 0)]
}
/// Where grid tile `g` of a plan `side` tiles wide lies with its front facing `u`, counted from the box's north-west tile.
pub fn turned(side: i32, u: Cell, g: Cell) -> Cell {
    let end = side - 1;
    match u {
        (0, 1) => g,
        (-1, 0) => (end - g.1, g.0),
        (0, -1) => (end - g.0, end - g.1),
        _ => (g.1, end - g.0),
    }
}

pub fn index(m: &GameMapData, c: Cell) -> usize {
    c.1 as usize * m.w as usize + c.0 as usize
}
pub fn owner(m: &GameMapData, i: usize) -> Option<FeatureKind> {
    usize::from(m.feature_grid[i])
        .checked_sub(1)
        .map(|k| m.features[k].kind)
}
/// The box of the landmark of `zone`.
pub fn footprint(m: &GameMapData, zone: Zone) -> TileRect {
    let a = m.anchors.iter().find(|a| a.zone == zone);
    a.expect("an anchor").footprint
}

/// Whether the map holds at `i` what the church's plan writes with `glyph`.
pub fn church_tile(m: &GameMapData, i: usize, glyph: u8) -> bool {
    let (tile, terrain, own) = (m.tiles[i], m.terrain[i], owner(m, i));
    match glyph {
        b'#' | b'P' => tile == TILE_WALL && terrain == 0 && own == Some(FeatureKind::Church),
        b'b' => tile == TILE_LOW && terrain == 2 && own == Some(FeatureKind::Church),
        b'G' => tile == TILE_WALL && terrain == 0 && own == Some(FeatureKind::Graveyard),
        b'+' => tile == TILE_LOW && terrain == 2 && own == Some(FeatureKind::Graveyard),
        _ => tile == TILE_FLOOR && terrain == 0 && own.is_none(),
    }
}
/// The way the church's plan lies on the finished map: its front.
pub fn church_front(m: &GameMapData) -> Option<Cell> {
    let r = footprint(m, Zone::Sentenced);
    fronts().into_iter().find(|&u| {
        church().iter().enumerate().all(|(y, row)| {
            row.bytes().enumerate().all(|(x, glyph)| {
                let p = turned(29, u, (x as i32, y as i32));
                church_tile(m, index(m, (r.x + p.0, r.y + p.1)), glyph)
            })
        })
    })
}
/// The marker's place on the finished map: seven by seven tiles east of the church. It does not turn with the church, but it lies
/// further south and nearer when the door looks west or east.
pub fn church_place(m: &GameMapData, front: Cell) -> Vec<Cell> {
    let r = footprint(m, Zone::Sentenced);
    // From the middle of the box: x 20.5 to 27.5 and z 0.5 to 7.5; door west or east x 16.5 to 23.5 and z 4.5 to 11.5.
    let (x, y) = if front.0 == 0 { (35, 15) } else { (31, 19) };
    (y..y + 7)
        .flat_map(|y| (x..x + 7).map(move |x| (r.x + x, r.y + y)))
        .collect()
}
