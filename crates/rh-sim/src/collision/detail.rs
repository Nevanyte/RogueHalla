//! Per-cell detail shapes (WALL-01, test-only): a validated, bounded table of template rows over a `TileMap`, and the
//! point rule that reads it. A cell without a row keeps its whole base tile. See `docs/backlog/packets/WALL-01.md`.
//!
//! STUB: admits every row list, names no shape, and answers every point as its whole base tile. The implementer
//! replaces the bodies below.
use crate::{
    map::{world_to_tile, TileMap},
    Vec2,
};

/// Dictionary version 1 (WALL-01 section 6). Local coordinates are closed [0,32] x [0,32], x east, y south.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
#[repr(u8)]
pub(crate) enum Template {
    /// LOW, terrain 2: keeps 12 <= y <= 20.
    HorizontalRail = 1,
    /// LOW, terrain 2: keeps 12 <= x <= 20.
    VerticalRail = 2,
    /// WALL, terrain 0: keeps x + y >= 12.
    BevelNw = 3,
    /// WALL, terrain 0: keeps (32 - x) + y >= 12.
    BevelNe = 4,
    /// WALL, terrain 0: keeps (32 - x) + (32 - y) >= 12.
    BevelSe = 5,
    /// WALL, terrain 0: keeps x + (32 - y) >= 12.
    BevelSw = 6,
    /// Test only, FLOOR, terrain 0, blocks as LOW: keeps [12,20] on both axes.
    Post = 7,
}

/// Why a row list was refused. `row` is the position of the refused row in the input slice.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(crate) enum DetailError {
    TooManyRows { count: usize },
    UnknownTemplate { row: usize },
    Experimental { row: usize },
    OutOfRange { row: usize },
    Perimeter { row: usize },
    WrongClass { row: usize },
    WrongTerrain { row: usize },
    Duplicate { row: usize },
    Descending { row: usize },
}

/// Admitted detail rows, sorted by cell, unique, at most one per cell of the map they were checked against.
#[derive(Clone, Debug, PartialEq, Eq)]
pub(crate) struct DetailSet {
    rows: Vec<(u32, Template)>,
}

impl DetailSet {
    /// Structural admission of untrusted rows `(cell index, template id)`; refuses template 7.
    pub(crate) fn checked(map: &TileMap, rows: &[(u32, u8)]) -> Result<Self, DetailError> {
        // STUB: refuses nothing and keeps nothing.
        let cells = map.tiles.len();
        Ok(Self {
            rows: Vec::with_capacity(rows.len().min(cells)),
        })
    }

    /// `checked` that also admits the experimental post (template 7). Tests only.
    pub(crate) fn checked_experimental(
        map: &TileMap,
        rows: &[(u32, u8)],
    ) -> Result<Self, DetailError> {
        // STUB: same as `checked`.
        Self::checked(map, rows)
    }

    /// The template admitted on `cell`, if any.
    pub(crate) fn shape_at(&self, cell: u32) -> Option<Template> {
        self.rows
            .iter()
            .find(|&&(at, _)| at == cell)
            .map(|&(_, template)| template)
    }
}

/// Is world point `p` blocked for `mask`? Out of bounds is blocked for every mask, as `TileMap::blocked`.
pub(crate) fn point_blocked(map: &TileMap, details: &DetailSet, p: Vec2, mask: u8) -> bool {
    let (tx, ty) = (world_to_tile(p.x), world_to_tile(p.y));
    // STUB: every cell answers as its whole base tile, detail or not.
    debug_assert!(details.rows.len() <= map.tiles.len());
    map.blocked(tx, ty, mask)
}
