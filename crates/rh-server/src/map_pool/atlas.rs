//! The saved natural maps (P-MAP-ATLAS-1): made ahead by the `map_atlas` tool, kept in `maps/natural/` and served
//! without running the generator.
//!
//! `manifest.json` lists each map with its file and SHA-256. A map file is `RHA1`, the JSON of its [`MapExport`] with the
//! five tile grids left empty (u32 length first), then each grid as its u32 length, u32 run count and (value u8, length
//! u16) runs, all little-endian.
use super::{
    admit_made, fresh_seed, into_arena, touch, MadeMap, MapPool, MapPoolOptions, NaturalMaker,
    Served,
};
use crate::room::MapAssets;
use rh_sim::{mapdata::MapExport, quests::board::map_admission, Secrets};
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use std::path::{Path, PathBuf};
use std::sync::{Arc, Mutex};
use std::thread;

mod files {
    include!(concat!(env!("OUT_DIR"), "/atlas_files.rs"));
}

const FORMAT: u32 = 1;
const MAGIC: &[u8; 4] = b"RHA1";
const MANIFEST: &str = "manifest.json";
const EXTENSION: &str = "rhmap";
/// Largest grid a file may claim, so a damaged length cannot ask for gigabytes.
const MAX_GRID: usize = 1 << 20;
/// Most maps a room tries before its quest board is refused.
const BOARD_TRIES: usize = 8;
/// Threads that dress and admit the saved maps at start.
const LOAD_THREADS: usize = 8;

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
    /// Change lines of the touch-up replayed on it; 0 when untouched.
    pub touched: u32,
    /// The map before its touch-up, which its decoration is made from.
    untouched: Option<Arc<MapExport>>,
}

impl SavedMap {
    /// The map as the live natural maker would serve it: dressed, admitted and encoded.
    pub fn assets(&self) -> Result<MapAssets, String> {
        admit_made(self.dressed(self.export.clone())?)
    }

    /// The decoration [`Self::assets`] sends.
    pub fn dressing(&self) -> Result<rh_mapdress::Dressing, String> {
        self.dress(&self.export)
    }

    /// The map as an `rh-map/2` file, which `balance_lab --map` and `rh-headless --map` read: a bot match on a saved map.
    /// STUB (P-MAP-ACCEPT-1).
    pub fn rh_map(&self) -> Result<Vec<u8>, String> {
        Err("not written yet".into())
    }

    /// The decoration of `export`: this map, or a copy repaired for a quest board.
    fn dress(&self, export: &MapExport) -> Result<rh_mapdress::Dressing, String> {
        let rules = crate::runtime::shipped_dress_rules().map_err(str::to_owned)?;
        Ok(match &self.untouched {
            Some(untouched) => touch::dressing(untouched, export, rules),
            None => rh_mapdress::dress_natural(
                &export.map,
                u64::from(export.legacy_map_hash_u32),
                rules,
            ),
        })
    }

    fn dressed(&self, export: MapExport) -> Result<MadeMap, String> {
        let dressing = self.dress(&export)?;
        let anchors = export.map.anchors.clone();
        Ok(MadeMap {
            arena: into_arena(export)?,
            dressing: Some(dressing),
            anchors,
        })
    }
}

#[derive(Serialize, Deserialize)]
struct Manifest {
    format: u32,
    maps: Vec<Row>,
}

#[derive(Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
struct Row {
    number: u32,
    seed: i64,
    attempt: u64,
    commit: String,
    map_hash: String,
    file: String,
    sha256: String,
    /// Change lines replayed on the map; this and the two below are present together, for a touched map only.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    touched: Option<u32>,
    /// The untouched map's hash, which seeds the touched map's decoration.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    decoration_seed: Option<String>,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    untouched: Option<Stored>,
}

/// A file of the folder and its checksum.
#[derive(Serialize, Deserialize)]
struct Stored {
    file: String,
    sha256: String,
}

/// The folder's manifest and maps.
#[derive(Clone, Debug)]
pub struct Atlas {
    pub maps: Vec<SavedMap>,
}

impl Atlas {
    /// The maps built into this binary from `maps/natural/`.
    pub fn embedded() -> Result<Self, String> {
        Self::load(|name| {
            files::FILES
                .iter()
                .find(|(n, _)| *n == name)
                .map(|(_, bytes)| bytes.to_vec())
                .ok_or_else(|| "not built into this binary".to_owned())
        })
        .map_err(|e| format!("saved maps in the binary: {e}"))
    }

    /// Read `dir/manifest.json` and every file it lists, verifying checksums, map hashes and the format version.
    pub fn open(dir: &Path) -> Result<Self, String> {
        Self::load(|name| std::fs::read(dir.join(name)).map_err(|e| e.to_string()))
            .map_err(|e| format!("saved maps in {}: {e}", dir.display()))
    }

    /// The numbers of the maps that differ from their regenerated seed with `dir`'s touch-up replayed. When a touch-up
    /// is refused on the regenerated map, an error that names those numbers and keeps why each was refused.
    pub fn stale(&self, dir: &Path) -> Result<Vec<u32>, String> {
        let mut out = Vec::new();
        let mut refused = Vec::new();
        for map in &self.maps {
            let seed = u32::try_from(map.export.map.seed).map_err(|e| e.to_string())?;
            let touch = touch_file(dir, map.export.map.seed)?;
            let now = match (NaturalMaker.export(seed)?, &touch) {
                (Some(fresh), Some((_, up))) => up
                    .apply(&fresh)
                    .map_err(|e| refused.push(format!("map {} (seed {seed}): {e}", map.number)))
                    .ok(),
                (fresh, _) => fresh,
            };
            if now.as_ref() != Some(&map.export) {
                out.push(map.number);
            }
        }
        if refused.is_empty() {
            Ok(out)
        } else {
            Err(format!(
                "maps {out:?} no longer match; {}",
                refused.join("; ")
            ))
        }
    }

    /// The number of each map and the change lines of its `.touch` file in `dir`. An error unless every file there is
    /// the file of a saved map, a map is stored as touched exactly when its file holds changes, and that file replayed on
    /// the stored untouched map gives the saved one. Generates nothing.
    pub fn check_touches(&self, dir: &Path) -> Result<Vec<(u32, usize)>, String> {
        let seeds: Vec<i64> = self.maps.iter().map(|m| m.export.map.seed).collect();
        no_stray_touch_files(dir, &seeds)?;
        let mut out = Vec::with_capacity(self.maps.len());
        for map in &self.maps {
            let seed = map.export.map.seed;
            let fail = |e: &str| format!("map {} (seed {seed}): {e}", map.number);
            let file = touch_file(dir, seed)?;
            let lines = file.as_ref().map_or(0, |(_, up)| up.changes());
            if (lines > 0) != map.untouched.is_some() {
                return Err(fail(if lines > 0 {
                    "its .touch file holds changes that were never saved"
                } else {
                    "it is saved as touched, and its .touch file is gone or holds no change"
                }));
            }
            if let Some((path, up)) = file {
                let untouched = map.untouched.as_deref().unwrap_or(&map.export);
                let replayed = up
                    .apply(untouched)
                    .map_err(|e| fail(&format!("{}: {e}", path.display())))?;
                if replayed != map.export || lines != map.touched as usize {
                    return Err(fail("its .touch file changed since it was saved"));
                }
            }
            out.push((map.number, lines));
        }
        Ok(out)
    }

    fn load(read: impl Fn(&str) -> Result<Vec<u8>, String>) -> Result<Self, String> {
        let text = read(MANIFEST).map_err(|e| format!("{MANIFEST}: {e}"))?;
        let value: serde_json::Value =
            serde_json::from_slice(&text).map_err(|e| format!("{MANIFEST}: {e}"))?;
        // Before the rows: a later format may shape them differently.
        if value["format"] != FORMAT {
            return Err(format!(
                "{MANIFEST}: format {}, this build reads format {FORMAT}",
                value["format"]
            ));
        }
        let manifest: Manifest =
            serde_json::from_value(value).map_err(|e| format!("{MANIFEST}: {e}"))?;
        let maps = manifest
            .maps
            .into_iter()
            .map(|row| {
                let file = row.file.clone();
                let fail = |e: String| format!("{file}: {e}");
                let fetch = |name: &str, sum: &str| -> Result<MapExport, String> {
                    let fail = |e: String| format!("{name}: {e}");
                    if Path::new(name).file_name() != Some(name.as_ref()) {
                        return Err(fail("not a plain file name".into()));
                    }
                    let bytes = read(name).map_err(fail)?;
                    if sha256(&bytes) != sum {
                        return Err(fail("checksum differs from the manifest".into()));
                    }
                    decode(&bytes).map_err(fail)
                };
                let export = fetch(&row.file, &row.sha256)?;
                if export.map.seed != row.seed
                    || export.map.attempt != row.attempt
                    || hex_hash(&export) != row.map_hash
                {
                    return Err(fail(
                        "seed, attempt or hash differs from the manifest".into(),
                    ));
                }
                let untouched = match (row.touched, &row.decoration_seed, &row.untouched) {
                    (None, None, None) => None,
                    (Some(_), Some(seed), Some(stored)) => {
                        let untouched = fetch(&stored.file, &stored.sha256)?;
                        if untouched.map.seed != row.seed || hex_hash(&untouched) != *seed {
                            return Err(fail("the untouched map differs from the manifest".into()));
                        }
                        Some(Arc::new(untouched))
                    }
                    _ => return Err(fail("a touched map's row is incomplete".into())),
                };
                Ok(SavedMap {
                    number: row.number,
                    commit: row.commit,
                    file: row.file,
                    export,
                    touched: row.touched.unwrap_or(0),
                    untouched,
                })
            })
            .collect::<Result<_, _>>()?;
        Ok(Self { maps })
    }

    /// Write the folder: one file per map, numbered from 1 in the given order, and `manifest.json`. Map files an earlier
    /// save left in the folder are removed. `maps` are untouched: each `<seed>.touch` file in the folder is replayed on
    /// its map, all of them before anything is written, so a refusal leaves the folder as it was. A map keeps the commit
    /// of its earlier row when its untouched map is the one that row was made from. Refused: a `.touch` file that would
    /// not be replayed, and the loss of an earlier row's touch-up (see [`Self::save_dropping`]).
    pub fn save(dir: &Path, commit: &str, maps: &[MapExport]) -> Result<(), String> {
        Self::save_dropping(dir, commit, maps, &[])
    }

    /// [`Self::save`], also allowing the earlier touch-up of each seed in `drop` to be gone.
    pub fn save_dropping(
        dir: &Path,
        commit: &str,
        maps: &[MapExport],
        drop: &[i64],
    ) -> Result<(), String> {
        let io = |path: &Path, e: std::io::Error| format!("{}: {e}", path.display());
        let seeds: Vec<i64> = maps.iter().map(|m| m.map.seed).collect();
        no_stray_touch_files(dir, &seeds)?;
        let earlier = earlier_rows(dir)?;
        for row in earlier.iter().filter(|r| r.touched.is_some()) {
            let kept = seeds.contains(&row.seed)
                && touch_file(dir, row.seed)?.is_some_and(|(_, up)| up.changes() > 0);
            if !kept && !drop.contains(&row.seed) {
                return Err(format!(
                    "seed {0} was saved touched and {0}.touch is gone, holds no change or its seed is not listed; \
                     restore it, or drop the touch-up of seed {0} by name",
                    row.seed
                ));
            }
        }
        let mut rows = Vec::with_capacity(maps.len());
        let mut files = Vec::with_capacity(maps.len());
        for (number, untouched) in (1u32..).zip(maps) {
            let seed = untouched.map.seed;
            let (touched, export) = match touch_file(dir, seed)? {
                Some((path, up)) => {
                    let export = up
                        .apply(untouched)
                        .map_err(|e| format!("{}: {e}", path.display()))?;
                    (up.changes(), export)
                }
                None => (0, untouched.clone()),
            };
            if touched > 0 {
                // `apply` judged the map bare; the server sends it decorated.
                SavedMap {
                    number,
                    commit: String::new(),
                    file: String::new(),
                    export: export.clone(),
                    touched: 0,
                    untouched: Some(Arc::new(untouched.clone())),
                }
                .assets()
                .map_err(|e| format!("seed {seed}: the decorated map: {e}"))?;
            }
            let file = format!("{number:03}-seed-{seed}.{EXTENSION}");
            let bytes = encode(&export)?;
            let base = encode(untouched)?;
            let base_sum = sha256(&base);
            let made = earlier.iter().find(|r| {
                r.seed == seed && r.untouched.as_ref().map_or(&r.sha256, |s| &s.sha256) == &base_sum
            });
            let mut row = Row {
                number,
                seed,
                attempt: export.map.attempt,
                commit: made.map_or_else(|| commit.to_owned(), |r| r.commit.clone()),
                map_hash: hex_hash(&export),
                file: file.clone(),
                sha256: sha256(&bytes),
                touched: None,
                decoration_seed: None,
                untouched: None,
            };
            if touched > 0 {
                let name = format!("{number:03}-seed-{seed}.untouched.{EXTENSION}");
                row.touched = Some(u32::try_from(touched).map_err(|e| e.to_string())?);
                row.decoration_seed = Some(hex_hash(untouched));
                row.untouched = Some(Stored {
                    file: name.clone(),
                    sha256: base_sum,
                });
                files.push((name, base));
            }
            files.push((file, bytes));
            rows.push(row);
        }
        std::fs::create_dir_all(dir).map_err(|e| io(dir, e))?;
        for (file, bytes) in &files {
            let path = dir.join(file);
            std::fs::write(&path, bytes).map_err(|e| io(&path, e))?;
        }
        for entry in std::fs::read_dir(dir).map_err(|e| io(dir, e))? {
            let path = entry.map_err(|e| io(dir, e))?.path();
            let stale = path.extension().is_some_and(|x| x == EXTENSION)
                && !files.iter().any(|(file, _)| path.ends_with(file));
            if stale {
                std::fs::remove_file(&path).map_err(|e| io(&path, e))?;
            }
        }
        let manifest = Manifest {
            format: FORMAT,
            maps: rows,
        };
        let mut text = serde_json::to_vec_pretty(&manifest).map_err(|e| e.to_string())?;
        text.push(b'\n');
        let path = dir.join(MANIFEST);
        std::fs::write(&path, text).map_err(|e| io(&path, e))
    }
}

/// The rows the folder's manifest holds now; none without a manifest. A manifest that cannot be read is an error, since
/// it may record touch-ups.
fn earlier_rows(dir: &Path) -> Result<Vec<Row>, String> {
    let path = dir.join(MANIFEST);
    let fail = |e: String| format!("{}: {e}", path.display());
    let text = match std::fs::read(&path) {
        Ok(text) => text,
        Err(e) if e.kind() == std::io::ErrorKind::NotFound => return Ok(Vec::new()),
        Err(e) => return Err(fail(e.to_string())),
    };
    let manifest: Manifest = serde_json::from_slice(&text).map_err(|e| fail(e.to_string()))?;
    if manifest.format != FORMAT {
        return Err(fail(format!("format {}", manifest.format)));
    }
    Ok(manifest.maps)
}

/// Refuses any file of `dir` that looks like a touch-up and is not exactly `<seed>.touch` of one of `seeds`: it would
/// never be replayed.
fn no_stray_touch_files(dir: &Path, seeds: &[i64]) -> Result<(), String> {
    let fail = |e: std::io::Error| format!("{}: {e}", dir.display());
    let entries = match std::fs::read_dir(dir) {
        Ok(entries) => entries,
        Err(e) if e.kind() == std::io::ErrorKind::NotFound => return Ok(()),
        Err(e) => return Err(fail(e)),
    };
    for entry in entries {
        let name = entry.map_err(fail)?.file_name();
        let name = name.to_string_lossy();
        if name.to_ascii_lowercase().ends_with(".touch")
            && !seeds.iter().any(|seed| *name == format!("{seed}.touch"))
        {
            return Err(format!(
                "{}: not `<seed>.touch` of a listed seed, so it would never be replayed",
                dir.join(&*name).display()
            ));
        }
    }
    Ok(())
}

/// `dir/<seed>.touch`, parsed, with its path; `None` when there is none.
fn touch_file(dir: &Path, seed: i64) -> Result<Option<(PathBuf, touch::TouchUp)>, String> {
    let path = dir.join(format!("{seed}.touch"));
    let fail = |e: String| format!("{}: {e}", path.display());
    let text = match std::fs::read_to_string(&path) {
        Ok(text) => text,
        Err(e) if e.kind() == std::io::ErrorKind::NotFound => return Ok(None),
        Err(e) => return Err(fail(e.to_string())),
    };
    let up = touch::TouchUp::parse(&text).map_err(fail)?;
    Ok(Some((path, up)))
}

/// SHA-256 of everything a saved file holds for `export`, anchors included (the map hash leaves them out): what ties
/// the map `map_atlas` pictured to the map it saves.
pub fn content_hash(export: &MapExport) -> Result<String, String> {
    Ok(sha256(&encode(export)?))
}

fn hex_hash(export: &MapExport) -> String {
    format!("{:08x}", export.legacy_map_hash_u32)
}

fn sha256(bytes: &[u8]) -> String {
    Sha256::digest(bytes)
        .iter()
        .map(|b| format!("{b:02x}"))
        .collect()
}

fn grids(export: &mut MapExport) -> [&mut Vec<u8>; 5] {
    let m = &mut export.map;
    [
        &mut m.tiles,
        &mut m.terrain,
        &mut m.region_grid,
        &mut m.territory_grid,
        &mut m.feature_grid,
    ]
}

fn encode(export: &MapExport) -> Result<Vec<u8>, String> {
    let mut rest = export.clone();
    let taken = grids(&mut rest).map(std::mem::take);
    let json = serde_json::to_vec(&rest).map_err(|e| e.to_string())?;
    let mut out = MAGIC.to_vec();
    let length = |out: &mut Vec<u8>, n: usize| -> Result<(), String> {
        let n = u32::try_from(n).map_err(|e| e.to_string())?;
        out.extend_from_slice(&n.to_le_bytes());
        Ok(())
    };
    length(&mut out, json.len())?;
    out.extend_from_slice(&json);
    for grid in taken {
        let mut runs: Vec<(u8, u16)> = Vec::new();
        for &v in &grid {
            match runs.last_mut() {
                Some((value, n)) if *value == v && *n < u16::MAX => *n += 1,
                _ => runs.push((v, 1)),
            }
        }
        length(&mut out, grid.len())?;
        length(&mut out, runs.len())?;
        for (v, n) in runs {
            out.push(v);
            out.extend_from_slice(&n.to_le_bytes());
        }
    }
    Ok(out)
}

fn take<'a>(rest: &mut &'a [u8], n: usize) -> Result<&'a [u8], String> {
    if rest.len() < n {
        return Err("the file is cut short".into());
    }
    let (head, tail) = rest.split_at(n);
    *rest = tail;
    Ok(head)
}

fn take_len(rest: &mut &[u8]) -> Result<usize, String> {
    let b = take(rest, 4)?;
    Ok(u32::from_le_bytes([b[0], b[1], b[2], b[3]]) as usize)
}

fn decode(bytes: &[u8]) -> Result<MapExport, String> {
    let mut rest = bytes;
    if take(&mut rest, 4)? != MAGIC {
        return Err("not a saved map file".into());
    }
    let n = take_len(&mut rest)?;
    let mut export: MapExport =
        serde_json::from_slice(take(&mut rest, n)?).map_err(|e| e.to_string())?;
    for grid in grids(&mut export) {
        let cells = take_len(&mut rest)?;
        let runs = take_len(&mut rest)?;
        if cells > MAX_GRID {
            return Err("a grid is too large".into());
        }
        grid.reserve_exact(cells);
        for _ in 0..runs {
            let run = take(&mut rest, 3)?;
            let n = usize::from(u16::from_le_bytes([run[1], run[2]]));
            if grid.len() + n > cells {
                return Err("a grid overruns its length".into());
            }
            grid.resize(grid.len() + n, run[0]);
        }
        if grid.len() != cells {
            return Err("a grid is cut short".into());
        }
    }
    if !rest.is_empty() {
        return Err("bytes after the last grid".into());
    }
    Ok(export)
}

/// The order maps are served in by one server process: every index once, shuffled, before any repeats.
pub struct Deck {
    order: Vec<usize>,
    next: usize,
    /// The index drawn last; `None` before the first draw, so every index can come first.
    last: Option<usize>,
    entropy: Box<dyn FnMut() -> u64 + Send>,
}

impl Deck {
    /// `len` is at least 1. `entropy` is the server's, never a match's secrets.
    pub fn new(len: usize, entropy: Box<dyn FnMut() -> u64 + Send>) -> Self {
        Self {
            order: (0..len).collect(),
            next: len,
            last: None,
            entropy,
        }
    }

    /// Below `n`, from the high bits of one entropy word.
    fn below(&mut self, n: usize) -> usize {
        ((u128::from((self.entropy)()) * n as u128) >> 64) as usize
    }

    /// The next index, below `len`.
    pub fn draw(&mut self) -> usize {
        let len = self.order.len();
        if self.next == len {
            for i in (1..len).rev() {
                let j = self.below(i + 1);
                self.order.swap(i, j);
            }
            if len > 1 && self.last == Some(self.order[0]) {
                let j = 1 + self.below(len - 1);
                self.order.swap(0, j);
            }
            self.next = 0;
        }
        let drawn = self.order[self.next];
        self.next += 1;
        self.last = Some(drawn);
        drawn
    }
}

/// The saved maps, loaded and admitted, and the order they are served in.
pub(super) struct Saved {
    maps: Vec<Ready>,
    deck: Mutex<Deck>,
}

struct Ready {
    assets: MapAssets,
    saved: SavedMap,
    seed: u32,
}

impl Ready {
    fn new(saved: SavedMap) -> Result<Self, String> {
        let fail = |e: String| format!("saved map {}: {e}", saved.file);
        Ok(Self {
            assets: saved.assets().map_err(fail)?,
            seed: u32::try_from(saved.export.map.seed).map_err(|e| fail(e.to_string()))?,
            saved,
        })
    }

    fn served(&self) -> Served {
        Served {
            seed: Some(self.seed),
            hash: Some(self.saved.export.legacy_map_hash_u32),
            configured: false,
        }
    }

    /// The map with `secrets`' board fitted on a copy.
    fn for_board(&self, secrets: Secrets) -> Result<MapAssets, String> {
        if !map_admission::needs_repair(&self.assets.arena, secrets)? {
            return Ok(self.assets.clone());
        }
        let repaired = map_admission::prepare(self.saved.export.clone(), secrets)?;
        admit_made(self.saved.dressed(repaired)?)
    }
}

impl Saved {
    pub(super) fn len(&self) -> usize {
        self.maps.len()
    }

    fn draw(&self) -> usize {
        // Poison-tolerant (rh-server AGENTS.md): a deck is valid after any panic in a draw.
        self.deck.lock().unwrap_or_else(|p| p.into_inner()).draw()
    }

    pub(super) fn take(&self) -> (MapAssets, Served) {
        let map = &self.maps[self.draw()];
        (map.assets.clone(), map.served())
    }

    /// The first of up to `BOARD_TRIES` different maps that takes `secrets`' board. Nothing is generated.
    pub(super) fn take_for_board(&self, secrets: Secrets) -> Result<(MapAssets, Served), String> {
        let tries = self.maps.len().min(BOARD_TRIES);
        let mut tried = Vec::with_capacity(tries);
        let mut last = String::new();
        while tried.len() < tries {
            let i = self.draw();
            if tried.contains(&i) {
                continue;
            }
            tried.push(i);
            let map = &self.maps[i];
            match map.for_board(secrets) {
                Ok(assets) => return Ok((assets, map.served())),
                Err(e) => last = e,
            }
        }
        Err(format!(
            "none of {tries} saved maps takes the quest board; the last: {last}"
        ))
    }
}

/// 64 bits of server entropy for the deck.
pub(super) fn fresh_entropy() -> u64 {
    (u64::from(fresh_seed()) << 33) ^ u64::from(fresh_seed())
}

impl MapPool {
    /// A pool that serves only `atlas`'s maps, in [`Deck`] order. It never runs the generator.
    pub fn start_atlas(
        atlas: Atlas,
        entropy: Box<dyn FnMut() -> u64 + Send>,
    ) -> Result<Self, String> {
        let len = atlas.maps.len();
        if len == 0 {
            return Err("no saved natural maps".into());
        }
        let threads = thread::available_parallelism()
            .map_or(1, usize::from)
            .min(LOAD_THREADS);
        let chunk = len.div_ceil(threads);
        let mut rest = atlas.maps.into_iter();
        let maps = thread::scope(|scope| {
            let mut workers = Vec::new();
            loop {
                let part: Vec<_> = rest.by_ref().take(chunk).collect();
                if part.is_empty() {
                    break;
                }
                workers.push(scope.spawn(move || {
                    part.into_iter()
                        .map(Ready::new)
                        .collect::<Result<Vec<_>, _>>()
                }));
            }
            let mut maps = Vec::with_capacity(len);
            for worker in workers {
                maps.extend(
                    worker
                        .join()
                        .map_err(|_| "loading a saved map panicked")??,
                );
            }
            Ok::<_, String>(maps)
        })?;
        // `target` 0: no worker. `configured` is never served, since every take goes to the saved maps first.
        let mut pool = Self::with(
            maps[0].assets.clone(),
            Arc::new(NaturalMaker),
            Box::new(fresh_seed),
            MapPoolOptions {
                target: 0,
                ..MapPoolOptions::default()
            },
        );
        pool.saved = Some(Saved {
            deck: Mutex::new(Deck::new(len, entropy)),
            maps,
        });
        Ok(pool)
    }

    /// How many saved maps this pool serves; `None` when it generates.
    pub fn saved_maps(&self) -> Option<usize> {
        self.saved.as_ref().map(Saved::len)
    }
}
