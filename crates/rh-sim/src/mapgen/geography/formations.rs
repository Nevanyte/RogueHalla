//! Rock formations by region: a few long ones, each along its own cause, with their fallen blocks.
use super::{
    banks::{floor_to_spare, keeps_open},
    distance,
    field::{apart2, around, extent, middle, pieces, unclaimed, Noise},
    ruins, Lie,
};
use crate::map::{TILE_FLOOR, TILE_WALL};
use crate::mapdata::Zone;
use crate::mapgen::{
    coliseum::{TilePt, H, W},
    grid_topology::segment_blocked,
    landmarks::{recipe_support::DIR16, signature::wind_dir16},
    repair,
};
use crate::math::{cos, sin, sqrt};
use crate::rng::hash_seed;
use std::{cmp::Reverse, collections::BinaryHeap};

/// What a formation runs along: away from the landmark, round it, down the slope, or with the wind.
#[derive(Clone, Copy, Debug)]
enum Along {
    Radial,
    Round,
    Slope,
    Wind,
}
/// One kind of formation of a region.
#[derive(Clone, Copy, Debug)]
struct Spine {
    along: Along,
    many: u32,
    /// Shortest and longest course in tiles, passes included.
    course: (f64, f64),
    /// Half the width at its widest.
    half: f64,
    /// How far from the landmark's box the middle of the course may lie.
    from: (f64, f64),
    /// Tiles kept from the region's other formations.
    apart: f64,
    /// Fallen blocks below the sheer side.
    talus: usize,
}
#[rustfmt::skip]
fn spine(along: Along, many: u32, course: (f64, f64), half: f64, from: (f64, f64), apart: f64, talus: usize) -> Spine {
    Spine { along, many, course, half, from, apart, talus }
}

/// The formations of each region, the one that carries the picture first. Fire's row is the only place that knows about
/// the volcano's surroundings.
#[rustfmt::skip]
fn plan(zone: Zone) -> Vec<Spine> {
    use Along::*;
    match zone {
        Zone::Fire => vec![
            spine(Radial, 1, (18.0, 34.0), 2.6, (3.0, 44.0), 10.0, 1),
            spine(Round, 1, (16.0, 30.0), 1.8, (4.0, 30.0), 8.0, 1),
        ],
        Zone::Plague => vec![
            spine(Radial, 1, (24.0, 44.0), 3.0, (6.0, 48.0), 9.0, 3),
            spine(Radial, 2, (14.0, 26.0), 1.5, (2.0, 24.0), 7.0, 1),
        ],
        Zone::Frost => vec![
            spine(Slope, 2, (24.0, 46.0), 2.9, (3.0, 46.0), 12.0, 2),
        ],
        Zone::Holy => vec![
            spine(Wind, 1, (22.0, 40.0), 3.8, (3.0, 60.0), 11.0, 4),
            spine(Wind, 1, (14.0, 26.0), 2.2, (3.0, 60.0), 9.0, 1),
        ],
        Zone::Sentenced => vec![
            spine(Slope, 1, (22.0, 42.0), 2.8, (3.0, 60.0), 11.0, 3),
            spine(Slope, 1, (15.0, 28.0), 1.6, (3.0, 44.0), 8.0, 1),
        ],
    }
}

/// Shape numbers all formations share. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Bend of the course off its cause: cell and swing in radians.
    bend: (f64, f64),
    /// Swing of the width along the course as a share of it (cell and swing), and of the ragged side's edge in tiles.
    swell: (f64, f64),
    rag: (f64, f64),
    /// Share of the width that lies on the sheer side.
    sheer: f64,
    /// Share of the course over which a formation gains its width and loses it again, and how fast it may widen from an
    /// end or a pass, tiles a tile.
    crest: (f64, f64),
    taper: f64,
    /// Open tiles between a formation and any other rock, water or fence, and from ground it may not take.
    room: f64,
    shy: f64,
    /// Tiles kept from a crate, a shrine's door, a camp's centre and its pack's places.
    loot: usize,
    door: usize,
    /// Spawns closer than this do not see each other.
    spawns: usize,
    camp: usize,
    pack: usize,
    /// A course this long has a cross joint: a pass so many tiles long, and the far part stepped sideways.
    joint: usize,
    pass: usize,
    step: f64,
    /// The smallest piece of a formation, and the shortest unbroken stretch worth having.
    least: usize,
    stretch: f64,
    /// Places a course is traced from, courses laid on trial, and how far apart their middles lie.
    starts: usize,
    trials: usize,
    other: f64,
    /// The widths a course is tried at, each a share of the one before.
    thin: [f64; 2],
    /// How much further than without formations a spawn may walk, and the longest walk over the shortest.
    detour: f64,
    ratio: f64,
    /// The clear square every region keeps, and the floor left for the banks.
    field: usize,
    spare: i64,
}
const RULES: Rules = Rules {
    bend: (17.0, 0.55),
    swell: (6.0, 0.6),
    rag: (3.0, 1.5),
    sheer: 0.8,
    crest: (0.14, 0.4),
    taper: 0.8,
    room: 2.7,
    shy: 0.7,
    loot: 2,
    door: 3,
    spawns: 10,
    camp: 4,
    pack: 1,
    joint: 30,
    pass: 5,
    step: 1.6,
    least: 7,
    stretch: 9.0,
    starts: 700,
    trials: 60,
    other: 3.0,
    thin: [1.0, 0.6],
    detour: 1.055,
    ratio: 1.18,
    field: 13,
    spare: 8,
};

/// Lift the stylers' loose rock and lay it again as a few long formations a region, each along its cause (the slope or the
/// wind of `lies`, or round the landmark), with fallen blocks below the sheer side only. Field fences bend with the ground,
/// and crater rims are heaped on the lee side. Buildings are left whole. Lifted ground becomes floor in
/// `nets.before_nets` too, so the repair owns what is laid on it.
///
/// Whole pieces of at least six tiles; no crate loses its wall, no camp its ground, no spawn more than a few percent of
/// its walk.
#[allow(clippy::too_many_arguments)]
pub(in crate::mapgen) fn raise_formations(
    state: &mut repair::State,
    inside: TilePt,
    nets: &mut repair::Nets,
    input: &repair::Input<'_>,
    lies: &[Lie],
    pool5: &[u8],
    places: bool,
    key: (u32, u32),
) {
    let doors = if places {
        shrine_doors(state)
    } else {
        Vec::new()
    };
    let mut site = Site {
        state,
        inside: inside.y as usize * W + inside.x as usize,
        nets,
        input,
        pool5,
        doors,
        key,
    };
    ruins::lift_loose_rock(&mut site, lies, places);
    let fences = ruins::take_fences(&mut site);
    ruins::wear_marsh(&mut site);
    for lie in lies {
        ruins::breach_rims(&mut site, lie);
    }
    let walks = site.walks();
    if places {
        super::mounds::lay_mounds(&mut site, lies, &walks);
    }
    // The region with the most floor to spare goes first: its rock lowers the bar the others are held to.
    let spare = floor_to_spare(site.state);
    let mut order: Vec<&Lie> = lies.iter().collect();
    order.sort_by_key(|l| (Reverse(spare[usize::from(l.slot)]), l.slot));
    // What found no place then is tried once more, when every region has taken its rock.
    let mut laid: Vec<Laid> = order.iter().map(|_| Laid::default()).collect();
    for round in 0..2 {
        for (lie, laid) in order.iter().zip(&mut laid) {
            site.region(lie, laid, &walks);
            if round == 0 {
                ruins::heap_rims(&mut site, lie);
            }
        }
    }
    ruins::lay_fences(&mut site, fences);
}

/// The door tiles of the shrines: a landmark lists them after its turn and its mirror.
fn shrine_doors(state: &repair::State) -> Vec<usize> {
    let shrines = state.features.iter().filter(|f| f.variant == "shrine");
    shrines
        .flat_map(|f| f.p.iter().skip(2).map(|&d| d as usize))
        .collect()
}

/// The attempt while its loose rock is laid again.
pub(super) struct Site<'a, 'b> {
    pub state: &'a mut repair::State,
    /// The floor tile inside the arena that walks are measured from.
    inside: usize,
    pub nets: &'a mut repair::Nets,
    pub input: &'a repair::Input<'b>,
    pub pool5: &'a [u8],
    /// The doors that keep open ground before them.
    doors: Vec<usize>,
    pub key: (u32, u32),
}
/// The formations of a region that stand: their places in its plan and the points of their courses.
#[derive(Default)]
struct Laid {
    stand: Vec<(usize, u32)>,
    at: Vec<(f64, f64)>,
}
/// A course traced over the ground: its points a tile apart, the way it runs at each, and half its width there (0 in a
/// pass).
struct Course {
    at: Vec<(f64, f64)>,
    way: Vec<(f64, f64)>,
    half: Vec<f64>,
}
/// Distance of every tile from what a formation keeps off: things that stand or lie in the way, and reserved ground.
pub(super) struct Clear {
    pub solid: Vec<f64>,
    pub kept: Vec<f64>,
}

impl Site<'_, '_> {
    /// Ground rock may take: unclaimed, not reserved, and no camp's.
    pub fn bare(&self, t: usize) -> bool {
        unclaimed(self.state, self.input, self.nets, self.pool5, RULES.loot, t)
            && self.input.protect[t] == 0
            && self.input.landmark_box[t] == 0
            && self.doors.iter().all(|&d| distance(t, d) > RULES.door)
            && self.input.camps.iter().all(|c| {
                distance(t, c.site) > RULES.camp
                    && c.spots.iter().all(|&p| distance(t, p) > RULES.pack)
            })
    }

    /// Whether every weapon crate leans on a wall or stands clear on all eight sides.
    pub fn crates_stand(&self) -> bool {
        self.input.crates_by_zone.iter().flatten().all(|&c| {
            [c - 1, c + 1, c - W, c + W]
                .iter()
                .any(|&q| self.state.tiles[q] == TILE_WALL)
                || around(c, 1).all(|q| self.state.tiles[q] == TILE_FLOOR)
        })
    }

    /// Whether every two spawns near each other have a wall on the line between them.
    pub fn spawns_hidden(&self) -> bool {
        let pool = self.input.pool;
        pool.iter().enumerate().all(|(i, &a)| {
            pool[i + 1..].iter().all(|&b| {
                let at = |t: usize| ((t % W) as i32, (t / W) as i32);
                let ((ax, ay), (bx, by)) = (at(a), at(b));
                apart2(a, b) >= RULES.spawns * RULES.spawns
                    || segment_blocked(&self.state.tiles, W, H, ax, ay, bx, by, TILE_WALL)
            })
        })
    }

    pub fn clear(&self, slot: u8) -> Clear {
        let s = &self.state;
        Clear {
            solid: far(|t| s.tiles[t] != TILE_FLOOR || s.terrain[t] != 0),
            kept: far(|t| s.zone[t] != slot || !self.bare(t)),
        }
    }

    /// Every spawn's walk to the tile inside the arena: a 5-7 field over floor, no corner cut. From stone every walk could
    /// be endless, and [`Site::fair`] would then pass anything.
    fn walks(&self) -> Vec<i64> {
        let open = |t: usize| self.state.tiles[t] == TILE_FLOOR;
        let start = self.inside;
        debug_assert!(open(start), "walks start in stone");
        let mut far = vec![i64::MAX; W * H];
        far[start] = 0;
        let mut queue = BinaryHeap::from([(Reverse(0), start)]);
        while let Some((Reverse(d), t)) = queue.pop() {
            if d > far[t] {
                continue;
            }
            for j in around(t, 1) {
                let (across, along) = (t / W * W + j % W, j / W * W + t % W);
                if j == t || !open(j) || !open(across) || !open(along) {
                    continue;
                }
                let step = d + if across == j || along == j { 5 } else { 7 };
                if step < far[j] {
                    far[j] = step;
                    queue.push((Reverse(step), j));
                }
            }
        }
        self.input.pool.iter().map(|&t| far[t]).collect()
    }

    /// Whether no spawn walks further than `detour` times its walk in `before`, and the longest walk stays near the
    /// shortest.
    pub fn fair(&self, before: &[i64], detour: f64) -> bool {
        let now = self.walks();
        let ratio = |v: &[i64]| {
            let (most, least) = (v.iter().max(), v.iter().min());
            most.zip(least).map_or(1.0, |(a, b)| *a as f64 / *b as f64)
        };
        now.iter()
            .zip(before)
            .all(|(&n, &b)| n as f64 <= b as f64 * detour)
            && ratio(&now) <= ratio(before).max(RULES.ratio)
    }

    /// Whether a region keeps its clear square of plain floor.
    pub fn has_field(&self, slot: u8) -> bool {
        self.field(slot) >= RULES.field
    }

    /// Side of the largest square of plain floor in a region.
    fn field(&self, slot: u8) -> usize {
        let mut side = vec![0usize; W * H];
        for t in W + 1..W * H {
            let s = &self.state;
            if s.zone[t] == slot && s.tiles[t] == TILE_FLOOR && s.terrain[t] == 0 {
                side[t] = 1 + side[t - 1].min(side[t - W]).min(side[t - W - 1]);
            }
        }
        side.into_iter().max().unwrap_or(0)
    }

    /// Floor the rock of a region may still take.
    pub fn budget(&self, slot: u8) -> i64 {
        floor_to_spare(self.state)[usize::from(slot)] - RULES.spare
    }

    /// Turn a piece to rock when the floor round it stays whole.
    pub fn heap(&mut self, piece: &[usize]) -> bool {
        let good = keeps_open(self.state, piece);
        if good {
            for &t in piece {
                self.state.tiles[t] = TILE_WALL;
            }
        }
        good
    }

    /// Lay the formations of a region's plan that do not stand yet.
    fn region(&mut self, lie: &Lie, laid: &mut Laid, walks: &[i64]) {
        let key = hash_seed(self.key.0, self.key.1, u32::from(lie.slot), 0x726f_636b);
        let lay = Lay::new(lie, key);
        for (n, spine) in plan(lie.zone).iter().enumerate() {
            for m in 0..spine.many {
                if laid.stand.contains(&(n, m)) {
                    continue;
                }
                let key = hash_seed(key, n as u32, m, 0x7370_696e);
                if let Some(course) = self.formation(lie, &lay, spine, key, &laid.at, walks) {
                    self.shed(lie, &lay, spine.talus, &course, key);
                    laid.at.extend(&course.at);
                    laid.stand.push((n, m));
                }
            }
        }
    }

    /// Lay one formation: the best of many courses that holds every limit.
    fn formation(
        &mut self,
        lie: &Lie,
        lay: &Lay,
        spine: &Spine,
        key: u32,
        laid: &[(f64, f64)],
        walks: &[i64],
    ) -> Option<Course> {
        let clear = self.clear(lie.slot);
        let mut starts: Vec<(u32, usize)> = (0..W * H)
            .filter(|&t| clear.kept[t] > RULES.shy && clear.solid[t] > RULES.room)
            .filter(|&t| (spine.from.0..=spine.from.1).contains(&lay.off(t)))
            .map(|t| (hash_seed(key, t as u32, 0, 0), t))
            .collect();
        starts.sort_unstable();
        starts.truncate(RULES.starts);
        let mut courses: Vec<(i64, u32, Course)> = starts
            .into_iter()
            .filter_map(|(hash, t)| {
                let course = self.trace(lie, lay, spine, &clear, hash, t)?;
                let near = |a: &(f64, f64)| {
                    laid.iter().any(|b| {
                        (a.0 - b.0).abs().max((a.1 - b.1).abs()) < spine.apart + spine.half
                    })
                };
                if course.at.iter().any(near) {
                    return None;
                }
                Some((-self.worth(lie, &course), hash, course))
            })
            .collect();
        courses.sort_by_key(|c| (c.0, c.1));
        let room = self.budget(lie.slot);
        // One bad place would fail many courses alike: those tried lie apart.
        let mut tried: Vec<(f64, f64)> = Vec::new();
        courses.retain(|(_, _, c)| {
            let (x, y) = c.at[c.at.len() / 2];
            let new = tried.len() < RULES.trials
                && tried
                    .iter()
                    .all(|p| (p.0 - x).abs().max((p.1 - y).abs()) >= RULES.other);
            if new {
                tried.push((x, y));
            }
            new
        });
        for (_, _, mut course) in courses {
            // Where the region has little floor to give, or the ground is close, the same course as a thin dyke.
            for thin in RULES.thin {
                for w in &mut course.half {
                    *w *= thin;
                }
                let rock = self.rock(lay, &course, &clear);
                let size: usize = rock.iter().map(Vec::len).sum();
                let longest = rock.iter().map(|p| length(p)).fold(0.0, f64::max);
                if size as i64 > room || longest < RULES.stretch {
                    continue;
                }
                let whole = rock.iter().all(|p| self.heap(p));
                if whole && self.has_field(lie.slot) && self.fair(walks, RULES.detour) {
                    return Some(course);
                }
                for &t in rock.iter().flatten() {
                    self.state.tiles[t] = TILE_FLOOR;
                }
            }
        }
        None
    }

    /// Follow the cause both ways from a tile. The course narrows where the ground is taken and breaks where it is full.
    fn trace(
        &self,
        lie: &Lie,
        lay: &Lay,
        spine: &Spine,
        clear: &Clear,
        hash: u32,
        start: usize,
    ) -> Option<Course> {
        let share = |shift: u32| f64::from(hash >> shift & 0xff) / 255.0;
        let want = spine.course.0 + share(0) * (spine.course.1 - spine.course.0);
        let inside = |p: (f64, f64)| {
            let t = tile(p)?;
            (self.state.zone[t] == lie.slot).then_some(t)
        };
        let walk = |sign: f64, steps: usize| {
            let mut p = middle(start);
            let mut out = Vec::new();
            for _ in 0..steps {
                let way = lay.way(spine.along, p);
                p = (p.0 + sign * way.0, p.1 + sign * way.1);
                if inside(p).is_none() {
                    break;
                }
                out.push(p);
            }
            out
        };
        let mut at = walk(-1.0, (want / 2.0) as usize);
        at.reverse();
        at.push(middle(start));
        at.extend(walk(1.0, (want / 2.0) as usize));
        let n = at.len();
        if (n as f64) < spine.course.0 {
            return None;
        }
        let way: Vec<(f64, f64)> = at.iter().map(|&p| lay.way(spine.along, p)).collect();
        let joint = (n >= RULES.joint).then(|| (n as f64 * (0.36 + 0.28 * share(8))) as usize);
        if let Some(joint) = joint {
            let step = if hash >> 16 & 1 == 0 {
                RULES.step
            } else {
                -RULES.step
            };
            for i in joint..n {
                at[i] = (at[i].0 - way[i].1 * step, at[i].1 + way[i].0 * step);
            }
        }
        let swell = Noise::new(hash_seed(hash, 1, 0, 0), RULES.swell.0);
        let mut half: Vec<f64> = (0..n)
            .map(|i| {
                let Some(t) = tile(at[i]) else { return 0.0 };
                if joint.is_some_and(|j| (j..j + RULES.pass).contains(&i)) {
                    return 0.0;
                }
                let along = i as f64 / n as f64;
                let body = (along / RULES.crest.0).min((1.0 - along) / RULES.crest.1);
                let wide = spine.half * sqrt(body.min(1.0)) * (1.0 + RULES.swell.1 * swell.at(t));
                wide.min(clear.solid[t] - RULES.room)
                    .min(clear.kept[t] - RULES.shy)
            })
            .map(|w| if w < 0.45 { 0.0 } else { w })
            .collect();
        // From an end or a pass it widens steadily, whatever cut it short.
        let mut most = 0.5;
        for w in &mut half {
            most = if *w == 0.0 {
                0.5
            } else {
                w.min(most) + RULES.taper
            };
            *w = w.min(most);
        }
        most = 0.5;
        for w in half.iter_mut().rev() {
            most = if *w == 0.0 {
                0.5
            } else {
                w.min(most) + RULES.taper
            };
            *w = w.min(most);
        }
        Some(Course { at, way, half })
    }

    /// How much a course is worth: its longest unbroken stretch first, then its mass, and a place by the region's edge
    /// before one in the open.
    fn worth(&self, lie: &Lie, course: &Course) -> i64 {
        let (mut run, mut longest, mut mass) = (0, 0, 0.0);
        for &w in &course.half {
            run = if w > 0.0 { run + 1 } else { 0 };
            longest = longest.max(run);
            mass += 2.0 * w;
        }
        let p = course.at[course.at.len() / 2];
        let edge = tile(p).map_or(0, |t| {
            (2..15)
                .find(|&r| around(t, r).any(|q| self.state.zone[q] != lie.slot))
                .unwrap_or(15)
        });
        6 * longest.min(22) + (3.0 * mass) as i64 - 2 * edge as i64
    }

    /// The rock of a course: within its width on either side, clean on the sheer side and ragged on the other.
    fn rock(&self, lay: &Lay, course: &Course, clear: &Clear) -> Vec<Vec<usize>> {
        let mut near: Vec<usize> = Vec::new();
        for (p, w) in course.at.iter().zip(&course.half) {
            if *w > 0.0 {
                near.extend(
                    tile(*p)
                        .into_iter()
                        .flat_map(|t| around(t, *w as usize + 3)),
                );
            }
        }
        near.sort_unstable();
        near.dedup();
        near.retain(|&t| {
            let (x, y) = middle(t);
            let gap = |i: usize| {
                let (px, py) = course.at[i];
                (x - px) * (x - px) + (y - py) * (y - py)
            };
            let Some(i) = (0..course.at.len()).min_by(|&a, &b| gap(a).total_cmp(&gap(b))) else {
                return false;
            };
            let ((px, py), (ux, uy), w) = (course.at[i], course.way[i], course.half[i]);
            let along = (x - px) * ux + (y - py) * uy;
            // Positive on the gentle side.
            let off = lay.side * ((y - py) * ux - (x - px) * uy);
            let reach = if off < 0.0 {
                w * RULES.sheer
            } else {
                w * (2.0 - RULES.sheer) + RULES.rag.1 * lay.rag.at(t) * (w / 2.0).min(1.0)
            };
            w > 0.0
                && along.abs() <= 0.9
                && off.abs() <= reach.max(0.5)
                && clear.kept[t] > 0.0
                && clear.solid[t] >= 2.0
        });
        let mut rock = pieces(&near);
        rock.retain(|p| p.len() >= RULES.least);
        rock
    }

    /// Blocks fallen from the sheer side, thinning out with the distance.
    fn shed(&mut self, lie: &Lie, lay: &Lay, many: usize, course: &Course, key: u32) {
        let mut spots: Vec<(u32, usize)> = Vec::new();
        for (i, ((&(x, y), &(ux, uy)), &w)) in course
            .at
            .iter()
            .zip(&course.way)
            .zip(&course.half)
            .enumerate()
        {
            if w < 1.0 {
                continue;
            }
            for off in 4..8u32 {
                let far = -lay.side * (w * RULES.sheer + f64::from(off));
                let hash = hash_seed(key, i as u32, off, 0x7461_6c75);
                if let Some(t) = tile((x - uy * far, y + ux * far)) {
                    spots.push((hash % 1000 + off * 170, t));
                }
            }
        }
        spots.sort_unstable();
        let mut left = many;
        // Two distance fields over the whole map: they change only when a block is laid.
        let mut clear = self.clear(lie.slot);
        for (hash, centre) in spots {
            if left == 0 {
                break;
            }
            let shape = Noise::new(hash_seed(key, hash, centre as u32, 0), 2.0);
            let block: Vec<usize> = around(centre, 2)
                .filter(|&t| {
                    let r = 1.55 + 0.75 * shape.at(t);
                    sqrt(apart2(t, centre) as f64) <= r
                })
                .collect();
            let fits = block.len() >= RULES.least - 1
                && pieces(&block).len() == 1
                && block.len() as i64 <= self.budget(lie.slot)
                && block
                    .iter()
                    .all(|&t| clear.kept[t] > 0.0 && clear.solid[t] > 2.0);
            if fits && self.heap(&block) {
                left -= 1;
                clear = self.clear(lie.slot);
            }
        }
    }
}

/// The lie of a region as its formations read it.
struct Lay {
    centre: (f64, f64),
    foot: [f64; 4],
    slope: (f64, f64),
    wind: (f64, f64),
    /// The side that weathers gently, the same for the whole region.
    side: f64,
    bend: Noise,
    rag: Noise,
}
impl Lay {
    fn new(lie: &Lie, key: u32) -> Self {
        let f = lie.footprint;
        let (x, y) = (f64::from(f.x), f64::from(f.y));
        let (w, h) = (f64::from(f.w) - 1.0, f64::from(f.h) - 1.0);
        Self {
            centre: (x + w / 2.0, y + h / 2.0),
            foot: [x, y, x + w, y + h],
            slope: bearing(lie.front),
            wind: bearing(wind_dir16(lie.front, lie.zone)),
            side: if key & 1 == 0 { 1.0 } else { -1.0 },
            bend: Noise::new(hash_seed(key, 1, 0, 0), RULES.bend.0),
            rag: Noise::new(hash_seed(key, 2, 0, 0), RULES.rag.0),
        }
    }

    /// Tiles between a tile and the landmark's box.
    fn off(&self, t: usize) -> f64 {
        let (x, y) = middle(t);
        let [x0, y0, x1, y1] = self.foot;
        (x0 - x).max(x - x1).max(y0 - y).max(y - y1).max(0.0)
    }

    /// The way a formation runs at a point: its cause, bent a little by the ground.
    fn way(&self, along: Along, p: (f64, f64)) -> (f64, f64) {
        let (dx, dy) = (p.0 - self.centre.0, p.1 - self.centre.1);
        let n = sqrt(dx * dx + dy * dy).max(1.0);
        let (x, y) = match along {
            Along::Radial => (dx / n, dy / n),
            Along::Round => (-dy / n, dx / n),
            Along::Slope => self.slope,
            Along::Wind => self.wind,
        };
        let turn = tile(p).map_or(0.0, |t| RULES.bend.1 * self.bend.at(t));
        let (c, s) = (cos(turn), sin(turn));
        (x * c - y * s, x * s + y * c)
    }
}

/// A DIR16 bearing as a unit vector.
pub(super) fn bearing(d: u8) -> (f64, f64) {
    let [x, y] = DIR16[usize::from(d)].map(f64::from);
    let n = sqrt(x * x + y * y);
    (x / n, y / n)
}
/// The tile under a point, away from the edge of the map.
fn tile((x, y): (f64, f64)) -> Option<usize> {
    let (x, y) = (x.round(), y.round());
    let inside = x >= 4.0 && y >= 4.0 && x <= W as f64 - 5.0 && y <= H as f64 - 5.0;
    inside.then(|| y as usize * W + x as usize)
}
/// The longer side of a piece's box, or its diagonal when it runs aslant.
fn length(piece: &[usize]) -> f64 {
    let [x0, y0, x1, y1] = extent(piece);
    let (w, h) = ((x1 - x0) as f64, (y1 - y0) as f64);
    sqrt(w * w + h * h) + 1.0
}
/// Distance of every tile from the nearest tile that is `on`, in tiles; straight steps count 1 and slanted ones 1.4.
fn far(on: impl Fn(usize) -> bool) -> Vec<f64> {
    let mut out: Vec<i32> = (0..W * H).map(|t| if on(t) { 0 } else { 9999 }).collect();
    let relax = |out: &mut Vec<i32>, t: usize, steps: [(usize, i32); 4], back: bool| {
        for (off, cost) in steps {
            let q = if back { t - off } else { t + off };
            out[t] = out[t].min(out[q] + cost);
        }
    };
    let steps = [(1, 5), (W - 1, 7), (W, 5), (W + 1, 7)];
    let inner = |t: &usize| (1..W - 1).contains(&(t % W)) && (1..H - 1).contains(&(t / W));
    for t in (0..W * H).filter(inner) {
        relax(&mut out, t, steps, true);
    }
    for t in (0..W * H).rev().filter(inner) {
        relax(&mut out, t, steps, false);
    }
    out.into_iter().map(|d| f64::from(d) / 5.0).collect()
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::mapgen::coliseum::{grand_layout, round_layout};

    /// On either grand arena the walks start on open floor: from that tile itself the walk is 0, and from the road before
    /// each gate there is one.
    #[test]
    fn walks_start_on_open_floor_inside_the_arena() {
        for layout in [grand_layout(), round_layout()] {
            let inside = layout.inside();
            let at = |x: i32, y: i32| y as usize * W + x as usize;
            let solid = |i: usize| {
                [&layout.border, &layout.wall_ring, &layout.pillars[0]]
                    .iter()
                    .any(|mask| mask[i] != 0)
            };
            let mut tiles: Vec<u8> = (0..W * H)
                .map(|i| if solid(i) { TILE_WALL } else { TILE_FLOOR })
                .collect();
            for t in layout.gates.iter().flat_map(|g| &g.tiles) {
                tiles[at(t.x, t.y)] = TILE_FLOOR;
            }
            let width = layout.co_rect.w;
            assert_eq!(tiles[at(inside.x, inside.y)], TILE_FLOOR, "{width} wide");
            let blank = vec![0u8; W * H];
            let mut state = repair::State {
                tiles: tiles.clone(),
                terrain: blank.clone(),
                zone: blank.clone(),
                territory_grid: blank.clone(),
                region_grid: blank.clone(),
                feature_owner: vec![0; W * H],
                features: Vec::new(),
            };
            let mut pool = vec![at(inside.x, inside.y)];
            pool.extend(layout.lane_out.iter().map(|t| at(t.x, t.y)));
            let site = Site {
                state: &mut state,
                inside: at(inside.x, inside.y),
                nets: &mut repair::Nets { before_nets: tiles },
                input: &repair::Input {
                    styled: true,
                    order: &[],
                    camps: &[],
                    clearing: &[],
                    pool: &pool,
                    protect: &blank,
                    landmark_box: &blank,
                    crates_by_zone: &[],
                    buildings: &[],
                },
                pool5: &blank,
                doors: Vec::new(),
                key: (0, 0),
            };
            let walks = site.walks();
            assert_eq!(walks[0], 0, "{width} wide");
            assert!(walks.iter().all(|&w| w < i64::MAX), "{width} wide");
        }
    }
}
