//! Back an ordinary pack against nearby walls. Change only orientation, after
//! all randomized placement and repair. The original roll wins ties, including open country.
//! Runs on trusted generation layers, before both camp records are derived from CampSite.
use super::{repair, H, W};
use crate::{
    map::{TILE_FLOOR, TILE_WALL},
    mapgen::zones::camps::CampSite,
};

pub(super) struct Clearing<'a> {
    pub state: &'a repair::State,
    pub pool: &'a [usize],
    pub crates: &'a [usize],
    pub landmark: &'a [u8],
    pub crate_buffer: usize,
    pub reach: usize,
    pub safe: f64,
}

fn separation(a: usize, b: usize) -> usize {
    (a % W).abs_diff(b % W).max((a / W).abs_diff(b / W))
}

fn nearest(spots: &[usize], spawn: usize) -> usize {
    spots
        .iter()
        .map(|&p| {
            let dx = (p % W).abs_diff(spawn % W);
            let dy = (p / W).abs_diff(spawn / W);
            dx * dx + dy * dy
        })
        .min()
        .unwrap_or(usize::MAX)
}

// The clearing is a disc. A rotation or a reflection preserves every squared distance,
// the chest exclusion and the assignment of each roster slot.
fn orient(site: usize, p: usize, mode: u8) -> Option<usize> {
    let mut dx = (p % W) as isize - (site % W) as isize;
    let mut dy = (p / W) as isize - (site / W) as isize;
    if mode & 1 != 0 {
        std::mem::swap(&mut dx, &mut dy);
    }
    if mode & 2 != 0 {
        dx = -dx;
    }
    if mode & 4 != 0 {
        dy = -dy;
    }
    let x = (site % W).checked_add_signed(dx)?;
    let y = (site / W).checked_add_signed(dy)?;
    (x < W && y < H).then_some(y * W + x)
}

impl Clearing<'_> {
    fn backed(&self, p: usize) -> bool {
        let (x, y) = (p % W, p / W);
        // Only sight-blocking walls in the five zones provide backing. The outer boundary,
        // the central arena, low rails, hazards and decorative props are not shelter.
        (y.saturating_sub(self.reach)..=(y + self.reach).min(H - 1)).any(|row| {
            (x.saturating_sub(self.reach)..=(x + self.reach).min(W - 1)).any(|col| {
                let q = row * W + col;
                (1..=5).contains(&self.state.region_grid[q]) && self.state.tiles[q] == TILE_WALL
            })
        })
    }

    fn allowed(&self, c: &CampSite, p: usize) -> bool {
        self.state.tiles[p] == TILE_FLOOR
            && self.state.terrain[p] == 0
            && self.state.zone[p] == c.zone
            && self.landmark[p] == 0
            && self
                .crates
                .iter()
                .all(|&q| separation(p, q) > self.crate_buffer)
    }

    pub(super) fn arrange(&self, camps: &mut [CampSite]) {
        let mut trial = Vec::new();
        let mut winner = Vec::new();
        for c in camps {
            if c.elite || self.landmark[c.site] != 0 {
                continue;
            }
            let score = |a: &[usize]| a.iter().filter(|&&p| self.backed(p)).count();
            let initial = score(&c.spots);
            if initial == c.spots.len() {
                continue;
            }
            let mut best = initial;
            winner.clear();
            for mode in 1..8 {
                trial.clear();
                for &p in &c.spots {
                    let Some(q) = orient(c.site, p, mode) else {
                        break;
                    };
                    if !self.allowed(c, q) {
                        break;
                    }
                    trial.push(q);
                }
                if trial.len() != c.spots.len() {
                    continue;
                }
                let candidate = score(&trial);
                if candidate <= best {
                    continue;
                }
                if self.pool.iter().any(|&spawn| {
                    let d = nearest(&trial, spawn);
                    (d as f64) < self.safe * self.safe && d < nearest(&c.spots, spawn)
                }) {
                    continue;
                }
                best = candidate;
                std::mem::swap(&mut winner, &mut trial);
                if best == c.spots.len() {
                    break;
                }
            }
            if !winner.is_empty() {
                c.spots.copy_from_slice(&winner);
            }
        }
    }
}
