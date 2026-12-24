//! Whether a finished map is good enough to be saved and played again and again (P-MAP-ACCEPT-1). `judge` reads a
//! `MapExport` and lists everything that is wrong with it; an empty list means yes. The generator asks the same `promises`
//! at the end of every attempt, so a rule added there holds for hand touch-ups and for the choice of the saved maps too.
//!
//! Pure reads: no draw, nothing written. Places come from the map (its anchors, features and grids), never from a
//! landmark's drawing. Limits and pointers are functions returning literals, with no `const` item: `tests/content.rs`
//! reads every `const` as a tunable of the match, and no match reads these.
mod borders;
mod dials;
mod walks;

pub use borders::{border_runs, BorderRuns};
pub use dials::{dial_marks, dial_marks_by, pointers, DialMark, Pointer, Spot, Stand, Sun};
pub(super) use walks::hazard;

use super::coliseum::{self, H, W};
use super::landmarks::signature::{self, frame::LandmarkFrame, SignatureContext};
use super::{certify, spawns, style_rime, style_zones, tail, terrain_gate};
use crate::map::TILE_LOW;
use crate::mapdata::{GameMapData, MapExport, TilePt, Zone};
use crate::quests::board::map_admission;
use std::fmt;

/// What a problem is about, in the order `judge` asks.
#[derive(Clone, Copy, Debug, PartialEq, Eq, PartialOrd, Ord, Hash)]
pub enum Rule {
    /// The map loads into the game.
    Loads,
    /// What the generator promises of every map it lets through.
    Generator,
    /// Every quest a board may draw finds its places, alone and beside every other.
    Quests,
    FrostLake,
    LavaWay,
    /// Natural rock makes no start walk a long way round.
    RockWay,
    Borders,
    /// Scenery leaves enough calm ground in every region. Asked by the server, which knows the props a map is served with
    /// (`rh_mapdress::calm_ground`); `judge` here never names it.
    CalmGround,
    /// Each landmark's dial has open ground where the shadow of its pointer ends.
    Dials,
}

impl Rule {
    pub fn all() -> [Self; 9] {
        use Rule::*;
        [
            Loads, Generator, Quests, FrostLake, LavaWay, RockWay, Borders, CalmGround, Dials,
        ]
    }

    pub fn name(self) -> &'static str {
        match self {
            Self::Loads => "loads",
            Self::Generator => "generator",
            Self::Quests => "quests",
            Self::FrostLake => "frost-lake",
            Self::LavaWay => "lava-way",
            Self::RockWay => "rock-way",
            Self::Borders => "borders",
            Self::CalmGround => "calm-ground",
            Self::Dials => "dials",
        }
    }

    /// A map that breaks one of these cannot be played as it is: no touch-up starts from it or ends in it. The others say
    /// whether a sound map is good enough.
    pub fn must_hold(self) -> bool {
        matches!(self, Self::Loads | Self::Generator | Self::Quests)
    }
}

/// One thing that is wrong with a map.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct Problem {
    pub rule: Rule,
    /// The rule in short, the same on every map: `open-connectivity`, `quest-Watchtowers`, `lake-size`, `dial-fire`.
    pub name: String,
    /// What is wrong on this map, in plain words.
    pub what: String,
    /// The tiles that are the trouble, when a few of them are; empty when no small change can help.
    pub tiles: Vec<TilePt>,
}

impl Problem {
    fn new(rule: Rule, name: impl Into<String>, what: impl Into<String>, tiles: &[usize]) -> Self {
        Self {
            rule,
            name: name.into(),
            what: what.into(),
            tiles: tiles.iter().map(|&i| point(i)).collect(),
        }
    }

    /// Whether changing a few tiles can put it right.
    pub fn small(&self) -> bool {
        !self.rule.must_hold() && !self.tiles.is_empty()
    }
}

impl fmt::Display for Problem {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{}", self.name)?;
        if !self.what.is_empty() {
            write!(f, ": {}", self.what)?;
        }
        if !self.tiles.is_empty() {
            write!(f, " [")?;
            for (k, p) in self.tiles.iter().take(6).enumerate() {
                write!(f, "{}{},{}", if k > 0 { " " } else { "" }, p.x, p.y)?;
            }
            let more = self.tiles.len().saturating_sub(6);
            if more > 0 {
                write!(f, " and {more} more")?;
            }
            write!(f, "]")?;
        }
        Ok(())
    }
}

/// The answer about one map.
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct Report {
    /// Everything that is wrong, in the order of `Rule`.
    pub problems: Vec<Problem>,
    /// Where each dial's mark goes; these tiles have to stay free.
    pub dials: Vec<DialMark>,
    /// The longest walk between two sides of the lava, in steps; `None` when there is none.
    pub lava_way: Option<u32>,
    /// The longest walk from a start to the arena's middle over the same walk without natural rock, in permille; `None`
    /// when a start has no way.
    pub rock_way: Option<u32>,
    pub borders: BorderRuns,
}

impl Report {
    /// Good enough to be one of the saved maps.
    pub fn accepted(&self) -> bool {
        self.problems.is_empty()
    }

    /// Not accepted, but everything that is wrong is small: a touch-up may put it right.
    pub fn touchable(&self) -> bool {
        !self.accepted() && self.problems.iter().all(Problem::small)
    }

    pub fn holds(&self, rule: Rule) -> bool {
        self.problems.iter().all(|p| p.rule != rule)
    }
}

/// The limits of the rules that no other module owns.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Limits {
    /// Owner: steps from one side of the lava to the other.
    pub lava_way: u32,
    /// Permille of its walk without natural rock that a start may walk.
    pub rock_way: u32,
    /// Of a hundred tile edges of border, those in straight runs of six or more.
    pub straight_share: f64,
    /// Tiles in the longest straight run of border.
    pub straight_run: usize,
    /// A lake this many tiles or fewer off its size is a small thing.
    pub lake_mend: usize,
}

pub fn limits() -> Limits {
    Limits {
        lava_way: 50,
        rock_way: 1080,
        straight_share: 42.0,
        straight_run: 16,
        lake_mend: 30,
    }
}

fn point(i: usize) -> TilePt {
    TilePt {
        x: (i % W) as i32,
        y: (i / W) as i32,
    }
}

/// A landmark frame as the guarantees read it, rebuilt from the finished map: the anchor, and the LOW lava the volcano
/// wrote.
fn frames(map: &GameMapData) -> Vec<LandmarkFrame> {
    let lava = signature::catalog_codes().lava;
    let cells: Vec<(u32, u8, u8)> = (0u32..)
        .zip(map.tiles.iter().zip(&map.terrain))
        .filter(|(_, (&tile, &terrain))| tile == TILE_LOW && terrain == lava)
        .map(|(i, (&tile, &terrain))| (i, tile, terrain))
        .collect();
    map.anchors
        .iter()
        .map(|anchor| LandmarkFrame {
            anchor: anchor.clone(),
            landing: None,
            marks: Vec::new(),
            features: Vec::new(),
            cells: cells.clone(),
        })
        .collect()
}

/// The generator's own rules for a finished map: what its last gates ask with (`Pipeline::build_attempt`).
pub(super) struct Promises<'a> {
    pub tail: &'a tail::Definition,
    /// `None` leaves the shape rule out (`Options::shape_gates` off).
    pub zone: Option<&'a [u8]>,
    pub styled: bool,
    pub signature: &'a SignatureContext<'a>,
    /// The landmark frames; `None` for a map without signature landmarks, which is not certified here.
    pub frames: Option<&'a [LandmarkFrame]>,
    pub guarantees: fn(Zone) -> &'static [style_zones::Guarantee],
}

/// Which gate a list of problems belongs to.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub(super) enum Gate {
    Shape,
    Terrain,
    /// The landmarks stand whole and the certifier has nothing to say.
    Landmarks,
    Guarantee(Zone, &'static str),
}

impl Promises<'_> {
    /// Every gate that does not hold with its problems, in the generator's order; only the first when `first`.
    pub(super) fn broken(
        &self,
        map: &GameMapData,
        first: bool,
    ) -> Result<Vec<(Gate, Vec<Problem>)>, &'static str> {
        let named = |name: &str, what: String| Problem::new(Rule::Generator, name, what, &[]);
        let mut out = Vec::new();
        if let Some(zone) = self.zone {
            if let Some(r) = tail::shape_gate(self.tail, &map.tiles, &map.feature_grid, zone)
                .map_err(|_| "shape admission")?
            {
                out.push((
                    Gate::Shape,
                    vec![named("shape", r.source_reason().to_owned())],
                ));
            }
        }
        if first && !out.is_empty() {
            return Ok(out);
        }
        let terrain = terrain_gate::validate(
            map,
            &terrain_gate::Options {
                styled: self.styled,
                prop_kinds: None,
            },
        )
        .map_err(|_| "terrain gate admission")?;
        if !terrain.is_empty() {
            let list = terrain.into_iter().map(|p| named("terrain", p)).collect();
            out.push((Gate::Terrain, list));
        }
        let Some(frames) = self.frames else {
            return Ok(out);
        };
        if first && !out.is_empty() {
            return Ok(out);
        }
        let mut whole = Vec::new();
        if !self.signature.intact(map) {
            let what = "a landmark is no longer as it was built, or something stands too near it";
            whole.push(named("signature-intact", what.to_owned()));
        }
        if !(first && !whole.is_empty()) {
            let strict = certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            };
            match certify::certify(map, &strict) {
                Ok(c) => whole.extend(c.failures.into_iter().map(|f| {
                    let what = if f.subject.is_empty() {
                        f.message
                    } else {
                        format!("{} ({})", f.message, f.subject)
                    };
                    named(f.rule, what)
                })),
                Err(e) => whole.push(named("certify", format!("{e:?}"))),
            }
        }
        if !whole.is_empty() {
            out.push((Gate::Landmarks, whole));
        }
        for frame in frames {
            let zone = frame.zone();
            for g in (self.guarantees)(zone) {
                if first && !out.is_empty() {
                    return Ok(out);
                }
                if !(g.check)(map, frame) {
                    let what = format!("the {} region breaks this rule", zone.as_str());
                    out.push((Gate::Guarantee(zone, g.rule), vec![named(g.rule, what)]));
                }
            }
        }
        Ok(out)
    }
}

/// Everything that is wrong with a finished natural map.
pub fn judge(export: &MapExport) -> Report {
    let m = &export.map;
    let mut out = Report::default();
    let fault = |name: &str, what: String| Problem::new(Rule::Loads, name, what, &[]);
    let whole = [
        m.tiles.len(),
        m.terrain.len(),
        m.region_grid.len(),
        m.feature_grid.len(),
    ];
    if (m.w as usize, m.h as usize) != (W, H) || whole.iter().any(|&n| n != W * H) {
        let what = format!("the map is {} by {} tiles, {W} by {H} wanted", m.w, m.h);
        out.problems.push(fault("size", what));
        return out;
    }
    let arena = export
        .clone()
        .validate()
        .map_err(|e| e.to_string())
        .and_then(|v| v.into_arena().map_err(|e| e.to_string()));
    let arena = arena
        .map_err(|e| out.problems.push(fault("validate", e)))
        .ok();
    if m.features.len() < m.feature_grid.iter().copied().max().unwrap_or(0).into() {
        return out;
    }

    // A saved map may hold either grand arena.
    let fixed = if m.coliseum.is_round() {
        coliseum::round_layout()
    } else {
        coliseum::grand_layout()
    };
    let signature = SignatureContext::new(&fixed);
    let zone: Vec<u8> = m
        .region_grid
        .iter()
        .map(|&r| if r <= 5 { r } else { 0 })
        .collect();
    let frames = frames(m);
    let promises = Promises {
        tail: &tail::DEFAULT_DEFINITION,
        zone: Some(&zone),
        styled: true,
        signature: &signature,
        frames: Some(&frames),
        guarantees: style_zones::guarantees,
    };
    match promises.broken(m, false) {
        Ok(broken) => out.problems.extend(broken.into_iter().flat_map(|b| b.1)),
        Err(e) => {
            let what = e.to_owned();
            out.problems
                .push(Problem::new(Rule::Generator, "gates", what, &[]));
        }
    }
    let have: Vec<Zone> = m.anchors.iter().map(|a| a.zone).collect();
    for zone in signature::reserved_zones() {
        if !have.contains(&zone) {
            let what = format!("the {} region has no landmark", zone.as_str());
            out.problems
                .push(Problem::new(Rule::Generator, "landmark-missing", what, &[]));
        }
    }
    out.problems
        .extend(walks::problems(m, &spawns::DEFAULT_DEFINITION));

    if let Some(arena) = &arena {
        for (name, why) in map_admission::refusals(export, arena) {
            out.problems
                .push(Problem::new(Rule::Quests, name, why, &[]));
        }
    }

    match frames.iter().find(|f| f.zone() == Zone::Frost) {
        Some(frost) => {
            let lakes = style_rime::lake_problems(m, frost, limits().lake_mend);
            out.problems.extend(
                lakes
                    .into_iter()
                    .map(|(name, what, tiles)| Problem::new(Rule::FrostLake, name, what, &tiles)),
            );
        }
        None => out.problems.push(Problem::new(
            Rule::FrostLake,
            "lake-mouth",
            "there is no cave mouth to lie before",
            &[],
        )),
    }

    let (steps, ends) = signature::way_round_lava(m);
    out.lava_way = steps;
    if steps.is_none_or(|n| n > limits().lava_way) {
        let what = match steps {
            Some(n) => format!(
                "{n} steps from one side of the lava to the other, {} at most",
                limits().lava_way
            ),
            None => "two sides of the lava are not joined".to_owned(),
        };
        let ends: &[usize] = if steps.is_some() { &ends } else { &[] };
        out.problems
            .push(Problem::new(Rule::LavaWay, "lava-way", what, ends));
    }

    let (longest, round) = walks::rock_way(m, limits().rock_way);
    out.rock_way = longest;
    out.problems.extend(round);

    out.borders = border_runs(m);
    out.problems.extend(borders::problems(&out.borders));

    let (marks, blocked) = dial_marks(m);
    out.dials = marks;
    out.problems.extend(blocked);
    out
}

/// The index of the feature that owns tile `i`.
fn owner(map: &GameMapData, i: usize) -> Option<usize> {
    usize::from(map.feature_grid[i]).checked_sub(1)
}
