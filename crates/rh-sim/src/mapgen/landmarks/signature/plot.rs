//! Ground a landmark keeps bare beside it, for something that comes to stand there and that the generator does not draw:
//! a marker, a front the client builds. It is no feature and owns no tile, so nothing on the finished map records it;
//! anyone reads it again from the landmark's box and the way its drawing lies there (`on_map`).
use super::blueprint::{Blueprint, Cell, Landing, Orientation, Write};
use super::site::plots_beside;
use super::spec::{specs, Spec};
use super::{at, DEFAULT_DEFINITION, W};
use crate::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use crate::mapdata::{MapFeature, TileRect, Zone};
use std::collections::BTreeSet;

/// The bare ground of one landmark.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Plot {
    /// First and last column, first and last row, counted on the map (x east, y south) from the north-west tile of the
    /// landmark's box, for each way it can stand in: front to the south, west, north and east, and the same mirrored.
    pub rects: [[i32; 4]; 8],
    /// Tiles straight ahead of the landmark's entrance that are not of the plot: something else leaves there.
    pub ahead: i32,
}

impl Plot {
    /// The same ground for both hands: `rects` are the four fronts'.
    pub fn one_handed([s, w, n, e]: [[i32; 4]; 4]) -> Self {
        Self {
            rects: [s, w, n, e, s, w, n, e],
            ahead: 0,
        }
    }
    /// The ground beside a box at `footprint` that lies in the way `o`.
    pub fn rect(&self, footprint: TileRect, o: Orientation) -> TileRect {
        let front = match o.front {
            (0, 1) => 0,
            (-1, 0) => 1,
            (0, -1) => 2,
            _ => 3,
        };
        let [x0, x1, y0, y1] = self.rects[front + 4 * usize::from(o.mirrored)];
        TileRect {
            x: footprint.x + x0,
            y: footprint.y + y0,
            w: (x1 - x0 + 1) as u32,
            h: (y1 - y0 + 1) as u32,
        }
    }
}

/// The plots of the landmark of `zone` whose site is `rect` with its first camp on `camp`, one for each hand that lies
/// elsewhere. None for a landmark without one.
pub(super) fn beside(zone: Zone, rect: TileRect, camp: Option<usize>) -> Vec<TileRect> {
    let d = DEFAULT_DEFINITION;
    let of = |s: &Spec| {
        let (plot, drawing) = (s.plot?, Blueprint::parse(s.drawing?, &s.legend).ok()?);
        plots_beside(&plot, &drawing, s.placement, rect, camp, &d)
    };
    let table = specs(&d);
    let entry = table.iter().find(|s| s.zone == zone);
    entry.and_then(of).unwrap_or_default()
}

/// The tiles of the plot of `spec` with its `drawing` landed as `landing`, in row order: those of its rectangle that the
/// drawing leaves empty. None for a landmark without one.
pub(super) fn tiles(spec: &Spec, drawing: &Blueprint, landing: &Landing) -> Vec<Cell> {
    let Some(plot) = &spec.plot else {
        return Vec::new();
    };
    let ahead = drawing.entrance(spec.entrance).into_iter();
    let ahead = ahead.flat_map(|(x, y)| (1..=plot.ahead).map(move |k| (x, y + k)));
    let drawn = drawing.glyphs().filter(|(_, g)| g.write != Write::Nothing);
    let taken: BTreeSet<Cell> = drawn
        .map(|(g, _)| g)
        .chain(ahead)
        .map(|g| landing.tile(g))
        .collect();
    let r = plot.rect(landing.footprint, landing.orientation);
    (r.y..r.y + r.h as i32)
        .flat_map(|y| (r.x..r.x + r.w as i32).map(move |x| (x, y)))
        .filter(|c| !taken.contains(c))
        .collect()
}

/// The tiles of every plot of a finished map, as indexes of its layers, read from its landmark features and the walls they
/// stand on: a map made before a drawing changed has none.
pub fn on_map(features: &[MapFeature], map_tiles: &[u8]) -> Vec<usize> {
    specs(&DEFAULT_DEFINITION)
        .iter()
        .filter(|s| s.plot.is_some())
        .filter_map(|s| {
            let drawing = Blueprint::parse(s.drawing?, &s.legend).ok()?;
            of(s, &drawing, features, map_tiles)
        })
        .flatten()
        .collect()
}

/// The tiles of the plot of `spec` on a finished map; `None` when its `drawing` stands nowhere on it.
pub(super) fn of(
    spec: &Spec,
    drawing: &Blueprint,
    features: &[MapFeature],
    map_tiles: &[u8],
) -> Option<Vec<usize>> {
    let landing = landed(drawing, spec, features, map_tiles)?;
    Some(
        tiles(spec, drawing, &landing)
            .into_iter()
            .map(index)
            .collect(),
    )
}

/// How `drawing` lies on the finished map: the box of the entry's first feature (the church's is its building, not the
/// yard), and the way in which every wall, low and open tile fits.
fn landed(
    drawing: &Blueprint,
    spec: &Spec,
    features: &[MapFeature],
    map_tiles: &[u8],
) -> Option<Landing> {
    let bbox = features.iter().find(|f| f.kind == spec.kind)?.bbox;
    let own = drawing.glyphs();
    let own = own.filter(|(_, g)| g.feature == Some(spec.kind) && g.write != Write::Nothing);
    let own: Vec<Cell> = own.map(|(c, _)| c).collect();
    let far = (drawing.size().0 - 1, drawing.size().1 - 1);
    let corners = [(0, 0), (far.0, 0), (0, far.1), far];
    Orientation::all().into_iter().find_map(|orientation| {
        let least = |tiles: &[Cell]| {
            let turned = || tiles.iter().map(|&g| orientation.turn(g));
            Some((turned().map(|c| c.0).min()?, turned().map(|c| c.1).min()?))
        };
        let (first, low) = (least(&own)?, least(&corners)?);
        let origin = (bbox.x - first.0, bbox.y - first.1);
        let size = if orientation.front.0 == 0 {
            drawing.size()
        } else {
            (drawing.size().1, drawing.size().0)
        };
        let landing = Landing {
            orientation,
            origin,
            footprint: TileRect {
                x: origin.0 + low.0,
                y: origin.1 + low.1,
                w: size.0 as u32,
                h: size.1 as u32,
            },
        };
        let fits = drawing.glyphs().all(|(g, glyph)| {
            let want = match glyph.write {
                Write::Wall => TILE_WALL,
                Write::Low(_) => TILE_LOW,
                Write::Nothing | Write::Floor(_) => TILE_FLOOR,
            };
            let (x, y) = landing.tile(g);
            at(x, y).is_some_and(|i| map_tiles.get(i) == Some(&want))
        });
        fits.then_some(landing)
    })
}

/// The index of a tile of a plot in the map's layers.
pub(super) fn index((x, y): Cell) -> usize {
    y as usize * W + x as usize
}
