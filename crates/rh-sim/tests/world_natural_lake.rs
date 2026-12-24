//! P-MAP-LAKE-1: on natural maps the Frost lakes get their place before the towers, the spawns and any rock, so that the
//! owner's whole lake rule and the Watchtowers quest's two towers hold by construction on nearly every map. The floors lie
//! a little under what the brief's prototype measured. Every measure reads the finished map (`support/natural_lake.rs`).
#[path = "support/natural_lake.rs"]
mod natural_lake;
#[path = "support/natural_shape.rs"]
mod shape;
use natural_lake::Frost;
use rh_sim::mapgen::{
    coliseum,
    pipeline::{Options, Pipeline},
};
use std::sync::{
    atomic::{AtomicI64, Ordering},
    Mutex, OnceLock,
};

const LAST: i64 = 256;

struct Sweep {
    maps: Vec<(i64, Frost)>,
    lost: Vec<i64>,
    attempts: u64,
}

/// The first map of each seed, as the server's natural pool makes it.
fn sweep() -> &'static Sweep {
    static SWEEP: OnceLock<Sweep> = OnceLock::new();
    SWEEP.get_or_init(|| {
        let fixed = coliseum::round_layout();
        let next = AtomicI64::new(1);
        let out = Mutex::new(Sweep {
            maps: vec![],
            lost: vec![],
            attempts: 0,
        });
        std::thread::scope(|s| {
            for _ in 0..8 {
                s.spawn(|| {
                    let generator = Pipeline::new(&fixed).with_natural_geography();
                    loop {
                        let seed = next.fetch_add(1, Ordering::Relaxed);
                        if seed > LAST {
                            break;
                        }
                        let map = generator
                            .certified_styled(seed, shape::options())
                            .expect("generator");
                        let mut out = out.lock().unwrap();
                        match map {
                            Some(m) => {
                                out.attempts += m.attempt + 1;
                                out.maps.push((seed, Frost::read(&m)));
                            }
                            None => out.lost.push(seed),
                        }
                    }
                });
            }
        });
        let mut out = out.into_inner().unwrap();
        out.maps.sort_by_key(|m| m.0);
        out
    })
}

/// At least `floor` of the sweep's maps hold `part`; the message names the seeds that do not.
fn on_most(what: &str, floor: usize, part: impl Fn(&Frost) -> bool) {
    let maps = &sweep().maps;
    let without: Vec<i64> = maps.iter().filter(|m| !part(&m.1)).map(|m| m.0).collect();
    let held = maps.len() - without.len();
    assert!(
        held >= floor,
        "{what} on {held} of {} maps, at least {floor}; not on seeds {without:?}",
        maps.len()
    );
}

/// The owner's rule: a lake of about 400 tiles on the line, three dry tiles before the mouth, a dry way round it, one
/// smaller second lake.
#[test]
fn the_whole_lake_rule_holds_on_nine_maps_in_ten() {
    on_most("the mouth lake keeps its rule", 231, |f| f.mouth_lake);
    on_most("a dry way leads round the lake", 250, |f| f.way);
    on_most("one smaller second lake", 250, |f| f.second);
    on_most("the whole rule holds", 231, Frost::rule);
}

/// The quest board's Watchtowers needs two.
#[test]
fn both_watchtowers_stand_and_can_be_reached() {
    on_most("two watchtowers", 250, |f| f.towers == 2);
    on_most("the lake rule and two watchtowers", 231, |f| {
        f.rule() && f.towers == 2
    });
}

/// A lake has bays and no ruled edge: part of it lies outside the ellipse of its own spread, and no stretch of shore runs
/// straight for long.
#[test]
fn the_shore_is_not_a_drawn_figure() {
    let maps = &sweep().maps;
    let mut bays: Vec<f64> = maps.iter().map(|m| m.1.bays).collect();
    let mut rulers: Vec<usize> = maps.iter().map(|m| m.1.ruler).collect();
    bays.sort_by(f64::total_cmp);
    rulers.sort_unstable();
    let (bay, ruler) = (bays[bays.len() / 2], rulers[rulers.len() / 2]);
    // A filled ellipse of 400 tiles has 0.00 to 0.02 of itself outside.
    assert!(
        bay >= 0.05,
        "median share of the lake outside its ellipse {bay:.3}, at least 0.05"
    );
    assert!(
        ruler <= 13,
        "median longest straight shore {ruler} tiles, at most 13"
    );
    on_most("no dry ground shut in by the lake", 246, |f| !f.island);
}

/// About as much ice as on maps without the cave, within a fifth: the owner's amounts rule, as `mapgen_land_frost.rs`
/// states it for maps that are not natural.
#[test]
fn the_ice_share_stays_within_a_fifth_of_option_off() {
    let fixed = coliseum::round_layout();
    let plain = Pipeline::new(&fixed);
    let options = Options {
        signature: false,
        ..shape::options()
    };
    let median = |mut v: Vec<f64>| {
        v.sort_by(f64::total_cmp);
        v[v.len() / 2]
    };
    let off = median(
        (1..=32)
            .map(|s| plain.generate_styled(s, None, options).expect("generator"))
            .map(|m| natural_lake::ice_share(&m))
            .collect(),
    );
    let on = median(sweep().maps.iter().map(|m| m.1.ice).collect());
    assert!(
        (0.8..=1.2).contains(&(on / off)),
        "ice on {on:.3} of Frost's free floor against {off:.3} without the cave: {:.2}, wanted 0.8 to 1.2",
        on / off
    );
}

/// Guard, green today: a quest board needs a player who starts in Frost (`quests/board`), and the lake must not take the
/// ground of all of them.
#[test]
fn players_still_start_in_frost() {
    on_most("a player starts in Frost", 250, |f| f.starts > 0);
}

/// Guard, green today: no seed loses its map, and the maps take about as many attempts.
#[test]
fn no_map_is_lost_and_few_attempts_are_spent() {
    let s = sweep();
    assert!(s.lost.is_empty(), "seeds {:?} have no map", s.lost);
    assert!(
        s.attempts <= 748,
        "{} attempts for {LAST} seeds, at most 748",
        s.attempts
    );
}

/// The figures of the brief's table.
#[test]
#[ignore = "prints the measures"]
fn print_the_measures() {
    let maps = &sweep().maps;
    let count = |part: &dyn Fn(&Frost) -> bool| maps.iter().filter(|m| part(&m.1)).count();
    println!(
        "maps {} lost {} attempts {} mouth lake {} way {} second {} rule {} towers {} rule and towers {} island {} starts {}",
        maps.len(),
        sweep().lost.len(),
        sweep().attempts,
        count(&|f| f.mouth_lake),
        count(&|f| f.way),
        count(&|f| f.second),
        count(&Frost::rule),
        count(&|f| f.towers == 2),
        count(&|f| f.rule() && f.towers == 2),
        count(&|f| f.island),
        count(&|f| f.starts > 0),
    );
    let mut bays: Vec<f64> = maps.iter().map(|m| m.1.bays).collect();
    let mut rulers: Vec<usize> = maps.iter().map(|m| m.1.ruler).collect();
    let mut ice: Vec<f64> = maps.iter().map(|m| m.1.ice).collect();
    bays.sort_by(f64::total_cmp);
    ice.sort_by(f64::total_cmp);
    rulers.sort_unstable();
    let n = maps.len() / 2;
    println!("bays {:.3} ruler {} ice {:.3}", bays[n], rulers[n], ice[n]);
}
