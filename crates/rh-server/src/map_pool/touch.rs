//! Hand touch-ups to saved natural maps (P-MAP-ATLAS-2): a small text file per map, replayed on the generated map and
//! refused when the result would not pass what an untouched map passes. The file format is in
//! `docs/backlog/packets/P-MAP-ATLAS-2.md`.
use rh_sim::mapdata::MapExport;

/// Most tiles whose class, terrain or region may differ from the untouched map.
pub const MAX_CHANGED_TILES: usize = 40;
/// Farthest a camp, chest or spawn may move from its untouched place, in tiles (Chebyshev).
pub const MAX_MOVE: u32 = 4;

/// One parsed touch-up file.
#[derive(Debug)]
pub struct TouchUp {}

impl TouchUp {
    pub fn parse(_text: &str) -> Result<Self, String> {
        Err("touch-ups are not implemented".into())
    }

    /// The number of change lines.
    pub fn changes(&self) -> usize {
        0
    }

    /// The touched map, its hash recomputed; an error naming the line that broke a rule.
    pub fn apply(&self, _untouched: &MapExport) -> Result<MapExport, String> {
        Err("touch-ups are not implemented".into())
    }
}
