//! Per-cell detail shapes (WALL-01, test-only): a validated, bounded table of template rows over a `TileMap`, and the
//! point rule that reads it. A cell without a row keeps its whole base tile. See `docs/backlog/packets/WALL-01.md`.
//!
//! The template numbers (12, 20, the bevel bound) are literals here, awaiting registration by the promotion packet.
use crate::{
    constants::TILE,
    map::{world_to_tile, TileMap, TILE_FLOOR, TILE_LOW, TILE_WALL},
    Vec2,
};

// WALL-02e: fine rows (several convex parts of any edge direction per cell) and their admission.
mod fine;
pub(crate) use fine::{FineError, FineRow};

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
    /// Fine cells (WALL-02e), sorted by cell; a fine cell has no template.
    fine: Vec<fine::FineCell>,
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
        Ok(Self {
            rows: out,
            fine: Vec::new(),
        })
    }

    fn fine_at(&self, cell: u32) -> Option<&fine::FineCell> {
        self.fine
            .binary_search_by_key(&cell, |f| f.cell)
            .ok()
            .map(|i| &self.fine[i])
    }

    /// The template admitted on `cell`, if any.
    pub(crate) fn shape_at(&self, cell: u32) -> Option<Template> {
        self.rows
            .binary_search_by_key(&cell, |&(at, _)| at)
            .ok()
            .map(|i| self.rows[i].1)
    }
}

/// One closed half-plane `nx * x + ny * y <= c` of a solid, in local cell coordinates, with small integer data.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
struct Face {
    nx: i32,
    ny: i32,
    c: i32,
}

/// The solid of a cell: its faces in the fixed order (square sides west, north, east, south, then the template's cuts).
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
struct Solid {
    faces: [Face; 8],
    len: usize,
    /// A fine part's exact extreme vertex coordinates (xmin, ymin, xmax, ymax) as (numerator, denominator); `None` for
    /// templates and whole squares, whose faces already are their tight axis sides.
    ext: Option<[(i64, i64); 4]>,
}

/// The solids of one cell: one for a template, a whole square or an outside cell, up to four for a fine cell.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
struct Parts {
    solids: [Solid; 4],
    len: usize,
}

impl Parts {
    fn one(solid: Solid) -> Self {
        Self {
            solids: [solid; 4],
            len: 1,
        }
    }

    fn solids(&self) -> &[Solid] {
        &self.solids[..self.len]
    }
}

impl Solid {
    fn new(cuts: &[Face]) -> Self {
        let f = |nx: i32, ny: i32, c: i32| Face { nx, ny, c };
        let mut faces = [f(0, 0, 0); 8];
        faces[0] = f(-1, 0, 0);
        faces[1] = f(0, -1, 0);
        faces[2] = f(1, 0, 32);
        faces[3] = f(0, 1, 32);
        for (i, cut) in cuts.iter().enumerate() {
            faces[4 + i] = *cut;
        }
        Self {
            faces,
            len: 4 + cuts.len(),
            ext: None,
        }
    }

    fn of(template: Option<Template>) -> Self {
        let f = |nx: i32, ny: i32, c: i32| Face { nx, ny, c };
        match template {
            None => Self::new(&[]),
            Some(Template::HorizontalRail) => Self::new(&[f(0, -1, -12), f(0, 1, 20)]),
            Some(Template::VerticalRail) => Self::new(&[f(-1, 0, -12), f(1, 0, 20)]),
            Some(Template::BevelNw) => Self::new(&[f(-1, -1, -12)]),
            Some(Template::BevelNe) => Self::new(&[f(1, -1, 20)]),
            Some(Template::BevelSe) => Self::new(&[f(1, 1, 52)]),
            Some(Template::BevelSw) => Self::new(&[f(-1, 1, 20)]),
            Some(Template::Post) => {
                Self::new(&[f(-1, 0, -12), f(0, -1, -12), f(1, 0, 20), f(0, 1, 20)])
            }
        }
    }

    /// The support sides' offsets (xmin, ymin, xmax, ymax) of a fine part, each converted by one division.
    fn support_faces(&self) -> Option<[f64; 4]> {
        self.ext.map(|e| {
            let d = |(n, q): (i64, i64)| n as f64 / q as f64;
            [d(e[0]), d(e[1]), d(e[2]), d(e[3])]
        })
    }

    fn faces(&self) -> &[Face] {
        &self.faces[..self.len]
    }

    fn contains(&self, x: f64, y: f64) -> bool {
        self.faces()
            .iter()
            .all(|f| f64::from(f.nx) * x + f64::from(f.ny) * y <= f64::from(f.c))
    }
}

impl Face {
    fn normal(&self) -> Vec2 {
        let (nx, ny) = (self.nx, self.ny);
        if nx == 0 || ny == 0 {
            Vec2 {
                x: f64::from(nx.signum()),
                y: f64::from(ny.signum()),
            }
        } else if nx.abs() == ny.abs() {
            let s = std::f64::consts::FRAC_1_SQRT_2;
            Vec2 {
                x: f64::from(nx.signum()) * s,
                y: f64::from(ny.signum()) * s,
            }
        } else {
            let l =
                crate::math::sqrt(f64::from(nx) * f64::from(nx) + f64::from(ny) * f64::from(ny));
            Vec2 {
                x: f64::from(nx) / l,
                y: f64::from(ny) / l,
            }
        }
    }
}

/// The solids of cell `(tx, ty)` for `mask`, or `None` when it does not block. Out of bounds blocks every mask.
fn cell_at(map: &TileMap, details: &DetailSet, tx: i64, ty: i64, mask: u8) -> Option<Parts> {
    if map.tile(tx, ty).is_none() {
        return Some(Parts::one(Solid::of(None)));
    }
    let cell = (ty as u64) * u64::from(map.w) + tx as u64;
    let cell = u32::try_from(cell).ok();
    if let Some(template) = cell.and_then(|c| details.shape_at(c)) {
        return (template.blocks_as() & mask != 0).then(|| Parts::one(Solid::of(Some(template))));
    }
    if let Some(fine) = cell.and_then(|c| details.fine_at(c)) {
        return (fine.blocks_as & mask != 0).then_some(fine.parts);
    }
    map.blocked(tx, ty, mask)
        .then(|| Parts::one(Solid::of(None)))
}

/// Is world point `p` blocked for `mask`? Out of bounds is blocked for every mask, as `TileMap::blocked`.
pub(crate) fn point_blocked(map: &TileMap, details: &DetailSet, p: Vec2, mask: u8) -> bool {
    let (tx, ty) = (world_to_tile(p.x), world_to_tile(p.y));
    match cell_at(map, details, tx, ty, mask) {
        None => false,
        Some(parts) => parts
            .solids()
            .iter()
            .any(|s| s.contains(p.x - tx as f64 * TILE, p.y - ty as f64 * TILE)),
    }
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
    /// The part of the owner cell's solid (its position in a fine row); 0 for templates, whole squares and outside
    /// cells.
    pub(crate) part: u8,
}

/// A query coordinate was NaN or infinite.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(crate) struct NonFinite;

/// The first contact of the closed segment `a -> b` with a solid that blocks `mask`.
///
/// The cells visited are those of the legacy `raycast` traversal; inside a visited cell the solid is closed and clipped
/// by Cyrus-Beck against its integer half-planes. Ties go to the smallest `(t, cell, face index)`.
pub(crate) fn first_ray_hit(
    map: &TileMap,
    details: &DetailSet,
    a: Vec2,
    b: Vec2,
    mask: u8,
) -> Result<Option<RayContact>, NonFinite> {
    if !(a.x.is_finite() && a.y.is_finite() && b.x.is_finite() && b.y.is_finite()) {
        return Err(NonFinite);
    }
    let (dx, dy) = (b.x - a.x, b.y - a.y);
    let mut best: Option<(RayContact, u8)> = None;
    let consider = |tx: i64, ty: i64, best: &mut Option<(RayContact, u8)>| {
        let Some(parts) = cell_at(map, details, tx, ty, mask) else {
            return;
        };
        let cell = map
            .tile(tx, ty)
            .map(|_| ((ty as u64) * u64::from(map.w) + tx as u64) as u32);
        let (lx, ly) = (a.x - tx as f64 * TILE, a.y - ty as f64 * TILE);
        for (part, solid) in parts.solids().iter().enumerate() {
            if let Some(c) = clip(solid, lx, ly, dx, dy, cell, part as u8) {
                if best.is_none_or(|cur| contact_key_less(&c, part as u8, &cur.0, cur.1)) {
                    *best = Some((c, part as u8));
                }
            }
        }
    };

    let mut tx = crate::math::floor_i64(a.x / TILE);
    let mut ty = crate::math::floor_i64(a.y / TILE);
    consider(tx, ty, &mut best);
    if map.tile(tx, ty).is_none() {
        // An out-of-bounds start is a contact at the origin; the face is only known when the clip found one.
        return Ok(Some(match best {
            Some((c, _)) if c.t == 0.0 => c,
            _ => RayContact {
                t: 0.0,
                cell: None,
                feature: None,
            },
        }));
    }
    if matches!(best, Some((c, _)) if c.cell.is_none()) {
        return Ok(best.map(|b| b.0));
    }
    let len = crate::math::sqrt(dx * dx + dy * dy);
    if len == 0.0 {
        return Ok(best.map(|b| b.0));
    }
    let step_x: i64 = if dx > 0.0 {
        1
    } else if dx < 0.0 {
        -1
    } else {
        0
    };
    let step_y: i64 = if dy > 0.0 {
        1
    } else if dy < 0.0 {
        -1
    } else {
        0
    };
    let edge = |t: i64, step: i64| t.saturating_add(i64::from(step > 0)) as f64 * TILE;
    let mut t_max_x = if step_x == 0 {
        f64::INFINITY
    } else {
        (edge(tx, step_x) - a.x) / dx
    };
    let mut t_max_y = if step_y == 0 {
        f64::INFINITY
    } else {
        (edge(ty, step_y) - a.y) / dy
    };
    // Backstop: the walk leaves the map within w + h crossings, and an out-of-bounds visit ends it below.
    let mut budget = 2 * (u64::from(map.w) + u64::from(map.h)) + 16;
    loop {
        let t = if t_max_x < t_max_y { t_max_x } else { t_max_y };
        if t > 1.0 || budget == 0 {
            break;
        }
        if matches!(best, Some((c, _)) if t > c.t) {
            break;
        }
        budget -= 1;
        let cross_x = t_max_x <= t;
        let cross_y = t_max_y <= t;
        if cross_x && cross_y {
            consider(tx.saturating_add(step_x), ty, &mut best);
            consider(tx, ty.saturating_add(step_y), &mut best);
        }
        if cross_x {
            tx = tx.saturating_add(step_x);
            t_max_x = (edge(tx, step_x) - a.x) / dx;
        }
        if cross_y {
            ty = ty.saturating_add(step_y);
            t_max_y = (edge(ty, step_y) - a.y) / dy;
        }
        consider(tx, ty, &mut best);
        if matches!(best, Some((c, _)) if c.cell.is_none()) {
            break;
        }
    }
    Ok(best.map(|b| b.0))
}

/// `(t, cell, part, face index)` order, with an out-of-bounds cell before every in-map cell and a missing face before
/// any face.
fn contact_key_less(x: &RayContact, px: u8, y: &RayContact, py: u8) -> bool {
    let fx = x.feature.map(|f| f.index);
    let fy = y.feature.map(|f| f.index);
    (x.t, x.cell, px, fx).partial_cmp(&(y.t, y.cell, py, fy)) == Some(std::cmp::Ordering::Less)
}

/// Cyrus-Beck clip of the segment (start `(ax, ay)` local, direction `(dx, dy)`, parameter [0, 1]) against a solid.
fn clip(
    solid: &Solid,
    ax: f64,
    ay: f64,
    dx: f64,
    dy: f64,
    cell: Option<u32>,
    part: u8,
) -> Option<RayContact> {
    let mut lo = f64::NEG_INFINITY;
    let mut hi = 1.0_f64;
    let mut feature: Option<usize> = None;
    for (i, f) in solid.faces().iter().enumerate() {
        let (nx, ny) = (f64::from(f.nx), f64::from(f.ny));
        let den = nx * dx + ny * dy;
        let num = f64::from(f.c) - (nx * ax + ny * ay);
        if den == 0.0 {
            if num < 0.0 {
                return None;
            }
        } else if den < 0.0 {
            let entry = num / den;
            if entry > lo {
                lo = entry;
                feature = Some(i);
            }
        } else {
            let exit = num / den;
            if exit < hi {
                hi = exit;
            }
        }
    }
    let t = if lo > 0.0 { lo } else { 0.0 };
    if t.is_nan() || t > hi {
        return None;
    }
    let feature = if lo >= 0.0 {
        feature.map(|i| Feature {
            index: i as u8,
            normal: solid.faces()[i].normal(),
            part,
        })
    } else {
        None
    };
    Some(RayContact {
        t: t + 0.0,
        cell,
        feature,
    })
}

// ---- WALL-02b: axis-aligned box bodies (`docs/backlog/packets/WALL-02b.md` section 6) ----

/// Why a body query was refused.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(crate) enum BodyError {
    /// A coordinate or a half-extent was NaN or infinite.
    NonFinite,
    /// A half-extent was zero or negative: a body has a positive size.
    Extent,
}

/// What a box meets when its centre moves from `a` to `b`.
#[derive(Clone, Copy, Debug, PartialEq)]
pub(crate) enum BodyContact {
    /// The box's interior meets no blocking solid's interior over the whole move; touching and sliding are free.
    Free,
    /// The earliest `t` in [0, 1) at which the box's interior enters a blocking solid's interior, the owner cell
    /// (`None` outside the map) and the face of that solid's expanded hull entered at `t`.
    Entering {
        t: f64,
        cell: Option<u32>,
        feature: Feature,
    },
    /// The box at `a` already overlaps a blocking solid's interior; `cell` is the least such owner (`None` first).
    Penetrating { cell: Option<u32> },
}

/// Does the box of half-extents (`hx`, `hy`) centred at `p` overlap the interior of no solid that blocks `mask`?
pub(crate) fn box_clear(
    map: &TileMap,
    details: &DetailSet,
    p: Vec2,
    hx: f64,
    hy: f64,
    mask: u8,
) -> Result<bool, BodyError> {
    Ok(first_contact(map, details, p, p, hx, hy, mask)? == BodyContact::Free)
}

/// The first contact of the box of half-extents (`hx`, `hy`) whose centre moves from `a` to `b`.
///
/// The centre segment is clipped (Cyrus-Beck, strict) against the expanded hull of every blocking solid whose cell
/// meets the swept box; the ring of outside cells is included, and a start reaching outside the map is penetration.
pub(crate) fn first_contact(
    map: &TileMap,
    details: &DetailSet,
    a: Vec2,
    b: Vec2,
    hx: f64,
    hy: f64,
    mask: u8,
) -> Result<BodyContact, BodyError> {
    contact_along(
        map,
        details,
        a,
        b,
        b.x - a.x,
        b.y - a.y,
        hx,
        hy,
        mask,
        false,
    )
}

/// `first_contact` for a start `a` and an explicit displacement `(dx, dy)`; `b` only bounds the cells to visit.
/// `strict` turns the near-parallel tolerance off (only `slide_box` redoing a free first leg whose end is not clear).
#[allow(clippy::too_many_arguments)]
fn contact_along(
    map: &TileMap,
    details: &DetailSet,
    a: Vec2,
    b: Vec2,
    dx: f64,
    dy: f64,
    hx: f64,
    hy: f64,
    mask: u8,
    strict: bool,
) -> Result<BodyContact, BodyError> {
    if !(a.x.is_finite()
        && a.y.is_finite()
        && b.x.is_finite()
        && b.y.is_finite()
        && hx.is_finite()
        && hy.is_finite())
    {
        return Err(BodyError::NonFinite);
    }
    if hx <= 0.0 || hy <= 0.0 {
        return Err(BodyError::Extent);
    }
    let (w, h) = (i64::from(map.w), i64::from(map.h));
    if a.x - hx < 0.0 || a.x + hx > w as f64 * TILE || a.y - hy < 0.0 || a.y + hy > h as f64 * TILE
    {
        return Ok(BodyContact::Penetrating { cell: None });
    }
    let range = |lo: f64, hi: f64, n: i64| {
        let first = (lo / TILE).ceil() - 1.0;
        let last = (hi / TILE).floor();
        let clamp = |v: f64| v.max(-1.0).min(n as f64) as i64;
        (clamp(first), clamp(last))
    };
    let (x0, x1) = range(a.x.min(b.x) - hx, a.x.max(b.x) + hx, w);
    let (y0, y1) = range(a.y.min(b.y) - hy, a.y.max(b.y) + hy, h);

    let mut penetrated: Option<Option<u32>> = None;
    let mut best: Option<(f64, Option<u32>, u8, usize, Vec2)> = None;
    for ty in y0..=y1 {
        for tx in x0..=x1 {
            let Some(parts) = cell_at(map, details, tx, ty, mask) else {
                continue;
            };
            let cell = map
                .tile(tx, ty)
                .map(|_| ((ty as u64) * u64::from(map.w) + tx as u64) as u32);
            let (lx, ly) = (a.x - tx as f64 * TILE, a.y - ty as f64 * TILE);
            for (part, solid) in parts.solids().iter().enumerate() {
                let mut inside = true;
                let mut excluded = false;
                let mut lo = f64::NEG_INFINITY;
                let mut hi = f64::INFINITY;
                let mut face = 0usize;
                let mut normal = Vec2 { x: 0.0, y: 0.0 };
                // The solid's faces, then (fine parts) the four support sides 16-19 of its extreme vertices.
                let support = solid.support_faces();
                let count = solid.faces().len() + if support.is_some() { 4 } else { 0 };
                for i in 0..count {
                    let (nx, ny, c, index, n) = if let Some(f) = solid.faces().get(i) {
                        (
                            f64::from(f.nx),
                            f64::from(f.ny),
                            f64::from(f.c),
                            i,
                            f.normal(),
                        )
                    } else {
                        let k = i - solid.faces().len();
                        let s = support.map_or([0.0; 4], |s| s);
                        let (ax, ay) = [(-1.0, 0.0), (0.0, -1.0), (1.0, 0.0), (0.0, 1.0)][k];
                        let c = if k < 2 { -s[k] } else { s[k] };
                        (ax, ay, c, 16 + k, Vec2 { x: ax, y: ay })
                    };
                    let num = c + (hx * nx.abs() + hy * ny.abs()) - (nx * lx + ny * ly);
                    let den = nx * dx + ny * dy;
                    // A face that is not an axis (a general or 45 degree face) is parallel to the move when the dot
                    // product is only the rounding left by a projection onto it. This applies to first legs too;
                    // `strict` (slide_box redoing a free first leg whose end is not clear) bypasses it.
                    let general = nx != 0.0 && ny != 0.0;
                    let parallel = den == 0.0
                        || general
                            && !strict
                            && den.abs()
                                <= 1e-12
                                    * crate::math::sqrt(nx * nx + ny * ny)
                                    * (dx.abs() + dy.abs());
                    if num.is_nan() || num <= 0.0 {
                        inside = false;
                    }
                    if parallel {
                        if num <= 0.0 {
                            excluded = true;
                        }
                    } else if den < 0.0 {
                        let entry = num / den;
                        if entry > lo {
                            lo = entry;
                            face = index;
                            normal = n;
                        }
                    } else {
                        let exit = num / den;
                        if exit < hi {
                            hi = exit;
                        }
                    }
                }
                if inside {
                    if penetrated.is_none_or(|cur| cell < cur) {
                        penetrated = Some(cell);
                    }
                    continue;
                }
                if excluded || !(lo >= 0.0 && lo < hi && lo < 1.0) {
                    continue;
                }
                let key = (lo + 0.0, cell, part as u8, face);
                let better = best.is_none_or(|cur| {
                    key.partial_cmp(&(cur.0, cur.1, cur.2, cur.3)) == Some(std::cmp::Ordering::Less)
                });
                if better {
                    best = Some((key.0, key.1, key.2, key.3, normal));
                }
            }
        }
    }
    if let Some(cell) = penetrated {
        return Ok(BodyContact::Penetrating { cell });
    }
    let Some((t, cell, part, face, normal)) = best else {
        return Ok(BodyContact::Free);
    };
    Ok(BodyContact::Entering {
        t,
        cell,
        feature: Feature {
            index: face as u8,
            normal,
            part,
        },
    })
}

// ---- WALL-02c: disc bodies (`docs/backlog/packets/WALL-02c.md` section 6) ----

/// One edge of a solid's polygon in world coordinates: the face it lies on, its integer normal, its tangent
/// `(-ny, nx)` (clockwise on screen: it points from `start` to `end`) and its offset-line constant.
#[derive(Clone, Copy)]
struct DiscEdge {
    face: usize,
    n: (f64, f64),
    t: (f64, f64),
    c: f64,
    unit: f64,
    start: (f64, f64),
    end: (f64, f64),
}

/// The polygon of `solid` placed at world offset `(ox, oy)`: each face's line clipped by the other faces; faces that
/// bound nothing give no edge.
fn disc_edges(solid: &Solid, ox: f64, oy: f64) -> ([Option<DiscEdge>; 8], usize) {
    let mut out = [None; 8];
    let faces = solid.faces();
    for (k, f) in faces.iter().enumerate() {
        let (nx, ny) = (f64::from(f.nx), f64::from(f.ny));
        let m = nx * nx + ny * ny;
        let (tx, ty) = (-ny, nx);
        let (px, py) = (f64::from(f.c) * nx / m, f64::from(f.c) * ny / m);
        let mut lo = f64::NEG_INFINITY;
        let mut hi = f64::INFINITY;
        let mut empty = false;
        for (j, g) in faces.iter().enumerate() {
            if j == k {
                continue;
            }
            let (gx, gy) = (f64::from(g.nx), f64::from(g.ny));
            let den = gx * tx + gy * ty;
            let num = f64::from(g.c) - (gx * px + gy * py);
            if den == 0.0 {
                if num < 0.0 {
                    empty = true;
                }
            } else if den > 0.0 {
                hi = hi.min(num / den);
            } else {
                lo = lo.max(num / den);
            }
        }
        if empty || lo >= hi {
            continue;
        }
        out[k] = Some(DiscEdge {
            face: k,
            n: (nx, ny),
            t: (tx, ty),
            c: f64::from(f.c) + nx * ox + ny * oy,
            unit: crate::math::sqrt(m),
            start: (px + lo * tx + ox, py + lo * ty + oy),
            end: (px + hi * tx + ox, py + hi * ty + oy),
        });
    }
    (out, faces.len())
}

/// Squared distance from `p` to the segment `a -> b` (axis-aligned segments clamp coordinates, as `circle_clear`).
fn segment_dist2(p: (f64, f64), a: (f64, f64), b: (f64, f64)) -> f64 {
    let q = if a.0 == b.0 {
        (a.0, p.1.max(a.1.min(b.1)).min(a.1.max(b.1)))
    } else if a.1 == b.1 {
        (p.0.max(a.0.min(b.0)).min(a.0.max(b.0)), a.1)
    } else {
        let (ex, ey) = (b.0 - a.0, b.1 - a.1);
        let s = (((p.0 - a.0) * ex + (p.1 - a.1) * ey) / (ex * ex + ey * ey)).clamp(0.0, 1.0);
        (a.0 + s * ex, a.1 + s * ey)
    };
    let (dx, dy) = (p.0 - q.0, p.1 - q.1);
    dx * dx + dy * dy
}

/// Does the disc of radius `r` centred at `p` overlap the interior of no solid that blocks `mask`?
pub(crate) fn disc_clear(
    map: &TileMap,
    details: &DetailSet,
    p: Vec2,
    r: f64,
    mask: u8,
) -> Result<bool, BodyError> {
    Ok(first_disc_contact(map, details, p, p, r, mask)? == BodyContact::Free)
}

/// The first contact of the disc of radius `r` whose centre moves from `a` to `b`.
///
/// For every blocking solid whose cell meets the swept disc (the ring of outside cells included), the entry is the
/// least root of an offset edge (inside the closed edge slab, moving inward) or of a vertex circle (in the vertex's
/// open region, `D > 0`); the least `(t, cell, part, feature index)` wins. A start overlapping a solid is penetration.
pub(crate) fn first_disc_contact(
    map: &TileMap,
    details: &DetailSet,
    a: Vec2,
    b: Vec2,
    r: f64,
    mask: u8,
) -> Result<BodyContact, BodyError> {
    if !(a.x.is_finite() && a.y.is_finite() && b.x.is_finite() && b.y.is_finite() && r.is_finite())
    {
        return Err(BodyError::NonFinite);
    }
    if r <= 0.0 {
        return Err(BodyError::Extent);
    }
    let (w, h) = (i64::from(map.w), i64::from(map.h));
    if a.x < 0.0 || a.x > w as f64 * TILE || a.y < 0.0 || a.y > h as f64 * TILE {
        return Ok(BodyContact::Penetrating { cell: None });
    }
    let (dx, dy) = (b.x - a.x, b.y - a.y);
    let range = |lo: f64, hi: f64, n: i64| {
        let first = (lo / TILE).ceil() - 1.0;
        let last = (hi / TILE).floor();
        let clamp = |v: f64| v.max(-1.0).min(n as f64) as i64;
        (clamp(first), clamp(last))
    };
    let (x0, x1) = range(a.x.min(b.x) - r, a.x.max(b.x) + r, w);
    let (y0, y1) = range(a.y.min(b.y) - r, a.y.max(b.y) + r, h);
    // Rounding slack at a slab boundary: the closed slab (the edge) wins a junction.
    let junction = 1e-9;
    let r2 = r * r;
    let big_a = dx * dx + dy * dy;

    let mut penetrated: Option<Option<u32>> = None;
    let mut best: Option<(f64, Option<u32>, u8, usize, Vec2)> = None;
    let mut offer = |key: (f64, Option<u32>, u8, usize), normal: Vec2| {
        let better = best.is_none_or(|cur| {
            key.partial_cmp(&(cur.0, cur.1, cur.2, cur.3)) == Some(std::cmp::Ordering::Less)
        });
        if better {
            best = Some((key.0, key.1, key.2, key.3, normal));
        }
    };
    for ty in y0..=y1 {
        for tx in x0..=x1 {
            let Some(parts) = cell_at(map, details, tx, ty, mask) else {
                continue;
            };
            let cell = map
                .tile(tx, ty)
                .map(|_| ((ty as u64) * u64::from(map.w) + tx as u64) as u32);
            let (ox, oy) = (tx as f64 * TILE, ty as f64 * TILE);
            for (part, solid) in parts.solids().iter().enumerate() {
                let part = part as u8;
                let (edges, n) = disc_edges(solid, ox, oy);
                let edges = &edges[..n];
                if solid.contains(a.x - ox, a.y - oy)
                    || edges
                        .iter()
                        .flatten()
                        .any(|e| segment_dist2((a.x, a.y), e.start, e.end) < r2)
                {
                    if penetrated.is_none_or(|cur| cell < cur) {
                        penetrated = Some(cell);
                    }
                    continue;
                }
                for e in edges.iter().flatten() {
                    // Offset edge.
                    let den = e.n.0 * dx + e.n.1 * dy;
                    if den < 0.0 {
                        let t = (e.c + r * e.unit - (e.n.0 * a.x + e.n.1 * a.y)) / den;
                        if (0.0..1.0).contains(&t) {
                            let (px, py) = (a.x + t * dx, a.y + t * dy);
                            let u = (px - e.start.0) * e.t.0 + (py - e.start.1) * e.t.1;
                            let len = (e.end.0 - e.start.0) * e.t.0 + (e.end.1 - e.start.1) * e.t.1;
                            if (-junction..=len + junction).contains(&u) {
                                offer(
                                    (t + 0.0, cell, part, e.face),
                                    solid.faces()[e.face].normal(),
                                );
                            }
                        }
                    }
                    // Vertex circle at this edge's end.
                    let v = e.end;
                    // The edge leaving `v`: the one whose start is nearest (exact for axis and 45 degree faces).
                    let mut next: Option<(&DiscEdge, f64)> = None;
                    for m in edges.iter().flatten() {
                        let (sx, sy) = (m.start.0 - v.0, m.start.1 - v.1);
                        let d2 = sx * sx + sy * sy;
                        if m.face != e.face
                            && d2 < 1e-12
                            && next.is_none_or(|(_, best_d2)| d2 < best_d2)
                        {
                            next = Some((m, d2));
                        }
                    }
                    let Some((next, _)) = next else {
                        continue;
                    };
                    let (ax, ay) = (a.x - v.0, a.y - v.1);
                    let bh = ax * dx + ay * dy;
                    let c = ax * ax + ay * ay - r2;
                    let disc = bh * bh - big_a * c;
                    if disc > 0.0 {
                        let t = (-bh - crate::math::sqrt(disc)) / big_a;
                        if (0.0..1.0).contains(&t) {
                            let (qx, qy) = (a.x + t * dx - v.0, a.y + t * dy - v.1);
                            if qx * e.t.0 + qy * e.t.1 > junction
                                && qx * next.t.0 + qy * next.t.1 < -junction
                            {
                                offer(
                                    (t + 0.0, cell, part, 8 + e.face),
                                    Vec2 {
                                        x: qx / r,
                                        y: qy / r,
                                    },
                                );
                            }
                        }
                    }
                }
            }
        }
    }
    if let Some(cell) = penetrated {
        return Ok(BodyContact::Penetrating { cell });
    }
    Ok(match best {
        None => BodyContact::Free,
        Some((t, cell, part, index, normal)) => BodyContact::Entering {
            t,
            cell,
            feature: Feature {
                index: index as u8,
                normal,
                part,
            },
        },
    })
}

// ---- WALL-02d: one slide step of a box body (`docs/backlog/packets/WALL-02d.md` section 6) ----

/// Where a sliding box ends.
#[derive(Clone, Copy, Debug, PartialEq)]
pub(crate) enum Slide {
    /// The box ends at `end`; `blocked` is true when the move met a contact (the first leg was `Entering`).
    Moved { end: Vec2, blocked: bool },
    /// The box at `a` already overlaps a solid's interior: it does not move (recovery is not this function's).
    Penetrating { cell: Option<u32> },
}

/// The point `p + s*d` if the box is clear there, otherwise the nearest clear point found by
/// stepping `s` back toward 0 (relative steps 1e-16, 2e-16, ... below 1, so never past `p`);
/// `p` itself (assumed clear) if none is. Rounding of `p + s*d` can put an exact contact or a
/// free leg's end a hair inside a solid; this keeps the slide's end clear without stopping it.
#[allow(clippy::too_many_arguments)]
fn clear_toward(
    map: &TileMap,
    details: &DetailSet,
    p: Vec2,
    d: Vec2,
    s: f64,
    hx: f64,
    hy: f64,
    mask: u8,
) -> Result<Vec2, BodyError> {
    let mut f = s;
    let mut back = 1e-16;
    while f > 0.0 {
        let c = Vec2 {
            x: p.x + f * d.x,
            y: p.y + f * d.y,
        };
        if box_clear(map, details, c, hx, hy, mask)? {
            return Ok(c);
        }
        if back >= 1.0 {
            break;
        }
        f = s * (1.0 - back);
        back *= 2.0;
    }
    Ok(p)
}

/// Moves the box of half-extents (`hx`, `hy`) from `a` toward `b`, sliding along the faces it meets (at most four).
pub(crate) fn slide_box(
    map: &TileMap,
    details: &DetailSet,
    a: Vec2,
    b: Vec2,
    hx: f64,
    hy: f64,
    mask: u8,
) -> Result<Slide, BodyError> {
    let mut contact = first_contact(map, details, a, b, hx, hy, mask)?;
    let mut p = a;
    let mut d = Vec2 {
        x: b.x - a.x,
        y: b.y - a.y,
    };
    let mut contacts = 0;
    loop {
        match contact {
            BodyContact::Penetrating { cell } => {
                return Ok(if contacts == 0 {
                    Slide::Penetrating { cell }
                } else {
                    Slide::Moved {
                        end: p,
                        blocked: true,
                    }
                });
            }
            BodyContact::Free => {
                let end = if contacts == 0 {
                    if box_clear(map, details, b, hx, hy, mask)? {
                        b
                    } else {
                        // Rounding put `b` a hair inside a face: redo the first leg strictly so it enters and slides.
                        let redo = contact_along(map, details, a, b, d.x, d.y, hx, hy, mask, true)?;
                        if matches!(redo, BodyContact::Entering { .. }) {
                            contact = redo;
                            continue;
                        }
                        clear_toward(map, details, p, d, 1.0, hx, hy, mask)?
                    }
                } else {
                    clear_toward(map, details, p, d, 1.0, hx, hy, mask)?
                };
                return Ok(Slide::Moved {
                    end,
                    blocked: contacts > 0,
                });
            }
            BodyContact::Entering { t, feature, .. } => {
                contacts += 1;
                let q = clear_toward(map, details, p, d, t, hx, hy, mask)?;
                let rest = 1.0 - t;
                let (rx, ry) = (rest * d.x, rest * d.y);
                let n = feature.normal;
                let dot = rx * n.x + ry * n.y;
                d = Vec2 {
                    x: rx - dot * n.x,
                    y: ry - dot * n.y,
                };
                // A general face leaves rounding into or out of the face: project the remainder once more.
                if n.x != 0.0 && n.y != 0.0 {
                    let dot = d.x * n.x + d.y * n.y;
                    d = Vec2 {
                        x: d.x - dot * n.x,
                        y: d.y - dot * n.y,
                    };
                }
                p = q;
                if contacts == 4 || d.x == 0.0 && d.y == 0.0 {
                    return Ok(Slide::Moved {
                        end: p,
                        blocked: true,
                    });
                }
                let e = Vec2 {
                    x: p.x + d.x,
                    y: p.y + d.y,
                };
                contact = contact_along(map, details, p, e, d.x, d.y, hx, hy, mask, false)?;
            }
        }
    }
}
