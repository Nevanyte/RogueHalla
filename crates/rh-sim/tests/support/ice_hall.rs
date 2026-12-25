// The plan of the ice hall (`docs/cloud/icehall-plan.txt`) and, for each front, the place beside it that stays bare for a
// marker. Read by `mapgen_ice_hall.rs` here and by `marker_place.rs` in rh-mapdress (P-MAP-ICEHALL-1). It knows nothing of
// the generator's own table.
#![allow(dead_code)]
use rh_sim::map::{TILE_FLOOR, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, Zone};

pub type Cell = (i32, i32);
/// Columns and rows of the plan.
pub const SIDE: i32 = 29;

/// The plan, row for row; row 0 is the back, row 28 the front with the mouth.
pub fn plan() -> [&'static str; 29] {
    [
        "..####...##########...######.",
        ".##..RRRRR........RRRRR...##.",
        "##.....RR..======...RR..=..##",
        "#..===....=========....===..#",
        "#.====.....=.....==========.#",
        "#.===.............=======...#",
        "#.====............======..RR#",
        "#.======.==...E...======.RR..",
        "#.===.....=.......======.RR..",
        "#.===.RRR.........======.RR..",
        "#.===.RRRR.=.....=======..RR#",
        "#.===.RRR..=.....========...#",
        "#...=.....==.....==========.#",
        "#RR..=======.....===.....==.#",
        "..RR.=======.....==..RRR.==.#",
        "..RR.=======.....==.RRRR.==.#",
        "..RR.=======.....==..RRR.==.#",
        "#RR..=.....=.....===........#",
        "#...==.RRR.=.....===......RR#",
        "#...==.RRR.=.....====...=.RR#",
        "#RR.==.RRR.=.....=.....==.RR#",
        ".RR........=.....=.RRR.==...#",
        ".RR......===.....=.RRR.====.#",
        "#RR......===.....=.RRR..===.#",
        "#...==.=====.....=....R.===.#",
        "#...........................#",
        "##.........................##",
        "###.......................##.",
        "..###########DDD###########..",
    ]
}

/// The 30 tiles of the box that lie outside the wall: open snow, as (column, row).
pub fn notches() -> Vec<Cell> {
    let rows: [(i32, &[i32]); 12] = [
        (0, &[0, 1, 6, 7, 8, 19, 20, 21, 28]),
        (1, &[0, 28]),
        (7, &[27, 28]),
        (8, &[27, 28]),
        (9, &[27, 28]),
        (14, &[0, 1]),
        (15, &[0, 1]),
        (16, &[0, 1]),
        (21, &[0]),
        (22, &[0]),
        (27, &[28]),
        (28, &[0, 1, 27, 28]),
    ];
    rows.iter()
        .flat_map(|&(y, xs)| xs.iter().map(move |&x| (x, y)))
        .collect()
}

pub fn glyph(g: Cell) -> u8 {
    plan()[g.1 as usize].as_bytes()[g.0 as usize]
}
pub fn grid() -> impl Iterator<Item = Cell> {
    (0..SIDE).flat_map(|y| (0..SIDE).map(move |x| (x, y)))
}

/// One of the eight ways the plan may lie: the map axis its front row faces, and whether it is mirrored left to right
/// before it is turned (`blueprint::Orientation::turn`).
#[derive(Clone, Copy, Debug, PartialEq, Eq, PartialOrd, Ord)]
pub struct Turn {
    pub front: Cell,
    pub mirrored: bool,
}
pub fn turns() -> impl Iterator<Item = Turn> {
    [false, true].into_iter().flat_map(|mirrored| {
        [(0, 1), (-1, 0), (0, -1), (1, 0)].map(|front| Turn { front, mirrored })
    })
}
impl Turn {
    /// Where grid tile `g` lies, counted from the box's north-west tile.
    pub fn at(self, g: Cell) -> Cell {
        let u = self.front;
        let s = if self.mirrored { -1 } else { 1 };
        let r = (s * u.1, -s * u.0);
        let to = |g: Cell| (g.0 * r.0 + g.1 * u.0, g.0 * r.1 + g.1 * u.1);
        let end = SIDE - 1;
        let ends = [(0, 0), (end, 0), (0, end), (end, end)].map(to);
        let least = |k: fn(&Cell) -> i32| ends.iter().map(k).min().unwrap();
        (to(g).0 - least(|c| c.0), to(g).1 - least(|c| c.1))
    }
    /// The marker's place: five by five tiles, one tile off the wall on the left hand of who looks out of the mouth, five
    /// to nine rows behind the front row. The mirror does not move it.
    pub fn place(self) -> Vec<Cell> {
        let plain = Turn {
            mirrored: false,
            ..self
        };
        (20..25)
            .flat_map(|y| (30..35).map(move |x| plain.at((x, y))))
            .collect()
    }
}

/// The north-west tile of the hall's box.
pub fn corner(m: &GameMapData) -> Cell {
    let a = m.anchors.iter().find(|a| a.zone == Zone::Frost);
    let r = a.expect("a Frost anchor").footprint;
    (r.x, r.y)
}
pub fn index(m: &GameMapData, c: Cell) -> usize {
    c.1 as usize * m.w as usize + c.0 as usize
}
pub fn owner(m: &GameMapData, i: usize) -> Option<FeatureKind> {
    usize::from(m.feature_grid[i])
        .checked_sub(1)
        .map(|k| m.features[k].kind)
}

/// The box's tiles that do not hold what the plan writes, with the plan lying as `turn`.
pub fn wrong(m: &GameMapData, ice: u8, turn: Turn) -> Vec<Cell> {
    let c = corner(m);
    grid()
        .filter(|&g| {
            let p = turn.at(g);
            let i = index(m, (c.0 + p.0, c.1 + p.1));
            let hall = owner(m, i) == Some(FeatureKind::Cave);
            !match glyph(g) {
                b'#' | b'R' => m.tiles[i] == TILE_WALL && hall,
                b'=' => m.tiles[i] == TILE_FLOOR && m.terrain[i] == ice && hall,
                _ => m.tiles[i] == TILE_FLOOR && m.terrain[i] != ice && !hall,
            }
        })
        .collect()
}
/// The way the plan lies on the finished map.
pub fn turn_of(m: &GameMapData, ice: u8) -> Option<Turn> {
    turns().find(|&t| wrong(m, ice, t).is_empty())
}
