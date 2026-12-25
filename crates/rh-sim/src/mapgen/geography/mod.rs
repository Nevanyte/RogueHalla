//! Natural geography: region borders, wall banks, corner joins, and small rock outcrops where two regions meet. All
//! outcrops grow on one side of the contact.
//! No client terrain rules or hidden continuation of the map beyond the perimeter.
mod banks;
mod borders;
mod corners;
mod erosion;
pub(super) mod field;
mod formations;
mod mounds;
mod pools;
mod ruins;
#[cfg(test)]
mod shape_tests;

use super::{
    coliseum::{H, W},
    repair,
};
use crate::{
    map::{TILE_FLOOR, TILE_WALL},
    rng::hash_seed,
};

pub(super) use banks::{bank_walls, uneven};
pub(super) use borders::contour_borders;
pub use borders::{border_runs, BorderRuns};
pub(super) use corners::join_corners;
pub(super) use formations::raise_formations;
pub(super) use pools::{shape_pools, Kept};

/// The facts of a region's lie. Anyone can compute them again from the finished map (`GameMapData::anchors`): the slope
/// runs down along `front`, radially from `footprint` where the land rises to its landmark, and the wind is
/// `signature::wind_dir16(front, zone)`.
#[derive(Clone, Copy, Debug)]
pub(super) struct Lie {
    pub zone: crate::mapdata::Zone,
    /// The zone's one-based slot in the attempt's order: its value in `State::zone`.
    pub slot: u8,
    pub front: u8,
    pub footprint: crate::mapdata::TileRect,
}

/// The steps natural geography adds to a styled, signed, decor-free attempt. None of them draws: their choices are
/// hashes of the seed, the attempt and the coordinates.
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct Parts {
    /// Region borders redrawn along smooth noise contours, before anything reads the zones.
    pub borders: bool,
    /// Rock banked against the outer wall and the cave, up to three tiles deep.
    pub banks: bool,
    /// Bog pools laid as crescents along the contours, frozen ponds with one smooth shore.
    pub pools: bool,
    /// Corner-only joins of ordinary walls closed.
    pub corners: bool,
    /// The stylers' loose rock laid again as long formations, each region's along its own cause.
    pub formations: bool,
    /// Small outcrops beside the borders, and ordinary packs turned towards shelter.
    pub outcrops: bool,
    /// The places the quests visit: a shrine beside the pilgrims' way to the temple, and (with `formations`) a village of
    /// barrows in the swamp.
    pub places: bool,
}
impl Parts {
    pub fn none() -> Self {
        Self::default()
    }
    /// The lie of the land (P-MAP-NATURAL-2).
    pub fn land() -> Self {
        Self {
            borders: true,
            banks: true,
            pools: true,
            corners: true,
            formations: false,
            outcrops: true,
            places: true,
        }
    }
    /// What `Pipeline::with_natural_geography` runs.
    pub fn all() -> Self {
        // Formations and their fallen blocks stand in for the outcrops.
        Self {
            formations: true,
            outcrops: false,
            ..Self::land()
        }
    }
}

/// Order-independent contact lithology. Inputs use the stable region codes, never the
/// (shuffled) slots in the match.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Formation {
    CinderRib,
    LavaBank,
    SplitBasalt,
    TuffShelf,
    RootLedge,
    ShaleTeeth,
    StoneStep,
    Moraine,
    MarlBank,
    MarbleFin,
}

pub fn formation(a: u8, b: u8) -> Option<Formation> {
    use Formation::*;
    Some(match (a.min(b), a.max(b)) {
        (1, 2) => CinderRib,
        (1, 3) => LavaBank,
        (1, 4) => SplitBasalt,
        (1, 5) => TuffShelf,
        (2, 3) => RootLedge,
        (2, 4) => ShaleTeeth,
        (2, 5) => StoneStep,
        (3, 4) => Moraine,
        (3, 5) => MarlBank,
        (4, 5) => MarbleFin,
        _ => return None,
    })
}

/// Local proportions of fire, sentenced, plague, frost, holy. A separable tent decays
/// to zero over five tiles. Never paint the arena or perimeter. Quantize by largest
/// remainder so all contributions sum to 255 even at a three-way boundary.
pub fn weights(regions: &[u8], x: usize, y: usize) -> Option<[u8; 5]> {
    if regions.len() != W * H || x >= W || y >= H || !(1..=5).contains(&regions[y * W + x]) {
        return None;
    }
    let mut mass = [0u32; 5];
    for row in y.saturating_sub(4)..=(y + 4).min(H - 1) {
        for col in x.saturating_sub(4)..=(x + 4).min(W - 1) {
            let code = regions[row * W + col];
            if (1..=5).contains(&code) {
                mass[usize::from(code - 1)] +=
                    ((5 - x.abs_diff(col)) * (5 - y.abs_diff(row))) as u32;
            }
        }
    }
    let total = mass.iter().sum::<u32>();
    let mut out = mass.map(|v| (255 * v / total) as u8);
    let mut rem = mass.map(|v| 255 * v % total);
    for _ in out.iter().sum::<u8>()..255 {
        let k = (0..5).max_by_key(|&i| rem[i]).unwrap();
        out[k] += 1;
        rem[k] = 0;
    }
    Some(out)
}

fn distance(a: usize, b: usize) -> usize {
    (a % W).abs_diff(b % W).max((a / W).abs_diff(b / W))
}

struct Site {
    centre: usize,
    home: u8,
    other: u8,
    vertical: bool,
    shelter: usize,
    salt: u32,
}

/// Try both sides of each contact. Use the inward normal of the actual local edge,
/// rather than a world-axis noise texture, to orient the bedding. Only retain
/// proposals where the two materials genuinely meet near the proposed centre.
fn sites(state: &repair::State, input: &repair::Input<'_>, key: (u32, u32)) -> Vec<Site> {
    let mut sites = Vec::new();
    for t in W..W * (H - 1) {
        let home = state.region_grid[t];
        if !(1..=5).contains(&home) || !(1..W - 1).contains(&(t % W)) {
            continue;
        }
        for q in [t - W, t + W, t - 1, t + 1] {
            let other = state.region_grid[q];
            if formation(home, other).is_none() {
                continue;
            }
            for step in 2..=3 {
                let Some(centre) = (t * (step + 1)).checked_sub(q * step) else {
                    continue;
                };
                if !(3..W - 3).contains(&(centre % W))
                    || !(3..H - 3).contains(&(centre / W))
                    || state.region_grid[centre] != home
                    || input.protect[centre] != 0
                {
                    continue;
                }
                // Rank sites by the rolled pack's nearby members. A rock can
                // back several members without intruding on the clearing.
                let shelter = input
                    .camps
                    .iter()
                    .filter(|c| {
                        !c.elite && c.zone == state.zone[centre] && distance(centre, c.site) <= 6
                    })
                    .map(|c| {
                        1 + c
                            .spots
                            .iter()
                            .filter(|&&p| distance(p, centre) <= 4)
                            .count()
                    })
                    .max()
                    .unwrap_or_default();
                sites.push(Site {
                    centre,
                    home,
                    other,
                    vertical: t.abs_diff(q) == 1,
                    shelter,
                    salt: hash_seed(key.0, key.1, centre as u32, 0x726f636b ^ u32::from(other)),
                });
            }
        }
    }
    sites.sort_by_key(|s| (std::cmp::Reverse(s.shelter), s.salt, s.centre));
    sites
}

/// At most two independent pieces per region, one per ordered contact. Never clip
/// a silhouette into a thin remnant to fit an obstructed site.
pub(super) fn add_outcrops(
    state: &mut repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
    key: (u32, u32),
    minimum: usize,
) {
    let mut occupied = [[false; 6]; 6];
    let mut centres = Vec::new();
    let mut count = [0; 6];
    let reserved: Vec<_> = (0..W * H)
        .map(|t| {
            input.protect[t] != 0
                || input.landmark_box[t] != 0
                || !field::unclaimed(state, input, nets, pool5, 1, t)
        })
        .collect();
    for s in sites(state, input, key) {
        let (a, b) = (usize::from(s.home), usize::from(s.other));
        if count[a] >= 2
            || occupied[a][b]
            || reserved[s.centre]
            || centres.iter().any(|&t| distance(s.centre, t) < 10)
        {
            continue;
        }
        let kind = formation(s.home, s.other).expect("site has two regions");
        let piece = erosion::weather(kind, s.centre, s.vertical, s.salt);
        if piece.len() < minimum {
            continue;
        }
        let clear = piece.iter().all(|&t| {
            !reserved[t]
                && (t / W - 1..=t / W + 1).all(|y| {
                    (t % W - 1..=t % W + 1).all(|x| {
                        let q = y * W + x;
                        state.region_grid[q] == s.home
                            && state.tiles[q] == TILE_FLOOR
                            && state.terrain[q] == 0
                            && state.feature_owner[q] == 0
                    })
                })
        });
        if !clear {
            continue;
        }
        for t in piece {
            state.tiles[t] = TILE_WALL;
        }
        occupied[a][b] = true;
        count[a] += 1;
        centres.push(s.centre);
    }
}
