//! The water of the bed: an outline bent by noise, flooded on the ground it may take.
use super::super::mouth_lake::best_first;
use super::super::targets::lake_rule;
use super::{grid, tiles, xy, RULES};
use crate::mapgen::coliseum::{CX, CY, H, W};
use crate::mapgen::geography::field::{around, extent, middle, pieces, Noise};
use crate::rng::hash_seed;

/// An outline: an ellipse bent by noise.
pub(super) struct Shore {
    size: usize,
    pub half: (f64, f64),
    wide: (Noise, f64),
    fine: (Noise, f64),
    shy: Noise,
}
impl Shore {
    pub fn new(key: u32, size: usize, aspect: f64, wide: (f64, f64), fine: (f64, f64)) -> Self {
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
    /// How deep a tile at `along` and `across` the outline lies: 1 in the middle, 0 at the rim. `room` is the tile's
    /// distance from ground the water may not take.
    pub fn depth(&self, t: usize, (along, across): (f64, f64), room: usize) -> f64 {
        let (a, b) = (along / self.half.0, across / self.half.1);
        let shy = 1.0 - (room.max(1) - 1).min(RULES.shy) as f64 / RULES.shy as f64;
        1.0 - (a * a + b * b) + self.wide.1 * self.wide.0.at(t) + self.fine.1 * self.fine.0.at(t)
            - RULES.shyness * shy * (0.5 + 1.5 * self.shy.at(t)).max(0.0)
    }
    /// The deepest `size` tiles that hang together round `seed`, without arms one tile wide or holes.
    pub fn flood(&self, depth: impl Fn(usize) -> f64, ground: &[u8], seed: usize) -> Vec<usize> {
        let mut rank: Vec<(i64, usize)> = (0..W * H)
            .filter(|&t| ground[t] == 1)
            .map(|t| ((-4096.0 * depth(t)) as i64, t))
            .collect();
        rank.sort_unstable();
        let body = |step: usize| {
            let mut on = vec![0u8; W * H];
            let deepest = rank.iter().take(self.size + 6 * step);
            deepest.for_each(|&(_, t)| on[t] = 1);
            body_at(&on, seed, ground)
        };
        // A higher step only ever adds water, so the first that holds enough is found by halving.
        let most = rank.len().min(3 * self.size).saturating_sub(self.size);
        let (mut low, mut high) = (0, most.div_ceil(6));
        while low < high {
            let step = (low + high) / 2;
            if body(step).len() + 6 > self.size {
                high = step;
            } else {
                low = step + 1;
            }
        }
        let found = body(low);
        if found.len() <= self.size + self.size / 12 {
            return found;
        }
        // The water broke into another basin: fill towards it from the landing instead.
        let mut val = vec![i64::MIN; W * H];
        rank.iter().for_each(|&(shallow, t)| val[t] = -shallow);
        let mut on = vec![0; W * H];
        best_first(W, H, ground, &val, &[seed], self.size, &mut on);
        let filled = body_at(&on, seed, ground);
        let before = if low > 0 { body(low - 1) } else { Vec::new() };
        if filled.len() > before.len() {
            filled
        } else {
            before
        }
    }
}

/// Each tile's distance (Chebyshev) from the nearest tile that is not `free`, `most` at most.
pub(super) fn room(free: &[u8], most: usize) -> Vec<usize> {
    let mut far = vec![most; W * H];
    let mut edge: Vec<usize> = (0..W * H).filter(|&t| free[t] == 0).collect();
    edge.iter().for_each(|&t| far[t] = 0);
    for d in 1..most {
        let mut next = Vec::new();
        for t in edge.into_iter().flat_map(|t| around(t, 1)) {
            if far[t] == most {
                far[t] = d;
                next.push(t);
            }
        }
        edge = next;
    }
    far
}

/// The dry ground a body shuts in, piece by piece.
fn holes(on: &[u8], body: &[usize]) -> Vec<Vec<usize>> {
    let [x0, y0, x1, y1] = extent(body);
    let (x0, y0) = (x0.saturating_sub(1), y0.saturating_sub(1));
    let (x1, y1) = ((x1 + 1).min(W - 1), (y1 + 1).min(H - 1));
    let dry: Vec<usize> = (y0..=y1)
        .flat_map(|y| (x0..=x1).map(move |x| y * W + x))
        .filter(|&t| on[t] == 0)
        .collect();
    let rim = |&t: &usize| t % W == x0 || t % W == x1 || t / W == y0 || t / W == y1;
    pieces(&dry)
        .into_iter()
        .filter(|p| !p.iter().any(rim))
        .collect()
}

/// Whether dry ground lies shut in by the water.
pub(super) fn rings(lake: &[usize]) -> bool {
    !holes(&grid(lake), lake).is_empty()
}

/// The tiles of `on` that lie in a square of four of their own.
pub(super) fn broad(on: &[u8]) -> Vec<u8> {
    (0..W * H).map(|t| u8::from(in_square(on, t))).collect()
}
fn in_square(on: &[u8], t: usize) -> bool {
    let (x, y) = (t % W, t / W);
    // The four squares round `t`, by whether they lie on the map and by their last tile.
    let squares = [
        (x > 0 && y > 0, t),
        (x + 1 < W && y > 0, t + 1),
        (x > 0 && y + 1 < H, t + W),
        (x + 1 < W && y + 1 < H, t + W + 1),
    ];
    squares.iter().any(|&(fits, last)| {
        fits && on[last] == 1 && on[last - 1] == 1 && on[last - W] == 1 && on[last - W - 1] == 1
    })
}

/// The body round `seed` of the tiles of `on` that lie in a square of four, its small holes filled where the ground allows;
/// in row order.
fn body_at(on: &[u8], seed: usize, ground: &[u8]) -> Vec<usize> {
    if on[seed] == 0 {
        return Vec::new();
    }
    let mut out = vec![0u8; W * H];
    out[seed] = 1;
    let mut body = vec![seed];
    let mut head = 0;
    while head < body.len() {
        let t = body[head];
        head += 1;
        for (fits, q) in [
            (t % W > 0, t.wrapping_sub(1)),
            (t % W + 1 < W, t + 1),
            (t >= W, t.wrapping_sub(W)),
            (t + W < W * H, t + W),
        ] {
            if fits && out[q] == 0 && in_square(on, q) {
                out[q] = 1;
                body.push(q);
            }
        }
    }
    for hole in holes(&out, &body) {
        if hole.len() <= 12 && hole.iter().all(|&t| ground[t] == 1) {
            body.extend(hole);
        }
    }
    body.sort_unstable();
    body
}

/// The second lake, in the widest open ground left.
pub(super) fn second(free: &[u8], key: u32) -> Vec<usize> {
    let room = room(free, 12);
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
    let depth = |t: usize| {
        let (x, y) = middle(t);
        let (x, y) = (x - sx, y - sy);
        shore.depth(t, (x * cos + y * sin, y * cos - x * sin), room[t])
            + if t == seed { 9.0 } else { 0.0 }
    };
    let mut lake = shore.flood(depth, free, seed);
    if lake.len() < RULES.second_least {
        let val: Vec<i64> = (0..W * H)
            .map(|t| i64::from(free[t]) * (4096.0 * depth(t)) as i64)
            .collect();
        let mut on = vec![0; W * H];
        best_first(W, H, free, &val, &[seed], RULES.second_least, &mut on);
        lake = tiles(&on);
    }
    if lake.len() < lake_rule().second.0 {
        lake.clear();
    }
    lake
}
