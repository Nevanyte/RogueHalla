//! The saved natural maps (P-MAP-ATLAS-1): made ahead by the `map_atlas` tool, kept in `maps/natural/` and served
//! without running the generator. Stub: the packet's implementer replaces every body.
use super::MapPool;
use crate::room::MapAssets;
use rh_sim::mapdata::MapExport;
use std::path::Path;

/// One saved map, verified against its manifest row.
#[derive(Clone, Debug)]
pub struct SavedMap {
    /// Its number in the manifest, unique in the folder.
    pub number: u32,
    /// The commit of the generator that made it.
    pub commit: String,
    /// Its file's name inside the folder.
    pub file: String,
    /// Everything the generator wrote, landmark anchors included.
    pub export: MapExport,
}

impl SavedMap {
    /// The map as the live natural maker would serve it: dressed, admitted and encoded.
    pub fn assets(&self) -> Result<MapAssets, String> {
        Err("P-MAP-ATLAS-1: not implemented".into())
    }
}

/// The folder's manifest and maps.
#[derive(Clone, Debug)]
pub struct Atlas {
    pub maps: Vec<SavedMap>,
}

impl Atlas {
    /// The maps built into this binary from `maps/natural/`.
    pub fn embedded() -> Result<Self, String> {
        Err("P-MAP-ATLAS-1: not implemented".into())
    }

    /// Read `dir/manifest.json` and every file it lists, verifying checksums, map hashes and the format version.
    pub fn open(_dir: &Path) -> Result<Self, String> {
        Err("P-MAP-ATLAS-1: not implemented".into())
    }

    /// Write the folder: one file per map, numbered from 1 in the given order, and `manifest.json`.
    pub fn save(_dir: &Path, _commit: &str, _maps: &[MapExport]) -> Result<(), String> {
        Err("P-MAP-ATLAS-1: not implemented".into())
    }
}

/// The order maps are served in: every index once, shuffled, before any repeats.
pub struct Deck {
    _len: usize,
    _entropy: Box<dyn FnMut() -> u64 + Send>,
}

impl Deck {
    /// `len` is at least 1. `entropy` is the server's, never a match's secrets.
    pub fn new(len: usize, entropy: Box<dyn FnMut() -> u64 + Send>) -> Self {
        Self {
            _len: len,
            _entropy: entropy,
        }
    }

    /// The next index, below `len`.
    pub fn draw(&mut self) -> usize {
        0
    }
}

impl MapPool {
    /// A pool that serves only `atlas`'s maps, in [`Deck`] order. It never runs the generator.
    pub fn start_atlas(
        _atlas: Atlas,
        _entropy: Box<dyn FnMut() -> u64 + Send>,
    ) -> Result<Self, String> {
        Err("P-MAP-ATLAS-1: not implemented".into())
    }
}
