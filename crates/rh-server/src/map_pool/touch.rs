//! Hand touch-ups to saved natural maps (P-MAP-ATLAS-2): a small text file per map, replayed on the generated map and
//! refused when the result would not pass what an untouched map passes. The file format is in
//! `docs/backlog/packets/P-MAP-ATLAS-2.md`.
use super::{admit, atlas::content_hash, into_arena, review};
use rh_sim::{
    map::{TILE_FLOOR, TILE_LOW, TILE_WALL},
    mapdata::{CampDef, FeatureKind, GameMapData, MapExport, TileRect, WorldPt, Zone},
    mapgen::{
        certify, coliseum,
        landmarks::signature::{self, frame::LandmarkFrame, SignatureContext},
        map_hash, style_zones, tail, terrain_gate,
    },
};
use std::collections::BTreeSet;

/// Most tiles whose class, terrain or region may differ from the untouched map.
pub const MAX_CHANGED_TILES: usize = 40;
/// Farthest a camp, chest or spawn may move from its untouched place, in tiles (Chebyshev).
pub const MAX_MOVE: u32 = 4;
/// Most move lines in one file.
pub const MAX_MOVES: usize = 12;
/// Quest boards a touched map must take, as `map_atlas candidates` requires of an untouched one.
const BOARDS: u64 = 64;
/// Kept unchanged round the coliseum (the gate lanes), round a landmark's box and round its entrances, in tiles.
const COLISEUM_MARGIN: i32 = 3;
const FOOTPRINT_MARGIN: i32 = 1;
const ENTRANCE_MARGIN: i32 = 3;
/// A moved camp's clearing, in tiles round its centre: what is dressed again.
const CLEARING: i32 = 3;
/// Largest rectangle a place may name, so a typing slip cannot ask for gigabytes.
const MAX_PLACE: usize = 10_000;
/// World units per tile.
const TILE: f64 = 32.0;

/// The terrain code of lava.
const LAVA: u8 = 1;
const LAVA_REFUSAL: &str = "only the volcano has lava and ember, and no natural map has a crevasse";

/// Ground that may be grown beside itself: verb, collision class, terrain code (the generator's catalogue).
const GROUND: [(&str, u8, u8); 4] = [
    ("fence", TILE_LOW, 2),
    ("bog", TILE_FLOOR, 5),
    ("ice", TILE_FLOOR, 6),
    ("light", TILE_FLOOR, 7),
];

#[derive(Clone, Debug)]
enum Thing {
    Camp(String),
    Chest((i32, i32)),
    Spawn((i32, i32)),
}

#[derive(Clone, Debug)]
enum Op {
    Floor(Vec<(i32, i32)>),
    Wall(Vec<(i32, i32)>),
    Ground(usize, Vec<(i32, i32)>),
    Region(Zone, Vec<(i32, i32)>),
    Move(Thing, (i32, i32)),
}

/// One change line.
#[derive(Clone, Debug)]
pub struct Change {
    /// Its line in the file, from 1.
    pub line: usize,
    /// What it does, as written.
    pub text: String,
    pub reason: String,
    op: Op,
}

impl Change {
    /// The tiles the line names: its places, or a move's source and destination where the file gives them.
    pub fn places(&self) -> Vec<(i32, i32)> {
        match &self.op {
            Op::Floor(p) | Op::Wall(p) | Op::Ground(_, p) | Op::Region(_, p) => p.clone(),
            Op::Move(Thing::Camp(_), to) => vec![*to],
            Op::Move(Thing::Chest(from) | Thing::Spawn(from), to) => vec![*from, *to],
        }
    }
}

/// One parsed touch-up file.
#[derive(Debug)]
pub struct TouchUp {
    seed: i64,
    hash: String,
    changes: Vec<Change>,
}

/// A touch-up replayed line by line, whether or not the result passes.
pub struct Draft {
    pub map: MapExport,
    /// For each line applied, the tiles it changed ([`changed_tiles`]).
    pub spots: Vec<BTreeSet<usize>>,
    /// The line that could not be applied; `map` holds the lines before it.
    pub error: Option<String>,
}

fn point(token: &str) -> Result<(i32, i32), String> {
    let bad = || format!("{token:?} is not a tile `x,y`");
    let (x, y) = token.split_once(',').ok_or_else(bad)?;
    Ok((x.parse().map_err(|_| bad())?, y.parse().map_err(|_| bad())?))
}

/// `x,y`, `x,y WxH` or `x,y x,y ...`.
fn places(tokens: &[&str]) -> Result<Vec<(i32, i32)>, String> {
    if let [at, size] = tokens {
        if let Some((w, h)) = size.split_once('x') {
            let (x, y) = point(at)?;
            let bad = || format!("{size:?} is not a size `WxH`");
            let (w, h): (usize, usize) =
                (w.parse().map_err(|_| bad())?, h.parse().map_err(|_| bad())?);
            if w == 0 || h == 0 || w.saturating_mul(h) > MAX_PLACE {
                return Err(bad());
            }
            let across = 0..w as i32;
            return Ok((0..h as i32)
                .flat_map(|dy| {
                    across
                        .clone()
                        .map(move |dx| (x.saturating_add(dx), y.saturating_add(dy)))
                })
                .collect());
        }
    }
    if tokens.is_empty() {
        return Err("no place given".into());
    }
    tokens.iter().map(|t| point(t)).collect()
}

fn zone(name: &str) -> Result<Zone, String> {
    [
        Zone::Fire,
        Zone::Sentenced,
        Zone::Plague,
        Zone::Frost,
        Zone::Holy,
    ]
    .into_iter()
    .find(|z| z.as_str() == name)
    .ok_or_else(|| format!("{name:?} is not a region (fire, sentenced, plague, frost, holy)"))
}

fn operation(text: &str) -> Result<Op, String> {
    let tokens: Vec<&str> = text.split_whitespace().collect();
    let (&verb, rest) = tokens.split_first().ok_or("no change given")?;
    if let Some(k) = GROUND.iter().position(|g| g.0 == verb) {
        return Ok(Op::Ground(k, places(rest)?));
    }
    match verb {
        "floor" => Ok(Op::Floor(places(rest)?)),
        "wall" => Ok(Op::Wall(places(rest)?)),
        "lava" | "ember" | "crevasse" => Err(format!("{verb} is not a touch-up: {LAVA_REFUSAL}")),
        "region" => {
            let (&name, rest) = rest.split_last().ok_or("no region given")?;
            Ok(Op::Region(zone(name)?, places(rest)?))
        }
        "move" => match rest {
            [kind, what, "to", to] => {
                let thing = match *kind {
                    "camp" => Thing::Camp((*what).to_owned()),
                    "chest" => Thing::Chest(point(what)?),
                    "spawn" => Thing::Spawn(point(what)?),
                    _ => return Err(format!("{kind:?} cannot move (camp, chest, spawn)")),
                };
                Ok(Op::Move(thing, point(to)?))
            }
            _ => Err("write `move <camp id|chest x,y|spawn x,y> to x,y`".into()),
        },
        _ => Err(format!(
            "unknown change {verb:?} (floor, wall, fence, bog, ice, light, region, move)"
        )),
    }
}

impl TouchUp {
    pub fn parse(text: &str) -> Result<Self, String> {
        let mut header = None;
        let mut changes = Vec::new();
        for (line, raw) in (1..).zip(text.lines()) {
            let raw = raw.trim();
            if raw.is_empty() || raw.starts_with('#') {
                continue;
            }
            let fail = |e: String| format!("line {line}: {e}");
            if header.is_none() {
                let tokens: Vec<&str> = raw.split_whitespace().collect();
                let bad = || fail("the first line must be `map <seed> <16 hex digits>`".into());
                let ["map", seed, hash] = tokens[..] else {
                    return Err(bad());
                };
                if hash.len() != 16 || !hash.bytes().all(|b| b.is_ascii_hexdigit()) {
                    return Err(bad());
                }
                header = Some((
                    seed.parse::<i64>().map_err(|_| bad())?,
                    hash.to_ascii_lowercase(),
                ));
                continue;
            }
            let (change, reason) = raw.split_once(':').unwrap_or((raw, ""));
            let (change, reason) = (change.trim(), reason.trim());
            if reason.is_empty() {
                return Err(fail("a reason is required: `<change> : <reason>`".into()));
            }
            changes.push(Change {
                line,
                text: change.to_owned(),
                reason: reason.to_owned(),
                op: operation(change).map_err(fail)?,
            });
        }
        let (seed, hash) = header.ok_or("no `map <seed> <hash>` line")?;
        Ok(Self {
            seed,
            hash,
            changes,
        })
    }

    /// The number of change lines.
    pub fn changes(&self) -> usize {
        self.changes.len()
    }

    /// The change lines, in file order.
    pub fn lines(&self) -> &[Change] {
        &self.changes
    }

    /// Refuses a file written for another seed or another version of the map.
    fn belongs_to(&self, untouched: &MapExport) -> Result<(), String> {
        if untouched.map.seed != self.seed {
            return Err(format!(
                "the file is for seed {}, the map is seed {}",
                self.seed, untouched.map.seed
            ));
        }
        let hash = content_hash(untouched)?;
        if hash[..16] != self.hash {
            return Err(format!(
                "the file was written for another version of seed {}: it says {}, the map is {}",
                self.seed,
                self.hash,
                &hash[..16]
            ));
        }
        Ok(())
    }

    /// The lines replayed in order, without the acceptance checks.
    pub fn draft(&self, untouched: &MapExport) -> Result<Draft, String> {
        self.belongs_to(untouched)?;
        let mut draft = Draft {
            map: untouched.clone(),
            spots: Vec::new(),
            error: None,
        };
        let mut moves = 0;
        for change in &self.changes {
            moves += usize::from(matches!(change.op, Op::Move(..)));
            let next = if moves > MAX_MOVES {
                Err(format!("at most {MAX_MOVES} moves on one map"))
            } else {
                step(&draft.map, untouched, change)
            };
            match next {
                Ok(next) => {
                    draft.spots.push(changed_tiles(&draft.map.map, &next.map));
                    draft.map = next;
                }
                Err(e) => {
                    draft.error = Some(format!("line {}: {e}", change.line));
                    break;
                }
            }
        }
        Ok(draft)
    }

    /// The touched map, its hash recomputed; an error naming the line that broke a rule.
    pub fn apply(&self, untouched: &MapExport) -> Result<MapExport, String> {
        self.belongs_to(untouched)?;
        if self.changes.is_empty() {
            return Ok(untouched.clone());
        }
        let before = check(untouched);
        if !before.is_empty() {
            return Err(format!(
                "seed {} may not be touched: the untouched map already fails: {}",
                self.seed,
                before.join(", ")
            ));
        }
        let draft = self.draft(untouched)?;
        if let Some(e) = draft.error {
            return Err(e);
        }
        if check(&draft.map).is_empty() {
            return Ok(draft.map);
        }
        // Name the first line after which a check fails.
        let mut map = untouched.clone();
        for change in &self.changes {
            map = step(&map, untouched, change)?;
            let failed = check(&map);
            if !failed.is_empty() {
                return Err(format!(
                    "line {}: the map after `{}` fails: {}",
                    change.line,
                    change.text,
                    failed.join(", ")
                ));
            }
        }
        Err("the touched map fails its checks".into())
    }
}

/// Every rule an untouched natural map passes that `export` does not, by name; empty when it passes.
///
/// The generator's rules mirror the gates at the end of `Pipeline::build_attempt`
/// (`rh-sim/src/mapgen/pipeline/mod.rs`), in its order: `tail::shape_gate`, `terrain_gate::validate`,
/// `SignatureContext::intact`, `certify` (strict, all zones), each anchor's `style_zones::guarantees`. A gate added
/// there must be added here. Then what the server and `map_atlas` ask: `MapExport::validate`, `admit`, the boards.
pub fn check(export: &MapExport) -> Vec<String> {
    let m = &export.map;
    let mut failed: Vec<String> = Vec::new();
    let arena = into_arena(export.clone());
    if let Err(e) = &arena {
        failed.push(format!("validate ({e})"));
    }
    let zones: Vec<u8> = m
        .region_grid
        .iter()
        .map(|&r| if r <= 5 { r } else { 0 })
        .collect();
    match tail::shape_gate(&tail::DEFAULT_DEFINITION, &m.tiles, &m.feature_grid, &zones) {
        Ok(None) => {}
        Ok(Some(r)) => failed.push(format!("shape ({})", r.source_reason())),
        Err(e) => failed.push(format!("shape ({e:?})")),
    }
    let gate = terrain_gate::Options {
        styled: true,
        prop_kinds: None,
    };
    match terrain_gate::validate(m, &gate) {
        Ok(problems) => failed.extend(problems.into_iter().map(|p| format!("terrain ({p})"))),
        Err(e) => failed.push(format!("terrain ({e:?})")),
    }
    // A saved map may hold either grand arena.
    let layout = if m.coliseum.is_round() {
        coliseum::round_layout()
    } else {
        coliseum::grand_layout()
    };
    if !SignatureContext::new(&layout).intact(m) {
        failed.push("signature-intact".into());
    }
    let all = certify::Options {
        styled: true,
        zone: true,
        strict: certify::Strict::All,
    };
    match certify::certify(m, &all) {
        Ok(certificate) => failed.extend(certificate.failures.into_iter().map(|f| {
            if f.subject.is_empty() {
                f.rule.to_owned()
            } else {
                format!("{} ({})", f.rule, f.subject)
            }
        })),
        Err(e) => failed.push(format!("certify ({e:?})")),
    }
    // Of a frame, the guarantees read the anchor and (`crater-clear-of-lava`) the lava the volcano wrote: the LOW lava
    // cells, which the finished map still holds. The rule itself leaves out those inside the cone's box.
    let lava: Vec<(u32, u8, u8)> = (0u32..)
        .zip(m.tiles.iter().zip(&m.terrain))
        .filter(|(_, (&tile, &terrain))| tile == TILE_LOW && terrain == LAVA)
        .map(|(i, (&tile, &terrain))| (i, tile, terrain))
        .collect();
    for anchor in &m.anchors {
        let frame = LandmarkFrame {
            anchor: anchor.clone(),
            landing: None,
            marks: Vec::new(),
            features: Vec::new(),
            cells: lava.clone(),
        };
        for g in style_zones::guarantees(anchor.zone) {
            if !(g.check)(m, &frame) {
                failed.push(g.rule.to_owned());
            }
        }
    }
    if let Ok(arena) = arena {
        if let Err(e) = admit(arena) {
            failed.push(format!("admit ({e})"));
        } else if let Some(k) = review::first_refused_board(export, BOARDS) {
            failed.push(format!("board (refuses board {k} of {BOARDS})"));
        }
    }
    failed.dedup();
    failed
}

fn centre_tile(p: WorldPt) -> (i32, i32) {
    ((p.x / TILE) as i32, (p.y / TILE) as i32)
}

fn centre_of((x, y): (i32, i32)) -> WorldPt {
    WorldPt {
        x: f64::from(x) * TILE + TILE / 2.0,
        y: f64::from(y) * TILE + TILE / 2.0,
    }
}

fn apart(a: (i32, i32), b: (i32, i32)) -> u32 {
    a.0.abs_diff(b.0).max(a.1.abs_diff(b.1))
}

fn near(r: TileRect, (x, y): (i32, i32), margin: i32) -> bool {
    x >= r.x - margin
        && y >= r.y - margin
        && x < r.x + r.w as i32 + margin
        && y < r.y + r.h as i32 + margin
}

fn index(m: &GameMapData, (x, y): (i32, i32)) -> Result<usize, String> {
    if x < 0 || y < 0 || x >= m.w as i32 || y >= m.h as i32 {
        return Err(format!("{x},{y} is off the map"));
    }
    Ok(y as usize * m.w as usize + x as usize)
}

fn sides(m: &GameMapData, i: usize) -> impl Iterator<Item = usize> {
    let (w, len) = (m.w as usize, m.tiles.len());
    [
        (i % w > 0).then(|| i - 1),
        (i % w + 1 < w).then(|| i + 1),
        i.checked_sub(w),
        (i + w < len).then_some(i + w),
    ]
    .into_iter()
    .flatten()
}

fn owner(m: &GameMapData, i: usize) -> Option<usize> {
    usize::from(m.feature_grid[i]).checked_sub(1)
}

/// The bush that owns the tile: cover to hide in, which its class and terrain do not show.
fn bush(m: &GameMapData, i: usize) -> Option<usize> {
    owner(m, i).filter(|&k| m.features[k].kind == FeatureKind::Bush)
}

/// Refuses a move that would put a chest, spawn or camp's ground at `at` on a bush.
fn clear_of_bush(m: &GameMapData, at: (i32, i32)) -> Result<(), String> {
    if index(m, at).is_ok_and(|i| bush(m, i).is_some()) {
        return Err(format!(
            "{},{} is in a bush, where no chest, spawn or camp may move",
            at.0, at.1
        ));
    }
    Ok(())
}

fn landmark_feature(kind: FeatureKind) -> bool {
    signature::landmark_kind(kind) || kind == FeatureKind::Hall
}

/// The tile's index, unless nothing there may be changed.
fn allowed(m: &GameMapData, at: (i32, i32)) -> Result<usize, String> {
    let i = index(m, at)?;
    let what = if near(m.coliseum.rect, at, COLISEUM_MARGIN) {
        "the coliseum and the tiles round it"
    } else if m
        .anchors
        .iter()
        .any(|a| near(a.footprint, at, FOOTPRINT_MARGIN))
    {
        "a landmark's ground"
    } else if m
        .anchors
        .iter()
        .flat_map(|a| &a.entrance)
        .any(|p| apart((p.x, p.y), at) <= ENTRANCE_MARGIN as u32)
    {
        "the way into a landmark"
    } else if owner(m, i).is_some_and(|k| landmark_feature(m.features[k].kind)) {
        "a tile of a landmark"
    } else if !(1..=5).contains(&m.region_grid[i]) {
        "outside the five regions"
    } else {
        return Ok(i);
    };
    Err(format!("{},{} is {what}, which may not change", at.0, at.1))
}

/// `map` with one more line, its derived records settled and its hash recomputed.
fn step(map: &MapExport, untouched: &MapExport, change: &Change) -> Result<MapExport, String> {
    let mut next = map.clone();
    let m = &mut next.map;
    match &change.op {
        Op::Floor(places) => {
            for &at in places {
                let i = allowed(m, at)?;
                m.tiles[i] = TILE_FLOOR;
                m.terrain[i] = 0;
                m.feature_grid[i] = 0;
            }
        }
        Op::Wall(places) => {
            for &at in places {
                let i = allowed(m, at)?;
                if m.tiles[i] == TILE_WALL && m.terrain[i] == 0 {
                    continue;
                }
                let infill = m
                    .features
                    .iter()
                    .position(|f| {
                        f.kind == FeatureKind::Infill && f.zone.code() == m.region_grid[i]
                    })
                    .and_then(|k| u8::try_from(k + 1).ok())
                    .ok_or("the region has no infill feature to own a wall")?;
                m.tiles[i] = TILE_WALL;
                m.terrain[i] = 0;
                m.feature_grid[i] = infill;
            }
        }
        Op::Ground(k, places) => grow(m, GROUND[*k], places)?,
        Op::Region(zone, places) => repaint(m, *zone, places)?,
        Op::Move(thing, to) => relocate(m, &untouched.map, thing, *to)?,
    }
    let changed = (0..m.tiles.len())
        .filter(|&i| {
            let u = &untouched.map;
            (m.tiles[i], m.terrain[i], m.region_grid[i])
                != (u.tiles[i], u.terrain[i], u.region_grid[i])
                || bush(m, i) != bush(u, i)
        })
        .count();
    if changed > MAX_CHANGED_TILES {
        return Err(format!(
            "{changed} tiles changed, at most {MAX_CHANGED_TILES} on one map"
        ));
    }
    settle(m, &untouched.map);
    next.legacy_map_hash_u32 =
        u32::from_str_radix(&map_hash::map_hash(m), 16).map_err(|e| e.to_string())?;
    Ok(next)
}

/// Grows a patch: each tile joins the feature of a neighbour of its own kind and region.
fn grow(
    m: &mut GameMapData,
    (verb, tile, terrain): (&str, u8, u8),
    places: &[(i32, i32)],
) -> Result<(), String> {
    let mut left = Vec::new();
    for &at in places {
        let i = allowed(m, at)?;
        if (m.tiles[i], m.terrain[i]) != (tile, terrain) {
            left.push(i);
        }
    }
    // Passes, so that a patch grows out from its edge whatever order its tiles come in.
    while !left.is_empty() {
        let before = left.len();
        left.retain(|&i| {
            let kin = sides(m, i).find(|&j| {
                (m.tiles[j], m.terrain[j]) == (tile, terrain)
                    && m.region_grid[j] == m.region_grid[i]
                    && owner(m, j).is_some_and(|k| !landmark_feature(m.features[k].kind))
            });
            let Some(j) = kin else { return true };
            (m.tiles[i], m.terrain[i], m.feature_grid[i]) = (tile, terrain, m.feature_grid[j]);
            false
        });
        if left.len() == before {
            let w = m.w as usize;
            return Err(format!(
                "no {verb} of its region lies beside {},{}: a touch-up grows a patch, it does not start one",
                left[0] % w,
                left[0] / w
            ));
        }
    }
    Ok(())
}

/// Moves plain floor to a neighbouring region; its camp territory follows a neighbour there.
fn repaint(m: &mut GameMapData, zone: Zone, places: &[(i32, i32)]) -> Result<(), String> {
    let mut left = Vec::new();
    for &at in places {
        let i = allowed(m, at)?;
        if m.region_grid[i] == zone.code() {
            continue;
        }
        if m.tiles[i] != TILE_FLOOR || m.terrain[i] != 0 || m.feature_grid[i] != 0 {
            return Err(format!(
                "only plain floor changes region; {},{} is not",
                at.0, at.1
            ));
        }
        left.push(i);
    }
    while !left.is_empty() {
        let before = left.len();
        left.retain(|&i| {
            let Some(j) = sides(m, i).find(|&j| m.region_grid[j] == zone.code()) else {
                return true;
            };
            m.region_grid[i] = zone.code();
            m.territory_grid[i] = m.territory_grid[j];
            false
        });
        if left.len() == before {
            let w = m.w as usize;
            return Err(format!(
                "no {} land lies beside {},{}",
                zone.as_str(),
                left[0] % w,
                left[0] / w
            ));
        }
    }
    Ok(())
}

/// `to` when it is near enough to `home` and in the region of `from`, and both may change.
fn destination(
    m: &GameMapData,
    home: (i32, i32),
    from: (i32, i32),
    to: (i32, i32),
) -> Result<WorldPt, String> {
    if apart(home, to) > MAX_MOVE {
        return Err(format!(
            "a move goes at most {MAX_MOVE} tiles; {},{} is {} from {},{}",
            to.0,
            to.1,
            apart(home, to),
            home.0,
            home.1
        ));
    }
    let (a, b) = (allowed(m, from)?, allowed(m, to)?);
    if m.region_grid[a] != m.region_grid[b] {
        return Err("a move may not leave its region".into());
    }
    if m.tiles[b] != TILE_FLOOR {
        return Err(format!("{},{} is not floor", to.0, to.1));
    }
    clear_of_bush(m, to)?;
    Ok(centre_of(to))
}

fn relocate(
    m: &mut GameMapData,
    untouched: &GameMapData,
    thing: &Thing,
    to: (i32, i32),
) -> Result<(), String> {
    match thing {
        Thing::Chest(from) => {
            let k = m
                .crate_spots
                .iter()
                .position(|&p| centre_tile(p) == *from)
                .ok_or_else(|| format!("no chest at {},{}", from.0, from.1))?;
            if m.crate_spots.iter().any(|&p| centre_tile(p) == to) {
                return Err("a chest stands there already".into());
            }
            let new = destination(m, centre_tile(untouched.crate_spots[k]), *from, to)?;
            let old = m.crate_spots[k];
            m.crate_spots[k] = new;
            for p in m.regions.iter_mut().flat_map(|r| &mut r.chest_spots) {
                if *p == old {
                    *p = new;
                }
            }
        }
        Thing::Spawn(from) => {
            let k = m
                .spawn_pool
                .iter()
                .position(|s| centre_tile(WorldPt { x: s.x, y: s.y }) == *from)
                .ok_or_else(|| format!("no spawn at {},{}", from.0, from.1))?;
            let home = untouched.spawn_pool[k];
            let home = centre_tile(WorldPt {
                x: home.x,
                y: home.y,
            });
            let new = destination(m, home, *from, to)?;
            (m.spawn_pool[k].x, m.spawn_pool[k].y) = (new.x, new.y);
            for region in &mut m.regions {
                region.spawns = m
                    .spawn_pool
                    .iter()
                    .filter(|s| s.zone == region.id)
                    .map(|s| WorldPt { x: s.x, y: s.y })
                    .collect();
            }
            let most = m.regions.iter().map(|r| r.spawns.len()).max().unwrap_or(0);
            m.spawns = (0..most)
                .flat_map(|n| m.regions.iter().filter_map(move |r| r.spawns.get(n)))
                .copied()
                .collect();
        }
        Thing::Camp(id) => {
            let k = m
                .camps
                .iter()
                .position(|c| c.id == *id)
                .ok_or_else(|| format!("no camp {id:?}"))?;
            if m.features
                .iter()
                .any(|f| f.kind == FeatureKind::Crater && f.p.first() == Some(&(k as i32)))
            {
                return Err(format!(
                    "camp {id} has a crater pinned to its centre; it cannot move"
                ));
            }
            let at = |c: &CampDef| centre_tile(WorldPt { x: c.x, y: c.y });
            let old = WorldPt {
                x: m.camps[k].x,
                y: m.camps[k].y,
            };
            let new = destination(m, at(&untouched.camps[k]), at(&m.camps[k]), to)?;
            let shift = |p: &mut WorldPt| {
                p.x += new.x - old.x;
                p.y += new.y - old.y;
            };
            // The clearing round the new centre, and each mob spot, which may lie outside it.
            for dy in -CLEARING..=CLEARING {
                for dx in -CLEARING..=CLEARING {
                    clear_of_bush(m, (to.0 + dx, to.1 + dy))?;
                }
            }
            for mut spot in m.camps[k].spots.clone() {
                shift(&mut spot);
                clear_of_bush(m, centre_tile(spot))?;
            }
            let camp = &mut m.camps[k];
            (camp.x, camp.y, camp.chest) = (new.x, new.y, new);
            camp.spots.iter_mut().for_each(shift);
            for view in m.regions.iter_mut().flat_map(|r| &mut r.mob_camps) {
                if view.id == *id {
                    (view.x, view.y) = (new.x, new.y);
                    view.spots.iter_mut().for_each(shift);
                }
            }
        }
    }
    Ok(())
}

/// The records derived from the grids, recomputed where they moved and left as the generator wrote them elsewhere.
fn settle(m: &mut GameMapData, untouched: &GameMapData) {
    let (w, len) = (m.w as usize, m.tiles.len());
    let xy = |i: usize| ((i % w) as i32, (i / w) as i32);
    for (k, f) in m.features.iter_mut().enumerate() {
        let id = k + 1;
        let same = (0..len).all(|i| {
            (usize::from(m.feature_grid[i]) == id) == (usize::from(untouched.feature_grid[i]) == id)
        });
        if same {
            f.tiles = untouched.features[k].tiles;
            f.bbox = untouched.features[k].bbox;
            continue;
        }
        let cells: Vec<usize> = (0..len)
            .filter(|&i| usize::from(m.feature_grid[i]) == id)
            .collect();
        f.tiles = cells.len() as u32;
        let columns = cells.iter().map(|&i| xy(i).0);
        let rows = cells.iter().map(|&i| xy(i).1);
        if let (Some(x0), Some(x1), Some(y0), Some(y1)) = (
            columns.clone().min(),
            columns.max(),
            rows.clone().min(),
            rows.max(),
        ) {
            f.bbox = TileRect {
                x: x0,
                y: y0,
                w: (x1 - x0 + 1) as u32,
                h: (y1 - y0 + 1) as u32,
            };
        }
        if f.kind == FeatureKind::Mere {
            if let Some(ice) = f.p.get_mut(1) {
                *ice = cells
                    .iter()
                    .filter(|&&i| m.terrain[i] == GROUND[2].2)
                    .count() as i32;
            }
        }
    }
    for region in &mut m.regions {
        region.area = m
            .region_grid
            .iter()
            .filter(|&&r| r == region.id.code())
            .count() as u32;
    }
    for (k, camp) in m.camps.iter_mut().enumerate() {
        let id = k + 1;
        let floor = |map_tiles: &[u8], territory: &[u8], i: usize| {
            map_tiles[i] == TILE_FLOOR && usize::from(territory[i]) == id
        };
        let old = &untouched.camps[k];
        let same = (camp.x, camp.y) == (old.x, old.y)
            && (0..len).all(|i| {
                floor(&m.tiles, &m.territory_grid, i)
                    == floor(&untouched.tiles, &untouched.territory_grid, i)
            });
        if same {
            (camp.area, camp.radius) = (old.area, old.radius);
            continue;
        }
        let (cx, cy) = centre_tile(WorldPt {
            x: camp.x,
            y: camp.y,
        });
        let (mut area, mut far) = (0, 0i32);
        for i in (0..len).filter(|&i| floor(&m.tiles, &m.territory_grid, i)) {
            let (x, y) = xy(i);
            area += 1;
            far = far.max((x - cx).pow(2) + (y - cy).pow(2));
        }
        camp.area = area;
        camp.radius = f64::from(far).sqrt() * TILE;
    }
}

/// The tiles that differ between two maps of one size: collision, terrain, region or owner; the old and new tile of a
/// moved chest or spawn; the clearing round the old and new centre of a moved camp.
pub fn changed_tiles(a: &GameMapData, b: &GameMapData) -> BTreeSet<usize> {
    let mut out: BTreeSet<usize> = (0..a.tiles.len())
        .filter(|&i| {
            (
                a.tiles[i],
                a.terrain[i],
                a.region_grid[i],
                a.feature_grid[i],
            ) != (
                b.tiles[i],
                b.terrain[i],
                b.region_grid[i],
                b.feature_grid[i],
            )
        })
        .collect();
    let mut mark = |p: WorldPt, reach: i32| {
        let (x, y) = centre_tile(p);
        for dy in -reach..=reach {
            for dx in -reach..=reach {
                if let Ok(i) = index(a, (x + dx, y + dy)) {
                    out.insert(i);
                }
            }
        }
    };
    for (&p, &q) in a.crate_spots.iter().zip(&b.crate_spots) {
        if p != q {
            mark(p, 0);
            mark(q, 0);
        }
    }
    for (p, q) in a.spawn_pool.iter().zip(&b.spawn_pool) {
        if p != q {
            mark(WorldPt { x: p.x, y: p.y }, 0);
            mark(WorldPt { x: q.x, y: q.y }, 0);
        }
    }
    for (p, q) in a.camps.iter().zip(&b.camps) {
        if (p.x, p.y) != (q.x, q.y) {
            mark(WorldPt { x: p.x, y: p.y }, CLEARING);
            mark(WorldPt { x: q.x, y: q.y }, CLEARING);
        }
    }
    out
}

/// A touched map's decoration: the untouched map's, except within 1 tile of a changed spot, where it is the touched
/// map's own. Both are seeded by the untouched map's hash, so what lies away from a change stays where it was.
pub(super) fn dressing(
    untouched: &MapExport,
    touched: &MapExport,
    rules: &rh_mapdress::Rules,
) -> rh_mapdress::Dressing {
    let seed = u64::from(untouched.legacy_map_hash_u32);
    let old = rh_mapdress::dress_natural(&untouched.map, seed, rules);
    let new = rh_mapdress::dress_natural(&touched.map, seed, rules);
    let (w, h) = (touched.map.w as i32, touched.map.h as i32);
    let mut beside = vec![false; touched.map.tiles.len()];
    for i in changed_tiles(&untouched.map, &touched.map) {
        let (x, y) = (i as i32 % w, i as i32 / w);
        for ny in (y - 1).max(0)..=(y + 1).min(h - 1) {
            for nx in (x - 1).max(0)..=(x + 1).min(w - 1) {
                beside[(ny * w + nx) as usize] = true;
            }
        }
    }
    let at = |p: &rh_mapdress::DressProp| {
        let i = (usize::from(p.y) / 32) * w as usize + usize::from(p.x) / 32;
        beside.get(i).copied().unwrap_or(false)
    };
    let near: Vec<_> = new.props.into_iter().filter(|p| at(p)).collect();
    let mut props: Vec<_> = old.props.into_iter().filter(|p| !at(p)).collect();
    props.truncate(rh_mapdress::MAX_PROPS.saturating_sub(near.len()));
    props.extend(near);
    let ground_variants = old
        .ground_variants
        .iter()
        .zip(&new.ground_variants)
        .enumerate()
        .map(|(i, (&a, &b))| if beside[i] { b } else { a })
        .collect();
    rh_mapdress::Dressing {
        props,
        ground_variants,
    }
}

/// Floor tiles of `after` with rock or a low wall on two opposite sides where `before` had none: passages one tile wide
/// that a touch-up newly makes, each with the way it runs.
pub fn new_narrow_passages(
    before: &GameMapData,
    after: &GameMapData,
) -> Vec<(i32, i32, &'static str)> {
    let w = after.w as usize;
    let narrow = |m: &GameMapData, i: usize, step: usize| {
        m.tiles[i] == TILE_FLOOR
            && m.tiles[i - step] != TILE_FLOOR
            && m.tiles[i + step] != TILE_FLOOR
    };
    let mut out = Vec::new();
    for i in w..after.tiles.len().saturating_sub(w) {
        for (step, runs) in [(1, "north-south"), (w, "east-west")] {
            if narrow(after, i, step) && !narrow(before, i, step) {
                out.push(((i % w) as i32, (i / w) as i32, runs));
            }
        }
    }
    out
}
