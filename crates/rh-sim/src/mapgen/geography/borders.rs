//! Region borders that wander.
use super::field::{apart2, Noise};
use crate::mapgen::{
    attempt::AttemptState,
    coliseum::{FixedLayout, H, W},
    grid_ops::{NB4, RING_OFF, SIMPLE},
    zones::{self, camps, ZoneContext, ZONES},
};
use crate::{mapdata::GameMapData, rng::hash_seed};
use std::collections::BTreeSet;

/// Shape numbers of natural borders. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Each border point moves by the sum of these noises, from bays a region is recognised by down to ragged edges:
    /// cell and reach in tiles.
    scales: [(f64, f64); 3],
    /// Ground a region holds round its landmark site and fan, so that no border runs along their straight sides: the mean
    /// in tiles, then cell and swing.
    collar: f64,
    collar_noise: (f64, f64),
    /// Contours tried, the one with the least odd borders kept; each has its own noise, and each bends `calmer` less than
    /// the one before.
    tries: u32,
    calmer: f64,
    /// Passes in which the tongues must be gone; a try that needs more is dropped.
    trim_passes: usize,
    /// What a tile of a thin tongue weighs against the straightness of the borders (`Borders::ruled`).
    wisp: u64,
    /// Tiles round a camp that stay in its region.
    camp_halo: usize,
    /// A region's reach round its camps stays this far inside the camp rules' limit.
    reach_slack: f64,
    /// Alternations of spur clearing and area levelling: the most, and how many come before the borders may be done.
    rounds: usize,
    settling: usize,
    /// Levelling: cell of the noise that places the bays, how much a tile hemmed in by the gaining region is preferred,
    /// and how much each further step into a bay costs (noise units).
    bay_cell: f64,
    bay_hemmed: f64,
    bay_depth: f64,
    /// Levelling stops when the regions' areas differ by at most this many tiles.
    even: usize,
    /// Slivers kept in hand for what repair may still move.
    sliver_slack: i32,
}
const RULES: Rules = Rules {
    scales: [(36.0, 9.0), (15.0, 6.0), (6.0, 2.0)],
    collar: 2.5,
    collar_noise: (8.0, 5.0),
    tries: 24,
    calmer: 0.03,
    trim_passes: 40,
    wisp: 22,
    camp_halo: 4,
    reach_slack: 1.0,
    rounds: 8,
    settling: 2,
    bay_cell: 11.0,
    bay_hemmed: 0.35,
    bay_depth: 0.12,
    even: 2,
    sliver_slack: 2,
};

/// How straight the borders between the five regions of a finished map run, in tile edges.
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct BorderRuns {
    pub edges: usize,
    /// Edges that lie in straight runs of at least six.
    pub straight: usize,
    pub longest: usize,
}
impl BorderRuns {
    /// Edges in straight runs, of a hundred.
    pub fn share(&self) -> f64 {
        100.0 * self.straight as f64 / self.edges.max(1) as f64
    }
}

/// Measure the region borders of a finished map, whoever made it, so that a choice of maps can refuse the ruled ones.
/// P-MAP-NATURAL-2 asks for a share of at most 42 and no run over 40 on a map; over seeds 1-200 half the maps without
/// contours have a share above 53, half of those with them one under 26. The two overlap: that no contour held is known
/// for certain only from `AttemptReport::straight_borders`.
pub fn border_runs(map: &GameMapData) -> BorderRuns {
    runs_of(&map.region_grid)
}
fn runs_of(zone: &[u8]) -> BorderRuns {
    let mut out = BorderRuns::default();
    if zone.len() != W * H {
        return out;
    }
    let region = |t: usize| (1..=5).contains(&zone[t]);
    for (across, along, lines, length) in [(W, 1, H - 1, W), (1, W, W - 1, H)] {
        for line in 0..lines {
            let mut run = 0;
            for k in 0..=length {
                let t = line * across + k * along;
                if k < length && region(t) && region(t + across) && zone[t] != zone[t + across] {
                    run += 1;
                    continue;
                }
                out.edges += run;
                out.straight += if run >= 6 { run } else { 0 };
                out.longest = out.longest.max(run);
                run = 0;
            }
        }
    }
    out
}

/// Swap border tiles between neighbouring regions along a smooth noise contour, in the partition and the territories.
/// Keeps the ring road, the camps' halos, the reserved sites and their fans, each region in one piece and every limit of
/// the partition (`ZoneDefinition`). Returns whether a contour held; when none did, the old straight borders stay.
pub(in crate::mapgen) fn contour_borders(
    state: &mut AttemptState,
    fixed: &FixedLayout,
    zones: &ZoneContext<'_>,
    key: (u32, u32),
) -> bool {
    let land = Land {
        fixed,
        zones,
        pinned: pinned(state, fixed),
        sites: sites(state),
        camps: &state.layout.camps,
        reach2: {
            let reach = camps::default_definition().territory_radius_max - RULES.reach_slack;
            (reach * reach) as usize
        },
    };
    let old = Borders {
        zone: state.partition.zone.clone(),
        territory: state.layout.territory_grid.clone(),
    };
    let mut best: Option<(u64, Borders)> = None;
    for n in 0..RULES.tries {
        let key = hash_seed(key.0, key.1, 0x626f_7264, n);
        let mut b = old.clone();
        b.bend(&land, key, 1.0 - RULES.calmer * f64::from(n));
        let bays = Noise::new(hash_seed(key, 3, 0, 0), RULES.bay_cell);
        let mut holds = false;
        for round in 0..RULES.rounds {
            b.clear_spurs(&land);
            b.level(&land, &bays);
            if !b.trim(&land) {
                break;
            }
            holds = round >= RULES.settling && b.hold(&land);
            if holds {
                break;
            }
        }
        if !holds {
            continue;
        }
        let odd = b.ruled() + RULES.wisp * b.wisps(&land);
        if best.as_ref().is_none_or(|(least, _)| odd < *least) {
            best = Some((odd, b));
        }
    }
    let Some((_, b)) = best else {
        return false;
    };
    state.partition.zone = b.zone;
    state.layout.territory_grid = b.territory;
    true
}

/// The tiles whose region is settled: the ring road, the landmark sites, their plots and fans, and the camps' halos.
fn pinned(state: &AttemptState, fixed: &FixedLayout) -> Vec<bool> {
    let mut out = vec![false; W * H];
    for &t in &fixed.ring_tiles {
        out[t] = true;
    }
    let mut pin = |[x0, y0, x1, y1]: [usize; 4]| {
        for y in y0..=y1.min(H - 1) {
            out[y * W + x0..=y * W + x1.min(W - 1)].fill(true);
        }
    };
    for site in sites(state) {
        pin(site);
    }
    for c in &state.layout.camps {
        let (x, y, r) = (c.site % W, c.site / W, RULES.camp_halo);
        pin([x.saturating_sub(r), y.saturating_sub(r), x + r, y + r]);
    }
    out
}

/// The boxes of the landmark sites, their plots and their fans: first and last column and row.
fn sites(state: &AttemptState) -> Vec<[usize; 4]> {
    let boxes = state
        .reserved
        .iter()
        .flat_map(|r| r.plots().into_iter().chain([r.rect]));
    let rects = boxes.map(|r| {
        let (x, y) = (r.x as usize, r.y as usize);
        [x, y, x + r.w as usize - 1, y + r.h as usize - 1]
    });
    let fans = state.fans.iter().map(|&(x0, y0, x1, y1)| [x0, y0, x1, y1]);
    rects.chain(fans).collect()
}

struct Land<'a> {
    fixed: &'a FixedLayout,
    zones: &'a ZoneContext<'a>,
    pinned: Vec<bool>,
    sites: Vec<[usize; 4]>,
    camps: &'a [camps::CampSite],
    reach2: usize,
}
#[derive(Clone)]
struct Borders {
    zone: Vec<u8>,
    territory: Vec<u8>,
}
fn at(tile: usize, off: i32) -> usize {
    (tile as i32 + off) as usize
}
/// Whether the tiles labelled `label` stay connected round `tile` when it leaves or joins them.
fn simple(grid: &[u8], tile: usize, label: u8) -> bool {
    let ring = RING_OFF
        .iter()
        .enumerate()
        .filter(|(_, &off)| grid[at(tile, off)] == label)
        .fold(0, |ring, (k, _)| ring | 1 << k);
    SIMPLE[ring] != 0
}
impl Borders {
    /// Hand `tile` to region `to` and to the nearest of that region's camps whose territory it touches. Refused where it
    /// is pinned, out of every such camp's reach, or would cut a region or a territory in two.
    fn hand_over(&mut self, land: &Land<'_>, tile: usize, to: u8) -> bool {
        let from = self.zone[tile];
        if from == to
            || to == 0
            || land.pinned[tile]
            || !simple(&self.zone, tile, from)
            || !simple(&self.zone, tile, to)
            || !simple(&self.territory, tile, self.territory[tile])
        {
            return false;
        }
        let nearest = NB4
            .iter()
            .map(|&off| at(tile, off))
            .filter(|&j| self.zone[j] == to && self.territory[j] != 0)
            .map(|j| {
                let camp = self.territory[j];
                (apart2(land.camps[usize::from(camp) - 1].site, tile), camp)
            })
            .min();
        match nearest {
            Some((d, camp)) if d <= land.reach2 => {
                self.zone[tile] = to;
                self.territory[tile] = camp;
                true
            }
            _ => false,
        }
    }

    /// Bend the borders: each tile asks for the region found where the noise displaces it to, or for the region whose
    /// landmark stands next to it; the swaps spread from the old border inwards.
    fn bend(&mut self, land: &Land<'_>, key: u32, reach: f64) {
        let axis = |axis: u32| {
            RULES.scales.map(|(cell, by)| {
                let key = hash_seed(key, 1, axis, cell as u32);
                (Noise::new(key, cell), reach * by)
            })
        };
        let (across, down) = (axis(0), axis(1));
        let moved = |v: usize, by: &[(Noise, f64)], t: usize, side: usize| {
            let by: f64 = by.iter().map(|(noise, reach)| reach * noise.at(t)).sum();
            (v as f64 + by).round().clamp(0.0, side as f64 - 1.0) as usize
        };
        let collar = self.collar(land, hash_seed(key, 2, 0, 0));
        let wish: Vec<(usize, u8)> = land
            .fixed
            .painted
            .iter()
            .map(|&t| match collar[t] {
                0 => {
                    let (x, y) = (moved(t % W, &across, t, W), moved(t / W, &down, t, H));
                    (t, self.zone[y * W + x])
                }
                z => (t, z),
            })
            .filter(|&(t, z)| z != 0 && z != self.zone[t])
            .collect();
        loop {
            let mut moved = false;
            for &(t, z) in &wish {
                moved |= self.zone[t] != z && self.hand_over(land, t, z);
            }
            if !moved {
                break;
            }
        }
    }

    /// The ground each landmark's region holds round its site and fan, uneven in width: the region by tile, 0 elsewhere.
    fn collar(&self, land: &Land<'_>, key: u32) -> Vec<u8> {
        let noise = Noise::new(key, RULES.collar_noise.0);
        let mut out = vec![0; W * H];
        for &t in &land.fixed.painted {
            let (x, y) = (t % W, t / W);
            let width = (RULES.collar + RULES.collar_noise.1 * noise.at(t)).max(0.0);
            let site = land.sites.iter().find(|[x0, y0, x1, y1]| {
                let dx = x0.saturating_sub(x).max(x.saturating_sub(*x1)) as f64;
                let dy = y0.saturating_sub(y).max(y.saturating_sub(*y1)) as f64;
                dx * dx + dy * dy <= width * width
            });
            if let Some([x0, y0, x1, y1]) = site {
                out[t] = self.zone[(y0 + y1) / 2 * W + (x0 + x1) / 2];
            }
        }
        out
    }

    /// Hand every spur too thin to hold a camp's clearing to the neighbour beside it.
    fn clear_spurs(&mut self, land: &Land<'_>) {
        let clearing = land.zones.clearing_offsets();
        let mut roomy = vec![false; W * H];
        for &t in &land.fixed.painted {
            let z = self.zone[t];
            if clearing
                .iter()
                .all(|&off| self.zone.get(at(t, off)) == Some(&z))
            {
                for &off in clearing {
                    roomy[at(t, off)] = true;
                }
            }
        }
        for &t in &land.fixed.painted {
            if roomy[t] {
                continue;
            }
            let z = self.zone[t];
            let other = NB4
                .iter()
                .map(|&off| self.zone[at(t, off)])
                .filter(|&b| b != z)
                .max();
            if let Some(b) = other {
                self.hand_over(land, t, b);
            }
        }
    }

    /// Take back every tongue one tile wide, tip first: tiles that lie in no square of four of their own region. False
    /// when tiles still change hands after `trim_passes`: two regions pass the same tiles to and fro.
    fn trim(&mut self, land: &Land<'_>) -> bool {
        for _ in 0..RULES.trim_passes {
            let mut moved = false;
            for &t in &land.fixed.painted {
                let z = self.zone[t];
                let square = |across: i32, down: i32| {
                    [across, down, across + down]
                        .iter()
                        .all(|&off| self.zone[at(t, off)] == z)
                };
                let row = W as i32;
                if square(1, row) || square(-1, row) || square(1, -row) || square(-1, -row) {
                    continue;
                }
                let most = NB4
                    .iter()
                    .map(|&off| self.zone[at(t, off)])
                    .filter(|&b| b != z && b != 0)
                    .max_by_key(|&b| NB4.iter().filter(|&&o| self.zone[at(t, o)] == b).count());
                if let Some(b) = most {
                    moved |= self.hand_over(land, t, b);
                }
            }
            if !moved {
                return true;
            }
        }
        false
    }

    fn areas(&self, land: &Land<'_>) -> [usize; ZONES + 1] {
        let mut out = [0; ZONES + 1];
        for &t in &land.fixed.painted {
            out[usize::from(self.zone[t])] += 1;
        }
        out
    }

    /// Even out the areas by pushing noise-shaped bays from the largest region towards the smallest, through the regions
    /// between them. (The partition's own balancer peels whole rows and leaves ruled edges.)
    fn level(&mut self, land: &Land<'_>, bays: &Noise) {
        for _ in 0..zones::default_definition().balance_rounds {
            let area = self.areas(land);
            let most = (1..=ZONES).max_by_key(|&z| area[z]).unwrap_or(1);
            let least = (1..=ZONES).min_by_key(|&z| area[z]).unwrap_or(1);
            let surplus = area[most] - area[least];
            if surplus <= RULES.even {
                return;
            }
            let chain = self.chain(land, most, least);
            if chain.is_empty() {
                return;
            }
            for pair in chain.windows(2) {
                self.push_bay(land, bays, pair[0] as u8, pair[1] as u8, surplus / 2);
            }
        }
    }

    /// The shortest row of touching regions from `from` to `to`, both included; empty when there is none.
    fn chain(&self, land: &Land<'_>, from: usize, to: usize) -> Vec<usize> {
        let mut touch = [[false; ZONES + 1]; ZONES + 1];
        for &t in &land.fixed.painted {
            for off in [1, W as i32] {
                let (a, b) = (
                    usize::from(self.zone[t]),
                    usize::from(self.zone[at(t, off)]),
                );
                touch[a][b] = true;
                touch[b][a] = true;
            }
        }
        // Search from the far end, so following the steps back gives the row in order.
        let mut next = [0; ZONES + 1];
        next[to] = to;
        let mut queue = vec![to];
        let mut head = 0;
        while head < queue.len() {
            let u = queue[head];
            head += 1;
            for v in 1..=ZONES {
                if touch[u][v] && next[v] == 0 {
                    next[v] = u;
                    queue.push(v);
                }
            }
        }
        if next[from] == 0 {
            return Vec::new();
        }
        let mut row = vec![from];
        while let Some(&u) = row.last().filter(|&&u| u != to) {
            row.push(next[u]);
        }
        row
    }

    fn push_bay(&mut self, land: &Land<'_>, bays: &Noise, from: u8, to: u8, tiles: usize) {
        let touching =
            |b: &Self, t: usize| NB4.iter().filter(|&&off| b.zone[at(t, off)] == to).count();
        let rank = |b: &Self, t: usize| {
            let hemmed = RULES.bay_hemmed * touching(b, t) as f64;
            (-1000.0 * (bays.at(t) + hemmed)) as i64
        };
        let mut open: BTreeSet<(i64, usize)> = land
            .fixed
            .painted
            .iter()
            .filter(|&&t| self.zone[t] == from && touching(self, t) > 0)
            .map(|&t| (rank(self, t), t))
            .collect();
        let deeper = (1000.0 * RULES.bay_depth) as i64;
        let mut moved = 0;
        while moved < tiles {
            let Some((cost, t)) = open.pop_first() else {
                break;
            };
            if !self.hand_over(land, t, to) {
                continue;
            }
            moved += 1;
            for off in NB4 {
                let j = at(t, off);
                if self.zone[j] == from {
                    open.insert((rank(self, j).max(cost) + deeper, j));
                }
            }
        }
    }

    /// Every limit the partition keeps: even areas, ring road contact, few slivers.
    fn hold(&self, land: &Land<'_>) -> bool {
        let d = zones::default_definition();
        let area = self.areas(land);
        let contact = zones::ring_contact(land.zones, &self.zone);
        let slivers = zones::sliver_counts(land.zones, &self.zone, &mut vec![0; W * H]);
        let most = area[1..].iter().max().unwrap_or(&0);
        area[1..]
            .iter()
            .all(|&a| (most - a) as i32 <= d.area_tolerance)
            && contact[1..].iter().all(|&c| c >= d.ring_contact_min)
            && slivers[1..]
                .iter()
                .all(|&s| s <= d.sliver_max - RULES.sliver_slack)
    }

    /// Tiles in no square of nine of their own region: tongues and hooks a tile or two wide.
    fn wisps(&self, land: &Land<'_>) -> u64 {
        let mut broad = vec![false; W * H];
        for &t in &land.fixed.painted {
            let z = self.zone[t];
            if RING_OFF.iter().all(|&off| self.zone[at(t, off)] == z) {
                broad[t] = true;
                for off in RING_OFF {
                    broad[at(t, off)] = true;
                }
            }
        }
        land.fixed.painted.iter().filter(|&&t| !broad[t]).count() as u64
    }

    /// How ruled the borders are: the straight run a tile of border lies in, on average over the tiles, in thousandths.
    fn ruled(&self) -> u64 {
        let (mut all, mut weighed) = (0, 0);
        for (across, along, lines, length) in [(W, 1, H - 1, W), (1, W, W - 1, H)] {
            for line in 0..lines {
                let mut run = 0;
                for k in 0..length {
                    let t = line * across + k * along;
                    let (a, b) = (self.zone[t], self.zone[t + across]);
                    if a != 0 && b != 0 && a != b {
                        run += 1;
                        continue;
                    }
                    all += run;
                    weighed += run * run;
                    run = 0;
                }
            }
        }
        weighed * 1000 / all.max(1)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// A ruled border counts whole, one that steps every third tile not at all, and the arena's rim is no border.
    #[test]
    fn a_ruled_border_is_told_from_one_that_steps() {
        let grid = |edge: &dyn Fn(usize) -> usize| -> Vec<u8> {
            (0..W * H)
                .map(|t| match (t % W, t / W) {
                    (0, _) | (_, 0) => 0,
                    (_, y) if y >= 100 => 6,
                    (x, y) => 1 + u8::from(x >= edge(y)),
                })
                .collect()
        };
        let ruled = runs_of(&grid(&|_| 80));
        assert_eq!((ruled.edges, ruled.straight, ruled.longest), (99, 99, 99));
        let steps = runs_of(&grid(&|y| 60 + y / 3));
        assert_eq!((steps.straight, steps.longest), (0, 3));
        assert_eq!(runs_of(&[1; 9]), BorderRuns::default());
    }
}
