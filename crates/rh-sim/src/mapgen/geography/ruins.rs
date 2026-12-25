//! What time has done to the things that stood before: loose rock lifted, crater rims heaped on the lee side, field fences
//! bent with the ground and partly gone. Buildings stand whole, the temple's columns too: the client draws its sculpted
//! models only over their exact floor plans.
use super::{
    distance,
    field::{apart2, around, beside, extent, middle, pieces, unclaimed, Noise},
    formations::{bearing, Site},
    Lie,
};
use crate::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use crate::mapdata::FeatureKind as K;
use crate::mapgen::{
    coliseum::{H, W},
    landmarks::signature::wind_dir16,
    repair,
};
use crate::math::sqrt;
use crate::rng::hash_seed;
use std::cmp::Reverse;

/// Shape numbers of the ruins. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Barrows that stay: solid ones, and ones with a passage.
    solid: usize,
    bored: usize,
    /// A crater's rim stays where its bearing from the camp, against the wind's, has a cosine above this; pieces under
    /// `crumb` tiles go, and a rim that would keep fewer than `arc` keeps its longest piece instead.
    breach: f64,
    crumb: usize,
    arc: usize,
    /// Depth of the heap outside a crater's rim: on the lee side, and what noise adds or takes (cell and swing). Below
    /// one tile there is none.
    lee: f64,
    heap: (f64, f64),
    /// Open tiles between a heap and anything but its crater.
    room: f64,
    /// The marsh round the great stump: grain of its worn edge (cell and swing, in neighbours), how often it is worn, the
    /// bog neighbours of eight below which a tile dries out and above which it floods, and its room from a camp.
    marsh: (f64, f64),
    wear: usize,
    dries: f64,
    floods: f64,
    camp: usize,
    /// Bend of the fences: cell and swing in tiles, and the most a line has moved from its place.
    bend: (f64, f64),
    drift: i32,
    /// Fences stand where this noise is above the mark: cell and mark.
    standing: (f64, f64),
    /// The shortest fence, and its room from walls and other fences.
    fence: usize,
    berth: usize,
    /// How far either side of a fence two tiles are joined, and the steps round its end beyond the straight way.
    sides: usize,
    round: usize,
}
const RULES: Rules = Rules {
    solid: 2,
    bored: 1,
    breach: -0.1,
    crumb: 6,
    arc: 10,
    lee: 1.9,
    heap: (4.0, 1.2),
    room: 2.7,
    marsh: (3.0, 1.3),
    wear: 2,
    dries: 2.7,
    floods: 4.4,
    camp: 3,
    bend: (18.0, 3.8),
    drift: 2,
    standing: (13.0, -0.8),
    fence: 6,
    berth: 2,
    sides: 3,
    round: 8,
};

/// Lift the stylers' loose rock, whole features only. A rock whose crate would then neither lean on a wall nor stand
/// clear stays, and so do the burial mounds a quest leads to, unless `places` lays its own (`mounds::lay_mounds`).
pub(super) fn lift_loose_rock(site: &mut Site<'_, '_>, lies: &[Lie], places: bool) {
    let kept = if places {
        Vec::new()
    } else {
        quest_mounds(site.state)
    };
    let mut gone = vec![false; site.state.features.len()];
    for (k, gone) in gone.iter_mut().enumerate() {
        let f = &site.state.features[k];
        let loose = matches!(f.kind, K::Barrow | K::Headland | K::Spire);
        if !loose || kept.contains(&k) || !lies.iter().any(|l| l.zone == f.zone) {
            continue;
        }
        let all: Vec<usize> = (0..W * H)
            .filter(|&t| usize::from(site.state.feature_owner[t]) == k + 1)
            .collect();
        let dry = all.iter().all(|&t| site.state.terrain[t] == 0);
        *gone = dry && clear_away(site, &owned(site.state, k, TILE_WALL));
    }
    forget(site.state, &gone);
}

/// The barrows Barrow Run needs (`quests::board::placement`): the largest solid ones, and those with a passage through
/// them that lie nearest to these, as one burial ground.
fn quest_mounds(state: &repair::State) -> Vec<usize> {
    let mounds = |passage: i32| {
        let kind = move |&k: &usize| {
            let f = &state.features[k];
            f.kind == K::Barrow && f.p.get(1) == Some(&passage)
        };
        (0..state.features.len()).filter(kind)
    };
    let mut kept: Vec<usize> = mounds(0).collect();
    kept.sort_by_key(|&k| (Reverse(owned(state, k, TILE_WALL).len()), k));
    kept.truncate(RULES.solid);
    let at = |k: usize| state.features[k].ay as usize * W + state.features[k].ax as usize;
    let mut bored: Vec<usize> = mounds(1).collect();
    bored.sort_by_key(|&k| (kept.iter().map(|&q| apart2(at(k), at(q))).min(), k));
    kept.extend(bored.into_iter().take(RULES.bored));
    kept
}

/// Breach the crater rims on the weather side: of each rim the part in the lee stays, so all craters of a map open the
/// same way.
pub(super) fn breach_rims(site: &mut Site<'_, '_>, lie: &Lie) {
    let wind = bearing(wind_dir16(lie.front, lie.zone));
    for k in 0..site.state.features.len() {
        let f = &site.state.features[k];
        if f.kind != K::Crater || f.zone != lie.zone {
            continue;
        }
        let (cx, cy) = (f64::from(f.ax), f64::from(f.ay));
        let rim = owned(site.state, k, TILE_WALL);
        let lee = |t: usize| {
            let (x, y) = middle(t);
            let (dx, dy) = (x - cx, y - cy);
            (dx * wind.0 + dy * wind.1) / sqrt(dx * dx + dy * dy).max(1.0)
        };
        let half: Vec<usize> = rim
            .iter()
            .copied()
            .filter(|&t| lee(t) > RULES.breach)
            .collect();
        let mut stays: Vec<usize> = pieces_across(&half)
            .into_iter()
            .filter(|p| p.len() >= RULES.crumb)
            .flatten()
            .collect();
        if stays.len() < RULES.arc {
            // The rim has its gap in the lee: its longest piece stays instead.
            let longest = pieces_across(&rim).into_iter().max_by_key(Vec::len);
            stays = longest.unwrap_or_default();
        }
        if stays.len() < RULES.crumb {
            continue;
        }
        let gone: Vec<usize> = rim.into_iter().filter(|t| !stays.contains(t)).collect();
        clear_away(site, &gone);
    }
}

/// Turn rock back to floor that nobody owns, unless a crate leans on it or it hides two spawns from each
/// other.
fn clear_away(site: &mut Site<'_, '_>, rock: &[usize]) -> bool {
    for &t in rock {
        site.state.tiles[t] = TILE_FLOOR;
    }
    let good = site.crates_stand() && site.spawns_hidden();
    for &t in rock {
        if good {
            site.state.feature_owner[t] = 0;
            site.nets.before_nets[t] = TILE_FLOOR;
        } else {
            site.state.tiles[t] = TILE_WALL;
        }
    }
    good
}

/// Tiles of one class that feature `k` owns.
fn owned(state: &repair::State, k: usize, class: u8) -> Vec<usize> {
    (0..W * H)
        .filter(|&t| usize::from(state.feature_owner[t]) == k + 1 && state.tiles[t] == class)
        .collect()
}

/// Pieces that hold together over edges and corners.
fn pieces_across(tiles: &[usize]) -> Vec<Vec<usize>> {
    let mut left = tiles.to_vec();
    let mut out = Vec::new();
    while let Some(start) = left.pop() {
        let mut piece = vec![start];
        let mut head = 0;
        while head < piece.len() {
            let t = piece[head];
            head += 1;
            left.retain(|&q| {
                let touches = apart2(q, t) <= 2;
                if touches {
                    piece.push(q);
                }
                !touches
            });
        }
        out.push(piece);
    }
    out
}

/// Take features off the record: the ids above them move down.
fn forget(state: &mut repair::State, gone: &[bool]) {
    let mut to = vec![0u16];
    let mut kept = 0;
    for &g in gone {
        kept += u16::from(!g);
        to.push(if g { 0 } else { kept });
    }
    for owner in &mut state.feature_owner {
        *owner = to[usize::from(*owner)];
    }
    let mut gone = gone.iter();
    state.features.retain(|_| gone.next() == Some(&false));
}

/// Heap ash and rock on the lee side of the crater rims, so that each is a crescent and not a wire.
pub(super) fn heap_rims(site: &mut Site<'_, '_>, lie: &Lie) {
    let wind = bearing(wind_dir16(lie.front, lie.zone));
    let depth = Noise::new(
        hash_seed(site.key.0, site.key.1, 0x7269_6d73, 0),
        RULES.heap.0,
    );
    for k in 0..site.state.features.len() {
        if site.state.features[k].kind != K::Crater || site.state.features[k].zone != lie.zone {
            continue;
        }
        let f = &site.state.features[k];
        let centre = f.ay as usize * W + f.ax as usize;
        let rim = owned(site.state, k, TILE_WALL);
        let solid: Vec<usize> = (0..W * H)
            .filter(|&t| {
                apart2(t, centre) < 400
                    && (site.state.tiles[t] != TILE_FLOOR || site.state.terrain[t] != 0)
                    && usize::from(site.state.feature_owner[t]) != k + 1
            })
            .collect();
        let mut near: Vec<usize> = rim.iter().flat_map(|&t| around(t, 3)).collect();
        near.sort_unstable();
        near.dedup();
        near.retain(|&t| {
            let Some(wall) = rim.iter().copied().min_by_key(|&q| (apart2(q, t), q)) else {
                return false;
            };
            let (out, ring) = (apart2(t, centre) as f64, apart2(wall, centre) as f64);
            let ((x, y), (cx, cy)) = (middle(t), middle(centre));
            let lee = ((x - cx) * wind.0 + (y - cy) * wind.1) / sqrt(out).max(1.0);
            let deep = RULES.lee * (0.4 + lee) + RULES.heap.1 * depth.at(t);
            let clear = RULES.room * RULES.room;
            out > ring
                && apart2(wall, t) as f64 <= deep.max(0.0) * deep.max(0.0)
                && site.bare(t)
                && site.state.zone[t] == lie.slot
                && solid.iter().all(|&q| apart2(q, t) as f64 >= clear)
        });
        for piece in pieces(&near) {
            let rests = piece.iter().any(|&t| beside(t).any(|q| rim.contains(&q)));
            if rests && piece.len() > 2 && piece.len() as i64 <= site.budget(lie.slot) {
                site.heap(&piece);
            }
        }
    }
}

/// Wear the square corners off the marsh round the great stump, which is drawn tile by tile: corners dry out, notches
/// fill. The causeways stay dry, because a tile floods only when most of its neighbours are bog, and so does the marsh's
/// box, which is the landmark's.
pub(super) fn wear_marsh(site: &mut Site<'_, '_>) {
    let camps: Vec<usize> = site.input.camps.iter().map(|c| c.site).collect();
    let dry: Vec<bool> = (0..W * H)
        .map(|t| {
            unclaimed(site.state, site.input, site.nets, site.pool5, 1, t)
                && camps.iter().all(|&c| distance(t, c) > RULES.camp)
        })
        .collect();
    let state = &mut *site.state;
    let Some(k) = state.features.iter().position(|f| f.kind == K::BogTree) else {
        return;
    };
    let id = k as u16 + 1;
    let marsh: Vec<usize> = (0..W * H)
        .filter(|&t| state.feature_owner[t] == id && state.terrain[t] != 0)
        .collect();
    let Some(&first) = marsh.first() else {
        return;
    };
    let bog = state.terrain[first];
    let whole: Vec<usize> = (0..W * H)
        .filter(|&t| state.feature_owner[t] == id)
        .collect();
    let [x0, y0, x1, y1] = extent(&whole);
    let edge = |t: usize| {
        let (x, y) = (t % W, t / W);
        [x == x0, y == y0, x == x1, y == y1]
    };
    let grain = Noise::new(
        hash_seed(site.key.0, site.key.1, 0x6d61_7273, 0),
        RULES.marsh.0,
    );
    for _ in 0..RULES.wear {
        let wet: Vec<bool> = (0..W * H)
            .map(|t| state.feature_owner[t] == id && state.terrain[t] == bog)
            .collect();
        for y in y0..=y1 {
            for x in x0..=x1 {
                let t = y * W + x;
                let beside = around(t, 1).filter(|&q| q != t && wet[q]).count() as f64;
                let lean = beside + RULES.marsh.1 * grain.at(t);
                if wet[t] && lean < RULES.dries {
                    let last = (0..4).any(|side| {
                        edge(t)[side]
                            && !around(t, W)
                                .any(|q| q != t && edge(q)[side] && state.feature_owner[q] == id)
                    });
                    if !last {
                        state.terrain[t] = 0;
                        state.feature_owner[t] = 0;
                    }
                } else if !wet[t] && lean > RULES.floods && dry[t] {
                    state.terrain[t] = bog;
                    state.feature_owner[t] = id;
                }
            }
        }
    }
}

/// A run of field fence, taken up so that the rock can be laid first.
pub(super) struct Fence {
    feature: usize,
    terrain: u8,
    run: Vec<usize>,
}

/// Take up the field fences.
pub(super) fn take_fences(site: &mut Site<'_, '_>) -> Vec<Fence> {
    let mut out = Vec::new();
    for k in 0..site.state.features.len() {
        if site.state.features[k].kind != K::FenceRow {
            continue;
        }
        for run in pieces(&owned(site.state, k, TILE_LOW)) {
            let terrain = site.state.terrain[run[0]];
            for &t in &run {
                site.state.tiles[t] = TILE_FLOOR;
                site.state.terrain[t] = 0;
                site.state.feature_owner[t] = 0;
                site.nets.before_nets[t] = TILE_FLOOR;
            }
            out.push(Fence {
                feature: k,
                terrain,
                run,
            });
        }
    }
    out
}

impl Site<'_, '_> {
    /// Whether both sides of a new fence, and of the old ones near it, still reach each other inside the region in a few
    /// steps round the end.
    fn goes_round(&self, fence: &[usize]) -> bool {
        let zone = self.state.zone[fence[0]];
        let open = |t: usize| {
            self.state.zone[t] == zone && self.state.tiles[t] == TILE_FLOOR && !fence.contains(&t)
        };
        let old = (0..W * H).filter(|&t| {
            self.state.tiles[t] == TILE_LOW
                && self.state.zone[t] == zone
                && fence.iter().any(|&q| distance(t, q) <= RULES.round)
        });
        let mut all = old.chain(fence.iter().copied());
        all.all(|t| {
            [1, W].iter().all(|&step| {
                (1..=RULES.sides)
                    .map(|k| (t - k * step, t + k * step, 2 * k + RULES.round))
                    .take_while(|&(a, b, _)| open(a) && open(b))
                    .all(|(a, b, most)| {
                        let mut seen = vec![a];
                        let mut from = 0;
                        for _ in 0..most {
                            let to = seen.len();
                            for i in from..to {
                                for q in beside(seen[i]) {
                                    if open(q) && !seen.contains(&q) {
                                        seen.push(q);
                                    }
                                }
                            }
                            from = to;
                        }
                        seen.contains(&b)
                    })
            })
        })
    }
}

/// A run of tiles, in order, each moved across the run by `aside`; where the line steps aside, tiles join the two parts.
/// None when it leaves the map.
fn bent(run: &[usize], flat: bool, aside: impl Fn(usize) -> i32) -> Option<Vec<usize>> {
    let mut out: Vec<usize> = Vec::new();
    let mut last: Option<usize> = None;
    for &t in run {
        let (along, across) = if flat { (t % W, t / W) } else { (t / W, t % W) };
        let to = usize::try_from(across as i32 + aside(t)).ok()?;
        if to >= if flat { H } else { W } {
            return None;
        }
        let from = last.unwrap_or(to);
        // The joint stands where the line was, one tile back.
        let joint = (from.min(to)..=from.max(to)).map(|c| (along - usize::from(from != to), c));
        for (a, c) in joint.chain([(along, to)]) {
            let t = if flat { c * W + a } else { a * W + c };
            if !out.contains(&t) {
                out.push(t);
            }
        }
        last = Some(to);
    }
    Some(out)
}

/// Put the fences back where they still stand: every line bends with the ground, as old plough land does, each has
/// strayed a little from its place, and whole corners of the fields have lost theirs.
pub(super) fn lay_fences(site: &mut Site<'_, '_>, fences: Vec<Fence>) {
    let key = hash_seed(site.key.0, site.key.1, 0x6665_6e63, 0);
    let bend = Noise::new(hash_seed(key, 1, 0, 0), RULES.bend.0);
    let standing = Noise::new(hash_seed(key, 2, 0, 0), RULES.standing.0);
    let mut rows = vec![0usize; site.state.features.len()];
    for f in &fences {
        rows[f.feature] = 1;
    }
    for fence in fences {
        let [x0, y0, x1, y1] = extent(&fence.run);
        let flat = x1 - x0 >= y1 - y0;
        let zone = site.state.zone[fence.run[0]];
        let mut run = fence.run.clone();
        run.sort_by_key(|&t| if flat { (t % W, t / W) } else { (t / W, t % W) });
        let hash = hash_seed(key, run[0] as u32, 3, 0);
        if standing.at(run[run.len() / 2]) < RULES.standing.1 {
            continue;
        }
        // All of one line has strayed alike.
        let line = if flat { y0 } else { x0 };
        let stray = (hash_seed(key, line as u32 / 3, 4, 0) % (2 * RULES.drift as u32 + 1)) as i32
            - RULES.drift;
        // One end may have gone.
        let end = (hash % 3) as usize;
        if run.len() <= end {
            continue;
        }
        let keep = if hash >> 4 & 1 == 0 {
            &run[..run.len() - end]
        } else {
            &run[end..]
        };
        // Where the ground it strayed to is taken, a line stands nearer to its old place.
        let laid = [stray, 0, -stray, 1, -1, 2, -2]
            .into_iter()
            .find_map(|aside| {
                let laid = bent(keep, flat, |t| {
                    (RULES.bend.1 * bend.at(t)).round() as i32 + aside
                })?;
                let fits = laid.len() >= RULES.fence
                    && pieces(&laid).len() == 1
                    && laid.iter().all(|&t| {
                        site.state.zone[t] == zone
                            && unclaimed(site.state, site.input, site.nets, site.pool5, 1, t)
                            && site.input.protect[t] == 0
                            && site.input.landmark_box[t] == 0
                            && around(t, RULES.berth).all(|q| site.state.tiles[q] == TILE_FLOOR)
                    });
                (fits && site.goes_round(&laid)).then_some(laid)
            });
        let Some(laid) = laid else {
            continue;
        };
        for t in laid {
            site.state.tiles[t] = TILE_LOW;
            site.state.terrain[t] = fence.terrain;
            site.state.feature_owner[t] = fence.feature as u16 + 1;
            site.nets.before_nets[t] = TILE_LOW;
            rows[fence.feature] = 2;
        }
    }
    let gone: Vec<bool> = rows.iter().map(|&r| r == 1).collect();
    forget(site.state, &gone);
}

#[cfg(test)]
mod tests {
    use super::*;

    /// A line that steps aside stays in one piece, and one that leaves the map is refused at once, on either edge.
    #[test]
    fn a_bent_fence_holds_together_or_is_refused() {
        let row: Vec<usize> = (20..29).map(|x| 5 * W + x).collect();
        let column: Vec<usize> = (20..29).map(|y| y * W + 5).collect();
        for (run, flat) in [(&row, true), (&column, false)] {
            let step = |t: usize| if (t % W).max(t / W) < 24 { 0 } else { 3 };
            let line = bent(run, flat, step).unwrap();
            assert_eq!((line.len(), pieces(&line).len()), (12, 1), "{line:?}");
            assert_eq!(bent(run, flat, |_| 0).as_ref(), Some(run));
            assert_eq!(bent(run, flat, |_| -6), None);
            assert_eq!(bent(run, flat, |_| W as i32), None);
        }
    }

    /// The temple stands whole on every natural map: each of its piers in its place, no rock laid or lifted inside its
    /// box. The client draws the sculpted temple only over exactly these tiles.
    #[test]
    fn the_temple_keeps_every_column() {
        use crate::mapdata::Zone;
        use crate::mapgen::pipeline::{Options, Pipeline};
        let fixed = crate::mapgen::coliseum::grand_layout();
        let plan = include_str!("../landmarks/signature/hall.txt");
        let rows: Vec<&str> = plan
            .lines()
            .filter(|l| !l.starts_with(';') && !l.trim().is_empty())
            .collect();
        let drawn = rows.iter().flat_map(|r| r.bytes());
        let walls = drawn.filter(|&b| b == b'#').count();
        assert!(
            rows.len() == 37 && walls > 12 * 9,
            "{} rows, {walls} walls",
            rows.len()
        );
        let maker = Pipeline::new(&fixed).with_natural_geography();
        let options = Options {
            decor: false,
            signature: true,
            ..Default::default()
        };
        for seed in 1..=4 {
            let map = maker
                .certified_styled(seed, options)
                .unwrap()
                .expect("a map");
            let hall = map
                .anchors
                .iter()
                .find(|a| a.zone == Zone::Holy)
                .expect("a temple");
            let f = hall.footprint;
            let mut solid = Vec::new();
            for y in f.y..f.y + f.h as i32 {
                for x in f.x..f.x + f.w as i32 {
                    let t = y as usize * W + x as usize;
                    if map.tiles[t] != TILE_FLOOR {
                        solid.push(t);
                    }
                }
            }
            let piers = pieces(&solid).iter().filter(|p| p.len() == 9).count();
            assert_eq!((piers, solid.len()), (12, walls), "seed {seed}");
        }
    }
}
