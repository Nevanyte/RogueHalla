//! Whether a finished map is good enough to be saved and played again and again (P-MAP-ACCEPT-1). `judge` reads a
//! `MapExport` and lists everything that is wrong with it; an empty list means yes. The generator asks the same `promises`
//! at the end of every attempt, so a rule added there holds for hand touch-ups and for the choice of the saved maps too.
//!
//! Pure reads: no draw, nothing written. Places come from the map (its anchors, features and grids), never from a
//! landmark's drawing. Limits and pointers are functions returning literals, with no `const` item: `tests/content.rs`
//! reads every `const` as a tunable of the match, and no match reads these.
//!
//! STUB: `judge`, `pointers`, `dial_marks`, `dial_marks_by` and `limits` are the implementer's (docs/backlog/packets/P-MAP-ACCEPT-1.md).
use crate::mapdata::{FeatureKind, GameMapData, MapExport, TilePt, Zone};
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

/// The borders between the five regions of a finished map, in tile edges.
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct BorderRuns {
    pub edges: usize,
    /// Edges that lie in straight runs of at least six.
    pub straight: usize,
    pub longest: usize,
}

impl BorderRuns {
    /// Edges in straight runs, of a hundred.
    pub fn share(&self) -> f64 {
        100.0 * self.straight as f64 / self.edges.max(1) as f64
    }
}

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

/// Where a dial's mark goes on this map.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct DialMark {
    pub zone: Zone,
    pub tile: TilePt,
    /// The tiles this far round it stay free as well.
    pub margin: i32,
}

/// The limits of the rules that no other module owns.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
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
    Limits::default()
}

/// Everything that is wrong with a finished natural map.
pub fn judge(_export: &MapExport) -> Report {
    Report::default()
}

/// Where the mark of every dial goes, and what is wrong where one has no place. A landmark that is missing is not judged
/// here.
pub fn dial_marks(_map: &GameMapData) -> (Vec<DialMark>, Vec<Problem>) {
    (Vec::new(), Vec::new())
}

/// [`dial_marks`] by another table.
pub fn dial_marks_by(_map: &GameMapData, _table: &[Pointer]) -> (Vec<DialMark>, Vec<Problem>) {
    (Vec::new(), Vec::new())
}

/// The dial of each landmark, in region order.
pub fn pointers() -> Vec<Pointer> {
    Vec::new()
}
