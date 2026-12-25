//! Oracle of P-MAP-ICEHALL-1: the ice hall on its new plan, whose wall opens at the corners and in five notches, and a bare
//! place of five by five tiles beside it for a marker that comes later. No legacy counterpart (DEV-020). Brief, with every
//! measured number: `docs/backlog/packets/P-MAP-ICEHALL-1.md`.
//!
//! Maps: seeds 1-24 as the server's natural pool makes them (`round_layout`, natural geography, signature on, no decor) and
//! seeds 1-8 on the same layout without natural geography, made once per test binary.
//!
//! Definitions (tile units):
//! * grid tile (gx, gy): character gx of row gy of the plan; row 0 is the back, row 28 the front. A turn sends it to the
//!   map: one of four fronts, mirrored or not (`support/ice_hall.rs`).
//! * notches: the 30 tiles of the box outside the wall. They are open snow and belong to nobody.
//! * the mouth: the three `D` tiles of the front row, which the Frost anchor names as its entrance.
//! * the main floor: what a walker two tiles wide reaches from the arena's gathering place.
//! * the marker's place: 25 tiles beside the hall (`Turn::place`).
#[path = "support/ice_hall.rs"]
mod ice_hall;
use ice_hall::{
    corner, glyph, grid, index, notches, owner, plan, turn_of, turns, wrong, Cell, Turn,
};
use rh_sim::constants::TILE;
use rh_sim::map::{TILE_FLOOR, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, MapExport, Zone};
use rh_sim::mapgen::landmarks::signature::{SignatureContext, DEFAULT_DEFINITION};
use rh_sim::mapgen::pipeline::{Options, Pipeline};
use rh_sim::mapgen::{coliseum, map_hash};
use rh_sim::quests::board::placement;
use std::collections::{BTreeMap, BTreeSet};
use std::sync::OnceLock;

fn rows_of(text: &str) -> Vec<&str> {
    text.lines()
        .filter(|l| !l.is_empty() && !l.starts_with(';'))
        .collect()
}
fn tile(x: f64, y: f64) -> Cell {
    ((x / TILE).floor() as i32, (y / TILE).floor() as i32)
}
fn near(c: Cell, reach: i32) -> impl Iterator<Item = Cell> {
    (-reach..=reach).flat_map(move |y| (-reach..=reach).map(move |x| (c.0 + x, c.1 + y)))
}

struct Site {
    name: String,
    map: GameMapData,
}
impl Site {
    fn turn(&self) -> Turn {
        turn_of(&self.map, DEFAULT_DEFINITION.ice)
            .unwrap_or_else(|| panic!("{}: the ice hall is not the plan", self.name))
    }
    fn on_map(&self, p: Cell) -> Cell {
        let c = corner(&self.map);
        (c.0 + p.0, c.1 + p.1)
    }
    fn place(&self) -> Vec<Cell> {
        self.turn()
            .place()
            .into_iter()
            .map(|p| self.on_map(p))
            .collect()
    }
    fn mouth(&self) -> BTreeSet<Cell> {
        let a = self.map.anchors.iter().find(|a| a.zone == Zone::Frost);
        let tiles = &a.expect("a Frost anchor").entrance;
        tiles.iter().map(|t| (t.x, t.y)).collect()
    }
    fn on(&self, c: Cell) -> bool {
        c.0 >= 0 && c.1 >= 0 && c.0 < self.map.w as i32 && c.1 < self.map.h as i32
    }
    fn floor(&self, c: Cell) -> bool {
        self.on(c) && self.map.tiles[index(&self.map, c)] == TILE_FLOOR
    }
    /// The floor joined to `from` through its four neighbours, but for the tiles of `shut`.
    fn joined(&self, from: Cell, shut: &BTreeSet<Cell>) -> BTreeSet<Cell> {
        let mut seen = BTreeSet::from([from]);
        let mut queue = vec![from];
        while let Some(c) = queue.pop() {
            for d in [(1, 0), (-1, 0), (0, 1), (0, -1)] {
                let n = (c.0 + d.0, c.1 + d.1);
                if self.floor(n) && !shut.contains(&n) && seen.insert(n) {
                    queue.push(n);
                }
            }
        }
        seen
    }
    /// What a walker two tiles wide stands on, coming from the arena.
    fn main_floor(&self) -> BTreeSet<Cell> {
        let block = |c: Cell| [(0, 0), (1, 0), (0, 1), (1, 1)].map(|d| (c.0 + d.0, c.1 + d.1));
        let from = coliseum::round_layout().inside();
        let from = (from.x, from.y);
        let mut seen = BTreeSet::from([from]);
        let mut queue = vec![from];
        let mut out = BTreeSet::new();
        while let Some(c) = queue.pop() {
            out.extend(block(c));
            for d in [(1, 0), (-1, 0), (0, 1), (0, -1)] {
                let n = (c.0 + d.0, c.1 + d.1);
                if block(n).into_iter().all(|t| self.floor(t)) && seen.insert(n) {
                    queue.push(n);
                }
            }
        }
        out
    }
}

fn make(kind: &str, generator: &Pipeline<'_>, seeds: std::ops::RangeInclusive<i64>) -> Vec<Site> {
    let options = Options {
        decor: false,
        signature: true,
        ..Options::default()
    };
    let asked = seeds.clone().count();
    let maps: Vec<Site> = seeds
        .filter_map(|seed| {
            let map = generator
                .certified_styled(seed, options)
                .expect("generator error")?;
            let name = format!("{kind} seed {seed}");
            Some(Site { name, map })
        })
        .collect();
    // About one seed in a thousand runs out of its 16 tries by bad luck alone.
    assert!(
        maps.len() + 1 >= asked,
        "{} of {asked} seeds gave a map",
        maps.len()
    );
    maps
}
fn natural() -> &'static [Site] {
    static MAPS: OnceLock<Vec<Site>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::round_layout();
        make(
            "natural",
            &Pipeline::new(&fixed).with_natural_geography(),
            1..=24,
        )
    })
}
fn plain() -> &'static [Site] {
    static MAPS: OnceLock<Vec<Site>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::round_layout();
        make("plain", &Pipeline::new(&fixed), 1..=8)
    })
}
fn maps() -> impl Iterator<Item = &'static Site> {
    natural().iter().chain(plain())
}

// ---- the plan ------------------------------------------------------------------------------------------------------

/// The blueprint file is the plan, tile for tile, and the generator reads it.
#[test]
fn the_blueprint_file_is_the_new_plan() {
    let file = include_str!("../../../docs/landmarks/blueprints/cave.txt");
    assert_eq!(rows_of(file), plan(), "docs/landmarks/blueprints/cave.txt");
    assert!(
        DEFAULT_DEFINITION.cave_grid == file,
        "the generator's copy is not the file"
    );
}

/// Every map carries exactly the plan, turned or mirrored, and nothing of the hall stands outside its box.
#[test]
fn every_map_carries_the_plan_in_one_of_its_turns() {
    let mut seen: BTreeMap<Turn, usize> = BTreeMap::new();
    for s in maps() {
        let best = turns()
            .map(|t| wrong(&s.map, DEFAULT_DEFINITION.ice, t).len())
            .min();
        assert_eq!(best, Some(0), "{}: tiles that are not the plan's", s.name);
        let own = (0..s.map.tiles.len())
            .filter(|&i| owner(&s.map, i) == Some(FeatureKind::Cave))
            .count();
        let drawn = grid().filter(|&g| b"#R=".contains(&glyph(g))).count();
        assert_eq!(own, drawn, "{}: tiles of the hall", s.name);
        *seen.entry(s.turn()).or_default() += 1;
    }
    assert!(seen.len() >= 6, "the ways it lies in: {seen:?}");
}

/// Each notch is open snow: a walker reaches it from the arena without going through the hall.
#[test]
fn the_notches_are_open_ground() {
    for s in maps() {
        let from = coliseum::round_layout().inside();
        let outside = s.joined((from.x, from.y), &s.mouth());
        let turn = s.turn();
        for g in notches() {
            let c = s.on_map(turn.at(g));
            assert!(outside.contains(&c), "{}: notch {g:?} is shut in", s.name);
            let i = index(&s.map, c);
            assert!(
                owner(&s.map, i).is_none(),
                "{}: notch {g:?} is owned",
                s.name
            );
        }
    }
}

/// The mouth is the one way into the chamber: with its three tiles shut, no floor leads from the elite camp out of the box.
#[test]
fn the_mouth_is_the_only_way_in() {
    for s in maps() {
        let turn = s.turn();
        let mouth = s.mouth();
        let drawn: BTreeSet<Cell> = grid()
            .filter(|&g| glyph(g) == b'D')
            .map(|g| s.on_map(turn.at(g)))
            .collect();
        assert_eq!(mouth, drawn, "{}: the anchor's entrance", s.name);
        let chamber = s.joined(s.on_map(turn.at((14, 7))), &mouth);
        let floor = grid().filter(|&g| b".=E".contains(&glyph(g))).count() - notches().len();
        assert_eq!(chamber.len(), floor, "{}: tiles of the chamber", s.name);
    }
}

/// Banks of rock still lean on the hall beside its notches. Were a notch taken for a mouth, no bank would stand within five
/// tiles of it, and the corners of the hall would be bare on every map.
#[test]
fn banks_lean_on_the_wall_beside_the_notches() {
    let mut beside = 0;
    for s in natural() {
        let turn = s.turn();
        let mouth = s.mouth();
        let clear = |c: Cell| {
            mouth
                .iter()
                .all(|m| (m.0 - c.0).abs().max((m.1 - c.1).abs()) > 5)
        };
        let c = corner(&s.map);
        let rock: BTreeSet<Cell> = notches()
            .into_iter()
            .flat_map(|g| near(s.on_map(turn.at(g)), 4))
            .filter(|&(x, y)| x < c.0 || y < c.1 || x >= c.0 + 29 || y >= c.1 + 29)
            .filter(|&t| s.on(t) && clear(t) && s.map.tiles[index(&s.map, t)] == TILE_WALL)
            .filter(|&(x, y)| x > 0 && y > 0 && x + 1 < s.map.w as i32 && y + 1 < s.map.h as i32)
            .collect();
        beside += usize::from(rock.len() >= 4);
    }
    assert!(
        beside * 2 >= natural().len(),
        "rock beside a notch on {beside} maps"
    );
}

// ---- the marker's place --------------------------------------------------------------------------------------------

/// The whole place is bare floor on every map: no wall, water, feature, camp, chest, spawn point, crate, loot or prop.
#[test]
fn the_markers_place_is_bare_floor() {
    for s in maps() {
        let place = s.place();
        let m = &s.map;
        for &c in &place {
            assert!(s.floor(c), "{}: {c:?} is no floor", s.name);
            let i = index(m, c);
            assert_eq!(m.terrain[i], 0, "{}: terrain at {c:?}", s.name);
            assert_eq!(owner(m, i), None, "{}: a feature at {c:?}", s.name);
        }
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
        on.retain(|(_, c)| place.contains(c));
        assert!(on.is_empty(), "{}: in the marker's place {on:?}", s.name);
    }
}

/// A body two tiles wide walks from the arena onto every tile of the place, and the place is Frost's own ground.
#[test]
fn the_markers_place_is_joined_to_the_main_floor() {
    for s in maps() {
        let main = s.main_floor();
        let off: Vec<Cell> = s
            .place()
            .into_iter()
            .filter(|c| !main.contains(c))
            .collect();
        assert!(off.is_empty(), "{}: cut off {off:?}", s.name);
        let hall = s.map.region_grid[index(&s.map, s.on_map((14, 14)))];
        let own = |c: &Cell| s.map.region_grid[index(&s.map, *c)] == hall;
        assert!(s.place().iter().all(own), "{}: in another region", s.name);
    }
}

/// No quest puts a giver or a place on it, whatever board is dealt.
#[test]
fn no_quest_stands_in_the_markers_place() {
    let mut boards = 0;
    for s in natural() {
        let place = s.place();
        let arena = MapExport {
            format: "rh-map/2".into(),
            legacy_map_hash_u32: u32::from_str_radix(&map_hash::map_hash(&s.map), 16).unwrap(),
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
                let on = site.objectives.iter().chain([&site.giver]);
                let on = on.map(|p| tile(p.x, p.y)).find(|c| place.contains(c));
                assert_eq!(on, None, "{} deal {deal}: {:?}", s.name, site.quest);
            }
        }
    }
    assert!(boards >= 230, "only {boards} boards fitted their maps");
}

/// A try that loses the place to a later step is refused: the end-of-try check sees one tile of rock in it.
#[test]
fn a_map_without_the_markers_place_is_refused() {
    let fixed = coliseum::round_layout();
    let signature = SignatureContext::new(&fixed);
    for s in natural().iter().take(4) {
        assert!(signature.intact(&s.map), "{}: as made", s.name);
        let place = s.place();
        for c in [place[0], place[12], place[24]] {
            let mut m = s.map.clone();
            let i = index(&m, c);
            m.tiles[i] = TILE_WALL;
            assert!(!signature.intact(&m), "{}: rock at {c:?} passes", s.name);
        }
    }
}

// ---- the maps as a whole -------------------------------------------------------------------------------------------

/// Seeds 1-128 of the natural pool: none is lost, and the plan and its marker cost few tries.
#[test]
fn no_map_is_lost_and_few_attempts_are_spent() {
    let fixed = coliseum::round_layout();
    let generator = Pipeline::new(&fixed).with_natural_geography();
    let options = Options {
        decor: false,
        signature: true,
        ..Options::default()
    };
    let next = std::sync::atomic::AtomicI64::new(1);
    let runs: Vec<(usize, u64)> = std::thread::scope(|scope| {
        let work = || {
            let mut out = (0, 0);
            loop {
                let seed = next.fetch_add(1, std::sync::atomic::Ordering::Relaxed);
                if seed > 128 {
                    return out;
                }
                let map = generator
                    .certified_styled(seed, options)
                    .expect("generator error");
                out.0 += usize::from(map.is_none());
                out.1 += map.map_or(16, |m| m.attempt + 1);
            }
        };
        let hands: Vec<_> = (0..4).map(|_| scope.spawn(work)).collect();
        hands
            .into_iter()
            .map(|h| h.join().expect("a worker"))
            .collect()
    });
    let (lost, tries) = runs.iter().fold((0, 0), |a, b| (a.0 + b.0, a.1 + b.1));
    println!("seeds 1-128: {lost} lost, {tries} attempts");
    assert_eq!(lost, 0, "maps lost");
    assert!(tries <= MOST_TRIES, "{tries} attempts for 128 maps");
}
/// The lake packet's maps took 288 attempts for the same seeds; twelve in a hundred more are allowed.
const MOST_TRIES: u64 = 322;
