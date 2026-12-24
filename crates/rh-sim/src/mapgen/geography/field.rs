//! What the natural shapes share: hash-keyed noise, neighbourhoods, connected pieces, unclaimed ground. Nothing here draws: a value is
//! a hash of the seed, the attempt and the coordinates.
use super::{distance, repair, H, W};
use crate::map::TILE_FLOOR;
use crate::mapdata::FeatureKind;
use crate::rng::hash_seed;

/// Smooth value noise from -1 to 1 with one random value every `cell` tiles. The lattice is turned by the angle of a
/// 3-4-5 triangle, so its contours favour neither the rows nor the columns of the map.
pub struct Noise {
    cell: f64,
    side: usize,
    lattice: Vec<f64>,
}
impl Noise {
    pub fn new(key: u32, cell: f64) -> Self {
        // The turned map spans 1.4 widths on both axes.
        let side = (1.4 * W.max(H) as f64 / cell) as usize + 3;
        let lattice = (0..side * side)
            .map(|i| {
                let h = hash_seed(key, 0x6e6f_6973, (i % side) as u32, (i / side) as u32);
                f64::from(h & 0xffff) / 32767.5 - 1.0
            })
            .collect();
        Self {
            cell,
            side,
            lattice,
        }
    }
    pub fn at(&self, tile: usize) -> f64 {
        let (x, y) = middle(tile);
        let u = (0.8 * x + 0.6 * y) / self.cell;
        let v = (0.8 * y - 0.6 * x + 0.6 * W as f64) / self.cell;
        let (i, j) = (u.floor(), v.floor());
        let ease = |t: f64| t * t * (3.0 - 2.0 * t);
        let (a, b) = (ease(u - i), ease(v - j));
        let k = j as usize * self.side + i as usize;
        let mix = |k: usize| self.lattice[k] * (1.0 - a) + self.lattice[k + 1] * a;
        mix(k) * (1.0 - b) + mix(k + self.side) * b
    }
}

/// Column and row of a tile.
pub fn middle(tile: usize) -> (f64, f64) {
    ((tile % W) as f64, (tile / W) as f64)
}

/// Squared distance of two tiles.
pub fn apart2(a: usize, b: usize) -> usize {
    let (x, y) = ((a % W).abs_diff(b % W), (a / W).abs_diff(b / W));
    x * x + y * y
}

/// The kind of the feature that owns a tile.
pub fn kind_at(state: &repair::State, tile: usize) -> Option<FeatureKind> {
    let k = usize::from(state.feature_owner[tile]).checked_sub(1)?;
    Some(state.features[k].kind)
}

/// Bare floor of a region that nobody claims: no feature, water, spawn or crate within `loot` tiles, and floor since
/// before the safety nets, so that the repair owns the rock laid on it. The protected ground, the landmarks' boxes and
/// the camps' room are the callers' own limits.
pub fn unclaimed(
    state: &repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
    loot: usize,
    tile: usize,
) -> bool {
    (1..=5).contains(&state.region_grid[tile])
        && state.tiles[tile] == TILE_FLOOR
        && nets.before_nets[tile] == TILE_FLOOR
        && state.terrain[tile] == 0
        && state.feature_owner[tile] == 0
        && pool5[tile] == 0
        && input
            .crates_by_zone
            .iter()
            .flatten()
            .all(|&q| distance(tile, q) > loot)
}

/// The tiles within `reach` rows and columns of `tile`, itself included, in row order.
pub fn around(tile: usize, reach: usize) -> impl Iterator<Item = usize> {
    let (x, y) = (tile % W, tile / W);
    let columns = x.saturating_sub(reach)..=(x + reach).min(W - 1);
    (y.saturating_sub(reach)..=(y + reach).min(H - 1))
        .flat_map(move |row| columns.clone().map(move |col| row * W + col))
}

/// First and last column and row of some tiles.
pub fn extent(tiles: &[usize]) -> [usize; 4] {
    tiles.iter().fold([W, H, 0, 0], |b, &t| {
        [
            b[0].min(t % W),
            b[1].min(t / W),
            b[2].max(t % W),
            b[3].max(t / W),
        ]
    })
}

/// The edge-connected pieces of some tiles, in the order their first tiles are listed.
pub fn pieces(tiles: &[usize]) -> Vec<Vec<usize>> {
    let mut left = vec![false; W * H];
    for &t in tiles {
        left[t] = true;
    }
    let mut out = Vec::new();
    for &start in tiles {
        if !left[start] {
            continue;
        }
        left[start] = false;
        let mut piece = vec![start];
        let mut head = 0;
        while head < piece.len() {
            let t = piece[head];
            head += 1;
            for j in beside(t) {
                if left[j] {
                    left[j] = false;
                    piece.push(j);
                }
            }
        }
        out.push(piece);
    }
    out
}

/// The tiles that share an edge with `tile`.
pub fn beside(tile: usize) -> impl Iterator<Item = usize> {
    around(tile, 1).filter(move |&j| j != tile && (j % W == tile % W || j / W == tile / W))
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Every tile reads inside the turned lattice, neighbours never jump, and the same key gives the same noise.
    #[test]
    fn noise_is_smooth_and_bounded_over_the_whole_map() {
        for cell in [3.0, 6.0, 36.0] {
            let (a, b) = (Noise::new(7, cell), Noise::new(7, cell));
            for t in 0..W * H {
                let v = a.at(t);
                assert!(v.abs() <= 1.0 && v == b.at(t), "cell {cell} tile {t}: {v}");
                if t % W > 0 {
                    // The steepest ease is 1.5 across a swing of 2, on each of the two turned axes.
                    let step = (v - a.at(t - 1)).abs();
                    assert!(
                        step <= 1.4 * 3.0 / cell,
                        "cell {cell} tile {t}: step {step}"
                    );
                }
            }
        }
    }

    #[test]
    fn pieces_join_over_edges_only() {
        let t = 40 * W + 40;
        let found = pieces(&[t, t + 1, t + W + 2, t + 2 * W + 2]);
        assert_eq!(found, [vec![t, t + 1], vec![t + W + 2, t + 2 * W + 2]]);
        assert_eq!(extent(&found[1]), [42, 41, 42, 42]);
        assert_eq!(around(0, 1).collect::<Vec<_>>(), [0, 1, W, W + 1]);
    }
}
