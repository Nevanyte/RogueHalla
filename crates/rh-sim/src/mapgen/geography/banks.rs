//! Rock banked against long straight walls.
use super::{
    distance,
    field::{apart2, around, beside, extent, kind_at, pieces, unclaimed, Noise},
};
use crate::map::{TILE_FLOOR, TILE_WALL};
use crate::mapdata::FeatureKind;
use crate::mapgen::{
    coliseum::{H, W},
    repair,
    zones::ZONES,
};
use crate::rng::hash_seed;

/// Shape numbers of the banks. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Depth of a bank in tiles: the mean, then cell and swing of a wide and a fine noise. Below one tile there is none.
    mean: f64,
    wide: (f64, f64),
    fine: (f64, f64),
    /// Reach of the search for the wall behind a tile: the most a bank can be deep.
    deepest: usize,
    /// Open tiles between a bank and any other rock, water or region.
    room: usize,
    /// Tiles kept clear round the cave's mouth, a camp's centre and a crate.
    mouth: usize,
    camp: usize,
    loot: usize,
    /// A piece is at least this large, and does not fill more than this share of its box.
    least: usize,
    boxy: f64,
    /// A piece that cannot stand whole is broken in two when it is at least this large.
    breaks: usize,
    /// Window in which the floor round a piece must stay in one piece.
    window: usize,
    /// The floor share (most over least) the banks may bring the regions to, and the tiles held back below it.
    floor_share: f64,
    floor_slack: i64,
}
const RULES: Rules = Rules {
    mean: 1.8,
    wide: (7.0, 3.2),
    fine: (3.0, 1.1),
    deepest: 3,
    room: 2,
    mouth: 5,
    camp: 5,
    loot: 2,
    least: 6,
    boxy: 0.75,
    breaks: 13,
    window: 8,
    floor_share: 1.13,
    floor_slack: 5,
};

/// Pile rock against the inside of the outer wall and the outside of the cave, nothing to three tiles deep by noise
/// along the wall. Whole pieces only, never across a passage, a camp's ground or the cave's mouth.
pub(in crate::mapgen) fn bank_walls(
    state: &mut repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
    key: (u32, u32),
) {
    let walls = Walls::find(state);
    let rock = heaped(state, input, nets, pool5, &walls, key);
    // The region with the most floor to spare goes first: its rock lowers the bar the others are held to.
    let mut slots: Vec<usize> = (1..=ZONES).collect();
    let spare = floor_to_spare(state);
    slots.sort_by_key(|&z| std::cmp::Reverse(spare[z]));
    for z in slots {
        let mut left = floor_to_spare(state)[z];
        let own: Vec<usize> = rock
            .iter()
            .copied()
            .filter(|&t| usize::from(state.zone[t]) == z)
            .collect();
        let mut queue = pieces(&own);
        while let Some(piece) = queue.pop() {
            if piece.len() < RULES.least {
                continue;
            }
            let size = piece.len() as i64;
            let [x0, y0, x1, y1] = extent(&piece);
            let filled = piece.len() as f64 / ((x1 - x0 + 1) * (y1 - y0 + 1)) as f64;
            if filled <= RULES.boxy && left > size + RULES.floor_slack && keeps_open(state, &piece)
            {
                left -= size;
                for t in piece {
                    state.tiles[t] = TILE_WALL;
                }
            } else if piece.len() >= RULES.breaks {
                queue.extend(broken(&piece));
            }
        }
    }
}

/// The walls that carry banks: the map's outer wall and the cave's outer walls.
struct Walls {
    on: Vec<bool>,
    /// The cave's box, and the floor gaps in its edge.
    cave: Option<[usize; 4]>,
    mouth: Vec<usize>,
}
impl Walls {
    fn find(state: &repair::State) -> Self {
        let mut on: Vec<bool> = (0..W * H)
            .map(|t| t % W == 0 || t / W == 0 || t % W == W - 1 || t / W == H - 1)
            .collect();
        for (t, on) in on.iter_mut().enumerate() {
            *on |= state.tiles[t] == TILE_WALL && kind_at(state, t) == Some(FeatureKind::Cave);
        }
        let (cave, mouth) = cave(state).unzip();
        let mouth = mouth.unwrap_or_default();
        Self { on, cave, mouth }
    }
    fn in_cave(&self, tile: usize) -> bool {
        self.cave.is_some_and(|b| inside(b, tile))
    }
}
/// The box of Frost's cave and its mouth: the floor gaps in the edge of the box.
pub(super) fn cave(state: &repair::State) -> Option<([usize; 4], Vec<usize>)> {
    let walls: Vec<usize> = (0..W * H)
        .filter(|&t| state.tiles[t] == TILE_WALL && kind_at(state, t) == Some(FeatureKind::Cave))
        .collect();
    let edge = (!walls.is_empty()).then(|| extent(&walls))?;
    let mouth = (0..W * H)
        .filter(|&t| {
            let (x, y) = (t % W, t / W);
            state.tiles[t] == TILE_FLOOR
                && inside(edge, t)
                && (x == edge[0] || y == edge[1] || x == edge[2] || y == edge[3])
        })
        .collect();
    Some((edge, mouth))
}
fn inside([x0, y0, x1, y1]: [usize; 4], tile: usize) -> bool {
    (x0..=x1).contains(&(tile % W)) && (y0..=y1).contains(&(tile / W))
}

/// Every free tile within the banks' depth of a wall.
fn heaped(
    state: &repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
    walls: &Walls,
    key: (u32, u32),
) -> Vec<usize> {
    let key = hash_seed(key.0, key.1, 0x6261_6e6b, 0);
    let wide = Noise::new(hash_seed(key, 0, 0, 0), RULES.wide.0);
    let fine = Noise::new(hash_seed(key, 1, 0, 0), RULES.fine.0);
    (0..W * H)
        .filter(|&t| !walls.in_cave(t) && unclaimed(state, input, nets, pool5, RULES.loot, t))
        .filter(|&t| {
            let behind = around(t, RULES.deepest)
                .filter(|&q| walls.on[q])
                .map(|q| (apart2(q, t), q))
                .min();
            let Some((d2, wall)) = behind else {
                return false;
            };
            let deep = RULES.mean + RULES.wide.1 * wide.at(t) + RULES.fine.1 * fine.at(t);
            // The ground just outside the cave is the landmark's own: only the cave's banks stand on it.
            let ground =
                walls.in_cave(wall) || (input.protect[t] == 0 && input.landmark_box[t] == 0);
            crate::math::sqrt(d2 as f64) <= deep
                && ground
                && input.camps.iter().all(|c| distance(t, c.site) > RULES.camp)
                && walls.mouth.iter().all(|&m| distance(m, t) > RULES.mouth)
                && around(t, RULES.room).all(|q| {
                    (state.tiles[q] == TILE_FLOOR || walls.on[q])
                        && (state.region_grid[q] == state.region_grid[t]
                            || state.region_grid[q] == 0)
                        && (state.terrain[q] == 0 || walls.in_cave(q))
                })
        })
        .collect()
}

/// Two parts of a piece, with a gap across its longer side that a body can use.
fn broken(piece: &[usize]) -> Vec<Vec<usize>> {
    let [x0, y0, x1, y1] = extent(piece);
    let along = |t: usize| if x1 - x0 > y1 - y0 { t % W } else { t / W };
    let mid = piece.iter().map(|&t| along(t)).sum::<usize>() / piece.len();
    let part = |keep: &dyn Fn(usize) -> bool| {
        let part: Vec<usize> = piece.iter().copied().filter(|&t| keep(along(t))).collect();
        pieces(&part)
    };
    let mut out = part(&|v| v + 1 < mid);
    out.extend(part(&|v| v > mid + 1));
    out
}

/// Floor tiles each zone slot may still lose before the finished map's floor share is at risk.
pub(super) fn floor_to_spare(state: &repair::State) -> [i64; ZONES + 1] {
    let mut floor = [0i64; ZONES + 1];
    for t in 0..W * H {
        if state.tiles[t] == TILE_FLOOR {
            floor[usize::from(state.zone[t])] += 1;
        }
    }
    let most = floor[1..].iter().copied().max().unwrap_or(0);
    floor.map(|f| f - (most as f64 / RULES.floor_share) as i64)
}

/// Whether the floor round `piece` stays in one piece, near it, when the piece turns to rock; and each camp's territory
/// with it, because repair hands a part cut off to another camp, beyond that camp's reach.
pub(super) fn keeps_open(state: &repair::State, piece: &[usize]) -> bool {
    let round = Round::new(state, piece);
    let mut camps: Vec<u8> = round.rim.iter().map(|&t| state.territory_grid[t]).collect();
    camps.sort_unstable();
    camps.dedup();
    round.whole(|_| true)
        && camps
            .into_iter()
            .all(|camp| round.whole(|t| state.territory_grid[t] == camp))
}

/// Whether every way through one tile has another way round it, near it, when the tile turns to rock. Only the floor that
/// shares an edge with the tile can lose a way: the tile across a corner was never reached through it.
pub(super) fn keeps_ways(state: &repair::State, tile: usize) -> bool {
    let mut round = Round::new(state, &[tile]);
    round.rim.retain(|&t| beside(tile).any(|q| q == t));
    round.rim.is_empty() || round.whole(|_| true)
}

/// The floor within `window` tiles of a piece, without the piece, and the part of it that touches the piece.
struct Round {
    near: Vec<bool>,
    rim: Vec<usize>,
}
impl Round {
    fn new(state: &repair::State, piece: &[usize]) -> Self {
        let mut near = vec![false; W * H];
        let mut rim = Vec::new();
        for &t in piece {
            for q in around(t, RULES.window) {
                near[q] = state.tiles[q] == TILE_FLOOR;
            }
            rim.extend(around(t, 1));
        }
        for &t in piece {
            near[t] = false;
        }
        rim.retain(|&t| near[t]);
        rim.sort_unstable();
        rim.dedup();
        Self { near, rim }
    }

    /// Whether the rim's tiles that are `own` reach each other over near floor that is `own`.
    fn whole(&self, own: impl Fn(usize) -> bool) -> bool {
        let Some(&start) = self.rim.iter().find(|&&t| own(t)) else {
            return false;
        };
        let mut seen = vec![false; W * H];
        seen[start] = true;
        let mut queue = vec![start];
        while let Some(t) = queue.pop() {
            for j in [t - 1, t + 1, t - W, t + W] {
                if self.near[j] && !seen[j] && own(j) {
                    seen[j] = true;
                    queue.push(j);
                }
            }
        }
        self.rim.iter().all(|&t| !own(t) || seen[t])
    }
}
