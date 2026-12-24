//! P-MAP-NATURAL-3: rock in natural mode stands in a few long formations with a cause, their fallen blocks beside them and
//! clear ground between; field fences jog with the ground and every forge and watchtower is whole. The maps certify and walk
//! as before and nothing draws. Every measure reads the finished map (`support/natural_shape.rs`). Fences, huts and
//! walks are judged on two hundred maps (`world_natural_rates.rs`).
#[path = "support/natural_shape.rs"]
mod shape;
use rh_sim::mapdata::{GameMapData, Zone};
use rh_sim::mapgen::{
    coliseum,
    geography::Parts,
    pipeline::{Phase, Pipeline},
};
use shape::SEEDS;
use std::sync::OnceLock;

/// A formation is a free-standing piece of rock of at least this many tiles; anything smaller is loose.
const BIG: usize = 18;

/// The maps of the eight sweep seeds, made once.
fn world(check: impl FnOnce(&[GameMapData])) {
    static MAPS: OnceLock<Vec<GameMapData>> = OnceLock::new();
    check(MAPS.get_or_init(|| {
        let fixed = coliseum::grand_layout();
        shape::sweep(&Pipeline::new(&fixed).with_natural_geography())
            .into_iter()
            .map(|(seed, m)| m.unwrap_or_else(|| panic!("seed {seed} has no certified map")))
            .collect()
    }));
}

/// The longest rock of a region, middle of the eight maps: today 5 to 10 tiles, 17 to 26 in the trial.
#[test]
fn every_region_has_a_long_formation() {
    world(|maps| {
        let mut without = 0;
        for region in 1..=5 {
            let mut longest: Vec<f64> = maps
                .iter()
                .map(|m| {
                    shape::standing(m, region)
                        .iter()
                        .map(|p| shape::length(m, p))
                        .fold(0.0, f64::max)
                })
                .collect();
            longest.sort_by(f64::total_cmp);
            without += longest.iter().filter(|&&l| l < 12.0).count();
            assert!(
                longest[maps.len() / 2] >= 14.0,
                "region {region}: longest rock by map {longest:.0?}, the middle one at least 14"
            );
        }
        assert!(
            without <= 6,
            "{without} of 40 regions have no rock 12 tiles long, at most 6"
        );
    });
}

/// Loose blocks lie where something broke. Today 42% of the free-standing rock is loose and a fifth of that is near a
/// larger piece; in the trial 10% and 85%.
#[test]
fn loose_rock_lies_beside_a_formation() {
    world(|maps| {
        let (mut loose, mut near, mut rock) = (0, 0, 0);
        for m in maps {
            for region in 1..=5 {
                let pieces = shape::standing(m, region);
                let (a, b) = shape::gathered(m, &pieces, BIG, 6);
                loose += a;
                near += b;
                rock += pieces.iter().map(Vec::len).sum::<usize>();
            }
        }
        assert!(
            near * 100 >= loose * 70 && loose * 100 <= rock * 20,
            "{near} of {loose} loose tiles within 6 of a formation (at least 70%), {loose} of {rock} tiles loose (at most \
             20%)"
        );
    });
}

/// In the three regions with one cause the rock follows it: down from the stump (Plague), along the wind (Holy), down the
/// slope (Sentenced). Chance alone puts a third within 30 degrees;
/// today 17 of 38, in the trial 79 of 81.
#[test]
fn formations_follow_their_cause() {
    world(|maps| {
        let (mut long, mut along) = (0, 0);
        for m in maps {
            for lie in shape::lies(m) {
                for p in shape::standing(m, lie.region)
                    .iter()
                    .filter(|p| p.len() >= 14 && shape::elongated(m, p))
                {
                    let (x, y) = shape::middle(m, p);
                    let cause = match lie.zone {
                        Zone::Plague => (x - lie.centre.0, y - lie.centre.1),
                        Zone::Holy => lie.wind,
                        Zone::Sentenced => lie.slope,
                        Zone::Fire | Zone::Frost => continue,
                    };
                    long += 1;
                    along += usize::from(shape::off_axis(m, p, cause) <= 30.0);
                }
            }
        }
        assert!(
            long >= 45 && along * 100 >= long * 80,
            "{along} of {long} long pieces follow their cause (at least 80% of at least 45)"
        );
    });
}

/// Guard, green today: every region keeps a clear square of plain floor for a fight. The attempts are judged by
/// `maps_come_as_often_as_before`, the walks
/// by `world_natural_rates.rs`.
#[test]
fn the_formations_certify_and_leave_room() {
    world(|maps| {
        for m in maps {
            assert!(
                m.attempt < shape::TRIES_PER_MAP,
                "seed {}: its map took {} tries, at most {}",
                m.seed,
                m.attempt + 1,
                shape::TRIES_PER_MAP
            );
            let failures = shape::certifies(m);
            assert!(failures.is_empty(), "seed {}: {failures:?}", m.seed);
            let floor = shape::floor_share(m);
            assert!(
                floor >= 82.0,
                "seed {}: {floor:.1}% floor, at least 82",
                m.seed
            );
            for region in 1..=5 {
                let clear = shape::clearest(m, region);
                assert!(
                    clear >= 11,
                    "seed {} region {region}: the largest clear square is {clear} tiles, at least 11",
                    m.seed
                );
            }
        }
    });
}

/// Guard, green today: 49 maps of 144 tries on `tmp/maps-1223b` @ 49115186e. Until 2026-12-23 the eight sweep seeds had 14
/// attempts between them, a limit of our own that chance alone broke in eleven groups of eight seeds out of twelve.
#[test]
fn maps_come_as_often_as_before() {
    let fixed = coliseum::grand_layout();
    shape::holds_the_rate(&Pipeline::new(&fixed).with_natural_geography(), 49);
}

/// Guard, green today: with and without the formations the same attempt draws the same up to the weapon crates, and the
/// landmarks, camps and crates stand where they stood.
#[test]
fn formations_draw_nothing_and_move_no_site() {
    let fixed = coliseum::grand_layout();
    let land = Pipeline::new(&fixed).with_natural_parts(Parts::land());
    let all = Pipeline::new(&fixed).with_natural_geography();
    let mut pairs = 0;
    for seed in SEEDS {
        for n in 0..2 {
            let (a, ta) = land
                .styled_attempt_with_trace(seed, n, shape::options())
                .unwrap();
            let (b, tb) = all
                .styled_attempt_with_trace(seed, n, shape::options())
                .unwrap();
            for phase in [Phase::Prefix, Phase::Styler, Phase::Crates] {
                let at = |t: &[rh_sim::mapgen::pipeline::Trace]| {
                    t.iter().find(|t| t.phase == phase).map(|t| t.continuation)
                };
                assert_eq!(at(&ta), at(&tb), "seed {seed} attempt {n} {phase:?}");
            }
            let (Some(a), Some(b)) = (a.map, b.map) else {
                continue;
            };
            pairs += 1;
            assert!(
                a.anchors == b.anchors && a.crate_spots == b.crate_spots,
                "seed {seed}: a landmark or a crate moved"
            );
            let camps = |m: &GameMapData| -> Vec<_> {
                m.camps
                    .iter()
                    .map(|c| (c.id.clone(), c.x, c.y, c.chest))
                    .collect()
            };
            assert!(camps(&a) == camps(&b), "seed {seed}: a camp moved");
        }
    }
    assert!(pairs >= 4, "only {pairs} attempts gave a map both ways");
}
