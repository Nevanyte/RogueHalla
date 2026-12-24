// The approved plan of the Fire volcano (owner, 2026-12-23) and, for each of its eight ways to lie, the yard its mine front
// needs clear. Read by `mapgen_volcano_mine.rs` here and by `mine_yard.rs` in rh-mapdress (P-MAP-LAVA-3). It knows nothing
// of the generator's own yard.
#![allow(dead_code)]
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, Zone};
use std::collections::BTreeSet;

pub type Cell = (i32, i32);

/// The plan, row for row; row 0 is the back, row 21 the front, where the streams leave.
pub fn plan() -> [&'static str; 22] {
    [
        ".......#########......",
        "......###########.....",
        "....##############....",
        "...#####XXXXXXX####...",
        "...####XXXXXXXXX#####.",
        "..####XXXXXXXXXXX####.",
        ".####XXXXHHHHHXXX####.",
        "####XXXXHHHHHHXXX###..",
        "####XXXX~~~~~HXXX###..",
        ".####XX~~~~~~~XXX####.",
        "..###XX~~~~~~~~XXX###.",
        "..###XX~~~~~~~~XXX####",
        ".####XX~~~~~~~~XXX####",
        ".###XX~~~~~~~~~XXX###.",
        "####XX~~~~~~~~~~XX###.",
        "####X~~~H~~~~H~~~X###.",
        ".###~~~XXX~~XXX~~~###.",
        ".##~~~XXXX~~XXXX~~~##.",
        ".##~~XXXXX~~XXXXX~~##.",
        "..#~~#####~~#####~~#..",
        "..#~~#####~~#####~~#..",
        "..#OO#####OO#####OO#..",
    ]
}

/// The plan's character at `g`.
pub fn glyph(g: Cell) -> u8 {
    plan()[g.1 as usize].as_bytes()[g.0 as usize]
}

/// Every grid tile of the plan.
pub fn grid() -> impl Iterator<Item = Cell> {
    (0..22).flat_map(|y| (0..22).map(move |x| (x, y)))
}

/// One of the eight ways the plan may lie: the map axis its front row faces, and whether it is mirrored left to right
/// before it is turned (`blueprint::Orientation::turn`).
#[derive(Clone, Copy, Debug, PartialEq, Eq, PartialOrd, Ord)]
pub struct Turn {
    pub front: Cell,
    pub mirrored: bool,
}

/// The ways in the client's numbers (`ReliefLayout.cs`): 0 streams south, 1 west, 2 north, 3 east, 4 to 7 the same mirrored.
pub fn turns() -> impl Iterator<Item = Turn> {
    [false, true].into_iter().flat_map(|mirrored| {
        [(0, 1), (-1, 0), (0, -1), (1, 0)].map(|front| Turn { front, mirrored })
    })
}

impl Turn {
    /// Where grid tile `g` lies in the box, from its north-west tile.
    pub fn at(self, g: Cell) -> Cell {
        let u = self.front;
        let s = if self.mirrored { -1 } else { 1 };
        let r = (s * u.1, -s * u.0);
        let to = |g: Cell| (g.0 * r.0 + g.1 * u.0, g.0 * r.1 + g.1 * u.1);
        let ends = [(0, 0), (21, 0), (0, 21), (21, 21)].map(to);
        let least = |k: fn(&Cell) -> i32| ends.iter().map(k).min().unwrap();
        (to(g).0 - least(|c| c.0), to(g).1 - least(|c| c.1))
    }

    /// The yard, in tiles from the box's north-west tile: the designer's rectangle for this way (first and last x, first and
    /// last y), less what the plan fills there and less the three tiles straight ahead of an outlet, where a stream runs.
    pub fn yard(self) -> Vec<Cell> {
        let (x0, x1, y0, y1) = match (self.front, self.mirrored) {
            ((0, 1), false) => (-2, 1, 9, 20),
            ((-1, 0), false) => (8, 17, 20, 24),
            ((0, -1), false) => (5, 15, 21, 24),
            ((1, 0), false) => (-1, 8, 16, 24),
            ((0, 1), true) => (-2, 3, 13, 24),
            ((-1, 0), true) => (6, 15, 20, 24),
            ((0, -1), true) => (6, 15, 21, 24),
            _ => (-3, 6, 14, 23),
        };
        let mut taken: BTreeSet<Cell> = self.rock();
        taken.extend(
            grid()
                .filter(|&g| b"~O".contains(&glyph(g)))
                .map(|g| self.at(g)),
        );
        for x in [3, 4, 10, 11, 17, 18] {
            taken.extend((22..=24).map(|y| self.at((x, y))));
        }
        (y0..=y1)
            .flat_map(|y| (x0..=x1).map(move |x| (x, y)))
            .filter(|c| !taken.contains(c))
            .collect()
    }

    /// The part of the yard within two tiles of the rock: what lies right before the entrances.
    pub fn doorstep(self) -> Vec<Cell> {
        let rock = self.rock();
        let mut yard = self.yard();
        yard.retain(|c| (-2..=2).any(|y| (-2..=2).any(|x| rock.contains(&(c.0 + x, c.1 + y)))));
        yard
    }

    fn rock(self) -> BTreeSet<Cell> {
        grid()
            .filter(|&g| b"#XH".contains(&glyph(g)))
            .map(|g| self.at(g))
            .collect()
    }
}

/// The north-west tile of the volcano's box.
pub fn corner(m: &GameMapData) -> Cell {
    let a = m.anchors.iter().find(|a| a.zone == Zone::Fire);
    let r = a.expect("a Fire anchor").footprint;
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

/// How many of the box's 484 tiles do not hold what the plan says when it lies as `turn`.
pub fn wrong(m: &GameMapData, lava: u8, turn: Turn) -> usize {
    let c = corner(m);
    grid()
        .filter(|&g| {
            let p = turn.at(g);
            let i = index(m, (c.0 + p.0, c.1 + p.1));
            let cone = owner(m, i) == Some(FeatureKind::Volcano);
            let holds = match glyph(g) {
                b'.' => m.tiles[i] == TILE_FLOOR && !cone,
                b'~' | b'O' => m.tiles[i] == TILE_LOW && m.terrain[i] == lava && cone,
                _ => m.tiles[i] == TILE_WALL && m.terrain[i] == 0 && cone,
            };
            !holds
        })
        .count()
}

/// The way the plan lies on `m`; `None` where the volcano is not the plan.
pub fn turn_of(m: &GameMapData, lava: u8) -> Option<Turn> {
    turns().find(|&t| wrong(m, lava, t) == 0)
}
