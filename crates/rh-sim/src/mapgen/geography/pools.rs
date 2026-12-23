//! Pools shaped by the ground.
use super::{
    field::{apart2, around, middle, pieces, Noise},
    Lie,
};
use crate::map::TILE_FLOOR;
use crate::mapdata::{FeatureKind, Zone};
use crate::mapgen::{
    coliseum::{H, W},
    repair,
};
use crate::math::{atan2, cos, sin, sqrt, wrap_angle};
use crate::rng::hash_seed;

/// Shape numbers of the pools. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Tiles a pool keeps from a landmark's box.
    landmark_room: usize,
    /// A bog of this many tiles becomes two crescents, and three from the second number.
    bands: (usize, usize),
    /// Crescents are laid a little over the pool's area: the ground takes some of it.
    ample: f64,
    /// Area over squared width of a crescent, and the least and greatest width.
    slender: f64,
    width: (f64, f64),
    /// Dry ground between two crescents.
    string: f64,
    /// Swing of a crescent's middle line in tiles, and of its width as a share: cell and swing.
    bend: (f64, f64),
    swell: (f64, f64),
    /// The smallest crescent kept, and the share of the pool's area at which a place is good enough and at which it will
    /// just do.
    least: usize,
    good: f64,
    fair: f64,
    /// Frozen ponds: how far a shore may move, how often the outline is blurred, and the shore's wide and fine noise:
    /// cell and swing in depth (0 on dry ground, 1 in the middle of a pond).
    shore_reach: usize,
    blurs: usize,
    wide: (f64, f64),
    fine: (f64, f64),
    /// Tiles behind the shore that faces the cave which stay water.
    mouth: usize,
}
const RULES: Rules = Rules {
    landmark_room: 2,
    bands: (30, 75),
    ample: 1.12,
    slender: 4.6,
    width: (1.8, 4.2),
    string: 2.6,
    bend: (7.0, 1.3),
    swell: (4.0, 0.3),
    least: 7,
    good: 0.85,
    fair: 0.62,
    shore_reach: 5,
    blurs: 3,
    wide: (9.0, 0.35),
    fine: (4.0, 0.12),
    mouth: 1,
};

/// The tiles no shape may take: the landmark boxes, the protected ground and the spawns' five-tile pads.
pub(in crate::mapgen) struct Kept<'a> {
    pub boxes: &'a [u8],
    pub protect: &'a [u8],
    pub pool5: &'a [u8],
}

/// Lay each bog pool again as one to three thin crescents along the contour round the great stump, dry strings between
/// them, and redraw each frozen pond's shore as one smooth water line. A pool keeps its feature and about its area; the
/// shore that faces the cave's mouth stays.
pub(in crate::mapgen) fn shape_pools(
    state: &mut repair::State,
    lies: &[Lie],
    kept: &Kept<'_>,
    key: (u32, u32),
) {
    for (kind, zone) in [
        (FeatureKind::Mere, Zone::Frost),
        (FeatureKind::BogPool, Zone::Plague),
    ] {
        let Some(lie) = lies.iter().find(|l| l.zone == zone) else {
            continue;
        };
        let wet: Vec<usize> = (0..W * H)
            .filter(|&t| {
                state.tiles[t] == TILE_FLOOR
                    && state.terrain[t] != 0
                    && usize::from(state.feature_owner[t])
                        .checked_sub(1)
                        .is_some_and(|k| state.features[k].kind == kind)
            })
            .collect();
        for body in pieces(&wet) {
            let key = hash_seed(key.0, key.1, body[0] as u32, 0x706f_6f6c);
            let pool = Pool::new(state, kept, lie, &body);
            let laid = match kind {
                FeatureKind::Mere => pool.pond(key),
                _ => pool.crescents(key),
            };
            if let Some(laid) = laid {
                flood(state, &body, &laid);
            }
        }
    }
}

/// Move the water of `body` to `laid`. Each tile goes to the feature of the nearest tile of the old pool; nothing moves
/// when that would leave a feature without a tile.
fn flood(state: &mut repair::State, body: &[usize], laid: &[usize]) {
    let owners: Vec<u16> = laid
        .iter()
        .filter_map(|&t| body.iter().min_by_key(|&&b| (apart2(b, t), b)))
        .map(|&b| state.feature_owner[b])
        .collect();
    if body
        .iter()
        .any(|&b| !owners.contains(&state.feature_owner[b]))
    {
        return;
    }
    let water = state.terrain[body[0]];
    for &t in body {
        state.terrain[t] = 0;
        state.feature_owner[t] = 0;
    }
    for (&t, owner) in laid.iter().zip(owners) {
        state.terrain[t] = water;
        state.feature_owner[t] = owner;
    }
}

/// One body of water and the ground it may cover.
struct Pool<'a> {
    state: &'a repair::State,
    kept: &'a Kept<'a>,
    lie: &'a Lie,
    body: &'a [usize],
    inside: Vec<bool>,
}
impl<'a> Pool<'a> {
    fn new(state: &'a repair::State, kept: &'a Kept<'a>, lie: &'a Lie, body: &'a [usize]) -> Self {
        let mut inside = vec![false; W * H];
        for &t in body {
            inside[t] = true;
        }
        Self {
            state,
            kept,
            lie,
            body,
            inside,
        }
    }

    fn clear_of_landmarks(&self, t: usize) -> bool {
        around(t, RULES.landmark_room).all(|q| self.kept.boxes[q] == 0)
    }

    /// Dry open floor of the pool's own region that nothing else claims, dry floor all round it.
    fn free(&self, t: usize) -> bool {
        let s = self.state;
        self.kept.protect[t] == 0
            && self.kept.pool5[t] == 0
            && s.terrain[t] == 0
            && s.feature_owner[t] == 0
            && self.clear_of_landmarks(t)
            && around(t, 1).all(|q| {
                s.tiles[q] == TILE_FLOOR
                    && (self.inside[q] || (s.zone[q] == self.lie.slot && s.terrain[q] == 0))
            })
    }

    /// Thin crescents along the contour round the landmark: arcs of circles about it, bent and swollen by noise. The
    /// first place that holds nearly all of them wins, nearest first, and otherwise the one that holds the most.
    fn crescents(&self, key: u32) -> Option<Vec<usize>> {
        let f = self.lie.footprint;
        let centre = (
            f64::from(f.x) + f64::from(f.w) / 2.0,
            f64::from(f.y) + f64::from(f.h) / 2.0,
        );
        let area = self.body.len() as f64;
        let (dx, dy) = self.body.iter().fold((0.0, 0.0), |(dx, dy), &t| {
            let (x, y) = middle(t);
            (dx + (x - centre.0) / area, dy + (y - centre.1) / area)
        });
        let (radius, bearing) = (sqrt(dx * dx + dy * dy), atan2(dy, dx));
        // Unequal shares: the band in the middle is the largest.
        let shares: &[f64] = match self.body.len() {
            n if n < RULES.bands.0 => &[1.0],
            n if n < RULES.bands.1 => &[0.58, 0.42],
            _ => &[0.33, 0.45, 0.22],
        };
        let mut best: Vec<usize> = Vec::new();
        for outward in [0.0, -3.0, 3.0] {
            for sideways in [0.0, -5.0, 5.0, -10.0, 10.0] {
                let mut laid = Vec::new();
                for (k, share) in shares.iter().enumerate() {
                    let wet = area * share * RULES.ample;
                    let width = sqrt(wet / RULES.slender).clamp(RULES.width.0, RULES.width.1);
                    let row = k as f64 - (shares.len() - 1) as f64 / 2.0;
                    let arc = Arc {
                        centre,
                        radius: radius + outward + row * (width + RULES.string),
                        bearing: bearing + sideways / radius.max(8.0),
                        width,
                        length: wet / width / 0.78,
                        key: hash_seed(key, k as u32, 1, 0),
                    };
                    let band: Vec<usize> = arc
                        .tiles()
                        .into_iter()
                        .filter(|&t| self.free(t) || (self.inside[t] && self.clear_of_landmarks(t)))
                        .collect();
                    laid.extend(
                        pieces(&band)
                            .into_iter()
                            .filter(|p| p.len() >= RULES.least)
                            .flatten(),
                    );
                }
                laid.sort_unstable();
                laid.dedup();
                if laid.len() > best.len() {
                    best = laid;
                }
                if best.len() as f64 >= RULES.good * area {
                    return Some(best);
                }
            }
        }
        (best.len() as f64 >= RULES.fair * area).then_some(best)
    }

    /// The pond with the same area and one smooth shore: its outline blurred, moved in and out by noise, and flooded to
    /// the level that covers as many tiles as before.
    fn pond(&self, key: u32) -> Option<Vec<usize>> {
        let mut near: Vec<usize> = self
            .body
            .iter()
            .flat_map(|&t| around(t, RULES.shore_reach))
            .collect();
        near.sort_unstable();
        near.dedup();
        let mut depth = vec![0.0; W * H];
        for &t in self.body {
            depth[t] = 1.0;
        }
        for _ in 0..RULES.blurs {
            let before = depth.clone();
            for &t in &near {
                let (sum, n) = around(t, 2).fold((0.0, 0), |(s, n), q| (s + before[q], n + 1));
                depth[t] = sum / f64::from(n);
            }
        }
        let wide = Noise::new(hash_seed(key, 0, 0, 0), RULES.wide.0);
        let fine = Noise::new(hash_seed(key, 1, 0, 0), RULES.fine.0);
        // The cave is met at its mouth across the ice: the shore nearest to it stays where the styler laid it.
        let f = self.lie.footprint;
        let to_cave = |t: usize| {
            let off = |v: usize, low: i32, size: u32| {
                let v = v as i32;
                (low - v).max(v - (low + size as i32 - 1)).max(0)
            };
            off(t % W, f.x, f.w).max(off(t / W, f.y, f.h)) as usize
        };
        let nearest = self.body.iter().map(|&t| to_cave(t)).min()?;
        let mut rank: Vec<(i64, usize)> = near
            .into_iter()
            .filter(|&t| self.inside[t] || self.free(t))
            .map(|t| {
                let held = self.inside[t] && to_cave(t) <= nearest + RULES.mouth;
                let level = depth[t]
                    + RULES.wide.1 * wide.at(t)
                    + RULES.fine.1 * fine.at(t)
                    + if held { 9.0 } else { 0.0 };
                ((-4096.0 * level) as i64, t)
            })
            .collect();
        rank.sort_unstable();
        let laid: Vec<usize> = rank.iter().take(self.body.len()).map(|&(_, t)| t).collect();
        pieces(&laid)
            .into_iter()
            .max_by_key(Vec::len)
            .filter(|p| p.len() as f64 >= RULES.good * self.body.len() as f64)
    }
}

/// A crescent: an arc about `centre`, thickest in its middle.
struct Arc {
    centre: (f64, f64),
    radius: f64,
    bearing: f64,
    width: f64,
    length: f64,
    key: u32,
}
impl Arc {
    fn tiles(&self) -> Vec<usize> {
        let slide = f64::from(self.key % 100) / 100.0 - 0.5;
        let mid = self.bearing + slide * 0.7 * self.length / self.radius.max(8.0);
        let bend = Noise::new(self.key, RULES.bend.0);
        let swell = Noise::new(self.key ^ 5, RULES.swell.0);
        let on_map = |v: f64, side: usize| v.clamp(1.0, side as f64 - 2.0) as usize;
        let heart = on_map(self.centre.1 + self.radius * sin(mid), H) * W
            + on_map(self.centre.0 + self.radius * cos(mid), W);
        around(heart, (self.length / 2.0) as usize + 4)
            .filter(|&t| {
                let (x, y) = middle(t);
                let (dx, dy) = (x - self.centre.0, y - self.centre.1);
                let along = wrap_angle(atan2(dy, dx) - mid) * self.radius / (self.length / 2.0);
                if along.abs() >= 1.0 {
                    return false;
                }
                let across = sqrt(dx * dx + dy * dy) - self.radius - RULES.bend.1 * bend.at(t);
                let half = self.width / 2.0 * sqrt(1.0 - along * along);
                across.abs() <= half * (1.0 + RULES.swell.1 * swell.at(t))
            })
            .collect()
    }
}
