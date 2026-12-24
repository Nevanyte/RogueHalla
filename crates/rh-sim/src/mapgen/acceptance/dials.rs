//! Whether each landmark's dial finds its ground. A dial is a tall pointed part of the landmark and a mark on the ground
//! where the end of its shadow lies. The sun of a region never moves and does not turn with the landmark, so which way the
//! landmark faces decides where the shadow ends.
//!
//! The mark lies at the end of the shadow, or a little way off where the landmark allows it. The ground under it is read from the finished
//! map; only the pointer's own place, which no map holds, is in the table `pointers`.
use super::{owner, point, Problem, Rule};
use crate::map::TILE_FLOOR;
use crate::mapdata::{FeatureKind, GameMapData, TilePt, Zone, ZoneAnchor};
use crate::mapgen::coliseum::{H, W};
use crate::mapgen::landmarks::signature;
use crate::mapgen::terrain_gate;
use crate::math;

/// A region's sun: where the shadow of a thing falls.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Sun {
    /// Degrees south of east.
    pub south_of_east: f64,
    /// Tiles of shadow for each tile of height.
    pub reach: f64,
}

/// Where a mark lies, in tiles from the middle of the landmark's box, x east, y south: as on the map, never turned.
#[derive(Clone, Copy, Debug, PartialEq)]
pub enum Spot {
    /// At the end of the shadow of a point standing at x and y, so high; or back along the shadow in half tiles, at most
    /// `back`: to where the landmark's own shadow begins.
    Shadow { point: (f64, f64, f64), back: f64 },
    /// A mark of fixed shape with its middle tile here; it may step one tile to any side when its place is taken.
    Place { at: (f64, f64) },
}

/// The spot of a landmark's mark for some of the ways it faces (unit vectors, x east, y south).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Stand {
    pub fronts: &'static [(i32, i32)],
    pub spot: Spot,
}

/// One landmark's dial.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Pointer {
    pub zone: Zone,
    /// The ways the landmark may face: a map where it faces another way is refused for that alone (`front-<region>`).
    pub faces: &'static [(i32, i32)],
    pub sun: Sun,
    /// Empty for a landmark whose shadow ends on its own stones and asks for no ground.
    pub stands: &'static [Stand],
    /// Free tiles round the mark's own on every side.
    pub margin: i32,
    /// Whether the tiles round the mark have to lie in the landmark's region too, not only its own tile.
    pub own_ground: bool,
    /// The feature whose box is under a roof: no mark lies there.
    pub roof: Option<FeatureKind>,
}

/// The dial of each landmark, in region order.
pub fn pointers() -> [Pointer; 5] {
    let every: &[(i32, i32)] = &[(1, 0), (0, 1), (-1, 0), (0, -1)];
    let sun = |south_of_east, reach| Sun {
        south_of_east,
        reach,
    };
    [
        Pointer {
            zone: Zone::Fire,
            faces: every,
            sun: sun(26.0, 1.25),
            stands: &[
                Stand {
                    fronts: &[(1, 0)],
                    spot: Spot::Shadow {
                        point: (1.0, 7.8, 12.3),
                        back: 3.5,
                    },
                },
                Stand {
                    fronts: &[(0, 1), (0, -1), (-1, 0)],
                    spot: Spot::Shadow {
                        point: (7.0, -2.75, 12.8),
                        back: 4.5,
                    },
                },
            ],
            margin: 1,
            own_ground: false,
            roof: None,
        },
        // A tall mark of 7 by 7 tiles beside the end of the shadow.
        Pointer {
            zone: Zone::Sentenced,
            faces: every,
            sun: sun(14.0, 1.55),
            stands: &[
                Stand {
                    fronts: &[(0, 1), (0, -1)],
                    spot: Spot::Place { at: (24.0, 4.0) },
                },
                Stand {
                    fronts: &[(1, 0), (-1, 0)],
                    spot: Spot::Place { at: (20.0, 8.0) },
                },
            ],
            margin: 3,
            own_ground: true,
            roof: None,
        },
        // The point lies across the ray, so the mark cannot move back.
        Pointer {
            zone: Zone::Plague,
            faces: every,
            sun: sun(38.0, 0.95),
            stands: &[Stand {
                fronts: &[(1, 0), (0, 1), (-1, 0), (0, -1)],
                spot: Spot::Shadow {
                    point: (-20.0, 9.0, 14.0),
                    back: 0.0,
                },
            }],
            margin: 1,
            own_ground: false,
            roof: None,
        },
        Pointer {
            zone: Zone::Frost,
            faces: every,
            sun: sun(62.0, 1.6),
            stands: &[
                Stand {
                    fronts: &[(0, -1)],
                    spot: Spot::Shadow {
                        point: (13.0, -5.0, 12.0),
                        back: 3.5,
                    },
                },
                Stand {
                    fronts: &[(0, 1), (1, 0), (-1, 0)],
                    spot: Spot::Shadow {
                        point: (5.0, 7.0, 15.0),
                        back: 3.5,
                    },
                },
            ],
            margin: 1,
            own_ground: false,
            roof: Some(FeatureKind::Cave),
        },
        // The shadow ends on the temple's own columns whichever way it faces.
        Pointer {
            zone: Zone::Holy,
            faces: every,
            sun: sun(47.0, 0.8),
            stands: &[],
            margin: 0,
            own_ground: false,
            roof: None,
        },
    ]
}

/// The height the game's shadow counts: whole up to 8 tiles, a quarter of what is above.
fn counted(height: f64) -> f64 {
    if height > 8.0 {
        8.0 + (height - 8.0) / 4.0
    } else {
        height
    }
}

/// Where a dial's mark goes on this map.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct DialMark {
    pub zone: Zone,
    pub tile: TilePt,
    /// The tiles this far round it stay free as well.
    pub margin: i32,
}

/// What stands in the way of one place: tiles that could be cleared, the map's edge (which, and how many tiles are
/// missing), or something else no touch-up changes.
enum Way {
    Free,
    Blocked(Vec<usize>),
    Edge(&'static str, i32),
    Never,
}

/// Open ground: floor of any region but the arena's, without healing light.
fn open(map: &GameMapData, i: usize) -> bool {
    let kinds = terrain_gate::default_definition();
    let ground = kinds.kinds.get(map.terrain[i] as usize).map(|k| k.key);
    map.tiles[i] == TILE_FLOOR
        && matches!(ground, Some("none" | "ember" | "bog" | "ice"))
        && (1..=5).contains(&map.region_grid[i])
}

fn way(map: &GameMapData, at: (f64, f64), pointer: &Pointer) -> (Way, TilePt) {
    let (x, y) = (at.0.floor() as i32, at.1.floor() as i32);
    let tile = TilePt { x, y };
    let (m, zone) = (pointer.margin, pointer.zone);
    let over = [
        ("east", x + m + 1 - W as i32),
        ("south", y + m + 1 - H as i32),
        ("west", m - x),
        ("north", m - y),
    ];
    if let Some((side, by)) = over.into_iter().filter(|o| o.1 > 0).max_by_key(|o| o.1) {
        return (Way::Edge(side, by), tile);
    }
    let inside = |p: TilePt, r: crate::mapdata::TileRect| {
        (r.x..r.x + r.w as i32).contains(&p.x) && (r.y..r.y + r.h as i32).contains(&p.y)
    };
    let roofed = pointer.roof.is_some_and(|kind| {
        map.features
            .iter()
            .any(|f| f.kind == kind && f.zone == zone && inside(tile, f.bbox))
    });
    let centre = y as usize * W + x as usize;
    if roofed || inside(tile, map.coliseum.rect) || map.region_grid[centre] != zone.code() {
        return (Way::Never, tile);
    }
    let around: Vec<usize> = (y - m..=y + m)
        .flat_map(|y| (x - m..=x + m).map(move |x| y as usize * W + x as usize))
        .collect();
    if pointer.own_ground && around.iter().any(|&i| map.region_grid[i] != zone.code()) {
        return (Way::Never, tile);
    }
    let blocked: Vec<usize> = around
        .into_iter()
        .filter(|&i| !open(map, i) || inside(point(i), map.coliseum.rect))
        .collect();
    let built = |i: usize| {
        owner(map, i)
            .map(|k| map.features[k].kind)
            .is_some_and(|k| signature::landmark_kind(k) || k == FeatureKind::Hall)
            || inside(point(i), map.coliseum.rect)
            || map.region_grid[i] == 0
    };
    if blocked.is_empty() {
        (Way::Free, tile)
    } else if blocked.iter().any(|&i| built(i)) {
        (Way::Never, tile)
    } else {
        (Way::Blocked(blocked), tile)
    }
}

/// The places the mark may take, the best first.
fn places(anchor: &ZoneAnchor, pointer: &Pointer) -> Vec<(f64, f64)> {
    let front = signature::axis(anchor.front);
    let r = anchor.footprint;
    let middle = (
        f64::from(r.x) + f64::from(r.w) / 2.0,
        f64::from(r.y) + f64::from(r.h) / 2.0,
    );
    let angle = pointer.sun.south_of_east.to_radians();
    let ray = (math::cos(angle), math::sin(angle));
    let mut out = Vec::new();
    for stand in pointer.stands.iter().filter(|s| s.fronts.contains(&front)) {
        match stand.spot {
            Spot::Shadow {
                point: (x, y, height),
                back,
            } => {
                let long = counted(height) * pointer.sun.reach;
                for k in 0..=(back * 2.0) as u32 {
                    let far = long - f64::from(k) / 2.0;
                    out.push((middle.0 + x + ray.0 * far, middle.1 + y + ray.1 * far));
                }
            }
            Spot::Place { at: (x, y) } => {
                for (dx, dy) in [(0.0, 0.0), (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)] {
                    out.push((middle.0 + x + dx, middle.1 + y + dy));
                }
            }
        }
    }
    out
}

/// Where the mark of every dial goes, and what is wrong where one has no place. A landmark that is missing is not judged
/// here.
pub fn dial_marks(map: &GameMapData) -> (Vec<DialMark>, Vec<Problem>) {
    dial_marks_by(map, &pointers())
}

/// [`dial_marks`] by another table.
pub fn dial_marks_by(map: &GameMapData, table: &[Pointer]) -> (Vec<DialMark>, Vec<Problem>) {
    let (mut marks, mut out) = (Vec::new(), Vec::new());
    for pointer in table {
        let Some(anchor) = map.anchors.iter().find(|a| a.zone == pointer.zone) else {
            continue;
        };
        if !pointer.faces.contains(&signature::axis(anchor.front)) {
            let name = format!("front-{}", pointer.zone.as_str());
            let what = "the landmark faces a way it may not face";
            out.push(Problem::new(Rule::Dials, name, what, &[]));
            continue;
        }
        if pointer.stands.is_empty() {
            continue;
        }
        let name = format!("dial-{}", pointer.zone.as_str());
        let places = places(anchor, pointer);
        // The place with the fewest tiles in the way, the one nearest the shadow's end on a tie.
        let mut best: Option<Vec<usize>> = None;
        let (mut free, mut edge) = (None, None);
        for (k, at) in places.into_iter().enumerate() {
            match way(map, at, pointer) {
                (Way::Free, tile) => {
                    free = Some(tile);
                    break;
                }
                (Way::Blocked(tiles), _) => {
                    if best.as_ref().is_none_or(|b| tiles.len() < b.len()) {
                        best = Some(tiles);
                    }
                }
                // The edge is the reason where the best place lies over it.
                (Way::Edge(side, by), _) if k == 0 => edge = Some((side, by)),
                (Way::Edge(..) | Way::Never, _) => {}
            }
        }
        match (free, best) {
            (Some(tile), _) => marks.push(DialMark {
                zone: pointer.zone,
                tile,
                margin: pointer.margin,
            }),
            (None, Some(tiles)) => {
                let what = format!(
                    "{} tiles stand where the end of the landmark's shadow is marked",
                    tiles.len()
                );
                out.push(Problem::new(Rule::Dials, name, what, &tiles));
            }
            (None, None) if edge.is_some() => {
                let (side, by) = edge.unwrap_or_default();
                let what = format!(
                    "the place of the mark reaches {by} tiles over the map's {side} edge: the landmark stands too near it"
                );
                out.push(Problem::new(Rule::Dials, name + "-edge", what, &[]));
            }
            (None, None) => {
                let what = "the mark would lie in another region, in the arena or on a landmark";
                out.push(Problem::new(Rule::Dials, name, what, &[]));
            }
        }
    }
    (marks, out)
}
