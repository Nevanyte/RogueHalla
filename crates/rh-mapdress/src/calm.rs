//! Calm ground: how much of a region's floor scenery leaves free.
use crate::Dressing;
use rh_sim::mapdata::{GameMapData, Zone};
use rh_sim::mapgen::landmarks::signature::{self, Band};

/// The least share of calm ground a region may have.
pub const CALM_MIN: f64 = 0.22;
/// Tiles from a calm tile within which no prop stands (Chebyshev).
const REACH: usize = 4;

/// Each region's share of calm ground, 0 to 1, for one map and one dressing of it: of the plain floor in the MID and FAR
/// band of the region's landmark, the tiles with no prop within four tiles. The core and near bands belong to the
/// landmark's own rings. A region without a landmark or without such floor has none: 0.
///
/// Every dressing of a map is one deal of the props, so judge a map by the dressing it is served with.
pub fn calm_ground(map: &GameMapData, dressing: &Dressing) -> [(Zone, f64); 5] {
    let (w, h) = (map.w as usize, map.h as usize);
    let mut near = vec![false; w * h];
    for p in &dressing.props {
        let (x, y) = (usize::from(p.x) / 32, usize::from(p.y) / 32);
        for row in y.saturating_sub(REACH)..(y + REACH + 1).min(h) {
            for col in x.saturating_sub(REACH)..(x + REACH + 1).min(w) {
                near[row * w + col] = true;
            }
        }
    }
    [
        Zone::Fire,
        Zone::Sentenced,
        Zone::Plague,
        Zone::Frost,
        Zone::Holy,
    ]
    .map(|zone| {
        let Some(anchor) = map.anchors.iter().find(|a| a.zone == zone) else {
            return (zone, 0.0);
        };
        let floor = (0..w * h).filter(|&i| {
            map.region_grid[i] == zone.code()
                && map.tiles[i] == 0
                && matches!(
                    signature::band(anchor, (i % w) as i32, (i / w) as i32),
                    Band::Mid | Band::Far
                )
        });
        let (all, calm) = floor.fold((0u32, 0u32), |(all, calm), i| {
            (all + 1, calm + u32::from(!near[i]))
        });
        (zone, f64::from(calm) / f64::from(all.max(1)))
    })
}
