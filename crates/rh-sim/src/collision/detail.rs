//! Per-cell detail shapes (WALL-01, test-only): a validated, bounded table of template rows over a `TileMap`, and the
//! point rule that reads it. A cell without a row keeps its whole base tile. See `docs/backlog/packets/WALL-01.md`.
//!
//! The template numbers (12, 20, the bevel bound) are literals here, awaiting registration by the promotion packet.
use crate::{
    constants::TILE,
    map::{world_to_tile, TileMap, TILE_FLOOR, TILE_LOW, TILE_WALL},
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

impl Template {
    fn from_id(id: u8) -> Option<Self> {
        Some(match id {
            1 => Self::HorizontalRail,
            2 => Self::VerticalRail,
            3 => Self::BevelNw,
            4 => Self::BevelNe,
            5 => Self::BevelSe,
            6 => Self::BevelSw,
            7 => Self::Post,
            _ => return None,
        })
    }

    /// (base tile class the cell must have, terrain code it must carry).
    fn required(self) -> (u8, u8) {
        match self {
            Self::HorizontalRail | Self::VerticalRail => (TILE_LOW, 2),
            Self::Post => (TILE_FLOOR, 0),
            _ => (TILE_WALL, 0),
        }
    }

    /// The class the shape blocks with.
    fn blocks_as(self) -> u8 {
        match self {
            Self::HorizontalRail | Self::VerticalRail | Self::Post => TILE_LOW,
            _ => TILE_WALL,
        }
    }

    /// Closed region, local coordinates in [0,32] x [0,32].
    fn contains(self, x: f64, y: f64) -> bool {
        match self {
            Self::HorizontalRail => (12.0..=20.0).contains(&y),
            Self::VerticalRail => (12.0..=20.0).contains(&x),
            Self::BevelNw => x + y >= 12.0,
            Self::BevelNe => (TILE - x) + y >= 12.0,
            Self::BevelSe => (TILE - x) + (TILE - y) >= 12.0,
            Self::BevelSw => x + (TILE - y) >= 12.0,
            Self::Post => (12.0..=20.0).contains(&x) && (12.0..=20.0).contains(&y),
        }
    }
}

impl DetailSet {
    /// Structural admission of untrusted rows `(cell index, template id)`; refuses template 7.
    pub(crate) fn checked(map: &TileMap, rows: &[(u32, u8)]) -> Result<Self, DetailError> {
        Self::admit(map, rows, false)
    }

    /// `checked` that also admits the experimental post (template 7). Tests only.
    pub(crate) fn checked_experimental(
        map: &TileMap,
        rows: &[(u32, u8)],
    ) -> Result<Self, DetailError> {
        Self::admit(map, rows, true)
    }

    fn admit(map: &TileMap, rows: &[(u32, u8)], experimental: bool) -> Result<Self, DetailError> {
        let (w, h) = (u64::from(map.w), u64::from(map.h));
        if rows.len() as u64 > w * h {
            return Err(DetailError::TooManyRows { count: rows.len() });
        }
        let mut out: Vec<(u32, Template)> = Vec::with_capacity(rows.len());
        for (row, &(cell, id)) in rows.iter().enumerate() {
            let template = Template::from_id(id).ok_or(DetailError::UnknownTemplate { row })?;
            if template == Template::Post && !experimental {
                return Err(DetailError::Experimental { row });
            }
            if u64::from(cell) >= w * h {
                return Err(DetailError::OutOfRange { row });
            }
            let (cx, cy) = (u64::from(cell) % w, u64::from(cell) / w);
            if cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1 {
                return Err(DetailError::Perimeter { row });
            }
            let (class, terrain) = template.required();
            if map.tiles[cell as usize] != class {
                return Err(DetailError::WrongClass { row });
            }
            let code = map.layers().map_or(0, |layers| {
                layers
                    .data()
                    .terrain
                    .get(cell as usize)
                    .copied()
                    .unwrap_or(0)
            });
            if code != terrain {
                return Err(DetailError::WrongTerrain { row });
            }
            if let Some(&(prev, _)) = out.last() {
                if cell == prev {
                    return Err(DetailError::Duplicate { row });
                }
                if cell < prev {
                    return Err(DetailError::Descending { row });
                }
            }
            out.push((cell, template));
        }
        Ok(Self { rows: out })
    }

    /// The template admitted on `cell`, if any.
    pub(crate) fn shape_at(&self, cell: u32) -> Option<Template> {
        self.rows
            .binary_search_by_key(&cell, |&(at, _)| at)
            .ok()
            .map(|i| self.rows[i].1)
    }
}

/// Is world point `p` blocked for `mask`? Out of bounds is blocked for every mask, as `TileMap::blocked`.
pub(crate) fn point_blocked(map: &TileMap, details: &DetailSet, p: Vec2, mask: u8) -> bool {
    let (tx, ty) = (world_to_tile(p.x), world_to_tile(p.y));
    if map.tile(tx, ty).is_some() {
        let cell = (ty as u64) * u64::from(map.w) + tx as u64;
        if let Some(template) = u32::try_from(cell).ok().and_then(|c| details.shape_at(c)) {
            let (lx, ly) = (p.x - tx as f64 * TILE, p.y - ty as f64 * TILE);
            return template.contains(lx, ly) && template.blocks_as() & mask != 0;
        }
    }
    map.blocked(tx, ty, mask)
}

/// A ray's first contact with a blocking solid (WALL-02a; `docs/backlog/packets/WALL-02a.md` section 6).
#[derive(Clone, Copy, Debug, PartialEq)]
pub(crate) struct RayContact {
    /// Segment parameter in [0, 1]: the contact point is `a + t * (b - a)`.
    pub(crate) t: f64,
    /// The owner cell (`row * w + column`); `None` for a cell outside the map.
    pub(crate) cell: Option<u32>,
    /// The face the segment enters through at `t`; `None` when the start already lies in the solid and the segment
    /// does not enter it through a face at `t = 0`.
    pub(crate) feature: Option<Feature>,
}

/// One half-plane of a solid: its index in the solid's fixed face order and its outward unit normal.
#[derive(Clone, Copy, Debug, PartialEq)]
pub(crate) struct Feature {
    pub(crate) index: u8,
    pub(crate) normal: Vec2,
}

/// A query coordinate was NaN or infinite.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(crate) struct NonFinite;

/// The first contact of the closed segment `a -> b` with a solid that blocks `mask`.
///
/// STUB (WALL-02a): whole tiles only through the legacy `raycast`, ignoring `details`; no cell, no feature.
pub(crate) fn first_ray_hit(
    map: &TileMap,
    _details: &DetailSet,
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Result<Option<RayContact>, NonFinite> {
    let hit = crate::geometry::raycast(map, a.x, a.y, b.x, b.y, mask);
    if !hit.hit {
        return Ok(None);
    }
    let (dx, dy) = (b.x - a.x, b.y - a.y);
    let len = crate::math::sqrt(dx * dx + dy * dy);
    let t = if len > 0.0 { hit.dist / len } else { 0.0 };
    Ok(Some(RayContact {
        t,
        cell: None,
        feature: None,
    }))
}
