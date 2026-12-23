//! Oracle of P-MAPGEN-SIG-SCALE-4: in signature mode the Fire volcano IS the owner-approved blueprint
//! (`docs/landmarks/blueprints/volcano.txt`; owner decision 2026-11-13, requirements L1 and L4, ADR 0028 rule G9;
//! amended by the owner decisions of 2026-11-14): one size (22 x 22, "22 across"), one layout, centred in the Fire
//! zone's reserved site's 30 x 30 inner rect in one of eight orientations, its front toward the coliseum; and one lava
//! flow leaves it from each outlet run, away from the cone, with the pools it ends in (none, one or several), without a
//! ford no one planned. One flow, not always the middle one, gets clearly further than the others. (P-MAP-LAVA-1, owner
//! request of 2026-12-22, "not just 3 directional flows"; until then three straight streams of 7-10, 10-14 and 7-10
//! tiles, two wide, each with one pool. Their shape is measured in `mapgen_lava_field.rs`.) The two rule changes of 2026-11-14 are pinned here too: a signature landmark's own lava is exempt
//! from terrain rule T5 (a LOW tile more than 4 tiles from floor), in the terrain gate and the certifier, and nothing
//! else is; and the Fire fan (below) is kept clear of camp halos and legacy landmark buildings. The zone fairness rule
//! (largest zone floor at most 1.15 times the smallest) is unchanged. Guarantees are hard (no tolerance); the lava
//! window and the attempt bounds are PROVISIONAL targets the implementer measures for the owner (the brief, "Numbers to
//! measure and report"). No legacy counterpart (DEV-020). Seeds 1-32, option on (no decor), `certified_styled`,
//! generated once per test binary. Brief: `docs/backlog/packets/P-MAPGEN-SIG-SCALE-4.md`.
//!
//! Definitions (tile units; x to the right, y down, the map's tile index `y * w + x`):
//! * the drawing: the lines of `volcano.txt` that do not start with `;` and are not empty; grid tile (gx, gy) is
//!   character gx of line gy. `#`, `X`, `H` are walls (terrain 0); `~` and `O` lava (LOW, terrain lava); `.` plain floor.
//!   Its front is the bottom, +gy. The outlet runs: the `O` tiles of the front row (gy = 21), in grid order left
//!   (gx 3-4), middle (10-11), right (17-18).
//! * the site: the Fire `ReservedSite` of the accepted attempt's prefix; its inner rect: the site shrunk by the core band
//!   (`DEFAULT_DEFINITION.bands[0]`) on every side (30 x 30); its centre tile: (rect.x + rect.w / 2, rect.y + rect.h / 2).
//!   The box: the inner rect shrunk by (30 - 22) / 2 = 4 on every side (22 x 22, centred).
//! * an orientation: a front direction u (one of (1, 0), (-1, 0), (0, 1), (0, -1)) and a mirror flag; r = (u.1, -u.0)
//!   unmirrored, -r mirrored. The drawing turned is g -> gx * r + gy * u; its box, translated so that its corner nearest
//!   the map origin is the box's, is the box. `grid_of` is the inverse (r and u are orthonormal), defined for every map
//!   tile, so a stream outside the box has grid coordinates too.
//! * the volcano: the one `Volcano` feature (index k); it equals the drawing under an orientation when every grid tile's
//!   map tile is: for a wall glyph a wall owned by the volcano with terrain 0; for `~` and `O` LOW with the lava terrain
//!   owned by the volcano; for `.` floor not owned by the volcano; and the volcano owns no other tile.
//! * a stream, a pool: a `LavaStream`, a `LavaPool` feature; its lava: the LOW lava tiles it owns. "Touches": Chebyshev
//!   distance at most 1.
//! * a flow: a stream with the pools listed after it, up to the next stream; the flows come in run order, and each
//!   stream's lava touches its run. A flow's reach: the straight distance from its lava tile nearest the middle of the
//!   cone's box to its furthest one.
//! * no ford: where two lava tiles of the flows touch at a corner, one of the two tiles beside both is not floor (else an
//!   8-connected walker crosses there). A crust, floor a tile or more wide between two pieces, is meant.
//! * front toward the coliseum: f = the DIR16 index of the largest dot product with (CX - t.x, CY - t.y), first on a tie;
//!   u is the dominant axis of `DIR16[f]` (x on a tie).
//! * the Fire fan (owner decision 2026-11-14): with u the front axis read at the Fire site's centre tile (the dominant
//!   axis of `front(t)`, x on a tie; on the built volcano t is the Fire anchor's centre and u the axis of the anchor's
//!   `front`, the axis the drawing's front row faces) and the inner rect
//!   (x0, y0)-(x1, y1) inclusive, the rectangle of the 14 (`fan_depth()`) tile rows or columns just beyond the inner
//!   rect's side that faces u, as wide as that side plus 14 (`fan_side()`) tiles on each end; clipped to the map. For
//!   u = (0, 1): x0 - 14 ..= x1 + 14 by y1 + 1 ..= y1 + 14; the other three by symmetry.
//! * far from floor (terrain rule T5, `certify::rules::R.snap` = 4): a tile whose 4-connected step distance through any
//!   tiles to the nearest floor tile exceeds 4 (the terrain gate's and the certifier's own measure).
//! * a signature landmark feature: a feature of kind `Volcano`, `LavaStream`, `LavaPool`, `Church`, `Graveyard`,
//!   `BogTree` or `Cave`.
//! * a camp's halo: the certifier's (as `mapgen_signature_reserve.rs`): tiles camp tile + (dx, dy), |dx|, |dy| <=
//!   `R.protection_span`, for which some |ox|, |oy| <= `R.halo` has (dx + ox)^2 + (dy + oy)^2 <= `R.clearing`^2.
//! * a legacy landmark building's tile: a tile the feature grid gives to a feature of kind `Landmark` (the legacy
//!   landmark stage's buildings).
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureJob, FeatureKind, GameMapData, TileRect, Zone};
use rh_sim::mapgen::certify::rules::R;
use rh_sim::mapgen::coliseum::{CX, CY};
use rh_sim::mapgen::landmarks::recipe_support::DIR16;
use rh_sim::mapgen::landmarks::signature::blueprint::{
    dir16, EntranceRule, Glyph, Legality, Placement, Write,
};
use rh_sim::mapgen::landmarks::signature::spec::{specs, FeatureAnchor, FeatureSpec};
use rh_sim::mapgen::landmarks::signature::{Placed, SignatureContext, DEFAULT_DEFINITION};
use rh_sim::mapgen::landmarks::stage::LandmarkStage;
use rh_sim::mapgen::landmarks::{recipes, stage};
use rh_sim::mapgen::{attempt, certify, coliseum, pipeline, terrain_gate};
use std::collections::{BTreeMap, BTreeSet, VecDeque};
use std::sync::OnceLock;

type Cell = (i32, i32);

// ---------------------------------------------------------------------------------------------------------------------
// The numbers (functions, not consts: `tests/content.rs` reads consts as unregistered tunables).
// ---------------------------------------------------------------------------------------------------------------------

/// The approved drawing, read from the docs (the owner's copy; the generator carries a byte-equal copy in the crate).
fn approved() -> &'static str {
    include_str!("../../../docs/landmarks/blueprints/volcano.txt")
}

/// The drawing's side (owner decision 2026-11-14: "22 across").
fn side() -> i32 {
    22
}

/// The side of the Fire site's inner rect the drawing is centred in (unchanged: the 34 site less the 2-tile apron).
fn inner_side() -> i32 {
    30
}

/// The outlet runs, grid order: left, middle, right (header definition).
fn runs() -> [[Cell; 2]; 3] {
    [
        [(3, 21), (4, 21)],
        [(10, 21), (11, 21)],
        [(17, 21), (18, 21)],
    ]
}

/// The ranges the outlet runs' lengths are drawn from (requirement L4, lengths by the owner decision of 2026-11-14), per
/// run in grid order, inclusive. Since P-MAP-LAVA-1 the drawn lengths say how far the main flow gets, not how long each is.
fn owner_len() -> [(i32, i32); 3] {
    [(7, 10), (10, 14), (7, 10)]
}

/// The owner's Fire fan (decision 2026-11-14): depth and the tiles added on each side of the inner rect's width.
fn fan_depth() -> i32 {
    14
}

fn fan_side() -> i32 {
    14
}

/// The Fire zone's lava per map, inclusive. The cone holds 136 lava tiles (130 `~`, 6 `O`). 200-270 until P-MAP-LAVA-1,
/// which gives the flows width (the upper end approved by the coordinator, 2026-12-22).
fn provisional_lava_window() -> (usize, usize) {
    (200, 310)
}

/// The attempts `certified_styled` tries per seed.
fn attempt_limit() -> u64 {
    16
}

/// PROVISIONAL (not set by the owner; the implementer measures it and the coordinator finalises it): the worst attempt
/// index over seeds 1-32. The measured prototype's worst over seeds 1-64 was 10; 12 with headroom.
fn worst_attempt_allowed() -> u64 {
    12
}

/// PROVISIONAL (not set by the owner; the implementer measures it and the coordinator finalises it): the attempts seeds
/// 1-32 use in all. The measured prototype used 210 over seeds 1-64: 105 scaled to 32 seeds, plus about 30%: 137.
fn attempts_allowed() -> u64 {
    137
}

/// The certifier's zone fairness rule (`zone-floor-share`), unchanged by the owner decision of 2026-11-14.
fn floor_share() -> f64 {
    1.15
}

/// The signature landmark kinds (header definition).
fn signature_kinds() -> [FeatureKind; 7] {
    [
        FeatureKind::Volcano,
        FeatureKind::LavaStream,
        FeatureKind::LavaPool,
        FeatureKind::Church,
        FeatureKind::Graveyard,
        FeatureKind::BogTree,
        FeatureKind::Cave,
    ]
}

// ---------------------------------------------------------------------------------------------------------------------
// The drawing and the orientations.
// ---------------------------------------------------------------------------------------------------------------------

fn grid() -> Vec<&'static [u8]> {
    approved()
        .lines()
        .filter(|l| !l.starts_with(';') && !l.is_empty())
        .map(str::as_bytes)
        .collect()
}

fn tiles_of(cs: &[u8]) -> Vec<Cell> {
    let mut out = Vec::new();
    for (gy, row) in grid().iter().enumerate() {
        for (gx, ch) in row.iter().enumerate() {
            if cs.contains(ch) {
                out.push((gx as i32, gy as i32));
            }
        }
    }
    out
}

/// One orientation: front direction and mirror flag.
type Orientation = (Cell, bool);

fn orientations() -> [Orientation; 8] {
    let mut out = [((0, 0), false); 8];
    for (k, u) in [(1, 0), (-1, 0), (0, 1), (0, -1)].into_iter().enumerate() {
        out[2 * k] = (u, false);
        out[2 * k + 1] = (u, true);
    }
    out
}

/// The drawing's turn of grid direction or tile `g` (header definition), about grid (0, 0).
fn turn(o: Orientation, g: Cell) -> Cell {
    let (u, mirrored) = o;
    let s = if mirrored { -1 } else { 1 };
    let r = (s * u.1, -s * u.0);
    (g.0 * r.0 + g.1 * u.0, g.0 * r.1 + g.1 * u.1)
}

/// The map tile grid (0, 0) lands on when the turned box's corner nearest the map origin is `corner`.
fn origin(o: Orientation, corner: Cell) -> Cell {
    let far = side() - 1;
    let ts = [(0, 0), (far, 0), (0, far), (far, far)].map(|g| turn(o, g));
    let lo = ts.iter().fold(ts[0], |m, c| (m.0.min(c.0), m.1.min(c.1)));
    (corner.0 - lo.0, corner.1 - lo.1)
}

/// Where grid tile `g` lands (header definition).
fn place(o: Orientation, corner: Cell, g: Cell) -> Cell {
    let (a, d) = (origin(o, corner), turn(o, g));
    (a.0 + d.0, a.1 + d.1)
}

/// The grid coordinates of map point `p` (real, so a tile's centre is `x + 0.5` on the map and `gx + 0.5` in the grid).
fn grid_of(o: Orientation, corner: Cell, p: (f64, f64)) -> (f64, f64) {
    let (u, mirrored) = o;
    let s = if mirrored { -1 } else { 1 };
    let r = (s * u.1, -s * u.0);
    let a = origin(o, corner);
    // Tile (x, y) is the grid tile g with g's centre at the map tile's centre: compare centres.
    let (px, py) = (p.0 - f64::from(a.0) - 0.5, p.1 - f64::from(a.1) - 0.5);
    (
        px * f64::from(r.0) + py * f64::from(r.1) + 0.5,
        px * f64::from(u.0) + py * f64::from(u.1) + 0.5,
    )
}

// ---------------------------------------------------------------------------------------------------------------------
// Maps.
// ---------------------------------------------------------------------------------------------------------------------

fn on_options() -> pipeline::Options {
    pipeline::Options {
        decor: false,
        signature: true,
        ..pipeline::Options::default()
    }
}

/// One seed: the finished map, the accepted attempt's prefix, and its Landmarks phase (stage and `Placed`).
struct Landed {
    seed: i64,
    map: GameMapData,
    prefix: attempt::AttemptState,
    stage: LandmarkStage,
    placed: Placed,
}

fn landmarks_phase(seed: i64, n: u64) -> Option<(attempt::AttemptState, LandmarkStage, Placed)> {
    let fixed = coliseum::fixed_layout();
    let context = attempt::AttemptContext::new(&fixed);
    let frame = attempt::begin_attempt_signature(&context, seed, n, true).expect("prefix input")?;
    let mut st = stage::StageContext::new(&fixed)
        .apply(&frame, &recipes::Recipes::default())
        .expect("stage input")?;
    let placed = SignatureContext::new(&fixed)
        .apply(&frame, &mut st)
        .expect("signature input")?;
    Some((frame.state, st, placed))
}

fn on_maps() -> &'static Vec<(i64, Option<Landed>)> {
    static MAPS: OnceLock<Vec<(i64, Option<Landed>)>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::fixed_layout();
        let generator = pipeline::Pipeline::new(&fixed);
        (1..=32)
            .map(|seed| {
                let landed = generator
                    .certified_styled(seed, on_options())
                    .expect("generator error")
                    .map(|map| {
                        let (prefix, stage, placed) = landmarks_phase(seed, map.attempt)
                            .unwrap_or_else(|| {
                                panic!("seed {seed}: the accepted attempt's Landmarks phase")
                            });
                        Landed {
                            seed,
                            map,
                            prefix,
                            stage,
                            placed,
                        }
                    });
                (seed, landed)
            })
            .collect()
    })
}

/// Every seed gives a map (G2, G5: a landmark is never a reason to lose a seed).
fn maps() -> impl Iterator<Item = &'static Landed> {
    on_maps().iter().map(|(seed, l)| {
        l.as_ref()
            .unwrap_or_else(|| panic!("seed {seed}: no map with the option on"))
    })
}

// ---------------------------------------------------------------------------------------------------------------------
// Helpers.
// ---------------------------------------------------------------------------------------------------------------------

fn at(m: &GameMapData, c: Cell) -> Option<usize> {
    (c.0 >= 0 && c.1 >= 0 && c.0 < m.w as i32 && c.1 < m.h as i32)
        .then(|| (c.1 * m.w as i32 + c.0) as usize)
}

fn cell(m: &GameMapData, i: usize) -> Cell {
    ((i as i32) % m.w as i32, (i as i32) / m.w as i32)
}

fn of_kind(m: &GameMapData, kind: FeatureKind) -> Vec<usize> {
    (0..m.features.len())
        .filter(|&k| m.features[k].kind == kind)
        .collect()
}

fn single(seed: i64, m: &GameMapData, kind: FeatureKind, zone: Zone) -> usize {
    let ks = of_kind(m, kind);
    assert_eq!(ks.len(), 1, "seed {seed}: {} {kind:?} features", ks.len());
    assert_eq!(m.features[ks[0]].zone, zone, "seed {seed}: {kind:?} zone");
    ks[0]
}

fn is_lava(m: &GameMapData, i: usize) -> bool {
    m.tiles[i] == TILE_LOW && m.terrain[i] == DEFAULT_DEFINITION.lava
}

/// The lava tiles feature `k` owns.
fn lava_of(m: &GameMapData, k: usize) -> Vec<Cell> {
    (0..m.feature_grid.len())
        .filter(|&i| usize::from(m.feature_grid[i]) == k + 1 && is_lava(m, i))
        .map(|i| cell(m, i))
        .collect()
}

fn chebyshev(a: Cell, b: Cell) -> i32 {
    (a.0 - b.0).abs().max((a.1 - b.1).abs())
}

fn touches(a: &[Cell], b: &[Cell]) -> bool {
    a.iter().any(|&p| b.iter().any(|&q| chebyshev(p, q) <= 1))
}

/// (x0, y0, x1, y1) of `r` grown by `by` (negative shrinks).
fn grow(r: TileRect, by: i32) -> (i32, i32, i32, i32) {
    (
        r.x - by,
        r.y - by,
        r.x + r.w as i32 - 1 + by,
        r.y + r.h as i32 - 1 + by,
    )
}

/// The Fire site's inner rect of the accepted attempt's prefix, (x0, y0, x1, y1) inclusive, asserted 30 x 30.
fn fire_inner(l: &Landed) -> (i32, i32, i32, i32) {
    let r = l
        .prefix
        .reserved
        .iter()
        .find(|r| r.zone == Zone::Fire)
        .unwrap_or_else(|| panic!("seed {}: no Fire site in the prefix", l.seed));
    let inner = grow(r.rect, -DEFAULT_DEFINITION.bands[0]);
    assert_eq!(
        (inner.2 - inner.0 + 1, inner.3 - inner.1 + 1),
        (inner_side(), inner_side()),
        "seed {}: the Fire site's inner rect {inner:?} is not {} a side",
        l.seed,
        inner_side()
    );
    inner
}

/// The Fire site of the accepted attempt's prefix: (the box's corner, the site's centre tile). The box is the 22 x 22
/// square centred in the 30 x 30 inner rect (header definition).
fn fire_site(l: &Landed) -> (Cell, Cell) {
    let (x0, y0, _, _) = fire_inner(l);
    let m = (inner_side() - side()) / 2;
    (
        (x0 + m, y0 + m),
        (x0 + inner_side() / 2, y0 + inner_side() / 2),
    )
}

fn front(t: Cell) -> u8 {
    let (dx, dy) = (i64::from(CX - t.0), i64::from(CY - t.1));
    let mut best = (0usize, i64::MIN);
    for (k, v) in DIR16.iter().enumerate() {
        let dot = dx * i64::from(v[0]) + dy * i64::from(v[1]);
        if dot > best.1 {
            best = (k, dot);
        }
    }
    best.0 as u8
}

fn axis(f: u8) -> Cell {
    let v = DIR16[usize::from(f)];
    if v[0].abs() >= v[1].abs() {
        (v[0].signum(), 0)
    } else {
        (0, v[1].signum())
    }
}

/// Grid tiles that differ from the drawing under `o` (first one described), and the volcano's tiles off its drawn ones.
fn mismatches(l: &Landed, o: Orientation) -> (usize, Option<String>, usize) {
    let m = &l.map;
    let k = single(l.seed, m, FeatureKind::Volcano, Zone::Fire);
    let (corner, _) = fire_site(l);
    let mut bad = 0;
    let mut first = None;
    let mut drawn = BTreeSet::new();
    for (gy, row) in grid().iter().enumerate() {
        for (gx, &ch) in row.iter().enumerate() {
            let g = (gx as i32, gy as i32);
            let p = place(o, corner, g);
            let Some(i) = at(m, p) else {
                bad += 1;
                first.get_or_insert_with(|| format!("grid {g:?} lands off the map at {p:?}"));
                continue;
            };
            let (tile, terrain, own) = (
                m.tiles[i],
                m.terrain[i],
                usize::from(m.feature_grid[i]) == k + 1,
            );
            let ok = match ch {
                b'#' | b'X' | b'H' => tile == TILE_WALL && own && terrain == 0,
                b'~' | b'O' => own && is_lava(m, i),
                _ => tile == TILE_FLOOR && !own,
            };
            if ch != b'.' {
                drawn.insert(i);
            }
            if !ok {
                bad += 1;
                first.get_or_insert_with(|| {
                    format!(
                        "grid {g:?} '{}' at {p:?}: tile {tile}, terrain {terrain}, owned by the volcano {own}",
                        ch as char
                    )
                });
            }
        }
    }
    let extra = (0..m.feature_grid.len())
        .filter(|&i| usize::from(m.feature_grid[i]) == k + 1 && !drawn.contains(&i))
        .count();
    (bad, first, extra)
}

/// The map tile and glyph every drawn (non-`.`) grid tile lands on under `o`, sorted: what "the landed tiles" of an
/// orientation are.
fn landed_tiles(l: &Landed, o: Orientation) -> Vec<(Cell, u8)> {
    let (corner, _) = fire_site(l);
    let mut out = Vec::new();
    for (gy, row) in grid().iter().enumerate() {
        for (gx, &ch) in row.iter().enumerate() {
            if ch != b'.' {
                let ch = if ch == b'O' || ch == b'~' { b'~' } else { b'#' };
                out.push((place(o, corner, (gx as i32, gy as i32)), ch));
            }
        }
    }
    out.sort();
    out
}

/// The orientation the volcano was drawn under, or a failed assertion naming the closest. The volcano must equal the
/// drawing under at least one of the eight orientations. The owner's 22 x 22 drawing is mirror-symmetric (every row
/// reads the same reversed; the outlet runs mirror onto each other), so a faithful stamp equals it under both mirror
/// states of its front: every orientation it equals must land the same tiles (wall glyphs on the same map tiles, lava
/// glyphs on the same map tiles), and which one was used (the outlet order, the side of each stream, the fan) is read
/// from the Fire frame's landing, which must be one of them. A single exact orientation is returned as is (the frame
/// test compares the landing with it).
fn orientation(l: &Landed) -> Orientation {
    let mut exact = Vec::new();
    let mut closest: Option<(usize, Orientation, Option<String>, usize)> = None;
    for o in orientations() {
        let (bad, first, extra) = mismatches(l, o);
        if bad == 0 && extra == 0 {
            exact.push(o);
        }
        if closest.as_ref().is_none_or(|c| bad + extra < c.0 + c.3) {
            closest = Some((bad, o, first, extra));
        }
    }
    let (bad, o, first, extra) = closest.unwrap();
    assert!(
        !exact.is_empty(),
        "seed {} (attempt {}): the volcano equals the drawing under no orientation; closest {o:?}: {bad} of {} tiles \
         differ (first: {first:?}), {extra} volcano tiles outside the drawing",
        l.seed,
        l.map.attempt,
        side() * side()
    );
    let tiles = landed_tiles(l, exact[0]);
    for &o in &exact[1..] {
        assert!(
            landed_tiles(l, o) == tiles,
            "seed {} (attempt {}): the volcano equals the drawing under {:?} and {o:?}, which land different tiles",
            l.seed,
            l.map.attempt,
            exact[0]
        );
    }
    if exact.len() == 1 {
        return exact[0];
    }
    let landing = l
        .placed
        .frames
        .iter()
        .find(|f| f.anchor.zone == Zone::Fire)
        .and_then(|f| f.landing);
    assert!(
        landing.is_some(),
        "seed {}: the volcano equals the drawing under {exact:?} and the Fire frame has no landing to choose",
        l.seed
    );
    let landing = landing.unwrap();
    let used = (landing.orientation.front, landing.orientation.mirrored);
    assert!(
        exact.contains(&used),
        "seed {}: the Fire frame landed under {used:?}, not one of the orientations the volcano equals {exact:?}",
        l.seed
    );
    used
}

/// The corners at which `lava` could be crossed (header definition of a ford).
fn fords(m: &GameMapData, lava: &BTreeSet<Cell>) -> Vec<Cell> {
    lava.iter()
        .copied()
        .filter(|&(x, y)| {
            [1, -1].iter().any(|&d| {
                let floor = |c: Cell| at(m, c).is_some_and(|i| m.tiles[i] == TILE_FLOOR);
                lava.contains(&(x + d, y + 1)) && floor((x + d, y)) && floor((x, y + 1))
            })
        })
        .collect()
}

/// One flow as found on the finished map: its run (index into `runs()`), its stream's lava, its pools' lava, its reach.
struct Stream {
    run: usize,
    lava: Vec<Cell>,
    pools: Vec<Vec<Cell>>,
    reach: f64,
}

/// The finished map's flows in run order; every matching rule asserted: one stream per outlet run, touching it.
fn streams(l: &Landed, o: Orientation) -> Vec<Stream> {
    let (seed, m) = (l.seed, &l.map);
    let (corner, _) = fire_site(l);
    let mut out: Vec<Stream> = Vec::new();
    for (k, f) in m.features.iter().enumerate() {
        match f.kind {
            FeatureKind::LavaStream => out.push(Stream {
                run: out.len(),
                lava: lava_of(m, k),
                pools: Vec::new(),
                reach: 0.0,
            }),
            FeatureKind::LavaPool => out
                .last_mut()
                .unwrap_or_else(|| panic!("seed {seed}: a pool before any stream"))
                .pools
                .push(lava_of(m, k)),
            _ => continue,
        }
        assert_eq!(f.zone, Zone::Fire, "seed {seed}: {:?} zone", f.kind);
    }
    assert_eq!(
        out.len(),
        runs().len(),
        "seed {seed}: streams; one per outlet run on every map"
    );
    let middle = grid_middle(o, corner);
    for (s, g) in out.iter_mut().zip(runs()) {
        let run: Vec<Cell> = g.iter().map(|&g| place(o, corner, g)).collect();
        assert!(
            touches(&s.lava, &run),
            "seed {seed}: stream {} does not leave its outlet run",
            s.run
        );
        let all = || s.lava.iter().chain(s.pools.iter().flatten());
        let far = |c: &Cell, p: (f64, f64)| {
            let (x, y) = (f64::from(c.0) - p.0, f64::from(c.1) - p.1);
            rh_sim::math::sqrt(x * x + y * y)
        };
        let from = all()
            .min_by(|a, b| far(a, middle).total_cmp(&far(b, middle)))
            .unwrap();
        let from = (f64::from(from.0), f64::from(from.1));
        s.reach = all().map(|c| far(c, from)).fold(0.0, f64::max);
    }
    out
}

/// The middle of the cone's box, in map tiles.
fn grid_middle(o: Orientation, corner: Cell) -> (f64, f64) {
    let far = side() - 1;
    let (a, b) = (place(o, corner, (0, 0)), place(o, corner, (far, far)));
    (f64::from(a.0 + b.0) / 2.0, f64::from(a.1 + b.1) / 2.0)
}

// ---------------------------------------------------------------------------------------------------------------------
// The table entry and the heading helper.
// ---------------------------------------------------------------------------------------------------------------------

/// The Fire entry of `specs` is the volcano drawing: its drawing the `Definition`'s `volcano_grid` (byte-equal to the
/// approved file); its legend: `#`, `X`, `H` walls and `~` lava (LOW, the catalog's lava code) owned by the volcano,
/// `O` lava owned by the volcano and a named mark, all four `Legality::WallGround` (the rule today's cone keeps:
/// `Site::wall` and `Site::ground`, so it stays off the legacy landmark protection and the legacy buildings' aprons, as
/// the bog tree, the other centred landmark, does), `.` plain floor (`Legality::Floor`, writes nothing, no feature); one
/// feature, the volcano (job `Landmark`, anchor point the anchor's centre); placed by `Placement::Centre`; entrance the
/// `O` tiles (`EntranceRule::Mark(b'O')`, the six outlets); no doorway check; members volcano, streams and pools, the
/// streams and pools by tile, no any-terrain kind. Red on the stub: the entry has no drawing.
#[test]
fn the_fire_entry_is_the_volcano_drawing_with_its_legend() {
    let d = DEFAULT_DEFINITION;
    let table = specs(&d);
    let fire = table.iter().find(|s| s.zone == Zone::Fire);
    assert!(fire.is_some(), "no Fire entry");
    let s = fire.unwrap();
    assert_eq!(s.kind, FeatureKind::Volcano, "the anchor kind");
    assert!(
        s.drawing == Some(d.volcano_grid) && d.volcano_grid == approved(),
        "the Fire entry's drawing is {:?} bytes, want the approved volcano.txt ({} bytes)",
        s.drawing.map(str::len),
        approved().len()
    );
    let glyph = |ch, write, feature, legality, mark| Glyph {
        ch,
        write,
        feature,
        legality,
        mark,
    };
    let v = Some(FeatureKind::Volcano);
    let lava = Write::Low(d.lava);
    let mut want = vec![
        glyph(b'#', Write::Wall, v, Legality::WallGround, false),
        glyph(b'.', Write::Nothing, None, Legality::Floor, false),
        glyph(b'H', Write::Wall, v, Legality::WallGround, false),
        glyph(b'O', lava, v, Legality::WallGround, true),
        glyph(b'X', Write::Wall, v, Legality::WallGround, false),
        glyph(b'~', lava, v, Legality::WallGround, false),
    ];
    want.sort_by_key(|g| g.ch);
    let mut got = s.legend.0.clone();
    got.sort_by_key(|g| g.ch);
    assert_eq!(got, want, "the Fire legend");
    assert_eq!(
        s.features,
        vec![FeatureSpec {
            kind: FeatureKind::Volcano,
            job: FeatureJob::Landmark,
            anchor: FeatureAnchor::Centre,
        }],
        "the Fire entry's features"
    );
    assert_eq!(s.placement, Placement::Centre, "the Fire placement");
    assert_eq!(s.entrance, EntranceRule::Mark(b'O'), "the Fire entrance");
    assert!(!s.doorway, "the volcano has no doorway check");
    let names =
        |v: &[FeatureKind]| -> BTreeSet<String> { v.iter().map(|k| format!("{k:?}")).collect() };
    assert_eq!(
        names(&s.members),
        names(&[
            FeatureKind::Volcano,
            FeatureKind::LavaStream,
            FeatureKind::LavaPool
        ]),
        "the Fire members"
    );
    assert_eq!(
        names(&s.by_tile),
        names(&[FeatureKind::LavaStream, FeatureKind::LavaPool]),
        "the Fire by-tile kinds"
    );
    assert!(s.any_terrain.is_empty(), "no any-terrain kind on Fire");
}

/// `blueprint::dir16` names the DIR16 index of a map direction (largest dot product, first on a tie): the eight unit and
/// diagonal directions are indices 0, 2, ..., 14; and under every orientation the outlet headings of `Definition`
/// (`outlet_heading`, grid directions) turn to the front's index for the middle run and to the front's index +-2 (45
/// degrees) for the side runs, the left run on the side the drawing's left turns to. Red on the stub: `dir16` is 0.
#[test]
fn the_heading_helper_turns_the_outlet_headings_into_dir16() {
    let eight = [
        ((1, 0), 0),
        ((1, 1), 2),
        ((0, 1), 4),
        ((-1, 1), 6),
        ((-1, 0), 8),
        ((-1, -1), 10),
        ((0, -1), 12),
        ((1, -1), 14),
    ];
    for (d, k) in eight {
        assert_eq!(dir16(d), k, "dir16({d:?})");
    }
    assert_eq!(dir16((2, 1)), 1, "dir16((2, 1))");
    let h = DEFAULT_DEFINITION.outlet_heading;
    for o in orientations() {
        let f = i32::from(dir16(o.0));
        let idx = |g: Cell| i32::from(dir16(turn(o, g)));
        assert_eq!(idx(h[1]), f, "{o:?}: the middle heading");
        // The drawing's left (-gx) is -r: unmirrored, turning from the front toward -r is +2 in DIR16 (y down).
        let left: i32 = if o.1 { -2 } else { 2 };
        assert_eq!(
            (idx(h[0]) - f).rem_euclid(16),
            left.rem_euclid(16),
            "{o:?}: the left heading"
        );
        assert_eq!(
            (idx(h[2]) - f).rem_euclid(16),
            (-left).rem_euclid(16),
            "{o:?}: the right heading"
        );
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The cone is the drawing.
// ---------------------------------------------------------------------------------------------------------------------

/// Seeds 1-32: the volcano equals the drawing under one of the eight orientations (both mirror states of one front
/// when, as the owner's drawing is, it is mirror-symmetric: they land the same tiles, and the Fire frame's landing is
/// one of them), its box the 22 x 22 square
/// centred in the Fire site's 30 x 30 inner rect; it owns nothing else. Red on the stub: the cone is a disc of about 5
/// tiles.
#[test]
fn the_volcano_is_the_blueprint_under_one_of_eight_orientations() {
    for l in maps() {
        orientation(l);
    }
}

/// The Fire anchor is the blueprint's: footprint the 22 x 22 box centred in the site's 30 x 30 inner rect (the
/// landing's box); centre the site's centre tile, which is a crater-lake tile (one of the four middle grid tiles
/// (10|11, 10|11), all `~`, LOW lava owned by the volcano) under every orientation, and the volcano feature's anchor
/// point; front the generator's rule from the centre, its axis the orientation's front; entrance the six outlet tiles,
/// row-major. Red on the stub.
#[test]
fn the_fire_anchor_is_the_box_the_crater_centre_and_the_six_outlets() {
    for l in maps() {
        let (seed, m) = (l.seed, &l.map);
        let a = m.anchors.iter().find(|a| a.zone == Zone::Fire);
        assert!(a.is_some(), "seed {seed}: no Fire anchor");
        let a = a.unwrap();
        assert_eq!(a.kind, FeatureKind::Volcano, "seed {seed}: anchor kind");
        let (corner, t) = fire_site(l);
        assert_eq!(
            grow(a.footprint, 0),
            (
                corner.0,
                corner.1,
                corner.0 + side() - 1,
                corner.1 + side() - 1
            ),
            "seed {seed}: the Fire footprint is not the 22 x 22 box centred in the site's inner rect"
        );
        assert_eq!((a.centre.x, a.centre.y), t, "seed {seed}: the Fire centre");
        let o = orientation(l);
        let g = grid_of(o, corner, (f64::from(t.0) + 0.5, f64::from(t.1) + 0.5));
        let g = (g.0.floor() as i32, g.1.floor() as i32);
        assert!(
            [10, 11].contains(&g.0) && [10, 11].contains(&g.1),
            "seed {seed}: the centre is grid tile {g:?}, not one of the middle four"
        );
        let k = single(seed, m, FeatureKind::Volcano, Zone::Fire);
        let i = at(m, t).unwrap();
        assert!(
            is_lava(m, i) && usize::from(m.feature_grid[i]) == k + 1,
            "seed {seed}: the centre {t:?} is not the volcano's crater lava"
        );
        assert_eq!(
            (m.features[k].ax, m.features[k].ay),
            t,
            "seed {seed}: the volcano feature's anchor point"
        );
        assert_eq!(a.front, front(t), "seed {seed}: the Fire front");
        assert_eq!(
            o.0,
            axis(a.front),
            "seed {seed}: the front row does not face the coliseum"
        );
        let mut want: Vec<Cell> = tiles_of(b"O")
            .into_iter()
            .map(|g| place(o, corner, g))
            .collect();
        want.sort_by_key(|c| (c.1, c.0));
        let got: Vec<Cell> = a.entrance.iter().map(|p| (p.x, p.y)).collect();
        assert_eq!(
            got, want,
            "seed {seed}: the Fire entrance (six outlets, row-major)"
        );
    }
}

/// Over seeds 1-32 both mirror states occur, and every front direction the Fire sites produce occurs. Red on the stub.
#[test]
fn the_mirror_and_every_front_direction_occur() {
    let (mut mirrors, mut dirs, mut fronts) = (BTreeSet::new(), BTreeSet::new(), BTreeSet::new());
    for l in maps() {
        let o = orientation(l);
        mirrors.insert(o.1);
        dirs.insert(o.0);
        fronts.insert(axis(front(fire_site(l).1)));
    }
    assert_eq!(
        mirrors.len(),
        2,
        "only mirrored = {mirrors:?} over seeds 1-32"
    );
    assert_eq!(dirs, fronts, "front directions used vs the sites' fronts");
}

// ---------------------------------------------------------------------------------------------------------------------
// Exactly three streams.
// ---------------------------------------------------------------------------------------------------------------------

/// Seeds 1-32, every map: one flow per outlet run, all in Fire, each stream touching its run (`streams`); every stream and
/// every pool holds at least 6 lava tiles, a pool with a 2x2 block; and the flows have no ford (header definition).
#[test]
fn one_flow_leaves_each_outlet_run_with_its_pools_and_no_ford() {
    for l in maps() {
        let seed = l.seed;
        let o = orientation(l);
        let ss = streams(l, o);
        for s in &ss {
            assert!(
                s.lava.len() >= 6,
                "seed {seed}: run {} stream of {} lava tiles",
                s.run,
                s.lava.len()
            );
            for pool in &s.pools {
                let set: BTreeSet<Cell> = pool.iter().copied().collect();
                let block = pool.iter().any(|&(x, y)| {
                    [(1, 0), (0, 1), (1, 1)]
                        .iter()
                        .all(|&(dx, dy)| set.contains(&(x + dx, y + dy)))
                });
                assert!(
                    pool.len() >= 6 && block,
                    "seed {seed}: run {} pool of {} lava tiles is not a pool",
                    s.run,
                    pool.len()
                );
            }
        }
        let all: BTreeSet<Cell> = ss
            .iter()
            .flat_map(|s| s.lava.iter().chain(s.pools.iter().flatten()))
            .copied()
            .collect();
        let bad = fords(&l.map, &all);
        assert!(bad.is_empty(), "seed {seed}: fords at {bad:?}");
    }
}

/// Seeds 1-32: one flow is the main one: it reaches at least 1.25 times as far as each other; and which outlet run it
/// leaves differs from map to map.
#[test]
fn one_flow_gets_clearly_furthest_and_it_is_not_always_the_middle_one() {
    let mut bad = Vec::new();
    let mut mains = BTreeSet::new();
    for l in maps() {
        let ss = streams(l, orientation(l));
        let main = ss
            .iter()
            .max_by(|a, b| a.reach.total_cmp(&b.reach))
            .unwrap();
        mains.insert(main.run);
        for s in ss.iter().filter(|s| s.run != main.run) {
            if main.reach < 1.25 * s.reach {
                bad.push(format!(
                    "seed {}: run {} reaches {:.1}, run {} {:.1}",
                    l.seed, main.run, main.reach, s.run, s.reach
                ));
            }
        }
    }
    assert!(bad.is_empty(), "{bad:#?}");
    assert_eq!(mains.len(), 3, "the main flow leaves only runs {mains:?}");
}

/// Seeds 1-32: the flows lead away from the cone: the middle of every pool's lava lies outside the cone's box and further
/// from its middle than the outlet run the flow leaves.
#[test]
fn the_flows_lead_away_from_the_cone() {
    for l in maps() {
        let seed = l.seed;
        let o = orientation(l);
        let (corner, _) = fire_site(l);
        let half = f64::from(side()) / 2.0;
        for s in &streams(l, o) {
            let run = &runs()[s.run];
            let off = |g: (f64, f64)| (g.0 - half, g.1 - half);
            let far = |v: (f64, f64)| rh_sim::math::sqrt(v.0 * v.0 + v.1 * v.1);
            let from = far(off((f64::from(run[0].0) + 1.0, f64::from(run[0].1) + 0.5)));
            for pool in &s.pools {
                let n = pool.len() as f64;
                let (sx, sy) = pool.iter().fold((0.0, 0.0), |acc, &c| {
                    let g = grid_of(o, corner, (f64::from(c.0) + 0.5, f64::from(c.1) + 0.5));
                    (acc.0 + g.0, acc.1 + g.1)
                });
                let v = off((sx / n, sy / n));
                assert!(
                    v.0.abs().max(v.1.abs()) > half && far(v) > from,
                    "seed {seed}: run {} pool at {v:.1?} from the cone's middle, its run at {from:.1}",
                    s.run
                );
            }
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The frame.
// ---------------------------------------------------------------------------------------------------------------------

/// Seeds 1-32, the accepted attempt's Landmarks phase: the Fire frame has a landing whose box is the anchor's footprint
/// and whose orientation is the one the finished map shows; its marks are exactly the six `O` tiles in grid order,
/// each with its grid tile; `heading((0, 1))` is the front axis and `heading` turns the side headings; its features are
/// the volcano, then for the left, the middle and the right run in that order its stream and that flow's pools (the draw
/// and write order follows the drawing, not the map), the i-th stream's lava touching the i-th run.
#[test]
fn the_fire_frame_lands_the_drawing_and_writes_the_streams_in_outlet_order() {
    use FeatureKind::{LavaPool, LavaStream, Volcano};
    for l in maps() {
        let seed = l.seed;
        let f = l.placed.frames.iter().find(|f| f.anchor.zone == Zone::Fire);
        assert!(f.is_some(), "seed {seed}: no Fire frame");
        let f = f.unwrap();
        assert!(
            f.landing.is_some(),
            "seed {seed}: the volcano's frame has no landing"
        );
        let landing = f.landing.unwrap();
        let o = orientation(l);
        let (corner, _) = fire_site(l);
        assert_eq!(
            (landing.orientation.front, landing.orientation.mirrored),
            o,
            "seed {seed}: the landing's orientation"
        );
        assert_eq!(
            landing.footprint, f.anchor.footprint,
            "seed {seed}: the landing's box"
        );
        let want: Vec<(u8, Cell, Cell)> = tiles_of(b"O")
            .into_iter()
            .map(|g| (b'O', g, place(o, corner, g)))
            .collect();
        let got: Vec<(u8, Cell, Cell)> = f
            .marks
            .iter()
            .map(|k| (k.ch, k.grid, (k.tile.x, k.tile.y)))
            .collect();
        assert_eq!(got, want, "seed {seed}: the frame's marks");
        assert_eq!(f.heading((0, 1)), Some(o.0), "seed {seed}: heading((0, 1))");
        for h in DEFAULT_DEFINITION.outlet_heading {
            assert_eq!(
                f.heading(h),
                Some(turn(o, h)),
                "seed {seed}: heading({h:?})"
            );
        }
        let kinds: Vec<FeatureKind> = f.features.iter().map(|&(k, _)| k).collect();
        assert_eq!(
            kinds[..2],
            [Volcano, LavaStream],
            "seed {seed}: the frame's first features"
        );
        assert!(
            kinds[1..]
                .iter()
                .all(|k| matches!(k, LavaStream | LavaPool)),
            "seed {seed}: the frame's features {kinds:?}"
        );
        assert_eq!(
            kinds.iter().filter(|k| **k == LavaStream).count(),
            runs().len(),
            "seed {seed}: one stream per run"
        );
        let st = &l.stage;
        let w = st.state.w as i32;
        let stage_streams: Vec<usize> = (0..st.state.features.len())
            .filter(|&k| {
                st.state.features[k].zone == Zone::Fire && st.state.features[k].kind == LavaStream
            })
            .collect();
        for (i, &k) in stage_streams.iter().enumerate() {
            let lava: Vec<Cell> = (0..st.state.feature_owner.len())
                .filter(|&j| {
                    usize::from(st.state.feature_owner[j]) == k + 1
                        && st.state.tiles[j] == TILE_LOW
                        && l.placed.terrain[j] == DEFAULT_DEFINITION.lava
                })
                .map(|j| (j as i32 % w, j as i32 / w))
                .collect();
            let run: Vec<Cell> = runs()[i].iter().map(|&g| place(o, corner, g)).collect();
            assert!(
                touches(&lava, &run),
                "seed {seed}: the stream written {i}th does not leave run {i} (grid order)"
            );
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// Lava.
// ---------------------------------------------------------------------------------------------------------------------

/// The generator's lava budget is the window (`provisional_lava_window`), and every map's Fire lava (the cone's crater
/// lake, channels and outlets, the streams and the pools) lies inside it.
#[test]
fn the_fire_lava_lies_in_the_provisional_window() {
    let w = provisional_lava_window();
    assert_eq!(
        DEFAULT_DEFINITION.lava_budget, w,
        "Definition::lava_budget is not the provisional window"
    );
    let mut bad = Vec::new();
    for l in maps() {
        let m = &l.map;
        let mut parts: BTreeMap<String, usize> = BTreeMap::new();
        for i in
            (0..m.tiles.len()).filter(|&i| is_lava(m, i) && m.region_grid[i] == Zone::Fire.code())
        {
            let kind = usize::from(m.feature_grid[i])
                .checked_sub(1)
                .map(|k| format!("{:?}", m.features[k].kind))
                .unwrap_or_else(|| "unowned".into());
            *parts.entry(kind).or_default() += 1;
        }
        let total: usize = parts.values().sum();
        if !(w.0..=w.1).contains(&total) {
            bad.push(format!("seed {}: {total} lava tiles {parts:?}", l.seed));
        }
    }
    assert!(bad.is_empty(), "outside {w:?}: {bad:#?}");
}

// ---------------------------------------------------------------------------------------------------------------------
// Guards: green on the stub, must keep passing.
// ---------------------------------------------------------------------------------------------------------------------

/// Guard. The generator's copy of the drawing is byte-equal to the approved file, and the drawing is what this oracle
/// reads: 22 x 22; 322 wall tiles (146 `#`, 96 `X`, 80 `H`), 130 `~`, 6 `O`, 26 `.` (the four cut corners); the `O`
/// tiles exactly the three runs of the front row; the outlet table of `Definition` is the owner's (headings 45 degrees
/// left, straight, 45 degrees right; lengths 7-10, 10-14, 7-10); the fan's depth and side are the owner's (14, 14).
#[test]
fn guard_the_drawing_and_the_outlet_table_are_the_owners() {
    let d = DEFAULT_DEFINITION;
    assert!(
        d.volcano_grid == approved(),
        "volcano_grid is not the approved file"
    );
    let g = grid();
    assert_eq!(g.len() as i32, side(), "rows");
    assert!(g.iter().all(|r| r.len() as i32 == side()), "columns");
    let count = |ch: u8| tiles_of(&[ch]).len();
    assert_eq!(
        b"#XH~O.".map(count),
        [136, 146, 40, 130, 6, 26],
        "glyph counts"
    );
    assert_eq!(tiles_of(b"O"), runs().concat(), "the outlet runs");
    assert_eq!(
        d.outlet_heading,
        [(-1, 1), (0, 1), (1, 1)],
        "outlet headings"
    );
    assert_eq!(d.outlet_len, owner_len(), "outlet lengths");
    assert_eq!(
        (d.fan_depth, d.fan_side),
        (fan_depth(), fan_side()),
        "the fan's depth and side"
    );
}

/// Guard. Every seed keeps all four signature landmarks and the Holy anchor and certifies with zero failures (every
/// zone strict).
#[test]
fn guard_every_zone_keeps_its_landmark_and_every_map_certifies_clean() {
    for l in maps() {
        let (seed, m) = (l.seed, &l.map);
        single(seed, m, FeatureKind::Volcano, Zone::Fire);
        single(seed, m, FeatureKind::Church, Zone::Sentenced);
        single(seed, m, FeatureKind::BogTree, Zone::Plague);
        single(seed, m, FeatureKind::Cave, Zone::Frost);
        assert!(
            m.anchors.iter().any(|a| a.zone == Zone::Holy),
            "seed {seed}: no Holy anchor"
        );
        let c = certify::certify(
            m,
            &certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            },
        )
        .unwrap_or_else(|e| panic!("seed {seed}: certifier refused the map: {e:?}"));
        let failures: Vec<String> = c
            .failures
            .iter()
            .map(|f| format!("{}/{}: {}", f.rule, f.subject, f.message))
            .collect();
        assert!(failures.is_empty(), "seed {seed}: {failures:?}");
    }
}

/// Guard (PROVISIONAL bound, `worst_attempt_allowed`, not set by the owner). The worst attempt index over seeds 1-32.
#[test]
fn guard_the_worst_attempt_stays_within_the_provisional_bound() {
    let worst = maps()
        .map(|l| (l.map.attempt, l.seed))
        .max()
        .expect("seeds generated");
    assert!(
        worst.0 <= worst_attempt_allowed(),
        "seed {}: attempt {} (provisional bound {})",
        worst.1,
        worst.0,
        worst_attempt_allowed()
    );
}

/// Guard (PROVISIONAL bound, `attempts_allowed`, not set by the owner). The attempts seeds 1-32 use in all.
#[test]
fn guard_the_attempts_used_stay_within_the_provisional_bound() {
    let used: u64 = maps().map(|l| l.map.attempt + 1).sum();
    assert!(
        used <= attempts_allowed(),
        "{used} attempts over seeds 1-32 (provisional bound {})",
        attempts_allowed()
    );
}

// ---------------------------------------------------------------------------------------------------------------------
// The lava rule (owner decision 2026-11-14): a signature landmark's own lava is exempt from T5; nothing else is.
// ---------------------------------------------------------------------------------------------------------------------

/// Per tile, the 4-connected step distance through any tiles to the nearest floor tile, searched up to `cap` steps
/// (`usize::MAX` beyond it): the terrain gate's and the certifier's T5 measure with `cap` = `R.snap`.
fn floor_steps(m: &GameMapData, cap: usize) -> Vec<usize> {
    let mut d = vec![usize::MAX; m.tiles.len()];
    let mut queue = VecDeque::new();
    for (i, step) in d.iter_mut().enumerate() {
        if m.tiles[i] == TILE_FLOOR {
            *step = 0;
            queue.push_back(i);
        }
    }
    while let Some(i) = queue.pop_front() {
        if d[i] >= cap {
            continue;
        }
        let c = cell(m, i);
        for (dx, dy) in [(1, 0), (-1, 0), (0, 1), (0, -1)] {
            if let Some(j) = at(m, (c.0 + dx, c.1 + dy)) {
                if d[j] == usize::MAX {
                    d[j] = d[i] + 1;
                    queue.push_back(j);
                }
            }
        }
    }
    d
}

/// The LOW tiles far from floor (header definition), ascending.
fn far_low(m: &GameMapData) -> Vec<usize> {
    let d = floor_steps(m, R.snap);
    (0..m.tiles.len())
        .filter(|&i| m.tiles[i] == TILE_LOW && d[i] > R.snap)
        .collect()
}

/// The kind of the feature owning tile `i`, if any.
fn owner_kind(m: &GameMapData, i: usize) -> Option<FeatureKind> {
    usize::from(m.feature_grid[i])
        .checked_sub(1)
        .map(|k| m.features[k].kind)
}

/// The terrain gate's T5 lines (`terrain_gate::validate`, styled, as the pipeline runs it) and whether the certifier
/// (styled, every zone strict) fails its `terrain-validator` rule (the certifier's T2-T11, T5 among them).
fn t5_verdicts(m: &GameMapData) -> (Vec<String>, bool) {
    let gate = terrain_gate::validate(
        m,
        &terrain_gate::Options {
            styled: true,
            prop_kinds: None,
        },
    )
    .expect("terrain gate input");
    let t5 = gate.into_iter().filter(|s| s.starts_with("T5")).collect();
    let c = certify::certify(
        m,
        &certify::Options {
            styled: true,
            zone: true,
            strict: certify::Strict::All,
        },
    )
    .expect("certifier input");
    (t5, c.failures.iter().any(|f| f.rule == "terrain-validator"))
}

/// The first feature of `m` that is not a signature landmark's, preferring `kind`: (index, kind).
fn non_signature_feature(m: &GameMapData, kind: FeatureKind) -> (usize, FeatureKind) {
    let k = (0..m.features.len())
        .find(|&k| m.features[k].kind == kind)
        .or_else(|| {
            (0..m.features.len()).find(|&k| !signature_kinds().contains(&m.features[k].kind))
        })
        .expect("a feature that is not a signature landmark's");
    (k, m.features[k].kind)
}

/// Seeds 1-32, every finished option-on map (each certifies clean: `guard_every_zone_keeps_its_landmark_and_every_map_
/// certifies_clean`): every LOW tile far from floor is lava owned by a signature landmark feature; every map has such
/// tiles (the crater lake's middle, about 112 tiles on the measured prototype: the exemption is used, not idle); and the
/// terrain gate reports no T5 line. Red on the stub: the small cone's crater lies within 4 tiles of floor.
#[test]
fn every_low_tile_far_from_floor_is_a_signature_landmarks_own_lava() {
    let mut bad = Vec::new();
    for l in maps() {
        let m = &l.map;
        let far = far_low(m);
        if far.is_empty() {
            bad.push(format!(
                "seed {}: no LOW tile is far from floor (the crater lake's middle must be)",
                l.seed
            ));
        }
        let stray: Vec<(Cell, Option<FeatureKind>)> = far
            .iter()
            .filter(|&&i| {
                !(is_lava(m, i) && owner_kind(m, i).is_some_and(|k| signature_kinds().contains(&k)))
            })
            .map(|&i| (cell(m, i), owner_kind(m, i)))
            .collect();
        if let Some(first) = stray.first() {
            bad.push(format!(
                "seed {}: {} far LOW tiles are not a signature landmark's lava, first {first:?}",
                l.seed,
                stray.len()
            ));
        }
        let (t5, _) = t5_verdicts(m);
        if !t5.is_empty() {
            bad.push(format!("seed {}: the terrain gate says {t5:?}", l.seed));
        }
    }
    assert!(bad.is_empty(), "{bad:#?}");
}

/// Through the public surface, option on, seeds 1-8: the crater lake's far tiles pass the terrain gate and the
/// certifier as built; with their feature-grid entry cleared (no owner), or given to a feature that is not a signature
/// landmark's (a Fire crater where the map has one), the same map fails both: the terrain gate reports a T5 line and
/// the certifier fails `terrain-validator`. The exemption is the owner's, by ownership, and nothing wider. Red on the
/// stub: no far tile to doctor.
#[test]
fn far_lava_no_signature_landmark_owns_still_fails_t5_option_on() {
    for l in maps().take(8) {
        let (seed, m) = (l.seed, &l.map);
        let far = far_low(m);
        assert!(
            !far.is_empty(),
            "seed {seed}: no LOW tile far from floor to doctor (the crater lake's middle must be)"
        );
        let (t5, failed) = t5_verdicts(m);
        assert!(
            t5.is_empty() && !failed,
            "seed {seed}: as built, the gate's T5 lines {t5:?}, the certifier's terrain-validator failed {failed}"
        );
        let (other, kind) = non_signature_feature(m, FeatureKind::Crater);
        for (name, owner) in [
            ("no owner".to_string(), 0u8),
            (
                format!("owner {kind:?}"),
                u8::try_from(other + 1).expect("feature id"),
            ),
        ] {
            let mut d = m.clone();
            for &i in &far {
                d.feature_grid[i] = owner;
            }
            let (t5, failed) = t5_verdicts(&d);
            assert!(
                !t5.is_empty(),
                "seed {seed}: the crater lake's far lava with {name}: no T5 line from the terrain gate"
            );
            assert!(
                failed,
                "seed {seed}: the crater lake's far lava with {name}: the certifier's terrain-validator passes"
            );
        }
    }
}

/// The option-off maps of seeds 1-4 (no decor), generated once per test binary.
fn off_maps() -> &'static Vec<(i64, GameMapData)> {
    static MAPS: OnceLock<Vec<(i64, GameMapData)>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::fixed_layout();
        let generator = pipeline::Pipeline::new(&fixed);
        (1..=4)
            .map(|seed| {
                let m = generator
                    .certified_styled(
                        seed,
                        pipeline::Options {
                            decor: false,
                            ..pipeline::Options::default()
                        },
                    )
                    .expect("generator error")
                    .unwrap_or_else(|| panic!("seed {seed}: no map with the option off"));
                (seed, m)
            })
            .collect()
    })
}

/// A doctored copy of `m` with ground far from floor: centre tile `i` and every tile within 4 (`R.snap`) 4-connected
/// steps of it turned to plain wall (terrain 0, no owner), so `i` is more than 4 steps from floor. The centre is the
/// first wall tile, deepest first (largest floor distance, then index order), off the border by more than 4, for which
/// the doctored map still passes the terrain gate with no line at all and the certifier's `terrain-validator`: the
/// walls alone break no terrain rule there, so what a lava tile at `i` breaks is T5.
fn far_ground(m: &GameMapData) -> (usize, GameMapData) {
    let d = floor_steps(m, usize::MAX);
    let (w, h, s) = (m.w as i32, m.h as i32, R.snap as i32);
    let mut walls: Vec<usize> = (0..m.tiles.len())
        .filter(|&i| {
            let c = cell(m, i);
            m.tiles[i] == TILE_WALL && c.0 > s && c.1 > s && c.0 < w - 1 - s && c.1 < h - 1 - s
        })
        .collect();
    walls.sort_by_key(|&i| (std::cmp::Reverse(d[i]), i));
    for &i in walls.iter().take(64) {
        let c = cell(m, i);
        let mut b = m.clone();
        for dy in -s..=s {
            for dx in -s..=s {
                if dx.abs() + dy.abs() <= s {
                    let j = at(m, (c.0 + dx, c.1 + dy)).expect("off the border");
                    b.tiles[j] = TILE_WALL;
                    b.terrain[j] = 0;
                    b.feature_grid[j] = 0;
                }
            }
        }
        let gate = terrain_gate::validate(
            &b,
            &terrain_gate::Options {
                styled: true,
                prop_kinds: None,
            },
        )
        .expect("terrain gate input");
        if gate.is_empty() && !t5_verdicts(&b).1 {
            return (i, b);
        }
    }
    panic!("no wall tile among the 64 deepest takes a clean block of wall round it");
}

/// Through the public surface, option off and option on, seeds 1-4: on ground far from floor (`far_ground`, which
/// passes the terrain gate and the certifier's `terrain-validator` as doctored), one lava tile (LOW, the lava terrain)
/// with no owner, or owned by a feature that is not a signature landmark's (option off: the legacy `LavaRiver`), makes
/// the terrain gate report a T5 line and the certifier fail `terrain-validator`. Green on the stub (T5 as today); it
/// pins that the exemption stays a signature landmark's, on both option settings.
#[test]
fn far_lava_on_doctored_ground_still_fails_t5_option_on_and_off() {
    let on = maps().take(4).map(|l| (l.seed, &l.map, "on"));
    let off = off_maps().iter().map(|(s, m)| (*s, m, "off"));
    for (seed, m, option) in on.chain(off) {
        let (t5, failed) = t5_verdicts(m);
        assert!(
            t5.is_empty() && !failed,
            "seed {seed} option {option}: as generated, the gate's T5 lines {t5:?}, terrain-validator failed {failed}"
        );
        let (i, ground) = far_ground(m);
        let (other, kind) = non_signature_feature(m, FeatureKind::LavaRiver);
        for (name, owner) in [
            ("no owner".to_string(), 0u8),
            (
                format!("owner {kind:?}"),
                u8::try_from(other + 1).expect("feature id"),
            ),
        ] {
            let mut d = ground.clone();
            d.tiles[i] = TILE_LOW;
            d.terrain[i] = DEFAULT_DEFINITION.lava;
            d.feature_grid[i] = owner;
            let (t5, failed) = t5_verdicts(&d);
            assert!(
                !t5.is_empty(),
                "seed {seed} option {option}: lava at {:?} with {name}: no T5 line from the terrain gate",
                cell(m, i)
            );
            assert!(
                failed,
                "seed {seed} option {option}: lava at {:?} with {name}: the certifier's terrain-validator passes",
                cell(m, i)
            );
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The fan (owner decision 2026-11-14) and the streams' ground.
// ---------------------------------------------------------------------------------------------------------------------

fn world_cell(x: f64, y: f64) -> Cell {
    ((x / R.tile).floor() as i32, (y / R.tile).floor() as i32)
}

/// The certifier's halo of the camp at tile `t` (header definition).
fn halo_of(t: Cell) -> Vec<Cell> {
    let s = R.protection_span;
    let mut out = Vec::new();
    for dy in -s..=s {
        for dx in -s..=s {
            let near = (-R.halo..=R.halo).any(|oy| {
                (-R.halo..=R.halo).any(|ox| {
                    f64::from((dx + ox).pow(2) + (dy + oy).pow(2)) <= R.clearing * R.clearing
                })
            });
            if near {
                out.push((t.0 + dx, t.1 + dy));
            }
        }
    }
    out
}

/// Every tile of the map in some camp's halo, with the camp's zone and tile.
fn halo_tiles(m: &GameMapData) -> BTreeMap<Cell, (Zone, Cell)> {
    let mut out = BTreeMap::new();
    for c in &m.camps {
        let t = world_cell(c.x, c.y);
        for h in halo_of(t) {
            out.entry(h).or_insert((c.zone, t));
        }
    }
    out
}

/// The Fire fan of the map (header definition): its tiles on the map. How the front axis is taken: the generator's
/// front rule (`front`: the DIR16 index toward the coliseum centre tile, largest dot product, first on a tie) read at
/// the Fire site's centre tile, then its dominant axis (`axis`, x on a tie). On the built volcano that tile is the Fire
/// anchor's centre and this axis is the anchor's front axis and the drawing's front row
/// (`the_fire_anchor_is_the_box_the_crater_centre_and_the_six_outlets`); reading it from the site keeps the fan defined
/// by the site alone, as the Prefix must place camps before any landmark exists.
fn fan(l: &Landed) -> Vec<Cell> {
    let m = &l.map;
    let (_, t) = fire_site(l);
    let (x0, y0, x1, y1) = fire_inner(l);
    let (d, s) = (fan_depth(), fan_side());
    let r = match axis(front(t)) {
        (0, 1) => (x0 - s, y1 + 1, x1 + s, y1 + d),
        (0, -1) => (x0 - s, y0 - d, x1 + s, y0 - 1),
        (1, 0) => (x1 + 1, y0 - s, x1 + d, y1 + s),
        _ => (x0 - d, y0 - s, x0 - 1, y1 + s),
    };
    let mut out = Vec::new();
    for y in r.1..=r.3 {
        for x in r.0..=r.2 {
            if at(m, (x, y)).is_some() {
                out.push((x, y));
            }
        }
    }
    out
}

/// Seeds 1-32, option on (owner decision 2026-11-14): no tile of the Fire fan lies in a camp's halo (every camp of the
/// map, of every zone) or belongs to a legacy landmark building (a tile owned by a `Landmark` feature). Red on the stub
/// where a camp or a building stands in front of the Fire site (nothing reserves that ground yet).
#[test]
fn the_fire_fan_holds_no_camp_halo_and_no_legacy_building() {
    let mut bad = Vec::new();
    for l in maps() {
        let m = &l.map;
        let halos = halo_tiles(m);
        let tiles = fan(l);
        if let Some((c, (zone, camp))) = tiles.iter().find_map(|c| halos.get(c).map(|h| (c, h))) {
            bad.push(format!(
                "seed {}: fan tile {c:?} in the halo of the {zone:?} camp at {camp:?}",
                l.seed
            ));
        }
        if let Some(c) = tiles
            .iter()
            .find(|&&c| owner_kind(m, at(m, c).unwrap()) == Some(FeatureKind::Landmark))
        {
            bad.push(format!(
                "seed {}: fan tile {c:?} belongs to a legacy landmark building",
                l.seed
            ));
        }
    }
    assert!(bad.is_empty(), "{bad:#?}");
}

/// Seeds 1-32, the brief's choice (known traps): the streams and pools may cross the legacy landmark protection (the
/// camps' clearings grown by `landmark_clearing_margin`; the first build's `volcano::free`, commit `c6aa171ac`, and the
/// measured prototype), but never a camp's halo: no tile a `LavaStream` or `LavaPool` feature owns (lava or ember)
/// lies in any camp's halo. A guard on the stub (today's streams keep off both).
#[test]
fn no_stream_or_pool_tile_lies_in_a_camp_halo() {
    let mut bad = Vec::new();
    for l in maps() {
        let m = &l.map;
        let halos = halo_tiles(m);
        for i in 0..m.tiles.len() {
            if matches!(
                owner_kind(m, i),
                Some(FeatureKind::LavaStream | FeatureKind::LavaPool)
            ) {
                if let Some((zone, camp)) = halos.get(&cell(m, i)) {
                    bad.push(format!(
                        "seed {}: {:?} tile {:?} in the halo of the {zone:?} camp at {camp:?}",
                        l.seed,
                        owner_kind(m, i).unwrap(),
                        cell(m, i)
                    ));
                }
            }
        }
    }
    assert!(bad.is_empty(), "{bad:#?}");
}

/// Guard (owner decision 2026-11-14: the zone fairness rule is NOT changed). The certifier's `zone-floor-share` rule is
/// still 1.15 (`R.floor_share`: the largest zone floor at most 1.15 times the smallest), and no kept map of seeds 1-32
/// fails it. The same check is one of those `guard_every_zone_keeps_its_landmark_and_every_map_certifies_clean` makes;
/// it is named here so that a change to the rule shows.
#[test]
fn guard_the_zone_fairness_rule_is_unchanged_and_holds() {
    assert_eq!(R.floor_share, floor_share(), "the certifier's floor share");
    for l in maps() {
        let c = certify::certify(
            &l.map,
            &certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            },
        )
        .unwrap_or_else(|e| panic!("seed {}: certifier refused the map: {e:?}", l.seed));
        assert!(
            !c.failures.iter().any(|f| f.rule == "zone-floor-share"),
            "seed {}: zone-floor-share fails",
            l.seed
        );
    }
}

// ---------------------------------------------------------------------------------------------------------------------
// The measurement for the owner.
// ---------------------------------------------------------------------------------------------------------------------

/// The report (not a gate check; run with `--ignored --nocapture`, on the stub for "before" and on the implementation
/// for "after"): seeds 1-64, option on: the attempt each lands on and every refusal by reason; the Fire lava by owner
/// kind; the three flows' reaches in run order (when the volcano is the drawing); the Fire crater count, option on and
/// option off; then the totals (the brief, "Numbers for the owner").
#[test]
#[ignore]
fn report_seeds_1_to_64() {
    let fixed = coliseum::fixed_layout();
    let generator = pipeline::Pipeline::new(&fixed);
    let mut refusals = BTreeMap::<String, usize>::new();
    let (mut used, mut worst, mut lost) = ((0u64, 0u64), ((0u64, 0i64), (0u64, 0i64)), Vec::new());
    let mut lava_range = (usize::MAX, 0usize);
    for seed in 1..=64i64 {
        let mut landed = None;
        for n in 0..attempt_limit() {
            let (report, _) = generator
                .styled_attempt_with_trace(seed, n, on_options())
                .expect("generator error");
            match report.map {
                Some(map) => {
                    landed = Some((n, map));
                    break;
                }
                None => {
                    *refusals
                        .entry(format!("{:?}", report.refusal.expect("refused attempt")))
                        .or_default() += 1;
                }
            }
        }
        let Some((n, map)) = landed else {
            eprintln!("seed {seed}: no map");
            lost.push(seed);
            continue;
        };
        used.1 += n + 1;
        worst.1 = worst.1.max((n, seed));
        if seed <= 32 {
            used.0 += n + 1;
            worst.0 = worst.0.max((n, seed));
        }
        let mut parts: BTreeMap<String, usize> = BTreeMap::new();
        for i in (0..map.tiles.len())
            .filter(|&i| is_lava(&map, i) && map.region_grid[i] == Zone::Fire.code())
        {
            let kind = usize::from(map.feature_grid[i])
                .checked_sub(1)
                .map(|k| format!("{:?}", map.features[k].kind))
                .unwrap_or_else(|| "unowned".into());
            *parts.entry(kind).or_default() += 1;
        }
        let total: usize = parts.values().sum();
        lava_range = (lava_range.0.min(total), lava_range.1.max(total));
        let craters = |m: &GameMapData| {
            m.features
                .iter()
                .filter(|f| f.kind == FeatureKind::Crater && f.zone == Zone::Fire)
                .count()
        };
        let off = generator
            .certified_styled(
                seed,
                pipeline::Options {
                    decor: false,
                    ..pipeline::Options::default()
                },
            )
            .expect("generator error")
            .map(|m| craters(&m));
        let (prefix, stage, placed) =
            landmarks_phase(seed, n).expect("the accepted attempt's Landmarks phase");
        let l = Landed {
            seed,
            map,
            prefix,
            stage,
            placed,
        };
        let drawn = if orientations().into_iter().any(|o| {
            let (bad, _, extra) = mismatches(&l, o);
            bad == 0 && extra == 0
        }) {
            vec![orientation(&l)]
        } else {
            Vec::new()
        };
        let reaches = match drawn[..] {
            [o] if of_kind(&l.map, FeatureKind::LavaStream).len() == 3 => {
                format!(
                    "{:.1?}",
                    streams(&l, o).iter().map(|s| s.reach).collect::<Vec<_>>()
                )
            }
            _ => "not the drawing".into(),
        };
        eprintln!(
            "seed {seed}: attempt {n}; lava {total} {parts:?}; reaches {reaches}; Fire craters on {} off {off:?}",
            craters(&l.map)
        );
    }
    eprintln!(
        "attempts {} / {} (seeds 1-32 / 1-64); worst {:?} / {:?} (attempt, seed); no map {lost:?}",
        used.0, used.1, worst.0, worst.1
    );
    eprintln!("refusals {refusals:?}");
    eprintln!("Fire lava over seeds 1-64: {lava_range:?}");
}
