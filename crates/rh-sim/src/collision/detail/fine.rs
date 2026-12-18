//! Fine detail rows (WALL-02e, test-only): up to four convex parts per cell, each the cell square cut by integer
//! half-planes of any direction, and their admission door. See `docs/backlog/packets/WALL-02e.md`.
use super::{DetailSet, Face, Parts, Solid};
use crate::{
    map::{TILE_LOW, TILE_WALL},
    TileMap,
};

/// One untrusted fine row: a cell, the class its parts block with, and per part its cuts `(nx, ny, c)`, each the
/// closed half-plane `nx * x + ny * y <= c` in local cell units (32 per cell, x east, y south).
#[derive(Clone, Debug, PartialEq, Eq)]
pub(crate) struct FineRow {
    pub(crate) cell: u32,
    pub(crate) blocks_as: u8,
    pub(crate) parts: Vec<Vec<(i32, i32, i32)>>,
}

/// Why a fine row list was refused. `row` is the position of the refused row in the input slice, `part` and `cut`
/// positions inside it.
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

/// An admitted fine cell: the class it blocks with and the solid of each part.
#[derive(Clone, Debug, PartialEq, Eq)]
pub(super) struct FineCell {
    pub(super) cell: u32,
    pub(super) blocks_as: u8,
    pub(super) parts: Parts,
}

/// The exact extreme vertex coordinates (xmin, ymin, xmax, ymax) of the polygon `faces` (closed), each as a fraction
/// (numerator, positive denominator); `None` when the polygon has no positive area.
fn extents(faces: &[Face]) -> Option<[(i64, i64); 4]> {
    let mut verts = [(0i64, 0i64, 1i64); 28];
    let mut n = 0;
    for i in 0..faces.len() {
        for j in (i + 1)..faces.len() {
            let (a1, b1, c1) = (
                i64::from(faces[i].nx),
                i64::from(faces[i].ny),
                i64::from(faces[i].c),
            );
            let (a2, b2, c2) = (
                i64::from(faces[j].nx),
                i64::from(faces[j].ny),
                i64::from(faces[j].c),
            );
            let det = a1 * b2 - a2 * b1;
            if det == 0 {
                continue;
            }
            let (mut xn, mut yn, mut d) = (c1 * b2 - c2 * b1, a1 * c2 - a2 * c1, det);
            if d < 0 {
                (xn, yn, d) = (-xn, -yn, -d);
            }
            let feasible = faces
                .iter()
                .all(|f| i64::from(f.nx) * xn + i64::from(f.ny) * yn <= i64::from(f.c) * d);
            if feasible {
                verts[n] = (xn, yn, d);
                n += 1;
            }
        }
    }
    let verts = &verts[..n];
    let mut area = false;
    'find: for (i, &(x1, y1, d1)) in verts.iter().enumerate() {
        for (j, &(x2, y2, d2)) in verts.iter().enumerate().skip(i + 1) {
            for &(x3, y3, d3) in verts.iter().skip(j + 1) {
                let (d1, d2, d3) = (i128::from(d1), i128::from(d2), i128::from(d3));
                let (x1, y1, x2, y2, x3, y3) = (
                    i128::from(x1),
                    i128::from(y1),
                    i128::from(x2),
                    i128::from(y2),
                    i128::from(x3),
                    i128::from(y3),
                );
                let cross = (x2 * d1 - x1 * d2) * (y3 * d1 - y1 * d3)
                    - (y2 * d1 - y1 * d2) * (x3 * d1 - x1 * d3);
                if cross != 0 {
                    area = true;
                    break 'find;
                }
            }
        }
    }
    if !area {
        return None;
    }
    let less = |p: i64, pd: i64, q: i64, qd: i64| {
        i128::from(p) * i128::from(qd) < i128::from(q) * i128::from(pd)
    };
    let mut out = [
        (verts[0].0, verts[0].2),
        (verts[0].1, verts[0].2),
        (verts[0].0, verts[0].2),
        (verts[0].1, verts[0].2),
    ];
    for &(x, y, d) in verts {
        if less(x, d, out[0].0, out[0].1) {
            out[0] = (x, d);
        }
        if less(y, d, out[1].0, out[1].1) {
            out[1] = (y, d);
        }
        if less(out[2].0, out[2].1, x, d) {
            out[2] = (x, d);
        }
        if less(out[3].0, out[3].1, y, d) {
            out[3] = (y, d);
        }
    }
    Some(out)
}

impl DetailSet {
    /// Structural admission of untrusted fine rows. Tests only.
    pub(crate) fn checked_fine(map: &TileMap, rows: &[FineRow]) -> Result<Self, FineError> {
        let (w, h) = (u64::from(map.w), u64::from(map.h));
        if rows.len() as u64 > w * h {
            return Err(FineError::TooManyRows { count: rows.len() });
        }
        let mut out: Vec<FineCell> = Vec::with_capacity(rows.len());
        for (row, r) in rows.iter().enumerate() {
            if u64::from(r.cell) >= w * h {
                return Err(FineError::OutOfRange { row });
            }
            let (cx, cy) = (u64::from(r.cell) % w, u64::from(r.cell) / w);
            if cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1 {
                return Err(FineError::Perimeter { row });
            }
            if r.blocks_as != TILE_WALL && r.blocks_as != TILE_LOW {
                return Err(FineError::Class { row });
            }
            if r.parts.is_empty() || r.parts.len() > 4 {
                return Err(FineError::PartCount { row });
            }
            let mut solid = Solid::new(&[]);
            let mut parts = Parts::one(solid);
            parts.len = r.parts.len();
            for (part, cuts) in r.parts.iter().enumerate() {
                if cuts.len() > 4 {
                    return Err(FineError::CutCount { row, part });
                }
                let mut faces = [Face { nx: 0, ny: 0, c: 0 }; 4];
                for (cut, &(nx, ny, c)) in cuts.iter().enumerate() {
                    if !(-64..=64).contains(&nx)
                        || !(-64..=64).contains(&ny)
                        || (nx == 0 && ny == 0)
                        || !(-4096..=4096).contains(&c)
                    {
                        return Err(FineError::Coefficient { row, part, cut });
                    }
                    faces[cut] = Face { nx, ny, c };
                }
                solid = Solid::new(&faces[..cuts.len()]);
                let Some(ext) = extents(solid.faces()) else {
                    return Err(FineError::EmptyPart { row, part });
                };
                solid.ext = Some(ext);
                parts.solids[part] = solid;
            }
            if let Some(prev) = out.last() {
                if r.cell == prev.cell {
                    return Err(FineError::Duplicate { row });
                }
                if r.cell < prev.cell {
                    return Err(FineError::Descending { row });
                }
            }
            out.push(FineCell {
                cell: r.cell,
                blocks_as: r.blocks_as,
                parts,
            });
        }
        Ok(Self {
            rows: Vec::new(),
            fine: out,
        })
    }
}
