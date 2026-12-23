//! Region borders that wander.
use super::field::{apart2, Noise};
use crate::mapgen::{
    attempt::AttemptState,
    coliseum::{FixedLayout, H, W},
    grid_ops::{NB4, RING_OFF, SIMPLE},
    zones::{self, camps, ZoneContext, ZONES},
};
use crate::rng::hash_seed;
use std::collections::BTreeSet;

/// Shape numbers of natural borders. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Each border point moves by a wide and a fine noise: cell and reach in tiles.
    wide: (f64, f64),
    fine: (f64, f64),
    /// Contours tried; each has its own noise, and each bends `calmer` less than the one before.
    tries: u32,
    calmer: f64,
    /// A contour with at most this share of straight border, in percent, is taken at once.
    wandering: usize,
    /// Tiles round a camp that stay in its region.
    camp_halo: usize,
    /// A region's reach round its camps stays this far inside the camp rules' limit.
    reach_slack: f64,
    /// Alternations of spur clearing and area levelling.
    rounds: usize,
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
    wide: (16.0, 7.0),
    fine: (7.0, 2.0),
    tries: 24,
    calmer: 0.03,
    wandering: 21,
    camp_halo: 4,
    reach_slack: 3.0,
    rounds: 3,
    bay_cell: 9.0,
    bay_hemmed: 0.35,
    bay_depth: 0.12,
    even: 2,
    sliver_slack: 4,
};

/// Swap border tiles between neighbouring regions along a smooth noise contour, in the partition and the territories.
/// Keeps the ring road, the camps' halos, the reserved sites and their fans, each region in one piece and every limit of
/// the partition (`ZoneDefinition`); leaves the old borders when no contour holds them.
pub(in crate::mapgen) fn contour_borders(
    state: &mut AttemptState,
    fixed: &FixedLayout,
    zones: &ZoneContext<'_>,
    key: (u32, u32),
) {
    let land = Land {
        fixed,
        zones,
        pinned: pinned(state, fixed),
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
    let mut best: Option<(usize, Borders)> = None;
    for n in 0..RULES.tries {
        let key = hash_seed(key.0, key.1, 0x626f_7264, n);
        let mut b = old.clone();
        b.bend(&land, key, 1.0 - RULES.calmer * f64::from(n));
        let bays = Noise::new(hash_seed(key, 3, 0, 0), RULES.bay_cell);
        for _ in 0..RULES.rounds {
            b.clear_spurs(&land);
            b.level(&land, &bays);
        }
        if !b.hold(&land) {
            continue;
        }
        let straight = b.straight();
        if best.as_ref().is_none_or(|(least, _)| straight < *least) {
            best = Some((straight, b));
        }
        if straight <= RULES.wandering {
            break;
        }
    }
    if let Some((_, b)) = best {
        state.partition.zone = b.zone;
        state.layout.territory_grid = b.territory;
    }
}

/// The tiles whose region is settled: the ring road, the landmark sites, their fans and the camps' halos.
fn pinned(state: &AttemptState, fixed: &FixedLayout) -> Vec<bool> {
    let mut out = vec![false; W * H];
    for &t in &fixed.ring_tiles {
        out[t] = true;
    }
    let mut pin = |x0: usize, y0: usize, x1: usize, y1: usize| {
        for y in y0..=y1.min(H - 1) {
            out[y * W + x0..=y * W + x1.min(W - 1)].fill(true);
        }
    };
    for r in &state.reserved {
        let (x, y) = (r.rect.x as usize, r.rect.y as usize);
        pin(x, y, x + r.rect.w as usize - 1, y + r.rect.h as usize - 1);
    }
    for &(x0, y0, x1, y1) in &state.fans {
        pin(x0, y0, x1, y1);
    }
    for c in &state.layout.camps {
        let (x, y, r) = (c.site % W, c.site / W, RULES.camp_halo);
        pin(x.saturating_sub(r), y.saturating_sub(r), x + r, y + r);
    }
    out
}

struct Land<'a> {
    fixed: &'a FixedLayout,
    zones: &'a ZoneContext<'a>,
    pinned: Vec<bool>,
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

    /// Bend the borders: each tile asks for the region found where the noise displaces it to, and the swaps spread from
    /// the old border inwards.
    fn bend(&mut self, land: &Land<'_>, key: u32, reach: f64) {
        let field = |k: u32, cell: f64| Noise::new(hash_seed(key, 1, k, 0), cell);
        let wide = [0, 1].map(|k| field(k, RULES.wide.0));
        let fine = [2, 3].map(|k| field(k, RULES.fine.0));
        let shift = |axis: usize, t: usize| {
            reach * (RULES.wide.1 * wide[axis].at(t) + RULES.fine.1 * fine[axis].at(t))
        };
        let wish: Vec<(usize, u8)> = land
            .fixed
            .painted
            .iter()
            .filter_map(|&t| {
                let to = |v: usize, by: f64, side: usize| {
                    (v as f64 + by).round().clamp(0.0, side as f64 - 1.0) as usize
                };
                let z = self.zone[to(t / W, shift(1, t), H) * W + to(t % W, shift(0, t), W)];
                (z != 0 && z != self.zone[t]).then_some((t, z))
            })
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

    /// Share of the border, in percent, that lies in straight runs of six tiles or more.
    fn straight(&self) -> usize {
        let (mut all, mut ruled) = (0, 0);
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
                    ruled += if run >= 6 { run } else { 0 };
                    run = 0;
                }
            }
        }
        ruled * 100 / all.max(1)
    }
}
