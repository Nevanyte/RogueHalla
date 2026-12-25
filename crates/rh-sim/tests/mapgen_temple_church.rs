//! Oracle of P-MAP-FAITH-2: the temple with twelve of its 32 piers, the church with benches and without the fences round its
//! graves, and a bare place of seven by seven tiles east of the church for a marker that comes later. No legacy counterpart
//! (DEV-020). Brief, with every measured number: `docs/backlog/packets/P-MAP-FAITH-2.md`.
//!
//! Maps: seeds 1-24 as the server's natural pool makes them (`round_layout`, natural geography, signature on, no decor) and
//! seeds 1-8 on the same layout without natural geography, made once per test binary. That every map carries both plans tile for
//! tile is also judged by `mapgen_signature_hall.rs` and `mapgen_signature_church.rs`, which read the blueprint files.
//!
//! Definitions (tile units):
//! * the plans, their turns and the marker's place: `support/temple_church.rs`.
//! * the main floor: what a walker two tiles wide reaches from the arena's gathering place.
#[path = "support/temple_church.rs"]
mod temple_church;
use rh_sim::constants::TILE;
use rh_sim::map::{TILE_FLOOR, TILE_LOW, TILE_WALL};
use rh_sim::mapdata::{FeatureKind, GameMapData, MapExport, Zone};
use rh_sim::mapgen::landmarks::signature::{SignatureContext, DEFAULT_DEFINITION};
use rh_sim::mapgen::pipeline::{Options, Pipeline};
use rh_sim::mapgen::{coliseum, map_hash};
use rh_sim::quests::board::placement;
use std::collections::{BTreeMap, BTreeSet};
use std::sync::OnceLock;
use temple_church::{
    church, church_front, church_place, footprint, index, owner, temple, tiles_of, turned, Cell,
};

fn rows_of(text: &str) -> Vec<&str> {
    text.lines()
        .filter(|l| !l.is_empty() && !l.starts_with(';'))
        .collect()
}
fn tile(x: f64, y: f64) -> Cell {
    ((x / TILE).floor() as i32, (y / TILE).floor() as i32)
}
struct Site {
    name: String,
    map: GameMapData,
}
impl Site {
    fn front(&self) -> Cell {
        church_front(&self.map)
            .unwrap_or_else(|| panic!("{}: the church is not the plan", self.name))
    }
    fn place(&self) -> Vec<Cell> {
        church_place(&self.map, self.front())
    }
    /// The church's tiles drawn with one of `glyphs`.
    fn in_church(&self, glyphs: &[u8]) -> Vec<Cell> {
        let (r, u) = (footprint(&self.map, Zone::Sentenced), self.front());
        let at = |g| turned(29, u, g);
        tiles_of(&church(), glyphs)
            .into_iter()
            .map(|g| (r.x + at(g).0, r.y + at(g).1))
            .collect()
    }
    fn on(&self, c: Cell) -> bool {
        c.0 >= 0 && c.1 >= 0 && c.0 < self.map.w as i32 && c.1 < self.map.h as i32
    }
    fn floor(&self, c: Cell) -> bool {
        self.on(c) && self.map.tiles[index(&self.map, c)] == TILE_FLOOR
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

// ---- the plans -----------------------------------------------------------------------------------------------------

/// The blueprint files are the plans, tile for tile, and the generator reads them.
#[test]
fn the_blueprint_files_are_the_new_plans() {
    let hall = include_str!("../../../docs/landmarks/blueprints/hall.txt");
    let church_file = include_str!("../../../docs/landmarks/blueprints/church.txt");
    assert_eq!(
        rows_of(hall),
        temple(),
        "docs/landmarks/blueprints/hall.txt"
    );
    assert_eq!(
        rows_of(church_file),
        church(),
        "docs/landmarks/blueprints/church.txt"
    );
    let d = DEFAULT_DEFINITION;
    assert!(
        d.hall_grid == hall,
        "the generator's temple is not the file"
    );
    assert!(
        d.church_grid == church_file,
        "the generator's church is not the file"
    );
}

/// The temple stands on twelve piers and its shrine, and its box is still the whole drawing: the quests, the certifier and the
/// client find it by that box, and the four corners are open.
#[test]
fn the_temple_has_twelve_piers_and_keeps_its_box() {
    for s in maps() {
        let hall: Vec<_> = s
            .map
            .features
            .iter()
            .filter(|f| f.kind == FeatureKind::Hall)
            .collect();
        assert_eq!(hall.len(), 1, "{}", s.name);
        assert_eq!(
            hall[0].bbox,
            footprint(&s.map, Zone::Holy),
            "{}: the box",
            s.name
        );
        assert_eq!(hall[0].p[2..4], [18, 12], "{}: radius and piers", s.name);
        let r = hall[0].bbox;
        let own = |c: &Cell| {
            s.map.tiles[index(&s.map, *c)] == TILE_WALL
                && owner(&s.map, index(&s.map, *c)) == Some(FeatureKind::Hall)
        };
        let walls = (0..37)
            .flat_map(|y| (0..37).map(move |x| (r.x + x, r.y + y)))
            .filter(own)
            .count();
        assert_eq!(walls, tiles_of(&temple(), b"#").len(), "{}: walls", s.name);
    }
}

/// The church lies exactly as drawn, in every front; its eighteen bench tiles are low and its own, and the graves have no fence.
#[test]
fn the_church_is_the_plan_with_its_benches() {
    let mut seen: BTreeMap<Cell, usize> = BTreeMap::new();
    for s in maps() {
        *seen.entry(s.front()).or_default() += 1;
        let low: BTreeSet<Cell> = (0..s.map.tiles.len())
            .filter(|&i| {
                s.map.tiles[i] == TILE_LOW && owner(&s.map, i) == Some(FeatureKind::Church)
            })
            .map(|i| ((i % s.map.w as usize) as i32, (i / s.map.w as usize) as i32))
            .collect();
        let benches: BTreeSet<Cell> = s.in_church(b"b").into_iter().collect();
        assert_eq!((low.len(), &low), (18, &benches), "{}: the benches", s.name);
        assert!(s.in_church(b"G").len() == 24, "{}: headstones", s.name);
    }
    assert_eq!(seen.len(), 4, "the ways the church looks: {seen:?}");
}

/// A body two tiles wide walks from the arena through the church's front door, down the aisle between the benches, past the camp and
/// out by the rear door, and round the benches on both sides.
#[test]
fn a_walker_goes_round_the_benches() {
    for s in maps() {
        let main = s.main_floor();
        for (what, glyph) in [("camp", b"E"), ("front door", b"D"), ("rear door", b"R")] {
            let off = s
                .in_church(glyph)
                .into_iter()
                .filter(|c| !main.contains(c))
                .count();
            assert_eq!(off, 0, "{}: the {what} is cut off", s.name);
        }
        let (r, u) = (footprint(&s.map, Zone::Sentenced), s.front());
        // The aisle, and the floor behind and before the benches.
        for g in [(14, 12), (9, 10), (19, 10), (9, 14), (19, 14)] {
            let p = turned(29, u, g);
            assert!(
                main.contains(&(r.x + p.0, r.y + p.1)),
                "{}: plan tile {g:?}",
                s.name
            );
        }
    }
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

/// A body two tiles wide walks from the arena onto every tile of the place, and the place is the church's own region.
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
        let church = s.map.region_grid[index(&s.map, s.in_church(b"E")[0])];
        let own = |c: &Cell| s.map.region_grid[index(&s.map, *c)] == church;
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
        for c in [place[0], place[24], place[48]] {
            let mut m = s.map.clone();
            let i = index(&m, c);
            m.tiles[i] = TILE_WALL;
            assert!(!signature.intact(&m), "{}: rock at {c:?} passes", s.name);
        }
    }
}

// ---- the maps as a whole -------------------------------------------------------------------------------------------

/// Seeds 1-128 of the natural pool: none is lost, and the plans and the marker cost few tries.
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
/// The maps from before the four new buildings took 288 attempts on these seeds; 12% more at most. The sum over 128 seeds
/// swings by 6% by chance, so two packets in a row cannot be told apart by it.
const MOST_TRIES: u64 = 322;
