//! The barrows of the Plague region in natural mode: three to five mounds round a small green, the largest bored through.
//! Barrow Run needs two to stand beside and one to walk through.
use super::{
    field::{apart2, around, extent, middle, pieces, Noise},
    formations::{bearing, Clear, Site},
    Lie,
};
use crate::map::TILE_FLOOR;
use crate::mapdata::{FeatureJob, FeatureKind, MapFeature, TileRect, Zone};
use crate::mapgen::coliseum::{H, W};
use crate::math::{cos, sin, sqrt};
use crate::rng::hash_seed;

/// Shape numbers of the mounds. They belong to the generator, not to the rule tables: no content hash reads them.
struct Rules {
    /// Half the width of each mound; the first is the bored one.
    halves: [f64; 5],
    /// The fewest mounds that serve the quest.
    least: usize,
    /// How much longer than wide a mound is, and the swing of its edge: cell and tiles.
    long: f64,
    edge: (f64, f64),
    /// Half the width of the tunnel, and the fewest tiles of rock on either side of it.
    bore: f64,
    side: usize,
    /// Open tiles between two mounds, and the most to the nearest one.
    lane: f64,
    near: f64,
    /// Open tiles to anything else that stands or lies in the way, and to ground no rock may take.
    room: f64,
    shy: f64,
    /// Tiles from the volcano's box: its foot is kept for what is built there.
    volcano: f64,
    /// Greens tried, how far apart, and how much a place's own chance weighs against its nearness, in tiles.
    greens: usize,
    other: usize,
    chance: f64,
    /// The least breadth of a village as a share of its length: below it the mounds stand in a row.
    round: f64,
    /// How much further a spawn may walk for the village: the ridges need the rest of what the walks can bear.
    detour: f64,
    /// Floor of the region left to its ridge.
    ridge: i64,
}
const RULES: Rules = Rules {
    halves: [3.7, 2.9, 2.6, 3.2, 2.5],
    least: 3,
    long: 1.22,
    edge: (2.5, 0.45),
    bore: 1.5,
    side: 6,
    lane: 2.8,
    near: 8.0,
    room: 2.2,
    shy: 0.8,
    volcano: 5.0,
    greens: 60,
    other: 4,
    chance: 5.0,
    round: 0.42,
    detour: 1.02,
    ridge: 90,
};

/// One mound to be: its middle, half its width and the way it lies.
#[derive(Clone, Copy, Debug)]
struct Mound {
    at: usize,
    half: f64,
    way: (f64, f64),
    hash: u32,
}
/// The tiles of a mound: its rock, and the floor of the tunnel through it.
struct Body {
    rock: Vec<usize>,
    slot: Vec<usize>,
}

/// Lay the village in the Plague region of `lies`, in place of the stylers' barrows; `walks` are the spawns' walks before
/// any formation. It goes before the ridges: they find a place round it, a mound finds none between them.
pub(super) fn lay_mounds(site: &mut Site<'_, '_>, lies: &[Lie], walks: &[i64]) {
    let Some(lie) = lies.iter().find(|l| l.zone == Zone::Plague) else {
        return;
    };
    let key = hash_seed(site.key.0, site.key.1, u32::from(lie.slot), 0x6d6f_756e);
    let mut clear = site.clear(lie.slot);
    if let Some(fire) = lies.iter().find(|l| l.zone == Zone::Fire) {
        for (t, kept) in clear.kept.iter_mut().enumerate() {
            *kept = kept.min(off(&fire.footprint, t) - RULES.volcano + RULES.shy);
        }
    }
    // Close together first; where the region is crowded, with less room for the ridge, then with longer lanes, and in a
    // row only where there is nothing else.
    for (near, rounds) in [
        (RULES.near, [(RULES.ridge, RULES.round), (0, RULES.round)]),
        (3.0 * RULES.near, [(0, RULES.round), (0, 0.0)]),
    ] {
        let villages = villages(&clear, key, near);
        for (ridge, round) in rounds {
            for many in (RULES.least..=RULES.halves.len()).rev() {
                for village in villages.iter().filter(|v| v.len() >= many) {
                    let village = &village[..many];
                    if breadth(village) >= round && site.raise(lie, village, walks, ridge) {
                        return;
                    }
                }
            }
        }
    }
}

/// Tiles between a tile and a box, the longer way of the two axes.
fn off(b: &TileRect, t: usize) -> f64 {
    let (x, y) = ((t % W) as i32, (t / W) as i32);
    let dx = (b.x - x).max(x - b.x - b.w as i32 + 1);
    let dy = (b.y - y).max(y - b.y - b.h as i32 + 1);
    f64::from(dx.max(dy))
}

/// The point in the middle of some mounds.
fn green(mounds: &[Mound]) -> (f64, f64) {
    let many = mounds.len() as f64;
    mounds.iter().fold((0.0, 0.0), |g, m| {
        let (x, y) = middle(m.at);
        (g.0 + x / many, g.1 + y / many)
    })
}

/// Breadth of a village over its length: 0 for mounds in a row, 1 for a ring.
fn breadth(village: &[Mound]) -> f64 {
    let (x0, y0) = green(village);
    let (a, b, c) = village.iter().fold((0.0, 0.0, 0.0), |s, m| {
        let (x, y) = middle(m.at);
        let (dx, dy) = (x - x0, y - y0);
        (s.0 + dx * dx, s.1 + dx * dy, s.2 + dy * dy)
    });
    let swing = sqrt((a - c) * (a - c) + 4.0 * b * b);
    sqrt(((a + c - swing) / (a + c + swing)).max(0.0))
}

/// The villages the ground has room for, each grown from its bored mound round its own green, in the order of their
/// chances.
fn villages(clear: &Clear, key: u32, near: f64) -> Vec<Vec<Mound>> {
    let fits = |t: usize, half: f64| {
        let r = half * sqrt(RULES.long);
        clear.solid[t] >= r + RULES.room && clear.kept[t] >= r + RULES.shy
    };
    let smallest = RULES.halves.iter().copied().fold(f64::MAX, f64::min);
    let seats: Vec<usize> = (0..W * H).filter(|&t| fits(t, smallest)).collect();
    let mut firsts: Vec<(u32, usize)> = seats
        .iter()
        .filter(|&&t| fits(t, RULES.halves[0]))
        .map(|&t| (hash_seed(key, t as u32, 0, 0), t))
        .collect();
    firsts.sort_unstable();
    let mut greens: Vec<(u32, usize)> = Vec::new();
    for (hash, t) in firsts {
        let new = greens
            .iter()
            .all(|g| apart2(g.1, t) >= RULES.other * RULES.other);
        if new && greens.len() < RULES.greens {
            greens.push((hash, t));
        }
    }
    greens
        .into_iter()
        .map(|(hash, first)| {
            let mut village = vec![mound(first, RULES.halves[0], hash)];
            for (n, &half) in RULES.halves.iter().enumerate().skip(1) {
                let (gx, gy) = green(&village);
                // Nearest to the green: so the mounds stand round it and not in a row.
                let next = seats
                    .iter()
                    .copied()
                    .filter(|&t| fits(t, half))
                    .filter(|&t| {
                        let gap = village
                            .iter()
                            .map(|m| {
                                sqrt(apart2(m.at, t) as f64) - (m.half + half) * sqrt(RULES.long)
                            })
                            .fold(f64::MAX, f64::min);
                        (RULES.lane..=near).contains(&gap)
                    })
                    .map(|t| {
                        let (x, y) = middle(t);
                        let from = sqrt((x - gx) * (x - gx) + (y - gy) * (y - gy));
                        let hash = hash_seed(hash, t as u32, n as u32, 0);
                        let worth = from + RULES.chance * f64::from(hash & 0xff) / 255.0;
                        ((1000.0 * worth) as i64, hash, t)
                    })
                    .min();
                village.extend(next.map(|(_, hash, t)| mound(t, half, hash)));
            }
            village
        })
        .collect()
}

fn mound(at: usize, half: f64, hash: u32) -> Mound {
    let turn = f64::from(hash >> 8 & 0xff) / 255.0 * core::f64::consts::PI;
    Mound {
        at,
        half,
        way: (cos(turn), sin(turn)),
        hash,
    }
}

impl Mound {
    /// Its tiles: an oval with a worn edge.
    fn tiles(&self) -> Vec<usize> {
        let edge = Noise::new(self.hash, RULES.edge.0);
        let (x0, y0) = middle(self.at);
        let long = sqrt(RULES.long);
        let all: Vec<usize> = around(self.at, self.half as usize + 3)
            .filter(|&t| {
                let (x, y) = middle(t);
                let along = ((x - x0) * self.way.0 + (y - y0) * self.way.1) / long;
                let across = ((y - y0) * self.way.0 - (x - x0) * self.way.1) * long;
                sqrt(along * along + across * across) <= self.half + RULES.edge.1 * edge.at(t)
            })
            .collect();
        let whole = pieces(&all).into_iter().max_by_key(Vec::len);
        whole.unwrap_or_default()
    }

    /// The bearing that looks at a point.
    fn facing(&self, (x, y): (f64, f64)) -> u8 {
        let (x0, y0) = middle(self.at);
        let look = |d: u8| {
            let (ux, uy) = bearing(d);
            ux * (x - x0) + uy * (y - y0)
        };
        (0..16)
            .max_by(|&a, &b| look(a).total_cmp(&look(b)))
            .unwrap_or(0)
    }

    /// Its body, with a tunnel along `bore` when it has one; `None` when the rock is not whole on every side of it.
    fn body(&self, bore: Option<u8>) -> Option<Body> {
        let (x0, y0) = middle(self.at);
        let (slot, rock): (Vec<usize>, Vec<usize>) = self.tiles().into_iter().partition(|&t| {
            let (x, y) = middle(t);
            bore.is_some_and(|d| {
                let (ux, uy) = bearing(d);
                ((x - x0) * uy - (y - y0) * ux).abs() < RULES.bore
            })
        });
        let sides = pieces(&rock);
        let whole = sides.len() == 1 + usize::from(bore.is_some())
            && sides.iter().all(|p| p.len() >= RULES.side);
        whole.then_some(Body { rock, slot })
    }
}

impl Site<'_, '_> {
    /// Raise the mounds of a village, all or none: the region has the floor for them, for `ridge` tiles of its ridge and
    /// for its clear square, every way stays open, and no spawn walks much further.
    fn raise(&mut self, lie: &Lie, village: &[Mound], walks: &[i64], ridge: i64) -> bool {
        // The tunnel opens on the green.
        let bore = village[0].facing(green(&village[1..]));
        let bodies: Option<Vec<Body>> = village
            .iter()
            .enumerate()
            .map(|(n, m)| m.body((n == 0).then_some(bore)))
            .collect();
        let Some(bodies) = bodies else {
            return false;
        };
        let rock: usize = bodies.iter().map(|b| b.rock.len()).sum();
        if rock as i64 > self.budget(lie.slot) - ridge {
            return false;
        }
        let good = bodies
            .iter()
            .all(|b| pieces(&b.rock).iter().all(|side| self.heap(side)))
            && self.crates_stand()
            && self.has_field(lie.slot)
            && self.fair(walks, RULES.detour);
        if !good {
            for &t in bodies.iter().flat_map(|b| &b.rock) {
                self.state.tiles[t] = TILE_FLOOR;
            }
            return false;
        }
        for (n, (mound, body)) in village.iter().zip(&bodies).enumerate() {
            self.record(lie.zone, mound, body, (n == 0).then_some(bore));
        }
        true
    }

    /// Put a mound that stands on the record: the rock and the tunnel's floor are its own.
    fn record(&mut self, zone: Zone, mound: &Mound, body: &Body, bore: Option<u8>) {
        let all: Vec<usize> = body.rock.iter().chain(&body.slot).copied().collect();
        let id = self.state.features.len() as u16 + 1;
        for &t in &all {
            self.state.feature_owner[t] = id;
        }
        let [x0, y0, x1, y1] = extent(&all);
        let mut jobs = vec![FeatureJob::Fork];
        if bore.is_some() {
            jobs.push(FeatureJob::Choke);
        }
        // As the stylers write a barrow: size in quarter tiles, bored or not, its bearing, and a side.
        let bearing = bore.map_or(mound.hash >> 16 & 15, u32::from);
        let p = vec![
            (4.0 * mound.half) as i32,
            i32::from(bore.is_some()),
            bearing as i32,
            if mound.hash & 1 == 0 { 1 } else { -1 },
        ];
        self.state.features.push(MapFeature {
            kind: FeatureKind::Barrow,
            variant: String::new(),
            zone,
            jobs,
            ax: (mound.at % W) as i32,
            ay: (mound.at / W) as i32,
            p,
            bbox: TileRect {
                x: x0 as i32,
                y: y0 as i32,
                w: (x1 - x0 + 1) as u32,
                h: (y1 - y0 + 1) as u32,
            },
            tiles: all.len() as u32,
        });
    }
}
