//! Natural maps (`geography::Parts::pools`): the ground of the Frost lakes is settled right after the camps, before the
//! watchtowers, the spawns and any rock, so that the owner's lake rule (`targets::lake_rule`) holds by the way the lakes
//! are laid. The bed is the lake before the cave's mouth, the dry way round it and one smaller second lake. Its shores
//! follow hashed noise; nothing here draws.
//!
//! It reaches the Frost styler as marks of the cave's frame (`Bed::mark`, `laid`), the way the mouth itself does.
mod walks;
mod water;
pub(in crate::mapgen) use walks::{pools, Routes, Worth};

use super::lakes::{off_limits, Lake};
use super::mouth_lake::{cheb_mouth, way_walk, Sig};
use super::targets::{lake_rule, Line};
use crate::map::TILE_FLOOR;
use crate::mapdata::{TilePt, ZoneAnchor};
use crate::mapgen::{
    coliseum::{self, FixedLayout, CX, CY, H, W},
    geography::field::{around, pieces},
    landmarks::signature::{band, frame::LandmarkFrame, frame::Mark, Band},
    repair, spawns,
};
use crate::rng::hash_seed;
use water::{broad, rings, room, second, Shore};

/// Shape numbers of the bed. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Tiles laid: the mouth lake, tried in turn; the second lake, and the least the second is laid with.
    lake: [usize; 2],
    second: usize,
    second_least: usize,
    /// Open ground round the second lake's middle beyond which more room counts for nothing.
    second_room: usize,
    /// Outlines tried in turn: length along the line over width.
    aspects: [f64; 12],
    /// The shore's wide and fine noise, cell and swing (1 is the way from the middle to the rim), and those of the second.
    wide: (f64, f64),
    fine: (f64, f64),
    second_wide: (f64, f64),
    second_fine: (f64, f64),
    /// A shore draws back unevenly from ground the water may not take: how near that is felt, and how strongly.
    shy: usize,
    shyness: f64,
    /// Dry tiles between the water and a camp's middle, tried in turn.
    camp: [usize; 3],
    /// Within this of the mouth the water may touch the region's border: some mouths look along it.
    landing: i32,
    /// How far off the line the middle may come out before the outline is moved back, and how often it is moved.
    off: f64,
    moves: usize,
    /// How often the lake gives way to the dry way round it.
    ways: usize,
    /// Dry tiles round the water a spawn keeps, and the ground for Frost's own players that is enough.
    spawn: usize,
    homes: usize,
    /// How many lakes that keep the rule are looked at for that ground.
    patience: usize,
    /// The longest walk of a pool over its shortest.
    even: f64,
    /// A ring round one start in Frost: its share to the near and the far side, and how finely the starts are gone through.
    ring: (f64, f64),
    rings: usize,
}
const RULES: Rules = Rules {
    lake: [396, 360],
    second: 120,
    second_least: 72,
    second_room: 6,
    aspects: [1.15, 0.9, 1.4, 0.75, 1.7, 0.6, 1.2, 2.1, 1.0, 1.5, 0.8, 1.8],
    wide: (8.0, 0.55),
    fine: (3.5, 0.18),
    second_wide: (5.0, 0.7),
    second_fine: (2.5, 0.2),
    shy: 3,
    shyness: 0.8,
    camp: [5, 4, 3],
    landing: 6,
    off: 3.0,
    moves: 8,
    ways: 3,
    spawn: 3,
    homes: 60,
    patience: 16,
    even: 1.12,
    ring: (0.03, 0.09),
    rings: 8,
};

/// What the bed reads of the attempt: the Frost region, its camps, and the ground no styler may touch.
pub(in crate::mapgen) struct Land<'a> {
    pub fixed: &'a FixedLayout,
    pub tiles: &'a [u8],
    pub zone: &'a [u8],
    pub slot: u8,
    pub camps: &'a [usize],
    pub hard: &'a [u8],
    pub anchor: &'a ZoneAnchor,
    /// The whole map's ground a player may start on before the towers and the water, and the walks from it.
    pub starts: &'a [usize],
    pub routes: &'a Routes,
}

/// The settled ground, as tiles in row order.
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub(in crate::mapgen) struct Bed {
    pub lake: Vec<usize>,
    pub second: Vec<usize>,
    pub way: Vec<usize>,
    /// Where the second lake may lie, once the towers and the spawns stand.
    free: Vec<u8>,
}

/// What a lake is worth, the weightier first (`Bed::worth`).
#[derive(Clone, Copy, PartialEq, PartialOrd)]
struct Merit {
    /// The parts of the rule that hold: size, gap across, gap on foot, line, dry way.
    kept: usize,
    /// How much of the wanted ground it leaves to Frost's players, and that it shuts in no dry ground, where a camp would be
    /// reached over ice alone.
    open: f64,
    size: usize,
}
impl Merit {
    fn whole(&self) -> bool {
        self.kept == 5
    }
    /// The whole rule, all the ground for the players and nothing shut in.
    fn full(&self) -> bool {
        self.whole() && self.open >= 1.5
    }
}

fn grid(tiles: &[usize]) -> Vec<u8> {
    let mut on = vec![0; W * H];
    for &t in tiles {
        on[t] = 1;
    }
    on
}
fn tiles(on: &[u8]) -> Vec<usize> {
    (0..W * H).filter(|&t| on[t] == 1).collect()
}
fn xy(t: usize) -> (i32, i32) {
    ((t % W) as i32, (t / W) as i32)
}
fn mouth_of(anchor: &ZoneAnchor) -> Vec<(i32, i32)> {
    anchor.entrance.iter().map(|p| (p.x, p.y)).collect()
}
/// How far a lake's middle lies off the line.
fn side(lake: &[usize], line: &Line) -> f64 {
    let sides = lake.iter().map(|&t| line.side(xy(t).0, xy(t).1));
    sides.sum::<f64>() / lake.len().max(1) as f64
}
/// How far a lake reaches along the line.
fn far_end(lake: &[usize], line: &Line) -> f64 {
    let along = lake.iter().map(|&t| line.along(xy(t).0, xy(t).1));
    along.fold(f64::MIN, f64::max)
}
/// Half the dry way's width.
fn way_half() -> i32 {
    (lake_rule().way_width - 1) / 2
}
/// The tiles of a dry way, from the walk of its middle.
fn broad_way(walk: Vec<usize>) -> Vec<usize> {
    let mut way: Vec<usize> = walk
        .into_iter()
        .flat_map(|t| around(t, way_half() as usize))
        .collect();
    way.sort_unstable();
    way.dedup();
    way
}

impl Bed {
    /// `None` where the ground before the mouth holds no lake worth the name; the styler then grows its own.
    pub fn plan(land: &Land<'_>, key: u32) -> Option<Self> {
        let mouth = mouth_of(land.anchor);
        let line = Line::new(&mouth, (CX, CY))?;
        let homes = land.homes();
        let mut best: Option<(Merit, Self)> = None;
        let mut whole = 0;
        // Closer to the camps, then smaller, only where the rule does not hold otherwise.
        'tries: for size in RULES.lake {
            for camp in RULES.camp {
                let ground = land.ground(&mouth, camp);
                let Some((landing, at_gap)) = land.landing(&ground, size, &mouth, &line) else {
                    continue;
                };
                // Without its landing the rule is lost already: a few outlines do.
                let tries = if at_gap { RULES.aspects.len() } else { 2 };
                for (n, aspect) in (0..).zip(RULES.aspects).take(tries) {
                    let shore = Shore::new(
                        hash_seed(key, 0x6c61_6b65, n, 0),
                        size,
                        aspect,
                        RULES.wide,
                        RULES.fine,
                    );
                    let Some(bed) = land.lay(&ground, &mouth, &line, &shore, landing) else {
                        continue;
                    };
                    let worth = bed.worth(&mouth, &line, land, &homes);
                    if best.as_ref().is_none_or(|(most, _)| worth > *most) {
                        best = Some((worth, bed));
                    }
                    whole += usize::from(worth.whole());
                    if worth.full() || whole > RULES.patience {
                        break 'tries;
                    }
                }
            }
        }
        let (_, mut bed) = best?;
        let water = Lake::from_set(W, H, bed.lake[0], grid(&bed.lake));
        let ground = land.ground(&mouth, RULES.camp[0]);
        bed.free = off_limits(W, H, &ground, &water, lake_rule().spacing + 1);
        bed.way.iter().for_each(|&t| bed.free[t] = 0);
        Some(bed)
    }

    fn worth(&self, mouth: &[(i32, i32)], line: &Line, land: &Land<'_>, homes: &[usize]) -> Merit {
        let rule = lake_rule();
        let gap = self.lake.iter().map(|&t| gap(mouth, t));
        let (across, steps) = (gap.clone().map(|g| g.0).min(), gap.map(|g| g.1).min());
        // A little within the bounds: the styler and the later rock may still move them.
        let kept = [
            (rule.size.0 + 10..=rule.size.1).contains(&self.lake.len()),
            across == Some(rule.mouth_gap + 1),
            steps == Some(rule.mouth_gap + 1),
            side(&self.lake, line).abs() <= f64::from(rule.axis_offset) - 0.4,
            !self.way.is_empty(),
        ];
        let kept = kept.iter().filter(|&&holds| holds).count();
        let open = if kept == 5 {
            let mut closed = vec![0; W * H];
            self.close_spawns(land.routes, pools().crossing[0], &mut closed);
            let left = homes.iter().filter(|&&t| closed[t] == 0);
            left.take(RULES.homes).count() as f64 / RULES.homes.min(homes.len()).max(1) as f64
        } else {
            0.0
        };
        Merit {
            kept,
            open: open + if rings(&self.lake) { 0.0 } else { 0.5 },
            size: self.lake.len(),
        }
    }

    /// Lay the second lake, clear of what stands by now and of the spawns' walks; across a walk only where nothing else is
    /// left.
    pub fn lay_second(&mut self, taken: &[u8], walks: &[Vec<usize>], key: u32) {
        let mut free = self.free.clone();
        for t in 0..W * H {
            free[t] &= u8::from(taken[t] == 0);
        }
        self.way.iter().for_each(|&t| free[t] = 0);
        let mut quiet = free.clone();
        for &t in walks.iter().flatten() {
            around(t, 1).for_each(|q| quiet[q] = 0);
        }
        self.second = second(&quiet, key);
        if self.second.is_empty() {
            self.second = second(&free, key);
        }
    }

    /// The dry way again, now that every region's landmarks and the towers stand.
    pub fn lay_way(&mut self, tiles: &[u8], terrain: &[u8], anchor: &ZoneAnchor) {
        let mouth = mouth_of(anchor);
        let Some(line) = Line::new(&mouth, (CX, CY)) else {
            return;
        };
        let on = grid(&self.lake);
        let dry: Vec<u8> = (0..W * H)
            .map(|t| u8::from(tiles[t] == TILE_FLOOR && terrain[t] == 0 && on[t] == 0))
            .collect();
        let far = far_end(&self.lake, &line);
        let old = grid(&self.way);
        let new = |t: usize| u32::from(old[t] == 0);
        let walk = way_walk(W, H, way_half(), &dry, &line, far, &mouth, new);
        self.way = broad_way(walk.unwrap_or_default());
    }

    /// Hand the bed to the styler with the cave's frame.
    pub fn mark(&self, frame: &mut LandmarkFrame) {
        for (ch, tiles) in [(b'L', &self.lake), (b'l', &self.second), (b'w', &self.way)] {
            frame.marks.extend(tiles.iter().map(|&t| Mark {
                ch,
                grid: (0, 0),
                tile: TilePt {
                    x: xy(t).0,
                    y: xy(t).1,
                },
            }));
        }
    }

    /// The tiles nothing solid may take: the water with its shore, and the way.
    pub fn kept(&self) -> impl Iterator<Item = usize> + '_ {
        let water = self.lake.iter().chain(&self.second);
        water
            .flat_map(|&t| around(t, 1))
            .chain(self.way.iter().copied())
    }

    /// The way stays open where rock was banked against the cave.
    pub fn open_way(&self, tiles: &mut [u8]) {
        for &t in &self.way {
            tiles[t] = TILE_FLOOR;
        }
    }

    /// Freeze the lanes across the bed, which the styler leaves dry: each walk that crosses no more water than it may, and
    /// the others too while the pool can spare their spawns. The lanes left stay dry ground.
    pub fn freeze(&self, state: &mut repair::State, walks: &[Vec<usize>], dry: &[u8]) {
        let mut wet = vec![false; W * H];
        for &t in self.lake.iter().chain(&self.second) {
            wet[t] = true;
        }
        let rules = spawns::default_definition();
        let long: Vec<&Vec<usize>> = walks
            .iter()
            .filter(|w| w.iter().filter(|&&t| wet[t]).count() > rules.hazard_walk_max as usize)
            .collect();
        if walks.len() < rules.pool_min + long.len() {
            for &t in long.into_iter().flatten() {
                around(t, 1).for_each(|q| wet[q] = false);
            }
        }
        for lake in [&self.lake, &self.second] {
            let Some(ice) = lake.iter().map(|&t| state.terrain[t]).find(|&k| k != 0) else {
                continue;
            };
            for &t in lake {
                if wet[t]
                    && dry[t] == 0
                    && state.tiles[t] == TILE_FLOOR
                    && state.feature_owner[t] != 0
                {
                    state.terrain[t] = ice;
                }
            }
        }
    }
}

/// The bed marked on the cave's frame: the lakes, and what the shelves need to know of them.
pub(super) fn laid(frame: Option<&LandmarkFrame>) -> Option<(Vec<Lake>, Sig)> {
    let read = |ch: u8| -> Vec<usize> {
        let marks = frame.into_iter().flat_map(|f| f.mark(ch));
        marks.map(|p| p.y as usize * W + p.x as usize).collect()
    };
    let bed = Bed {
        lake: read(b'L'),
        second: read(b'l'),
        way: read(b'w'),
        free: Vec::new(),
    };
    if bed.lake.is_empty() {
        return None;
    }
    let lakes: Vec<Lake> = [&bed.lake, &bed.second]
        .into_iter()
        .filter(|l| !l.is_empty())
        .map(|l| Lake::from_set(W, H, l[l.len() / 2], grid(l)))
        .collect();
    let mut keep = vec![0; W * H];
    for t in bed.kept() {
        keep[t] = 1;
    }
    let sig = Sig {
        keep,
        region: lakes.iter().map(|l| l.set.clone()).collect(),
        val: vec![vec![0; W * H]; lakes.len()],
        target: lakes.iter().map(|l| l.area).collect(),
    };
    Some((lakes, sig))
}

/// A tile's distance from the mouth: across (Chebyshev), and in steps.
fn gap(mouth: &[(i32, i32)], t: usize) -> (i32, i32) {
    let (x, y) = xy(t);
    let steps = mouth.iter().map(|m| (m.0 - x).abs() + (m.1 - y).abs());
    (cheb_mouth(mouth, x, y), steps.min().unwrap_or(i32::MAX))
}

impl Land<'_> {
    /// The ground water may take: open floor of the region with its own floor all round, off the arena's road, the
    /// camps, the cave and the dry tiles before the mouth.
    fn ground(&self, mouth: &[(i32, i32)], reach: usize) -> Vec<u8> {
        let road = i32::from(coliseum::default_definition().ring_road)
            + super::default_definition().ring_extra;
        let mut near_camp = vec![false; W * H];
        for &c in self.camps {
            for t in around(c, reach) {
                let (dx, dy) = (xy(t).0 - xy(c).0, xy(t).1 - xy(c).1);
                near_camp[t] |= dx * dx + dy * dy <= (reach * reach) as i32;
            }
        }
        let open = |t: usize| {
            let (x, y) = xy(t);
            let near = cheb_mouth(mouth, x, y);
            self.zone[t] == self.slot
                && self.hard[t] == 0
                && !near_camp[t]
                && i32::from(self.fixed.dist_fp[t]) > road
                && band(self.anchor, x, y) != Band::Core
                && near > lake_rule().mouth_gap
                && around(t, 1).count() == 9
                && around(t, 1).all(|q| {
                    self.tiles[q] == TILE_FLOOR
                        && (near <= RULES.landing || self.zone[q] == self.slot)
                })
        };
        (0..W * H).map(|t| u8::from(open(t))).collect()
    }

    /// Where the water comes nearest to the mouth, and whether that is exactly the gap: straight ahead of a mouth tile, so
    /// that the walk is as short as the gap. Not in a pocket too small for a lake of `size`.
    fn landing(
        &self,
        ground: &[u8],
        size: usize,
        mouth: &[(i32, i32)],
        line: &Line,
    ) -> Option<(usize, bool)> {
        let near = (lake_rule().mouth_gap + 1, lake_rule().mouth_gap + 1);
        let mut open = vec![0u8; W * H];
        for piece in pieces(&tiles(&broad(ground))) {
            if piece.len() >= size {
                piece.into_iter().for_each(|t| open[t] = 1);
            }
        }
        // Beside a camp the one tile straight ahead may be all there is.
        let single: Vec<usize> = (0..W * H)
            .filter(|&t| ground[t] == 1 && open[t] == 0 && gap(mouth, t) == near)
            .filter(|&t| [t - 1, t + 1, t - W, t + W].iter().any(|&q| open[q] == 1))
            .collect();
        single.iter().for_each(|&t| open[t] = 1);
        let off = |t: usize| line.side(xy(t).0, xy(t).1).abs();
        let at = (0..W * H)
            .filter(|&t| open[t] == 1 && line.along(xy(t).0, xy(t).1) > 0.0)
            .min_by(|&p, &q| {
                let nearer = gap(mouth, p).cmp(&gap(mouth, q));
                nearer.then(off(p).total_cmp(&off(q)))
            })?;
        Some((at, gap(mouth, at) == near))
    }

    /// The lake with one outline and the dry way round it, the water at `landing`.
    fn lay(
        &self,
        ground: &[u8],
        mouth: &[(i32, i32)],
        line: &Line,
        shore: &Shore,
        landing: usize,
    ) -> Option<Bed> {
        // The neighbours' ground is not ours to keep open.
        let cost = |t: usize| u32::from(self.zone[t] != self.slot) * 2;
        let open: Vec<u8> = (0..W * H)
            .map(|t| u8::from(self.tiles[t] == TILE_FLOOR && !self.cave(t)))
            .collect();
        let mut ground = ground.to_vec();
        let mut blocked = None;
        for _ in 0..RULES.ways {
            let Some(lake) = balanced(&ground, line, shore, landing) else {
                break;
            };
            let on = grid(&lake);
            let dry: Vec<u8> = (0..W * H).map(|t| open[t] & (1 - on[t])).collect();
            let far = far_end(&lake, line);
            if let Some(walk) = way_walk(W, H, way_half(), &dry, line, far, mouth, cost) {
                return Some(Bed {
                    lake,
                    way: broad_way(walk),
                    ..Bed::default()
                });
            }
            // Give the way its ground and lay the lake beside it.
            let across = way_walk(W, H, way_half(), &open, line, far, mouth, |t| {
                cost(t) + u32::from(on[t]) * if t == landing { 1 << 20 } else { 8 }
            });
            for t in broad_way(across.unwrap_or_default()) {
                ground[t] &= u8::from(t == landing);
            }
            blocked = Some(lake);
        }
        blocked.map(|lake| Bed {
            lake,
            ..Bed::default()
        })
    }

    /// The region's ground on the ring the spawns are commonly picked on: the outer half of the map's starts, less the
    /// outermost.
    fn homes(&self) -> Vec<usize> {
        let mut walks: Vec<i32> = self.starts.iter().map(|&t| self.routes.walk(t)).collect();
        walks.sort_unstable();
        let Some(last) = walks.len().checked_sub(1) else {
            return Vec::new();
        };
        let ring = walks[last / 2]..=walks[last * 17 / 20];
        let home = |t: &usize| self.zone[*t] == self.slot && ring.contains(&self.routes.walk(*t));
        self.starts.iter().copied().filter(home).collect()
    }

    fn cave(&self, t: usize) -> bool {
        let f = self.anchor.footprint;
        let (x, y) = (xy(t).0 - f.x, xy(t).1 - f.y);
        x >= 0 && y >= 0 && x < f.w as i32 && y < f.h as i32
    }
}

/// The lake with one outline, moved to and fro until its middle lies on the line, or as near as the ground lets it.
fn balanced(ground: &[u8], line: &Line, shore: &Shore, landing: usize) -> Option<Vec<usize>> {
    let near = f64::from(lake_rule().mouth_gap + 1);
    let room = room(ground, RULES.shy + 1);
    let mut aim = 0.0;
    let mut best: Option<(f64, Vec<usize>)> = None;
    for _ in 0..RULES.moves {
        let level = |t: usize| {
            let (x, y) = xy(t);
            let at = (
                line.along(x, y) - near - shore.half.0,
                line.side(x, y) - aim,
            );
            // The water comes to the tiles before the mouth whatever the noise says.
            let to = f64::from((x - xy(landing).0).abs().max((y - xy(landing).1).abs()));
            shore.depth(t, at, room[t]) + (3.0 - 1.2 * to).max(0.0)
        };
        let lake = shore.flood(level, ground, landing);
        if lake.len() < super::default_definition().lake_min {
            break;
        }
        let astray = side(&lake, line);
        aim -= astray;
        let gain = best.as_ref().map_or(f64::MAX, |b| b.0 - astray.abs());
        if gain > 0.0 {
            best = Some((astray.abs(), lake));
        }
        if astray.abs() <= RULES.off || gain.abs() < 0.1 {
            break;
        }
    }
    best.map(|b| b.1)
}
