//! Oracle of P-MAP-LAVA-3 (owner, 2026-12-23): one fixed volcano again, on a new drawing ("might be easier to keep the
//! original more realistic volcano. Then have the mine at the base of it, or built into the opposite side of the
//! streams"; on the finished pictures: "Yes, that's it"). Every map carries exactly that drawing, turned or mirrored; a
//! mine front stands at its foot, before a yard of floor that nothing else takes; the flows end in one fan. No legacy
//! counterpart (DEV-020). Brief, with every measured number: `docs/backlog/packets/P-MAP-LAVA-3.md`.
//!
//! Maps: seeds 1-24 as the server's natural pool makes them (`grand_layout`, natural geography, signature on, no decor)
//! and seeds 1-8 on the same layout without natural geography, made once per test binary.
//!
//! Definitions (tile units):
//! * grid tile (gx, gy): character gx of row gy of the drawing; row 0 is the back, row 21 the front. A turn sends it to
//!   the map: one of four fronts, mirrored or not (`support/mine_yard.rs`).
//! * the yard: the floor before the mine front. The front stands where the camera sees it, so which tiles these are depends
//!   on the way the plan lies (`Turn::yard`, the designer's table of 2026-12-23).
//! * main floor: what a two-tile-wide walker reaches from the arena's centre (4-connected steps of a 2 x 2 block of
//!   floor).
//! * a toe: the lava of one `LavaPool`.
#[path = "support/mine_yard.rs"]
mod mine_yard;
use mine_yard::{corner, glyph, index, owner, plan, turn_of, turns, wrong, Cell, Turn};
use rh_sim::constants::TILE;
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, MapExport, Zone};
use rh_sim::mapgen::landmarks::signature::{SignatureContext, DEFAULT_DEFINITION};
use rh_sim::mapgen::landmarks::{recipes, stage};
use rh_sim::mapgen::map_hash;
use rh_sim::mapgen::pipeline::{Options, Phase, Pipeline};
use rh_sim::mapgen::{attempt, coliseum};
use rh_sim::quests::board::placement;
use std::collections::{BTreeMap, BTreeSet};
use std::sync::OnceLock;

fn drawing_file() -> &'static str {
    include_str!("../../../docs/landmarks/blueprints/volcano.txt")
}

fn rows_of(text: &str) -> Vec<&str> {
    text.lines()
        .filter(|l| !l.is_empty() && !l.starts_with(';'))
        .collect()
}

struct Site {
    name: String,
    map: GameMapData,
    turn: Option<Turn>,
}

impl Site {
    fn at(&self, turn: Turn, g: Cell) -> Cell {
        self.on_map(turn.at(g))
    }
    /// The map tile of a tile counted from the box's north-west one.
    fn on_map(&self, p: Cell) -> Cell {
        let c = corner(&self.map);
        (c.0 + p.0, c.1 + p.1)
    }
    fn index(&self, c: Cell) -> usize {
        index(&self.map, c)
    }
    fn owner(&self, i: usize) -> Option<FeatureKind> {
        owner(&self.map, i)
    }
    fn lava(&self, i: usize) -> bool {
        self.map.tiles[i] == TILE_LOW && self.map.terrain[i] == DEFAULT_DEFINITION.lava
    }
    fn turn(&self) -> Turn {
        self.turn
            .unwrap_or_else(|| panic!("{}: the volcano is not the approved plan", self.name))
    }
    fn yard(&self) -> Vec<Cell> {
        let yard = self.turn().yard();
        yard.into_iter().map(|p| self.on_map(p)).collect()
    }
    /// The main floor, but for the tiles of `shut`.
    fn main_floor(&self, shut: &BTreeSet<Cell>) -> BTreeSet<Cell> {
        let block = |c: Cell| [(0, 0), (1, 0), (0, 1), (1, 1)].map(|d| (c.0 + d.0, c.1 + d.1));
        let open = |c: Cell| {
            c.0 >= 0
                && c.1 >= 0
                && c.0 < self.map.w as i32
                && c.1 < self.map.h as i32
                && self.map.tiles[self.index(c)] == TILE_FLOOR
                && !shut.contains(&c)
        };
        let from = tile(self.map.coliseum.centre.x, self.map.coliseum.centre.y);
        let mut seen = BTreeSet::from([from]);
        let mut queue = vec![from];
        let mut out = BTreeSet::new();
        while let Some(c) = queue.pop() {
            out.extend(block(c));
            for d in [(1, 0), (-1, 0), (0, 1), (0, -1)] {
                let n = (c.0 + d.0, c.1 + d.1);
                if block(n).into_iter().all(open) && seen.insert(n) {
                    queue.push(n);
                }
            }
        }
        out
    }
}

fn tile(x: f64, y: f64) -> Cell {
    ((x / TILE).floor() as i32, (y / TILE).floor() as i32)
}

fn options() -> Options {
    Options {
        decor: false,
        signature: true,
        ..Options::default()
    }
}

fn read(name: String, map: GameMapData) -> Site {
    let turn = turn_of(&map, DEFAULT_DEFINITION.lava);
    Site { name, map, turn }
}

fn natural() -> &'static [Site] {
    static MAPS: OnceLock<Vec<Site>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::grand_layout();
        let generator = Pipeline::new(&fixed).with_natural_geography();
        let maps: Vec<Site> = (1..=24)
            .filter_map(|seed| make("natural", &generator, seed))
            .collect();
        // About one seed in a thousand runs out of its 16 tries by bad luck alone.
        assert!(maps.len() >= 23, "{} of 24 seeds gave a map", maps.len());
        maps
    })
}

fn plain() -> &'static [Site] {
    static MAPS: OnceLock<Vec<Site>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::grand_layout();
        let generator = Pipeline::new(&fixed);
        let maps: Vec<Site> = (1..=8)
            .filter_map(|seed| make("grand", &generator, seed))
            .collect();
        assert!(maps.len() >= 7, "{} of 8 seeds gave a map", maps.len());
        maps
    })
}

fn make(kind: &str, generator: &Pipeline<'_>, seed: i64) -> Option<Site> {
    let map = generator
        .certified_styled(seed, options())
        .expect("generator error")?;
    Some(read(format!("{kind} seed {seed}"), map))
}

fn maps() -> impl Iterator<Item = &'static Site> {
    natural().iter().chain(plain())
}

// ---- the plan ------------------------------------------------------------------------------------------------------

/// The blueprint file is the approved plan, tile for tile, with the owner's words over it, and the generator reads it.
#[test]
fn the_blueprint_file_is_the_approved_plan() {
    let file = drawing_file();
    assert_eq!(
        rows_of(file),
        plan(),
        "docs/landmarks/blueprints/volcano.txt"
    );
    assert!(
        DEFAULT_DEFINITION.volcano_grid == file,
        "the generator's copy is not the file"
    );
    let head: String = file.lines().filter(|l| l.starts_with(';')).collect();
    for words in ["2026-12-23", "Yes, that's it"] {
        assert!(head.contains(words), "the head does not say {words:?}");
    }
}

/// Every map carries exactly the plan, and nothing of the volcano stands outside its box.
#[test]
fn every_map_carries_the_plan_in_one_of_its_turns() {
    for s in maps() {
        let best = turns()
            .map(|t| wrong(&s.map, DEFAULT_DEFINITION.lava, t))
            .min()
            .unwrap();
        assert_eq!(best, 0, "{}: tiles that are not the plan's", s.name);
        let own = (0..s.map.tiles.len())
            .filter(|&i| s.owner(i) == Some(FeatureKind::Volcano))
            .count();
        let drawn = plan().concat().chars().filter(|&c| c != '.').count();
        assert_eq!(own, drawn, "{}: tiles of the volcano", s.name);
    }
}

/// All eight ways occur and each carries the plan, seen where the volcano is stamped (seeds 1-48, two tries each),
/// with its own yard clear of the flows. The hand is the first number of the Fire site's own stream, as before this packet, and the step takes none of the try's main
/// stream: no draw is added before the hand, moved or taken away.
#[test]
fn all_eight_ways_occur_and_the_hand_is_still_the_first_draw() {
    let fixed = coliseum::grand_layout();
    let context = attempt::AttemptContext::new(&fixed);
    let signature = SignatureContext::new(&fixed);
    let mut seen: BTreeMap<Turn, usize> = BTreeMap::new();
    for seed in 1..=48 {
        for n in 0..2 {
            let begun = attempt::begin_attempt_signature(&context, seed, n, true).expect("prefix");
            let Some(frame) = begun else { continue };
            let Some(mut stage) = stage::StageContext::new(&fixed)
                .apply(&frame, &recipes::Recipes::default())
                .expect("stage")
            else {
                continue;
            };
            let Some(placed) = signature
                .apply_only(&frame, &mut stage, Zone::Fire)
                .expect("signature")
            else {
                continue;
            };
            let landing = placed.landed()[0].landing;
            let turn = Turn {
                front: landing.orientation.front,
                mirrored: landing.orientation.mirrored,
            };
            let site = frame.state.reserved.iter().find(|r| r.zone == Zone::Fire);
            let first = site.expect("a Fire site").stream.clone().next_u32();
            assert_eq!(
                turn.mirrored,
                first % 2 == 1,
                "seed {seed} try {n}: the hand"
            );
            for (y, row) in plan().iter().enumerate() {
                for (x, glyph) in row.bytes().enumerate() {
                    let c = landing.tile((x as i32, y as i32));
                    let i = c.1 as usize * coliseum::W + c.0 as usize;
                    let want = match glyph {
                        b'.' => TILE_FLOOR,
                        b'~' | b'O' => TILE_LOW,
                        _ => TILE_WALL,
                    };
                    assert_eq!(
                        stage.state.tiles[i], want,
                        "seed {seed} try {n} {turn:?}: grid tile ({x}, {y})"
                    );
                }
            }
            for p in turn.yard() {
                let c = (landing.footprint.x + p.0, landing.footprint.y + p.1);
                let i = c.1 as usize * coliseum::W + c.0 as usize;
                let holds = (
                    stage.state.tiles[i],
                    placed.terrain[i],
                    stage.state.feature_owner[i],
                );
                assert_eq!(
                    holds,
                    (TILE_FLOOR, 0, 0),
                    "seed {seed} try {n} {turn:?}: {p:?} of the yard"
                );
            }
            *seen.entry(turn).or_insert(0) += 1;
        }
    }
    assert_eq!(seen.len(), 8, "the ways seen: {seen:?}");
    let generator = Pipeline::new(&fixed);
    for seed in 1..=4 {
        let (_, trace) = generator
            .styled_attempt_with_trace(seed, 0, options())
            .expect("generator error");
        let at = |p: Phase| trace.iter().find(|t| t.phase == p).map(|t| t.continuation);
        if at(Phase::Landmarks).is_some() {
            assert_eq!(
                at(Phase::Prefix),
                at(Phase::Landmarks),
                "seed {seed}: the main stream"
            );
        }
    }
}

/// The flows leave where they left: through the six outlet tiles, each pair with a flow of its own before it.
#[test]
fn the_flows_leave_by_the_same_three_outlets() {
    for s in maps() {
        let turn = s.turn();
        let mut fed = BTreeSet::new();
        for run in [[3, 4], [10, 11], [17, 18]] {
            let owner = run.iter().find_map(|&x| {
                let i = s.index(s.at(turn, (x, 22)));
                (s.lava(i) && s.owner(i) == Some(FeatureKind::LavaStream))
                    .then_some(s.map.feature_grid[i])
            });
            assert!(owner.is_some(), "{}: no flow leaves outlet {run:?}", s.name);
            fed.insert(owner);
        }
        assert_eq!(fed.len(), 3, "{}: a flow of its own per outlet", s.name);
        let door: BTreeSet<Cell> = s
            .map
            .anchors
            .iter()
            .find(|a| a.zone == Zone::Fire)
            .map(|a| a.entrance.iter().map(|p| (p.x, p.y)).collect())
            .unwrap();
        let drawn: BTreeSet<Cell> = [3, 4, 10, 11, 17, 18].map(|x| s.at(turn, (x, 21))).into();
        assert_eq!(door, drawn, "{}: the anchor's entrance", s.name);
    }
}

// ---- the mine's yard -----------------------------------------------------------------------------------------------

/// The yard is bare floor of the Fire region: no wall, no lava or ember, nothing a feature owns, and no camp, chest,
/// spawn point, crate, loot spot or prop of the map stands on it.
#[test]
fn the_yard_is_bare_floor() {
    for s in maps() {
        let yard: BTreeSet<Cell> = s.yard().into_iter().collect();
        for &c in &yard {
            let i = s.index(c);
            let m = &s.map;
            assert!(
                (m.tiles[i], m.terrain[i], m.feature_grid[i]) == (TILE_FLOOR, 0, 0),
                "{}: {c:?} is tile {} terrain {} of {:?}",
                s.name,
                m.tiles[i],
                m.terrain[i],
                s.owner(i)
            );
            assert_eq!(m.region_grid[i], Zone::Fire.code(), "{}: {c:?}", s.name);
        }
        let m = &s.map;
        let mut on: Vec<(&str, Cell)> = Vec::new();
        for c in &m.camps {
            on.push(("camp", tile(c.x, c.y)));
            on.push(("chest", tile(c.chest.x, c.chest.y)));
            on.extend(c.spots.iter().map(|p| ("camp spot", tile(p.x, p.y))));
        }
        on.extend(m.spawn_pool.iter().map(|p| ("spawn", tile(p.x, p.y))));
        on.extend(m.crate_spots.iter().map(|p| ("crate", tile(p.x, p.y))));
        on.extend(m.ground_spots.iter().map(|p| ("loot", tile(p.x, p.y))));
        on.extend(m.props.iter().map(|p| ("prop", tile(p.x, p.y))));
        on.retain(|(_, c)| yard.contains(c));
        assert!(on.is_empty(), "{}: in the yard {on:?}", s.name);
    }
}

/// A body two tiles wide walks from the arena onto every tile of the yard.
#[test]
fn the_yard_is_joined_to_the_main_floor() {
    for s in maps() {
        let main = s.main_floor(&BTreeSet::new());
        let off: Vec<Cell> = s.yard().into_iter().filter(|c| !main.contains(c)).collect();
        assert!(off.is_empty(), "{}: cut off {off:?}", s.name);
    }
}

/// No quest puts a giver or a place in the yard, whatever board is dealt.
#[test]
fn no_quest_stands_in_the_yard() {
    let mut boards = 0;
    for s in natural() {
        let yard: BTreeSet<Cell> = s.yard().into_iter().collect();
        let hash = u32::from_str_radix(&map_hash::map_hash(&s.map), 16).expect("hash");
        let arena = MapExport {
            format: "rh-map/2".into(),
            legacy_map_hash_u32: hash,
            map: s.map.clone(),
        }
        .validate()
        .expect("valid map")
        .into_arena()
        .expect("arena");
        for deal in 0..12u32 {
            let mut roll = rh_sim::rng::Mulberry32::new(deal);
            let Ok(board) = placement::plan(&arena.map, &mut || roll.next_f64()) else {
                continue;
            };
            boards += 1;
            for site in &board {
                for p in site.objectives.iter().chain([&site.giver]) {
                    assert!(
                        !yard.contains(&tile(p.x, p.y)),
                        "{} deal {deal}: {:?} stands in the yard",
                        s.name,
                        site.quest
                    );
                }
            }
        }
    }
    assert!(boards >= 48, "only {boards} boards fitted their maps");
}

/// A try whose yard is lost to a later step is refused: the end-of-try check sees one tile of rock in it.
#[test]
fn a_map_without_its_yard_is_refused() {
    let fixed = coliseum::grand_layout();
    let signature = SignatureContext::new(&fixed);
    for s in natural().iter().take(4) {
        assert!(signature.intact(&s.map), "{}: as made", s.name);
        let yard = s.yard();
        for c in [yard[0], yard[yard.len() / 2], yard[yard.len() - 1]] {
            let mut m = s.map.clone();
            m.tiles[s.index(c)] = TILE_WALL;
            assert!(!signature.intact(&m), "{}: rock at {c:?} passes", s.name);
        }
    }
}

/// The plan and its yard cost no tries. The same 144 tries (seeds 1-48, the first three of each) on the base gave 49 maps;
/// per reason `base` counts what they were refused for. Single tries fall either way when the ground changes, so each reason
/// may be named four times more. The sum over a few seeds' first maps says less: it swings by a third with no change at all.
#[test]
fn the_plan_and_its_yard_cost_no_tries() {
    let fixed = coliseum::grand_layout();
    let generator = Pipeline::new(&fixed).with_natural_geography();
    let base = |reason: &str| match reason {
        "Prefix" => 41,
        "SpawnRatio" => 18,
        "Repair(RadiusPost)" => 13,
        "Signature" => 10,
        "SpawnPool" => 6,
        "Guarantee" => 5,
        "SignatureDiscarded" | "Shape" => 1,
        _ => 0,
    };
    let (mut made, mut refused) = (0, BTreeMap::<String, usize>::new());
    for seed in 1..=48 {
        for n in 0..3 {
            let (report, _) = generator
                .styled_attempt_with_trace(seed, n, options())
                .expect("generator error");
            let Some(why) = report.refusal else {
                made += 1;
                continue;
            };
            let why = format!("{why:?}");
            let name = match why.split([' ', '{']).next().unwrap() {
                shape if shape.starts_with("Shape") => "Shape",
                name => name,
            };
            *refused.entry(name.to_string()).or_insert(0) += 1;
        }
    }
    println!("{made} maps of 144 tries, refused {refused:?}");
    let more: Vec<_> = refused.iter().filter(|(r, &n)| n > base(r) + 4).collect();
    assert!(
        more.is_empty(),
        "refused more often than on the base: {more:?}"
    );
    assert!(made >= 45, "{made} maps of 144 tries, 49 on the base");
}

// ---- the ground round it -------------------------------------------------------------------------------------------

/// Two ways on foot lead past the volcano: with either flank shut from the box to the edge of the map, the floor behind
/// its back row is still joined to the main floor.
#[test]
fn two_ways_lead_past_the_volcano() {
    for s in maps() {
        let turn = s.turn();
        let all = s.main_floor(&BTreeSet::new());
        let behind: Vec<Cell> = (-2..0)
            .flat_map(|y| (7..=15).map(move |x| (x, y)))
            .map(|g| s.at(turn, g))
            .filter(|c| all.contains(c))
            .collect();
        assert!(!behind.is_empty(), "{}: no way behind it", s.name);
        for (name, xs) in [("left", -160..0), ("right", 22..182)] {
            let shut: BTreeSet<Cell> = xs
                .flat_map(|x| [10, 11].map(|y| s.at(turn, (x, y))))
                .collect();
            let main = s.main_floor(&shut);
            assert!(
                behind.iter().all(|c| main.contains(c)),
                "{}: with its {name} flank shut the ground behind is cut off",
                s.name
            );
        }
    }
}

/// No pocket of floor in the box or the yard is narrower than two tiles.
#[test]
fn no_floor_pocket_at_the_foot_is_narrower_than_two_tiles() {
    for s in maps() {
        let turn = s.turn();
        let main = s.main_floor(&BTreeSet::new());
        let narrow: Vec<Cell> = (0..22)
            .flat_map(|y| (0..22).map(move |x| (x, y)))
            .filter(|&g| glyph(g) == b'.')
            .map(|g| s.at(turn, g))
            .filter(|c| !main.contains(c))
            .collect();
        assert!(narrow.is_empty(), "{}: {narrow:?}", s.name);
    }
}

// ---- the ends of the flows ----------------------------------------------------------------------------------------

/// How wide each toe is across its flow for its length along it. Along: from the middle of the flow's lava within 6 tiles
/// of the toe's middle to that middle. The main flow's own toe, the first pool after the stream that gets furthest from
/// the cone, is left out: it is a field of three or four lobes.
fn toes(s: &Site) -> Vec<f64> {
    let own = |k: usize| -> Vec<(f64, f64)> {
        (0..s.map.tiles.len())
            .filter(|&i| usize::from(s.map.feature_grid[i]) == k + 1 && s.lava(i))
            .map(|i| ((i % s.map.w as usize) as f64, (i / s.map.w as usize) as f64))
            .collect()
    };
    let mut flows: Vec<Vec<Vec<(f64, f64)>>> = Vec::new();
    for (k, f) in s.map.features.iter().enumerate() {
        match f.kind {
            FeatureKind::LavaStream => flows.push(vec![own(k)]),
            FeatureKind::LavaPool => flows.last_mut().expect("a stream first").push(own(k)),
            _ => {}
        }
    }
    let far = |a: (f64, f64), b: (f64, f64)| {
        rh_sim::math::sqrt((a.0 - b.0) * (a.0 - b.0) + (a.1 - b.1) * (a.1 - b.1))
    };
    let mean = |v: &[(f64, f64)]| {
        let n = v.len() as f64;
        (
            v.iter().map(|p| p.0).sum::<f64>() / n,
            v.iter().map(|p| p.1).sum::<f64>() / n,
        )
    };
    let c = corner(&s.map);
    let middle = (f64::from(c.0) + 10.5, f64::from(c.1) + 10.5);
    let reach = |f: &[Vec<(f64, f64)>]| {
        f.iter()
            .flatten()
            .map(|&p| far(p, middle))
            .fold(0.0, f64::max)
    };
    let most = flows.iter().map(|f| reach(f)).fold(0.0, f64::max);
    let mut out = Vec::new();
    for f in &flows {
        for toe in &f[if reach(f) == most { 2.min(f.len()) } else { 1 }..] {
            let end = mean(toe);
            let near: Vec<(f64, f64)> = f[0]
                .iter()
                .copied()
                .filter(|&p| far(p, end) <= 6.0)
                .collect();
            if near.len() < 3 {
                continue;
            }
            let from = mean(&near);
            let n = far(end, from).max(0.01);
            let v = ((end.0 - from.0) / n, (end.1 - from.1) / n);
            let span = |k: &dyn Fn(&(f64, f64)) -> f64| {
                let at: Vec<f64> = toe.iter().map(k).collect();
                1.0 + at.iter().copied().fold(f64::MIN, f64::max)
                    - at.iter().copied().fold(f64::MAX, f64::min)
            };
            let along = span(&|p| p.0 * v.0 + p.1 * v.1);
            let across = span(&|p| p.1 * v.0 - p.0 * v.1);
            out.push(across / along);
        }
    }
    out
}

/// A side flow or a breakout ends in one fan that runs on ahead, with at most a short shoulder. Two lobes of a size, one to
/// either side, make a hammer head: wider across than long.
#[test]
fn a_flow_ends_in_one_fan_and_not_in_two_lobes() {
    let mut all: Vec<f64> = natural().iter().flat_map(toes).collect();
    all.sort_by(f64::total_cmp);
    assert!(all.len() >= 12, "only {} toes on the maps", all.len());
    let middle = all[all.len() / 2];
    let heads = all.iter().filter(|&&r| r > 1.2).count();
    assert!(
        middle <= 1.05 && heads * 4 <= all.len(),
        "the middle toe is {middle:.2} times as wide as long (at most 1.05), {heads} of {} over 1.2 (at most a quarter)",
        all.len()
    );
}

/// Not a check: prints the measures, for the brief (`-- --ignored --nocapture print_the_measures`).
#[test]
#[ignore = "prints the measures"]
fn print_the_measures() {
    let mut refused: BTreeMap<u64, usize> = BTreeMap::new();
    for s in maps() {
        *refused.entry(s.map.attempt).or_insert(0) += 1;
        println!(
            "{} attempt {} turn {:?} toes {:.2?}",
            s.name,
            s.map.attempt,
            s.turn,
            toes(s)
        );
    }
    println!("maps by refused tries {refused:?}");
}
