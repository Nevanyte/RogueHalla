//! What the `map_atlas` tool measures about a candidate map (P-MAP-ATLAS-1). Stub: the packet's implementer replaces
//! every body and adds the fields its scoring needs.
use rh_sim::mapdata::MapExport;

#[derive(Clone, Debug, Default, PartialEq)]
pub struct Measures {
    /// Floor tiles over all tiles.
    pub floor_share: f64,
    /// Tiles of each region (fire, sentenced, plague, frost, holy) over all tiles.
    pub region_share: [f64; 5],
    /// Fair walking: the worst spawn's mean walk to the camps minus the best spawn's, in world units.
    pub camp_walk_spread: f64,
    /// The same for the chests.
    pub chest_walk_spread: f64,
    /// The same for the walk to the centre.
    pub centre_walk_spread: f64,
    /// The longest straight run of border between two regions, in tiles.
    pub longest_border: u32,
}

pub fn measure(_map: &MapExport) -> Result<Measures, String> {
    Ok(Measures::default())
}

/// How many of the quest boards drawn from `Secrets::from_seed(0..boards)` the map cannot take.
pub fn board_refusals(_map: &MapExport, _boards: u64) -> u64 {
    u64::MAX
}

/// How alike two maps are, from 0 (nothing in common) to 1 (the same map).
pub fn likeness(_a: &MapExport, _b: &MapExport) -> f64 {
    0.0
}

/// Up to `want` distinct candidate indices, preferring high `scores` while keeping them unlike one another
/// (`likeness(i, j)` in 0..=1). The best-scored candidate is always among them.
pub fn pick_spread(
    _scores: &[f64],
    _likeness: impl Fn(usize, usize) -> f64,
    _want: usize,
) -> Vec<usize> {
    Vec::new()
}
