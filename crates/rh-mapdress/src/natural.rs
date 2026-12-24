//! Scenery of natural maps (P-MAP-SCENERY-1): groups with a cause and calm ground between them, in place of the
//! per-tile rolls of [`crate::dress`]. The rules are `rules/natural.json`.
//!
//! Per zone, in this order: the Holy green pockets, the lantern line, each rule's `atLeast` groups, then one group per
//! cell of a jittered grid (some cells left empty). A rule's `site` facts hold at a group's centre and its `member`
//! facts at every member; facts are `[min, max]` Chebyshev distances in tiles, or 0 or 1 for `lee` and `behind`.
//! Every group is listed nearest to its centre first; the wire sorts props by place, so the client reads the groups again
//! from closeness. All draws are hash noise from the map hash and a rule name.
use crate::{chebyshev_field, class_of, hash, jitter, push, DressProp, Grid, Rules, TileClass};
use rh_sim::mapdata::{Zone, ZoneAnchor};
use rh_sim::mapgen::landmarks::recipe_support::DIR16;
use rh_sim::mapgen::landmarks::signature::{self, Band, DEFAULT_DEFINITION};
use serde::Deserialize;
use std::collections::BTreeMap;

const SOURCE: &str = include_str!("../rules/natural.json");
/// How far upwind rock still shelters a tile.
const LEE: i64 = 5;

#[derive(Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
struct Natural {
    cell: usize,
    /// Least tiles between group centres.
    spacing: i64,
    /// Kinds low enough to lie on the floor tile beside lava, ember, bog or ice.
    flat: Vec<String>,
    zones: Vec<NaturalZone>,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
struct NaturalZone {
    zone: Zone,
    /// The wind blows toward DIR16 step `front + wind` of the zone's anchor.
    wind: usize,
    /// Share of the zone's grid cells left without a group.
    empty_percent: u64,
    groups: Vec<Group>,
    lanterns: Option<Lanterns>,
    pockets: Option<Pockets>,
}

#[derive(Clone, Copy, Deserialize, PartialEq, Eq, PartialOrd, Ord)]
#[serde(rename_all = "lowercase")]
enum Fact {
    High,
    Low,
    Rock,
    Bog,
    Ice,
    Lava,
    Rim,
    Lee,
    Behind,
}

#[derive(Clone, Copy, Default, Deserialize, PartialEq, Eq)]
#[serde(rename_all = "lowercase")]
enum Shape {
    #[default]
    Clump,
    /// Grave plots: straight rows, all one way across the zone.
    Rows,
    /// A broken line continuing the landmark's rows.
    Column,
}

type Facts = BTreeMap<Fact, [u32; 2]>;

#[derive(Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
struct Group {
    name: String,
    kinds: Vec<String>,
    accent: Option<String>,
    size: [u64; 2],
    radius: i64,
    #[serde(default)]
    weight: u64,
    #[serde(default)]
    at_least: u32,
    #[serde(default)]
    shape: Shape,
    #[serde(default = "floor")]
    on: Vec<TileClass>,
    /// Landmark bands the group may stand in; mid and far unless named.
    #[serde(default = "outer_bands")]
    bands: Vec<Band>,
    #[serde(default)]
    site: Facts,
    #[serde(default)]
    member: Facts,
    /// Among the sites that qualify, those with these facts come first.
    #[serde(default)]
    prefer: Facts,
}

#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Lanterns {
    kinds: Vec<String>,
    gap: [u64; 2],
}

#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Pockets {
    count: usize,
    radius: i64,
    apart: i64,
    grove: Group,
    satellites: u64,
    green: Vec<Group>,
}

fn floor() -> Vec<TileClass> {
    vec![TileClass::Floor, TileClass::Light]
}

fn outer_bands() -> Vec<Band> {
    vec![Band::Mid, Band::Far]
}

fn parse() -> Natural {
    // The file is embedded and `the_rule_file_parses_and_names_known_kinds` reads it.
    serde_json::from_str(SOURCE).expect("rules/natural.json")
}

/// Facts of the finished map, shared by all zones.
struct Fields {
    high: Vec<u32>,
    low: Vec<u32>,
    rock: Vec<u32>,
    bog: Vec<u32>,
    ice: Vec<u32>,
    lava: Vec<u32>,
    hazard: Vec<u32>,
    is_rock: Vec<bool>,
}

fn fields(g: &Grid) -> Fields {
    let (map, n) = (g.map, g.w * g.h);
    let d = DEFAULT_DEFINITION;
    let terrain = |i: usize| map.terrain.get(i).copied().unwrap_or(0);
    let pool = |i: usize| map.tiles[i] == 2 && terrain(i) == d.lava;
    let low =
        |i: usize| map.tiles[i] == 2 && !pool(i) && terrain(i) != d.bog && terrain(i) != d.ice;
    let field = |f: &dyn Fn(usize) -> bool| {
        chebyshev_field(g.w, g.h, &(0..n).map(f).collect::<Vec<bool>>())
    };
    let lava = |i: usize| pool(i) || terrain(i) == d.ember;
    let bog = |i: usize| terrain(i) == d.bog;
    let ice = |i: usize| terrain(i) == d.ice;
    Fields {
        high: field(&|i| map.tiles[i] == 1),
        low: field(&low),
        rock: field(&|i| map.tiles[i] == 1 || low(i)),
        bog: field(&bog),
        ice: field(&ice),
        lava: field(&lava),
        hazard: field(&|i| lava(i) || bog(i) || ice(i)),
        is_rock: (0..n).map(|i| map.tiles[i] == 1 || low(i)).collect(),
    }
}

/// Tiles no tall prop may stand on: within 3 tiles of a camp disc or of a camp-to-gate corridor tile.
fn tall_keep_off(g: &Grid) -> Vec<bool> {
    let mut out = vec![false; g.w * g.h];
    for i in 0..g.w * g.h {
        if g.corridor[i] {
            for j in disc(g, i, 3) {
                out[j] = true;
            }
        }
        let (cx, cy) = centre(g, i);
        out[i] |= g.map.camps.iter().any(|c| {
            let reach = c.r + 96.0;
            (cx - c.x) * (cx - c.x) + (cy - c.y) * (cy - c.y) <= reach * reach
        });
    }
    out
}

fn xy(g: &Grid, i: usize) -> (i64, i64) {
    ((i % g.w) as i64, (i / g.w) as i64)
}

fn centre(g: &Grid, i: usize) -> (f64, f64) {
    let (x, y) = xy(g, i);
    (x as f64 * 32.0 + 16.0, y as f64 * 32.0 + 16.0)
}

fn at(g: &Grid, x: i64, y: i64) -> Option<usize> {
    (x >= 0 && y >= 0 && x < g.w as i64 && y < g.h as i64).then(|| y as usize * g.w + x as usize)
}

fn d2(g: &Grid, a: usize, b: usize) -> i64 {
    let ((ax, ay), (bx, by)) = (xy(g, a), xy(g, b));
    (ax - bx) * (ax - bx) + (ay - by) * (ay - by)
}

/// The tiles within `r` tiles (Euclidean) of `i`, row-major.
fn disc(g: &Grid, i: usize, r: i64) -> Vec<usize> {
    let (x, y) = xy(g, i);
    let mut out = Vec::new();
    for dy in -r..=r {
        for dx in -r..=r {
            if dx * dx + dy * dy <= r * r {
                out.extend(at(g, x + dx, y + dy));
            }
        }
    }
    out
}

/// Whether rock stands within [`LEE`] tiles of tile `i`, within 45 degrees of straight upwind.
fn lee_of(g: &Grid, is_rock: &[bool], wind: [i64; 2], i: usize) -> bool {
    let (x, y) = xy(g, i);
    let [wx, wy] = wind;
    (-LEE..=LEE).any(|dy| {
        (-LEE..=LEE).any(|dx| {
            let d2 = dx * dx + dy * dy;
            let dot = -(dx * wx + dy * wy);
            (1..=LEE * LEE).contains(&d2)
                && dot > 0
                && 2 * dot * dot >= d2 * 1024 * 1024
                && at(g, x + dx, y + dy).is_some_and(|j| is_rock[j])
        })
    })
}

/// One zone's scatter.
struct Field<'a, 'm> {
    g: &'a mut Grid<'m>,
    f: &'a Fields,
    tall_off: &'a [bool],
    rules: &'a Rules,
    /// By kind code: may lie beside a hazard.
    flat: [bool; 256],
    /// By tile of the zone: rock stands upwind (see [`lee_of`]).
    lee: Vec<bool>,
    natural: &'a Natural,
    zone: Zone,
    anchor: Option<&'m ZoneAnchor>,
    map_hash: u64,
    centres: Vec<usize>,
    out: &'a mut Vec<DressProp>,
}

impl Field<'_, '_> {
    fn code(&self, name: &str) -> Option<u8> {
        self.rules
            .kinds
            .iter()
            .find(|k| k.name == name)
            .map(|k| k.code)
    }

    fn seed(&self, name: &str) -> u64 {
        hash::stage_seed(self.map_hash, name)
    }

    fn band(&self, i: usize) -> Band {
        let (x, y) = xy(self.g, i);
        self.anchor
            .map_or(Band::Far, |a| signature::band(a, x as i32, y as i32))
    }

    /// Rock within 2 tiles stands between the tile and the landmark.
    fn behind(&self, i: usize) -> bool {
        let Some(a) = self.anchor else { return false };
        let Some(mid) = at(self.g, i64::from(a.centre.x), i64::from(a.centre.y)) else {
            return false;
        };
        disc(self.g, i, 2)
            .into_iter()
            .any(|j| self.f.is_rock[j] && d2(self.g, j, mid) < d2(self.g, i, mid))
    }

    fn holds(&self, i: usize, facts: &Facts) -> bool {
        facts.iter().all(|(fact, [min, max])| {
            let (x, y) = xy(self.g, i);
            let v = match fact {
                Fact::High => self.f.high[i],
                Fact::Low => self.f.low[i],
                Fact::Rock => self.f.rock[i],
                Fact::Bog => self.f.bog[i],
                Fact::Ice => self.f.ice[i],
                Fact::Lava => self.f.lava[i],
                Fact::Rim => x.min(y).min(self.g.w as i64 - 1 - x.max(y)) as u32,
                Fact::Lee => u32::from(self.lee[i]),
                Fact::Behind => u32::from(self.behind(i)),
            };
            (*min..=*max).contains(&v)
        })
    }

    /// Whether a prop of `kind` from `rule` may stand on tile `i`.
    fn fits(&self, i: usize, kind: u8, rule: &Group) -> bool {
        let tall = self.rules.is_tall(kind);
        let flat = self.flat[usize::from(kind)];
        self.g.open(i, self.zone, &rule.on, tall)
            && !(tall && self.tall_off[i])
            && !(!flat && class_of(self.g.map, i) == TileClass::Floor && self.f.hazard[i] <= 1)
            && rule.bands.contains(&self.band(i))
            && self.holds(i, &rule.member)
    }

    /// Lays one group round `site` if enough of it fits (3 members, or all of a smaller group). `key` separates the
    /// draws of groups; `lead` picks the group's one leading kind.
    fn lay(&mut self, rule: &Group, site: usize, key: u64) -> bool {
        let seed = self.seed(&rule.name);
        let lead = (hash::at(seed, key, 0, 11) % rule.kinds.len().max(1) as u64) as usize;
        let Some(lead) = rule.kinds.get(lead).and_then(|n| self.code(n)) else {
            return false;
        };
        let accent = rule.accent.as_ref().and_then(|n| self.code(n));
        let [min, max] = rule.size;
        let want = (min + hash::at(seed, key, 0, 12) % (max - min + 1)) as usize;
        // The accent is a few smaller things at the group's edge, never half of it.
        let accents = accent.map_or(0, |_| (want / 3).min(3));
        let members: Vec<(usize, u8)> = match rule.shape {
            Shape::Clump => self.clump(rule, site, seed, want, accents, lead, accent),
            Shape::Rows => self.rows(rule, site, seed, want, lead),
            Shape::Column => self.column(rule, site, seed, want, accents, lead, accent),
        };
        if members.len() < (want.min(3)) {
            return false;
        }
        let mut members = members;
        members.sort_by_key(|&(i, _)| (d2(self.g, i, site), i));
        for (i, kind) in members {
            let h = hash::at(seed, i as u64, 0, 13);
            let (x, y) = (i % self.g.w, i / self.g.w);
            let pos = if rule.shape == Shape::Clump {
                jitter(x, y, h >> 8)
            } else {
                ((x * 32 + 16) as u16, (y * 32 + 16) as u16)
            };
            push(self.out, self.g, self.rules, kind, pos, h);
        }
        self.centres.push(site);
        true
    }

    /// Unevenly spaced members: nearer tiles are likelier, and no member is boxed in by two others.
    #[allow(clippy::too_many_arguments)]
    fn clump(
        &self,
        rule: &Group,
        site: usize,
        seed: u64,
        want: usize,
        accents: usize,
        lead: u8,
        accent: Option<u8>,
    ) -> Vec<(usize, u8)> {
        let mut order: Vec<(u64, usize)> = disc(self.g, site, rule.radius)
            .into_iter()
            .map(|i| {
                let near = d2(self.g, i, site) as u64 * 100;
                (near + hash::at(seed, i as u64, site as u64, 14) % 900, i)
            })
            .collect();
        order.sort_unstable();
        let mut out: Vec<(usize, u8)> = Vec::new();
        for (_, i) in order {
            if out.len() >= want {
                break;
            }
            let kind = match accent {
                Some(a) if out.len() >= want - accents => a,
                _ => lead,
            };
            let crowd = out.iter().filter(|&&(j, _)| d2(self.g, i, j) <= 2).count();
            if crowd < 2 && self.fits(i, kind, rule) {
                out.push((i, kind));
            }
        }
        out
    }

    /// The direction rows run, as a tile step: across the landmark's front.
    fn row_step(&self) -> (i64, i64) {
        let v = DIR16[usize::from(self.anchor.map_or(4, |a| a.front)) % 16];
        if v[0].abs() >= v[1].abs() {
            (0, 1)
        } else {
            (1, 0)
        }
    }

    /// Two rows 3 tiles apart, a grave on each tile along them; a missing grave leaves its gap.
    fn rows(
        &self,
        rule: &Group,
        site: usize,
        seed: u64,
        want: usize,
        lead: u8,
    ) -> Vec<(usize, u8)> {
        let (sx, sy) = xy(self.g, site);
        let (ax, ay) = self.row_step();
        let per_row = want.div_ceil(2).max(3);
        let mut out = Vec::new();
        for n in 0..want + per_row {
            if out.len() >= want {
                break;
            }
            let (row, col) = ((n / per_row) as i64, (n % per_row) as i64);
            let along = col - per_row as i64 / 2;
            let across = row * 3 - 2;
            let Some(i) = at(
                self.g,
                sx + ax * along + ay * across,
                sy + ay * along + ax * across,
            ) else {
                continue;
            };
            if hash::at(seed, i as u64, 0, 15) % 10 != 0 && self.fits(i, lead, rule) {
                out.push((i, lead));
            }
        }
        out
    }

    /// A line toward the landmark, inside the span of its box, a member every other tile.
    #[allow(clippy::too_many_arguments)]
    fn column(
        &self,
        rule: &Group,
        site: usize,
        seed: u64,
        want: usize,
        accents: usize,
        lead: u8,
        accent: Option<u8>,
    ) -> Vec<(usize, u8)> {
        let Some(a) = self.anchor else {
            return Vec::new();
        };
        let f = a.footprint;
        let (sx, sy) = xy(self.g, site);
        let in_x = sx >= i64::from(f.x) && sx < i64::from(f.x) + i64::from(f.w);
        let in_y = sy >= i64::from(f.y) && sy < i64::from(f.y) + i64::from(f.h);
        let (ax, ay) = match (in_x, in_y) {
            (true, false) => (0, 1),
            (false, true) => (1, 0),
            _ => return Vec::new(),
        };
        let mut out: Vec<(usize, u8)> = Vec::new();
        for step in [0i64, 2, -2, 4, -4, 6, -6, 8] {
            if out.len() >= want {
                break;
            }
            let Some(i) = at(self.g, sx + ax * step, sy + ay * step) else {
                continue;
            };
            let kind = match accent {
                Some(c) if out.len() >= want - accents => c,
                _ => lead,
            };
            let gap = step != 0 && hash::at(seed, i as u64, 0, 16) % 6 == 0;
            if !gap && self.fits(i, kind, rule) {
                out.push((i, kind));
            }
        }
        out
    }

    /// Lays `rule` at its best centre among `tiles` (preferred facts first, then hash order), trying further centres
    /// when one cannot hold a group.
    fn lay_among(&mut self, rule: &Group, tiles: &[usize], key: u64) -> bool {
        let Some(lead) = rule.kinds.first().and_then(|n| self.code(n)) else {
            return false;
        };
        let seed = self.seed(&rule.name) ^ key;
        let spacing = self.natural.spacing;
        let mut sites: Vec<(bool, u64, usize)> = tiles
            .iter()
            .copied()
            .filter(|&i| {
                self.centres
                    .iter()
                    .all(|&c| d2(self.g, i, c) >= spacing * spacing)
                    && self.fits(i, lead, rule)
                    && self.holds(i, &rule.site)
            })
            .map(|i| {
                let preferred = !rule.prefer.is_empty() && self.holds(i, &rule.prefer);
                (preferred, hash::at(seed, i as u64, 0, 17), i)
            })
            .collect();
        sites.sort_unstable_by(|a, b| b.cmp(a));
        sites
            .into_iter()
            .take(24)
            .any(|(_, _, site)| self.lay(rule, site, hash::at(key, site as u64, 0, 18)))
    }

    /// Green pockets on the zone's most sheltered ground: a palm grove with low growth round it.
    fn pockets(&mut self, p: &Pockets, tiles: &[usize]) {
        let seed = self.seed(&p.grove.name);
        let mut scored: Vec<(u64, usize)> = tiles
            .iter()
            .copied()
            .filter(|&i| matches!(self.band(i), Band::Mid | Band::Far))
            .filter(|&i| i % 3 == 0)
            .map(|i| {
                let ground = disc(self.g, i, p.radius);
                let free = ground
                    .iter()
                    .filter(|&&j| self.g.open(j, self.zone, &p.grove.on, true) && !self.tall_off[j])
                    .count() as u64;
                let shelter = ground
                    .iter()
                    .filter(|&&j| self.f.is_rock[j] || class_of(self.g.map, j) == TileClass::Light)
                    .count()
                    .min(30) as u64;
                (
                    free.min(90) + shelter * 2 + hash::at(seed, i as u64, 0, 19) % 40,
                    i,
                )
            })
            .collect();
        scored.sort_unstable_by(|a, b| b.cmp(a));
        let mut made: Vec<usize> = Vec::new();
        for (_, mid) in scored {
            if made.len() >= p.count {
                break;
            }
            if made.iter().any(|&m| d2(self.g, m, mid) < p.apart * p.apart) {
                continue;
            }
            if !self.lay(&p.grove, mid, mid as u64) {
                continue;
            }
            made.push(mid);
            let ground = disc(self.g, mid, p.radius);
            for n in 0..p.satellites {
                let rule = &p.green[(n % p.green.len() as u64) as usize];
                let salt = self.seed(&rule.name) ^ hash::at(mid as u64, n, 0, 20);
                // Satellites crowd closer than groups elsewhere: the pocket is one dense place.
                let site = ground
                    .iter()
                    .copied()
                    .filter(|&i| {
                        self.code(&rule.kinds[0])
                            .is_some_and(|k| self.fits(i, k, rule))
                            && d2(self.g, i, mid) >= 9
                    })
                    .max_by_key(|&i| (hash::at(salt, i as u64, 0, 21), i));
                if let Some(site) = site {
                    self.lay(rule, site, salt);
                }
            }
        }
    }

    /// Lanterns from the landmark's gate toward the nearest arena gate, at uneven gaps, beside the line.
    fn lanterns(&mut self, l: &Lanterns) {
        let Some(a) = self.anchor else { return };
        let Some(door) = a.entrance.first() else {
            return;
        };
        let (x, y) = (i64::from(door.x), i64::from(door.y));
        let gates = &self.g.map.coliseum.gates;
        let end = gates
            .iter()
            .map(|g| ((g.x / 32.0) as i64, (g.y / 32.0) as i64))
            .min_by_key(|&(gx, gy)| (gx - x) * (gx - x) + (gy - y) * (gy - y));
        let Some((ex, ey)) = end else { return };
        let len = (ex - x).abs().max((ey - y).abs());
        if len == 0 {
            return;
        }
        let seed = self.seed("sent-lanterns");
        let [min, max] = l.gap;
        let (mut t, mut n) = (3i64, 0u64);
        while t < len {
            let h = hash::at(seed, n, 0, 22);
            let (px, py) = (x + (ex - x) * t / len, y + (ey - y) * t / len);
            let kind = l.kinds[usize::from(h % 5 == 0).min(l.kinds.len() - 1)].clone();
            let Some(kind) = self.code(&kind) else { return };
            let spot = at(self.g, px, py).and_then(|line| {
                disc(self.g, line, 2)
                    .into_iter()
                    .filter(|&i| {
                        self.g.open(i, self.zone, &[TileClass::Floor], false)
                            && self.f.hazard[i] > 1
                    })
                    // One tile off the line itself.
                    .min_by_key(|&i| {
                        (
                            (d2(self.g, i, line) - 1).abs(),
                            hash::at(h, i as u64, 0, 23),
                        )
                    })
            });
            if let Some(i) = spot {
                let pos = jitter(i % self.g.w, i / self.g.w, h >> 8);
                push(self.out, self.g, self.rules, kind, pos, h);
            }
            t += (min + (h >> 24) % (max - min + 1)) as i64;
            n += 1;
        }
    }

    /// One group at most per cell of the grid; `emptyPercent` of the cells stay empty.
    fn cells(&mut self, groups: &[Group], tiles: &[usize], empty_percent: u64) {
        let size = self.natural.cell;
        let grid = self.seed("natural-cells");
        // The grid's origin moves with the map, so cell edges are not the same on every map.
        let (ox, oy) = (
            (grid % size as u64) as usize,
            ((grid >> 16) % size as u64) as usize,
        );
        let mut cells: BTreeMap<(usize, usize), Vec<usize>> = BTreeMap::new();
        for &i in tiles {
            let key = ((i / self.g.w + oy) / size, (i % self.g.w + ox) / size);
            cells.entry(key).or_default().push(i);
        }
        for ((cy, cx), inside) in cells {
            let key = hash::at(grid, cx as u64, cy as u64, 24);
            if key % 100 < empty_percent {
                continue;
            }
            let mut left: Vec<&Group> = groups.iter().filter(|r| r.weight > 0).collect();
            let mut draw = key >> 8;
            while !left.is_empty() {
                let total: u64 = left.iter().map(|r| r.weight).sum();
                draw = hash::mix(draw);
                let mut pick = draw % total;
                let n = left
                    .iter()
                    .position(|r| {
                        let hit = pick < r.weight;
                        pick = pick.saturating_sub(r.weight);
                        hit
                    })
                    .unwrap_or(0);
                if self.lay_among(left.remove(n), &inside, key) {
                    break;
                }
            }
        }
    }
}

/// The natural scenery of every zone, appended to `out`.
pub(crate) fn scatter(g: &mut Grid, rules: &Rules, map_hash: u64, out: &mut Vec<DressProp>) {
    let natural = parse();
    let map = g.map;
    let f = fields(g);
    let tall_off = tall_keep_off(g);
    for z in &natural.zones {
        let anchor = map.anchors.iter().find(|a| a.zone == z.zone);
        let front = anchor.map_or(4, |a| usize::from(a.front));
        let [wx, wy] = DIR16[(front + z.wind) % 16];
        let tiles: Vec<usize> = (0..g.w * g.h)
            .filter(|&i| g.zone_of(i) == z.zone.code() && map.tiles[i] == 0)
            .collect();
        let wind = [i64::from(wx), i64::from(wy)];
        let mut lee = vec![false; g.w * g.h];
        for &i in &tiles {
            lee[i] = lee_of(g, &f.is_rock, wind, i);
        }
        let mut flat = [false; 256];
        for k in &rules.kinds {
            flat[usize::from(k.code)] = natural.flat.contains(&k.name);
        }
        let mut field = Field {
            g: &mut *g,
            f: &f,
            tall_off: &tall_off,
            rules,
            natural: &natural,
            zone: z.zone,
            anchor,
            flat,
            lee,
            map_hash,
            centres: Vec::new(),
            out: &mut *out,
        };
        if let Some(p) = &z.pockets {
            field.pockets(p, &tiles);
        }
        if let Some(l) = &z.lanterns {
            field.lanterns(l);
        }
        for rule in &z.groups {
            for n in 0..rule.at_least {
                let key = hash::at(field.seed(&rule.name), u64::from(n), 0, 25);
                field.lay_among(rule, &tiles, key);
            }
        }
        field.cells(&z.groups, &tiles, z.empty_percent);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_rule_file_parses_and_names_known_kinds() {
        let (natural, rules) = (parse(), Rules::starter());
        let mut names: Vec<&String> = natural.flat.iter().collect();
        for z in &natural.zones {
            let pockets = z
                .pockets
                .iter()
                .flat_map(|p| std::iter::once(&p.grove).chain(&p.green));
            for r in z.groups.iter().chain(pockets) {
                assert!(!r.kinds.is_empty() && r.size[0] <= r.size[1], "{}", r.name);
                names.extend(r.kinds.iter().chain(&r.accent));
            }
            names.extend(z.lanterns.iter().flat_map(|l| &l.kinds));
        }
        for name in names {
            assert!(rules.kinds.iter().any(|k| &k.name == name), "{name}");
        }
        assert_eq!(natural.zones.len(), 5);
    }
}
