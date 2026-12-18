//! Fine detail rows (WALL-02e, test-only): up to four convex parts per cell, each the cell square cut by integer
//! half-planes of any direction, and their admission door. See `docs/backlog/packets/WALL-02e.md`.
use super::DetailSet;
use crate::TileMap;

/// One untrusted fine row: a cell, the class its parts block with, and per part its cuts `(nx, ny, c)`, each the
/// closed half-plane `nx * x + ny * y <= c` in local cell units (32 per cell, x east, y south).
// STUB (WALL-02e): the implementer reads every field and removes this allow.
#[allow(dead_code)]
#[derive(Clone, Debug, PartialEq, Eq)]
pub(crate) struct FineRow {
    pub(crate) cell: u32,
    pub(crate) blocks_as: u8,
    pub(crate) parts: Vec<Vec<(i32, i32, i32)>>,
}

/// Why a fine row list was refused. `row` is the position of the refused row in the input slice, `part` and `cut`
/// positions inside it.
// STUB (WALL-02e): the implementer constructs every variant and removes this allow.
#[allow(dead_code)]
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(crate) enum FineError {
    TooManyRows { count: usize },
    OutOfRange { row: usize },
    Perimeter { row: usize },
    Class { row: usize },
    PartCount { row: usize },
    CutCount { row: usize, part: usize },
    Coefficient { row: usize, part: usize, cut: usize },
    EmptyPart { row: usize, part: usize },
    Duplicate { row: usize },
    Descending { row: usize },
}

impl DetailSet {
    /// Structural admission of untrusted fine rows. Tests only.
    // STUB (WALL-02e): admits nothing; the queries ignore fine rows. The implementer removes this allow.
    #[allow(dead_code)]
    pub(crate) fn checked_fine(map: &TileMap, rows: &[FineRow]) -> Result<Self, FineError> {
        let _ = (map, rows);
        Ok(Self { rows: Vec::new() })
    }
}
