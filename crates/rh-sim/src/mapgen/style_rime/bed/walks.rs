//! The players' walks round the bed: which ground a spawn may take, and how good a picked pool is.
use super::{grid, xy, Bed, RULES};
use crate::constants::TILE;
use crate::map::MASK_MOVE;
use crate::mapgen::{
    coliseum::{FixedLayout, CX, CY, H, W},
    geography::field::around,
    grid_topology::segment_blocked,
    spawns,
};

/// How a spawn pool is picked round the bed.
pub(in crate::mapgen) struct Pools {
    /// The places a pick may start from, those that are enough, and those it is filled to.
    pub least: usize,
    pub enough: usize,
    pub full: usize,
    /// Those that start in Frost: a quest board needs one (`quests::board`), and the gate may still drop one.
    pub homes: usize,
    /// The longest walk over the shortest while filling: the second only where the first leaves too few places, the last
    /// where the pool would be lost.
    pub even: [f64; 3],
    /// The most water a walk may cross, try by try; the last try takes any.
    pub crossing: [usize; 7],
}
pub(in crate::mapgen) fn pools() -> Pools {
    let most = spawns::default_definition().hazard_walk_max as usize;
    Pools {
        least: 18,
        enough: 26,
        full: 27,
        homes: 2,
        even: [1.06, RULES.even, 1.15],
        crossing: [most, most, most, most, most, most, usize::MAX],
    }
}

/// `Bed::judge` of a pool, the weightier first: the greater the better.
#[derive(Clone, Copy, Debug, PartialEq, PartialOrd)]
pub(in crate::mapgen) struct Worth {
    enough: bool,
    pub homes: usize,
    even: bool,
    evenness: f64,
}
impl Worth {
    /// Enough walks and enough of them from home, of lengths that leave the home ones a chance beside the rock to come.
    pub fn fair(&self) -> bool {
        self.enough && self.homes == pools().homes && -self.evenness <= pools().even[2] - 0.01
    }
    pub fn good(&self) -> bool {
        self.fair() && self.even
    }
}

/// The walk to the arena from every tile that has one.
pub(in crate::mapgen) struct Routes {
    walk: Vec<i32>,
    /// The nearer first: a tile, and its walk's first leg.
    legs: Vec<(usize, Leg)>,
}
#[derive(Clone, Copy)]
enum Leg {
    /// Straight to a gate.
    Gate(i32, i32),
    /// Round a corner: on as from the next tile.
    Next(Option<usize>),
}
impl Routes {
    pub fn new(fixed: &FixedLayout, tiles: &[u8]) -> Self {
        let walk = spawns::prepare_from(tiles, fixed.inside()).centre_walk;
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
        order.sort_unstable_by_key(|&t| (walk[t], t));
        let first = |t: usize| {
            let at = xy(t);
            // The gate a walk makes for: the shortest way by it to the arena's middle.
            let by = |g: (i32, i32)| far(at, g) + far(g, (CX, CY));
            let gate = gates.iter().min_by(|&&a, &&b| by(a).total_cmp(&by(b)));
            match gate {
                Some(&(x, y)) if !segment_blocked(tiles, W, H, at.0, at.1, x, y, MASK_MOVE) => {
                    Leg::Gate(x, y)
                }
                _ => {
                    let beside = around(t, 1).filter(|&q| walk[q] >= 0);
                    Leg::Next(beside.min_by_key(|&q| (walk[q], q)))
                }
            }
        };
        let legs = order.into_iter().map(|t| (t, first(t))).collect();
        Self { walk, legs }
    }
    /// The length of a tile's walk (`walk_field16`), below 0 without one.
    pub fn walk(&self, t: usize) -> i32 {
        self.walk[t]
    }
    /// How many tiles of `on` each walk crosses.
    fn crossed(&self, on: &[u8]) -> Vec<usize> {
        let mut crossed = vec![0; W * H];
        for &(t, leg) in &self.legs {
            crossed[t] = match leg {
                Leg::Gate(gx, gy) => {
                    let mut n = 0;
                    spawns::walk_segment(xy(t).0, xy(t).1, gx, gy, |x, y| {
                        n += usize::from(on[y as usize * W + x as usize]);
                        false
                    });
                    n
                }
                Leg::Next(next) => usize::from(on[t]) + next.map_or(0, |q| crossed[q]),
            };
        }
        crossed
    }
}

/// Whether a walk crosses no more of the water `wet` than a spawn's walk may.
fn crosses_little(wet: &[u8], walk: &[usize]) -> bool {
    let most = spawns::default_definition().hazard_walk_max as usize;
    walk.iter().filter(|&&t| wet[t] == 1).count() <= most
}

impl Bed {
    /// Whether a tile is Frost ground.
    pub fn home(&self, zone: &[u8], t: usize) -> bool {
        self.lake.first().is_some_and(|&l| zone[l] == zone[t])
    }

    /// Close to the spawns the water, its shore, and the ground whose walk to the arena crosses more than `crossing` tiles
    /// of water: beyond the eight a walk may cross (`spawns`) such a spawn would be lost, or cut the lake in two.
    pub fn close_spawns(&self, routes: &Routes, crossing: usize, closed: &mut [u8]) {
        for &t in &self.lake {
            around(t, RULES.spawn).for_each(|q| closed[q] = 1);
        }
        for (c, crossed) in closed.iter_mut().zip(routes.crossed(&grid(&self.lake))) {
            *c |= u8::from(crossed > crossing);
        }
    }

    /// Close what lies off the ring round one of the `homes`, try by try farther from the `walk` of a pool that had none.
    pub fn ring_home(
        &self,
        routes: &Routes,
        homes: &[usize],
        walk: i32,
        n: usize,
        closed: &mut [u8],
    ) {
        let mut levels: Vec<i32> = homes.iter().map(|&t| routes.walk(t)).collect();
        levels.sort_unstable_by_key(|&l| ((l - walk).abs(), l));
        let Some(&level) = levels.get(levels.len() * n.saturating_sub(1) / RULES.rings) else {
            return;
        };
        // The room lies on that pool's side, where most ground is.
        let (near, far) = RULES.ring;
        let (low, high) = if level < walk {
            (near, far)
        } else {
            (far, near)
        };
        let ring = f64::from(level) * (1.0 - low)..=f64::from(level) * (1.0 + high);
        for (t, c) in closed.iter_mut().enumerate() {
            *c |= u8::from(!ring.contains(&f64::from(routes.walk(t))));
        }
    }

    /// The starts whose walk crosses more water than a walk may, with the ground beside them: what `close_spawns` reckons
    /// from the first leg can be a few tiles short of the walk itself.
    pub fn too_wet<'a>(
        &self,
        walks: &'a [(f64, Vec<usize>)],
    ) -> impl Iterator<Item = usize> + use<'a> {
        let wet = grid(&self.lake);
        let long = walks.iter().filter(move |w| !crosses_little(&wet, &w.1));
        long.filter_map(|w| w.1.first()).flat_map(|&t| around(t, 2))
    }

    /// A pool's walks over the mouth lake, the weightier first: whether enough of them cross no more water than a walk may;
    /// how many of those start from ground that is `home`, up to the wanted; whether they are of a length with room for the
    /// rock to come; and how even they are.
    pub fn judge(&self, walks: &[(f64, Vec<usize>)], home: impl Fn(usize) -> bool) -> Worth {
        let wet = grid(&self.lake);
        let rules = spawns::default_definition();
        let kept: Vec<&(f64, Vec<usize>)> = walks
            .iter()
            .filter(|w| crosses_little(&wet, &w.1))
            .collect();
        let at_home = |w: &&&(f64, Vec<usize>)| w.1.first().is_some_and(|&t| home(t));
        let longest = kept.iter().map(|w| w.0).fold(0.0, f64::max);
        let shortest = kept.iter().map(|w| w.0).fold(f64::MAX, f64::min);
        let even = longest / shortest;
        Worth {
            enough: kept.len() >= rules.pool_min,
            homes: kept.iter().filter(at_home).take(pools().homes).count(),
            even: even <= RULES.even,
            evenness: -even,
        }
    }
}
