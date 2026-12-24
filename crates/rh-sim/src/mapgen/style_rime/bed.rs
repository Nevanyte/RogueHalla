//! Natural maps (`geography::Parts::pools`): the ground of the Frost lakes is settled right after the camps, before the
//! watchtowers, the spawns and any rock, so that the owner's lake rule (`targets::lake_rule`) holds by construction. The
//! bed is the lake before the cave's mouth, the dry way round it and one smaller second lake. Its shores follow hashed
//! noise; nothing here draws.
//!
//! It reaches the Frost styler as marks of the cave's frame (`Bed::mark`, `laid`), the way the mouth itself does.
use super::lakes::{off_limits, Lake};
use super::mouth_lake::{best_first, cheb_mouth, way_walk, Sig};
use super::targets::{lake_rule, Line};
use crate::constants::TILE;
use crate::map::{MASK_MOVE, TILE_FLOOR};
use crate::mapdata::{TilePt, ZoneAnchor};
use crate::mapgen::{
    coliseum::{self, FixedLayout, CX, CY, H, W},
    geography::field::{around, middle, pieces, Noise},
    grid_topology::segment_blocked,
    landmarks::signature::{band, frame::LandmarkFrame, frame::Mark, Band},
    repair, spawns,
};
use crate::rng::hash_seed;

/// Shape numbers of the bed. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Tiles laid: the mouth lake, the second lake, and the least the second is laid with.
    lake: usize,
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
    /// How far off the line the middle may come out before the outline is moved back, and how often it is moved.
    off: f64,
    moves: usize,
    /// Dry tiles round the water a spawn keeps.
    spawn: usize,
    /// The longest walk of a pool over its shortest.
    even: f64,
}
const RULES: Rules = Rules {
    lake: 396,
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
    off: 3.0,
    moves: 8,
    spawn: 3,
    even: 1.12,
};

/// How a spawn pool is picked round the bed.
pub(in crate::mapgen) struct Pools {
    /// The places a pick may start from, those that are enough, and those it is filled to.
    pub least: usize,
    pub enough: usize,
    pub full: usize,
    /// The longest walk over the shortest while filling; the second only where the first leaves too few places.
    pub even: [f64; 2],
    /// The most water a walk may cross, try by try; the last try takes any.
    pub crossing: [usize; 5],
}
/// `Bed::judge` of a pool: the greater the better.
#[derive(Clone, Copy, Debug, PartialEq, PartialOrd)]
pub(in crate::mapgen) struct Worth {
    enough: bool,
    homes: usize,
    even: bool,
    evenness: f64,
}
impl Worth {
    pub fn good(&self) -> bool {
        self.enough && self.homes == 2 && self.even
    }
}
pub(in crate::mapgen) fn pools() -> Pools {
    let most = spawns::default_definition().hazard_walk_max as usize;
    Pools {
        least: 18,
        enough: 26,
        full: 27,
        even: [1.06, 1.12],
        crossing: [most, most, most, most, usize::MAX],
    }
}

/// `Bed::worth` of a lake that keeps the rule and rings no dry ground.
fn whole() -> usize {
    5500
}

/// What the bed reads of the attempt: the Frost region, its camps, and the ground no styler may touch.
pub(in crate::mapgen) struct Land<'a> {
    pub fixed: &'a FixedLayout,
    pub tiles: &'a [u8],
    pub zone: &'a [u8],
    pub slot: u8,
    pub camps: &'a [usize],
    pub hard: &'a [u8],
    pub anchor: &'a ZoneAnchor,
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

impl Bed {
    /// `None` where the ground before the mouth holds no lake worth the name; the styler then grows today's.
    pub fn plan(land: &Land<'_>, key: u32) -> Option<Self> {
        let mouth: Vec<(i32, i32)> = land.anchor.entrance.iter().map(|p| (p.x, p.y)).collect();
        let line = Line::new(&mouth, (CX, CY))?;
        let mut best: Option<(usize, Self)> = None;
        // Closer to the camps only where the rule does not hold otherwise.
        for camp in RULES.camp {
            let ground = land.ground(&mouth, camp);
            for (n, aspect) in (0..).zip(RULES.aspects) {
                let shore = Shore::new(
                    hash_seed(key, 0x6c61_6b65, n, 0),
                    RULES.lake,
                    aspect,
                    RULES.wide,
                    RULES.fine,
                );
                let Some(bed) = land.lay(&ground, &mouth, &line, &shore) else {
                    continue;
                };
                let worth = bed.worth(&mouth, &line);
                if best.as_ref().is_none_or(|(most, _)| worth > *most) {
                    best = Some((worth, bed));
                }
                if worth >= whole() {
                    break;
                }
            }
            if best.as_ref().is_some_and(|b| b.0 >= whole()) {
                break;
            }
        }
        let ground = land.ground(&mouth, RULES.camp[0]);
        let (_, mut bed) = best?;
        let mut free = off_limits(
            W,
            H,
            &ground,
            &Lake::from_set(W, H, bed.lake[0], grid(&bed.lake)),
            lake_rule().spacing + 1,
        );
        for &t in &bed.way {
            free[t] = 0;
        }
        bed.free = free;
        Some(bed)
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

    /// The parts of the rule that hold, a thousand each, and the size.
    fn worth(&self, mouth: &[(i32, i32)], line: &Line) -> usize {
        let rule = lake_rule();
        let near = self
            .lake
            .iter()
            .map(|&t| cheb_mouth(mouth, xy(t).0, xy(t).1))
            .min();
        let steps = |t: usize| {
            mouth
                .iter()
                .map(move |m| (m.0 - xy(t).0).abs() + (m.1 - xy(t).1).abs())
        };
        let nearest = self.lake.iter().flat_map(|&t| steps(t)).min();
        [
            (rule.size.0 + 10..=rule.size.1).contains(&self.lake.len()),
            near == Some(rule.mouth_gap + 1),
            nearest == Some(rule.mouth_gap + 1),
            side(&self.lake, line).abs() <= f64::from(rule.axis_offset) - 0.4,
            !self.way.is_empty(),
        ]
        .iter()
        .filter(|&&holds| holds)
        .count()
            * 1000
            + 500 * usize::from(!rings(&self.lake))
            + self.lake.len() / 10
    }

    /// The dry way again, now that every region's landmarks and the towers stand.
    pub fn lay_way(&mut self, tiles: &[u8], terrain: &[u8], anchor: &ZoneAnchor) {
        let mouth: Vec<(i32, i32)> = anchor.entrance.iter().map(|p| (p.x, p.y)).collect();
        let Some(line) = Line::new(&mouth, (CX, CY)) else {
            return;
        };
        let on = grid(&self.lake);
        let dry: Vec<u8> = (0..W * H)
            .map(|t| u8::from(tiles[t] == TILE_FLOOR && terrain[t] == 0 && on[t] == 0))
            .collect();
        let far = self
            .lake
            .iter()
            .map(|&t| line.along(xy(t).0, xy(t).1))
            .fold(f64::MIN, f64::max);
        let old = grid(&self.way);
        let r = (lake_rule().way_width - 1) / 2;
        let walk = way_walk(W, H, r, &dry, &line, far, &mouth, |t| {
            u32::from(old[t] == 0)
        });
        self.way = walk
            .into_iter()
            .flatten()
            .flat_map(|t| around(t, r as usize))
            .collect();
        self.way.sort_unstable();
        self.way.dedup();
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

    /// Close to the spawns the water, its shore, and the ground whose walk to the arena crosses more water than a walk may
    /// (`spawns`, eight tiles): such a spawn would be lost, or cut the lake in two.
    pub fn close_spawns(
        &self,
        fixed: &FixedLayout,
        tiles: &[u8],
        crossing: usize,
        closed: &mut [u8],
    ) {
        let mut wet = vec![false; W * H];
        for &t in self.lake.iter().chain(&self.second) {
            wet[t] = true;
            around(t, RULES.spawn).for_each(|q| closed[q] = 1);
        }
        let walk = spawns::prepare_from(tiles, fixed.inside()).centre_walk;
        // The gate a walk makes for: the shortest way by it to the arena's middle.
        let gates: Vec<(i32, i32)> = fixed
            .gates
            .iter()
            .map(|g| ((g.x / TILE) as i32, (g.y / TILE) as i32))
            .collect();
        let far = |a: (i32, i32), b: (i32, i32)| {
            let (dx, dy) = (f64::from(a.0 - b.0), f64::from(a.1 - b.1));
            crate::math::sqrt(dx * dx + dy * dy)
        };
        let mut order: Vec<usize> = (0..W * H).filter(|&t| walk[t] >= 0).collect();
        order.sort_by_key(|&t| (walk[t], t));
        let mut crossed = vec![0usize; W * H];
        for t in order {
            let at = xy(t);
            let gate = gates.iter().min_by(|&&a, &&b| {
                let by = |g| far(at, g) + far(g, (CX, CY));
                by(a).total_cmp(&by(b))
            });
            let Some(&gate) = gate else { return };
            crossed[t] = if !segment_blocked(tiles, W, H, at.0, at.1, gate.0, gate.1, MASK_MOVE) {
                let mut n = 0;
                spawns::walk_segment(at.0, at.1, gate.0, gate.1, |x, y| {
                    n += usize::from(wet[y as usize * W + x as usize]);
                    false
                });
                n
            } else {
                // Round a corner: as from the next tile of its walk.
                let next = around(t, 1)
                    .filter(|&q| walk[q] >= 0)
                    .min_by_key(|&q| (walk[q], q));
                usize::from(wet[t]) + next.map_or(0, |q| crossed[q])
            };
            if crossed[t] > crossing {
                closed[t] = 1;
            }
        }
    }

    /// A pool's walks over the mouth lake, the weightier first: whether enough of them cross no more water than a walk may;
    /// how many of those start from ground that is `home`, up to two; whether they are of a length with room for the rock to
    /// come; and how even they are.
    pub fn judge(&self, walks: &[(f64, Vec<usize>)], home: impl Fn(usize) -> bool) -> Worth {
        let wet = grid(&self.lake);
        let rules = spawns::default_definition();
        let short: Vec<&(f64, Vec<usize>)> = walks
            .iter()
            .filter(|(_, w)| {
                w.iter().filter(|&&t| wet[t] == 1).count() <= rules.hazard_walk_max as usize
            })
            .collect();
        let lengths: Vec<f64> = short.iter().map(|w| w.0).collect();
        // A quest board needs a player who starts at home (`quests::board`), and the gate may still drop one.
        let homes = short
            .iter()
            .filter(|w| w.1.first().is_some_and(|&t| home(t)));
        let homes = homes.take(2).count();
        let longest = lengths.iter().copied().fold(0.0, f64::max);
        let shortest = lengths.iter().copied().fold(f64::MAX, f64::min);
        let even = longest / shortest;
        Worth {
            enough: lengths.len() >= rules.pool_min,
            homes,
            even: even <= RULES.even,
            evenness: -even,
        }
    }

    /// Whether a tile is Frost ground.
    pub fn home(&self, zone: &[u8], t: usize) -> bool {
        self.lake.first().is_some_and(|&l| zone[l] == zone[t])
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
    let lakes: Vec<Lake> = [&bed.lake, &bed.second]
        .into_iter()
        .filter(|l| !l.is_empty())
        .map(|l| Lake::from_set(W, H, l[l.len() / 2], grid(l)))
        .collect();
    if bed.lake.is_empty() {
        return None;
    }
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

/// How far a lake's middle lies off the line.
fn side(lake: &[usize], line: &Line) -> f64 {
    lake.iter()
        .map(|&t| line.side(xy(t).0, xy(t).1))
        .sum::<f64>()
        / lake.len().max(1) as f64
}

/// An outline: an ellipse bent by noise.
struct Shore {
    size: usize,
    half: (f64, f64),
    wide: (Noise, f64),
    fine: (Noise, f64),
    shy: Noise,
}
impl Shore {
    fn new(key: u32, size: usize, aspect: f64, wide: (f64, f64), fine: (f64, f64)) -> Self {
        let across = crate::math::sqrt(size as f64 / (core::f64::consts::PI * aspect));
        let noise = |n: u32, cell: f64| Noise::new(hash_seed(key, n, 0, 0), cell);
        Self {
            size,
            half: (across * aspect, across),
            wide: (noise(0, wide.0), wide.1),
            fine: (noise(1, fine.0), fine.1),
            shy: noise(2, wide.0 / 1.5),
        }
    }
    /// How deep a tile at `along` and `across` the outline lies: 1 in the middle, 0 at the rim.
    fn depth(&self, t: usize, (along, across): (f64, f64), ground: &[u8]) -> f64 {
        let (a, b) = (along / self.half.0, across / self.half.1);
        let near = (1..=RULES.shy).find(|&r| around(t, r).any(|q| ground[q] == 0));
        let shy = near.map_or(0.0, |r| 1.0 - (r - 1) as f64 / RULES.shy as f64);
        1.0 - (a * a + b * b) + self.wide.1 * self.wide.0.at(t) + self.fine.1 * self.fine.0.at(t)
            - RULES.shyness * shy * (0.5 + 1.5 * self.shy.at(t)).max(0.0)
    }
    /// The deepest `size` tiles that hang together round `seed`, without arms one tile wide or holes.
    fn flood(&self, level: impl Fn(usize) -> f64, ground: &[u8], seed: usize) -> Vec<usize> {
        let mut rank: Vec<(i64, usize)> = (0..W * H)
            .filter(|&t| ground[t] == 1)
            .map(|t| ((-4096.0 * level(t)) as i64, t))
            .collect();
        rank.sort_unstable();
        let mut best = Vec::new();
        for n in (self.size..rank.len() + 6).step_by(6) {
            let mut on = vec![0u8; W * H];
            for &(_, t) in &rank[..n.min(rank.len())] {
                on[t] = 1;
            }
            let body = body_at(&broad(&on), seed, ground);
            if body.len() > self.size + self.size / 12 {
                // The water broke into another basin: fill towards it from the landing instead.
                let val: Vec<i64> = {
                    let mut val = vec![i64::MIN; W * H];
                    for &(depth, t) in &rank {
                        val[t] = -depth;
                    }
                    val
                };
                let mut on = vec![0; W * H];
                best_first(W, H, ground, &val, &[seed], self.size, &mut on);
                let body = body_at(&broad(&on), seed, ground);
                if body.len() > best.len() {
                    best = body;
                }
                break;
            }
            if body.len() > best.len() {
                best = body;
            }
            if best.len() + 6 > self.size || n >= 3 * self.size {
                break;
            }
        }
        best
    }
}

/// Whether dry ground lies shut in by the water: a camp on an island is reached over ice alone.
fn rings(lake: &[usize]) -> bool {
    let on = grid(lake);
    let dry: Vec<usize> = (0..W * H).filter(|&t| on[t] == 0).collect();
    pieces(&dry).len() > 1
}

/// The tiles that lie in a square of four of their own.
fn broad(on: &[u8]) -> Vec<u8> {
    let mut out = vec![0; W * H];
    for t in 0..W * (H - 1) {
        let square = [t, t + 1, t + W, t + W + 1];
        if t % W < W - 1 && square.iter().all(|&q| on[q] == 1) {
            for q in square {
                out[q] = 1;
            }
        }
    }
    out
}

/// The body of `on` that holds `seed`, its small holes filled where the ground allows.
fn body_at(on: &[u8], seed: usize, ground: &[u8]) -> Vec<usize> {
    let Some(body) = pieces(&tiles(on)).into_iter().find(|p| p.contains(&seed)) else {
        return Vec::new();
    };
    let mut out = grid(&body);
    let dry: Vec<usize> = (0..W * H).filter(|&t| out[t] == 0).collect();
    for hole in pieces(&dry) {
        if hole.len() <= 12 && hole.iter().all(|&t| ground[t] == 1) {
            for t in hole {
                out[t] = 1;
            }
        }
    }
    tiles(&out)
}

impl Land<'_> {
    /// The ground water may take: open floor of the region with its own floor all round, off the arena's road, the
    /// camps, the cave and the dry tiles before the mouth.
    fn ground(&self, mouth: &[(i32, i32)], reach: usize) -> Vec<u8> {
        let road = i32::from(coliseum::default_definition().ring_road)
            + super::default_definition().ring_extra;
        let near_camp: Vec<bool> = {
            let mut near = vec![false; W * H];
            for &c in self.camps {
                for t in around(c, reach) {
                    let (dx, dy) = (xy(t).0 - xy(c).0, xy(t).1 - xy(c).1);
                    near[t] |= dx * dx + dy * dy <= (reach * reach) as i32;
                }
            }
            near
        };
        (0..W * H)
            .map(|t| {
                let (x, y) = xy(t);
                u8::from(
                    self.zone[t] == self.slot
                        && self.hard[t] == 0
                        && !near_camp[t]
                        && i32::from(self.fixed.dist_fp[t]) > road
                        && band(self.anchor, x, y) != Band::Core
                        && cheb_mouth(mouth, x, y) > lake_rule().mouth_gap
                        && around(t, 1).count() == 9
                        && around(t, 1)
                            .all(|q| self.tiles[q] == TILE_FLOOR && self.zone[q] == self.slot),
                )
            })
            .collect()
    }

    /// The lake with one outline and the dry way round it.
    fn lay(&self, ground: &[u8], mouth: &[(i32, i32)], line: &Line, shore: &Shore) -> Option<Bed> {
        let near = lake_rule().mouth_gap + 1;
        let off = |t: usize| line.side(xy(t).0, xy(t).1);
        // Not in a pocket too small for a lake.
        let mut roomy = vec![0; W * H];
        for piece in pieces(&tiles(&broad(ground))) {
            if piece.len() >= RULES.lake {
                piece.into_iter().for_each(|t| roomy[t] = 1);
            }
        }
        let seed = (0..W * H)
            .filter(|&t| roomy[t] == 1 && line.along(xy(t).0, xy(t).1) > 0.0)
            .min_by(|&p, &q| {
                // Straight ahead of a mouth tile, so that the walk is as short as the gap.
                let gap = |t: usize| {
                    let (x, y) = xy(t);
                    let steps = mouth.iter().map(|m| (m.0 - x).abs() + (m.1 - y).abs());
                    (cheb_mouth(mouth, x, y), steps.min())
                };
                gap(p)
                    .cmp(&gap(q))
                    .then(off(p).abs().total_cmp(&off(q).abs()))
            })?;
        let mut ground = ground.to_vec();
        let mut aim = 0.0;
        let mut bed = Bed::default();
        for _ in 0..RULES.moves {
            let level = |t: usize| {
                let (x, y) = xy(t);
                // The landing: the water comes to the three tiles before the mouth whatever the noise says.
                let landing = f64::from((x - xy(seed).0).abs().max((y - xy(seed).1).abs()));
                shore.depth(
                    t,
                    (
                        line.along(x, y) - f64::from(near) - shore.half.0,
                        line.side(x, y) - aim,
                    ),
                    &ground,
                ) + (3.0 - 1.2 * landing).max(0.0)
            };
            let lake = shore.flood(level, &ground, seed);
            if lake.len() < super::default_definition().lake_min {
                break;
            }
            let far = lake
                .iter()
                .map(|&t| line.along(xy(t).0, xy(t).1))
                .fold(f64::MIN, f64::max);
            let on = grid(&lake);
            let dry = |wet: bool| -> Vec<u8> {
                (0..W * H)
                    .map(|t| {
                        u8::from(
                            self.tiles[t] == TILE_FLOOR && !self.cave(t) && (wet || on[t] == 0),
                        )
                    })
                    .collect()
            };
            // The neighbours' ground is not ours to keep open.
            let cost = |t: usize| u32::from(self.zone[t] != self.slot) * 2;
            let r = (lake_rule().way_width - 1) / 2;
            let walk = way_walk(W, H, r, &dry(false), line, far, mouth, cost);
            let blocked = walk.is_none();
            let walk = walk.or_else(|| {
                way_walk(W, H, r, &dry(true), line, far, mouth, |t| {
                    cost(t) + u32::from(on[t]) * if t == seed { 1 << 20 } else { 8 }
                })
            });
            let mut way: Vec<usize> = walk
                .into_iter()
                .flatten()
                .flat_map(|t| around(t, r as usize))
                .collect();
            way.sort_unstable();
            way.dedup();
            let astray = side(&lake, line);
            if blocked {
                // Give the way its ground and lay the lake beside it.
                for t in way {
                    if t != seed {
                        ground[t] = 0;
                    }
                }
                bed = Bed {
                    lake,
                    ..Bed::default()
                };
            } else {
                let better = bed.way.is_empty() || astray.abs() < side(&bed.lake, line).abs();
                if better {
                    bed = Bed {
                        lake,
                        way,
                        ..Bed::default()
                    };
                }
                if astray.abs() <= RULES.off {
                    break;
                }
            }
            aim -= astray;
        }
        (!bed.lake.is_empty()).then_some(bed)
    }

    fn cave(&self, t: usize) -> bool {
        let f = self.anchor.footprint;
        let (x, y) = (xy(t).0 - f.x, xy(t).1 - f.y);
        x >= 0 && y >= 0 && x < f.w as i32 && y < f.h as i32
    }
}

/// The second lake, in the widest open ground left.
fn second(free: &[u8], key: u32) -> Vec<usize> {
    let mut room = vec![0usize; W * H];
    for t in (0..W * H).filter(|&t| free[t] == 1) {
        room[t] = (1..12)
            .find(|&r| around(t, r).any(|q| free[q] == 0))
            .unwrap_or(12);
    }
    let turn = |n: u32| f64::from(hash_seed(key, 0x7475_726e, n, 0) % 1000) / 1000.0;
    let shore = Shore::new(
        key,
        RULES.second,
        1.0 + 0.9 * turn(0),
        RULES.second_wide,
        RULES.second_fine,
    );
    let slant = core::f64::consts::PI * turn(1);
    let (sin, cos) = (crate::math::sin(slant), crate::math::cos(slant));
    let Some(seed) = (0..W * H)
        .filter(|&t| free[t] == 1)
        // Wide enough, and then far out, where the least ground has its walk across it.
        .max_by_key(|&t| {
            let (x, y) = (xy(t).0 - CX, xy(t).1 - CY);
            let out = crate::math::sqrt(f64::from(x * x + y * y)) as usize;
            (10 * room[t].min(RULES.second_room) + out / 2, t)
        })
    else {
        return Vec::new();
    };
    let (sx, sy) = middle(seed);
    let level = |t: usize| {
        let (x, y) = middle(t);
        let (x, y) = (x - sx, y - sy);
        shore.depth(t, (x * cos + y * sin, y * cos - x * sin), free)
            + if t == seed { 9.0 } else { 0.0 }
    };
    let mut lake = shore.flood(level, free, seed);
    if lake.len() < RULES.second_least {
        let mut on = vec![0; W * H];
        let val: Vec<i64> = (0..W * H)
            .map(|t| {
                if free[t] == 1 {
                    (4096.0 * level(t)) as i64
                } else {
                    0
                }
            })
            .collect();
        best_first(W, H, free, &val, &[seed], RULES.second_least, &mut on);
        lake = tiles(&on);
    }
    if lake.len() < lake_rule().second.0 {
        lake.clear();
    }
    lake
}
