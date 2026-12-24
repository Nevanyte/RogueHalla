//! What a natural map generator can promise of its maps taken together and not of each one: counts, shares and rates, on the
//! first certified maps of seeds 1 to 200 with the round arena, as the server makes them, made once for this file.
//!
//! On the eight sweep maps such a limit is decided by chance. Over 640 seeds, taken eight at a time, 40 fences on eight maps
//! failed 25 or 26 sets of 80 and no walk over 1080 permille 12 or 13, with one generator as with the next. Each test names
//! the rate measured, and how often its limit turns red by chance alone.
#[path = "support/natural_quests.rs"]
mod quests;
#[path = "support/natural_shape.rs"]
mod shape;
use rh_sim::mapdata::{GameMapData, Zone};
use rh_sim::mapgen::{
    coliseum, landmarks::recipes::direct_family::sanctum::front_side, pipeline::Pipeline,
};
use std::sync::OnceLock;

fn maps() -> &'static [GameMapData] {
    static MAPS: OnceLock<Vec<GameMapData>> = OnceLock::new();
    MAPS.get_or_init(|| {
        let fixed = coliseum::round_layout();
        let maps = shape::many(&Pipeline::new(&fixed).with_natural_geography(), 1..=200);
        assert!(
            maps.len() >= 196,
            "only {} of 200 seeds have a map",
            maps.len()
        );
        maps
    })
}

/// Every forge and watchtower that stands is whole (coordinator's decision of 2026-12-23): the client draws its sculpted
/// model only over the exact floor plan, and there is no model of a ruined one.
///
/// Asked of 200 maps, and at least three on two maps as before (12 on eight). Measured three a map.
#[test]
fn every_hut_is_whole() {
    let maps = maps();
    let mut all = 0;
    for m in maps {
        let (huts, whole) = shape::huts(m);
        all += huts;
        assert!(
            whole == huts,
            "seed {}: {whole} of {huts} huts with all four corners",
            m.seed
        );
    }
    println!("{all} huts on {} maps", maps.len());
    assert!(
        all * 2 >= maps.len() * 3,
        "{all} huts on {} maps, at least three on two",
        maps.len()
    );
}

/// Field fences lose their ruler and still stand: at least 19 on four maps, and at most 60% of them dead straight. Measured
/// 5.2 a map and 40% (over 640 maps 5.1 and 39%; round the old arena 5.4, and the limit was five a map).
///
/// A map has 0 to 12 fences (standard deviation 2.2), so 200 maps know their mean to 0.15 and fall under 19 on four by chance
/// once in a hundred times. With no bend in the lines all are dead straight; with half the fields bare 2.6 a map are left.
#[test]
fn fences_jog_and_still_stand() {
    let maps = maps();
    let (mut fences, mut straight) = (0, 0);
    for m in maps {
        let (all, ruled) = shape::fences(m);
        fences += all;
        straight += ruled;
    }
    println!(
        "{fences} fences on {} maps, {straight} dead straight",
        maps.len()
    );
    assert!(
        4 * fences >= 19 * maps.len() && straight * 100 <= fences * 60,
        "{fences} fences on {} maps (at least 19 on four), {straight} of them dead straight (at most 60%)",
        maps.len()
    );
}

/// What natural rock costs a start's way to the middle: at most 1010 permille on average, more than 1080 only on a few maps
/// and nowhere more than 1130. Measured 1005, one map of 200, and 1081 (over 640 maps four and 1098).
///
/// 1080 is a rule for one map, and until 2026-12-24 the eight sweep maps had to keep it. Round the old arena, with walks from
/// its middle, the generator broke it on two maps in a hundred, so one set of eight in seven failed by chance. Of the
/// generator it is a rate: 3% is wanted, and eight maps of 200 is what a rate of 2% passes by chance once in fifty times; one
/// of 6% is caught six times in seven, one of 10% always. The average alone sees nothing: when ridges may stand across any
/// way it is 1007, and 60 maps of 200 have a walk over 1080.
/// Every saved map keeps to 1080 without exception (P-MAP-ACCEPT-1).
#[test]
fn the_rock_costs_few_starts_a_long_way() {
    let maps = maps();
    let walks: Vec<(i64, i64, i64)> = maps
        .iter()
        .map(|m| {
            let walks = shape::stretch(m);
            let mean = walks.iter().sum::<i64>() / walks.len() as i64;
            (m.seed, walks.into_iter().max().expect("starts"), mean)
        })
        .collect();
    let mean = walks.iter().map(|w| w.2).sum::<i64>() / walks.len() as i64;
    let long: Vec<_> = walks.iter().filter(|w| w.1 > 1080).collect();
    println!("walks: {mean} permille on average, over 1080 on {long:?}");
    assert!(
        mean <= 1010,
        "natural rock makes the walks {mean} permille on average, at most 1010"
    );
    assert!(
        long.len() * 25 <= maps.len(),
        "{} of {} maps have a walk over 1080 permille (at most 8 of 200): (seed, longest, mean) {long:?}",
        long.len(),
        maps.len()
    );
    assert!(
        long.iter().all(|w| w.1 <= 1130),
        "a walk over 1130 permille: (seed, longest, mean) {long:?}"
    );
}

/// P-MAP-QUEST-LAND-1: a natural map's shrine is sited from the side its temple really opens on. The temple turns to one of
/// sixteen bearings first, so one that lies aslant of the arena does not always open on the nearer side.
///
/// Four shrines of five stand within 24 tiles of the way to the temple's entrance: 85% over 640 maps, 21 of these 199 stand
/// further off, and 200 maps of such a generator turn the limit red by chance once in 45 times. Where a temple opens on the
/// farther side a shrine sited from the nearer one lies off the way: there at most three of ten may, measured 1 of 37. Sited
/// from the nearer side as until 2026-12-24, 16 of 34 do; sited without the way, 146 of 200 stand further off.
///
/// Two maps of 640 have no shrine (seed 70 here): how many maps may miss a quest's place is the next test's to say.
#[test]
fn the_shrine_is_sited_from_the_temples_real_front() {
    let maps = maps();
    let (mut wrong, mut far, mut aslant, mut aslant_far) = (Vec::new(), Vec::new(), 0, 0);
    let mut shrines = 0;
    for m in maps {
        let temple = m.anchors.iter().find(|a| a.zone == Zone::Holy).unwrap();
        let b = temple.footprint;
        let middle = (
            f64::from(b.x) + f64::from(b.w) / 2.0,
            f64::from(b.y) + f64::from(b.h) / 2.0,
        );
        let n = temple.entrance.len() as f64;
        let door = temple.entrance.iter().fold((0.0, 0.0), |s, p| {
            (
                s.0 + (f64::from(p.x) + 0.5) / n,
                s.1 + (f64::from(p.y) + 0.5) / n,
            )
        });
        let out = (door.0 - middle.0, door.1 - middle.1);
        let side = front_side(b);
        let along = out.0 * f64::from(side.0) + out.1 * f64::from(side.1);
        if along < out.0.abs().max(out.1.abs()) {
            wrong.push(m.seed);
        }
        let arena = (f64::from(m.w) / 2.0, f64::from(m.h) / 2.0);
        let to = (arena.0 - middle.0, arena.1 - middle.1);
        let farther = (to.0.abs() > to.1.abs()) != (side.0 != 0);

        let Some(shrine) = m.features.iter().find(|f| f.variant == "shrine") else {
            continue;
        };
        shrines += 1;
        aslant += usize::from(farther);
        let s = &shrine.bbox;
        let at = (
            f64::from(s.x) + f64::from(s.w) / 2.0,
            f64::from(s.y) + f64::from(s.h) / 2.0,
        );
        let off = (0..=100)
            .map(|k| {
                let k = f64::from(k) / 100.0;
                let x = door.0 + k * (arena.0 - door.0) - at.0;
                let y = door.1 + k * (arena.1 - door.1) - at.1;
                (x * x + y * y).sqrt()
            })
            .fold(f64::MAX, f64::min);
        if off > 24.0 {
            far.push((m.seed, off.round()));
            aslant_far += usize::from(farther);
        }
    }
    println!(
        "{shrines} shrines, {aslant} of temples that open on the farther side ({aslant_far} far), far shrines {far:?}"
    );
    assert!(
        aslant >= 10,
        "{shrines} shrines, only {aslant} of them of a temple that opens on the farther side"
    );
    assert!(
        wrong.is_empty(),
        "the side the shrine is sited from is not where the temple's entrance lies: {wrong:?}"
    );
    assert!(
        aslant_far * 10 <= aslant * 3,
        "{aslant_far} of {aslant} temples that open on the farther side have a shrine more than 24 tiles from the way to \
         their entrance, at most 30%: it is sited from the nearer side"
    );
    assert!(
        far.len() * 100 <= shrines * 20,
        "{} of {shrines} shrines more than 24 tiles from the way to the temple's entrance, at most 20%: {far:?}",
        far.len()
    );
}

/// P-MAP-QUEST-LAND-1: natural maps hold every place a quest visits (the watchtowers are P-MAP-LAKE-1's). The generator may
/// miss one on three maps in a hundred (decided 2026-12-24); every saved map takes every quest (P-MAP-ACCEPT-1).
///
/// More than ten maps of 200 are missed by chance once in 25 times at a rate of three in a hundred, and once in 350 at the
/// measured one, two in a hundred (13 of 640: ten without barrows, two without a shrine, one without a spawn in Fire); a rate
/// of eight is caught nine times in ten. Measured 195 of 200, and 124 of 199 sited as before that packet.
#[test]
fn ninety_five_of_a_hundred_natural_maps_hold_every_place() {
    let maps = maps();
    let (good, why) = quests::accepted(maps);
    println!(
        "{good} of {} maps accept every quest but the watchtowers'",
        maps.len()
    );
    assert!(
        good * 100 >= maps.len() * 95,
        "{good} of {} maps accept every quest but the watchtowers'; refusals by seed: {why:?}",
        maps.len()
    );
}
