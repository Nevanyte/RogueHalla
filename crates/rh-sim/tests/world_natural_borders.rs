//! P-MAP-NATURAL-2: the lie of the land in natural mode. Region borders wander, the outer wall and the cave's wall are
//! banked with rock, bog pools lie along the contours, and no two walls meet only at a corner; the maps certify and walk as before, nothing draws, and
//! maps without natural mode do not change. Every measure reads the finished map (`support/natural_shape.rs`).
#[path = "support/natural_shape.rs"]
mod shape;
use rh_sim::mapdata::{FeatureKind, GameMapData, Zone};
use rh_sim::mapgen::{
    coliseum,
    geography::Parts,
    pipeline::{Options, Phase, Pipeline},
};
use shape::{Runs, SEEDS};

fn land(check: impl FnOnce(&[GameMapData])) {
    let fixed = coliseum::grand_layout();
    let maps = shape::sweep(&Pipeline::new(&fixed).with_natural_parts(Parts::land()));
    let maps: Vec<GameMapData> = maps
        .into_iter()
        .map(|(seed, m)| m.unwrap_or_else(|| panic!("seed {seed} has no certified map")))
        .collect();
    check(&maps);
}

/// Today 46 a map (371 on the sweep), nearly all in Fire's crater rims; the trial left 16.
#[test]
fn walls_do_not_meet_only_at_a_corner() {
    land(|maps| {
        let joins: Vec<usize> = maps.iter().map(shape::corner_joins).collect();
        assert!(
            joins.iter().sum::<usize>() <= 40 && joins.iter().all(|&j| j <= 10),
            "corner-only joins by seed {joins:?}: at most 40 on the sweep and 10 on a map"
        );
    });
}

/// Today 51.8% of the border lies in straight runs of 6 or more and the longest is 57 tiles; the trial had 28.2% and
/// 32. A smooth contour with no favoured direction lies within 9.5 degrees of an axis, so in such runs, for about 21%.
#[test]
fn region_borders_wander() {
    land(|maps| {
        let mut all = Runs::default();
        let by_map: Vec<f64> = maps
            .iter()
            .map(|m| {
                let b = shape::borders(m);
                all.extend(&b);
                b.share(6)
            })
            .collect();
        assert!(
            all.share(6) <= 36.0 && by_map.iter().all(|&s| s <= 42.0) && all.longest() <= 40,
            "{:.1}% of the border in straight runs of 6 or more (at most 36), by seed {by_map:.0?} (at most 42), longest \
             {} tiles (at most 40)",
            all.share(6),
            all.longest()
        );
    });
}

/// Today the outer wall is one tile thick all round and the cave's outer wall is bare. In the trial 32% of the outer
/// wall was thicker (21% on the barest map) and the caves carried 113 tiles of bank on the sweep. The ice hall's new wall is
/// open in 30 places, with 4 to 13 tiles between two of them (P-MAP-ICEHALL-1): 37 tiles.
#[test]
fn long_walls_are_banked_unevenly() {
    land(|maps| {
        let mut thick = [0usize; 9];
        let mut ruler = 0;
        for m in maps {
            let sides = shape::outer_wall(m);
            let steps: Vec<usize> = sides.iter().flatten().copied().collect();
            for &t in &steps {
                thick[t] += 1;
            }
            let banked = steps.iter().filter(|&&t| t > 1).count() * 100 / steps.len();
            assert!(
                banked >= 12,
                "seed {}: {banked}% of the outer wall is banked, at least 12",
                m.seed
            );
            ruler += shape::ruler_wall(&sides);
        }
        let steps: usize = thick.iter().sum();
        let banked = steps - thick[1];
        assert!(
            banked * 100 >= steps * 22,
            "{banked} of {steps} steps of outer wall are banked, at least 22%"
        );
        assert!(
            thick[2] * 20 >= steps && thick[3] * 20 >= steps && thick[1] * 5 >= steps * 2,
            "thickness {thick:?}: at least 5% of the wall two thick, 5% three thick and 40% left open"
        );
        assert!(
            ruler <= 120 * maps.len(),
            "the longest stretch of even wall is {} tiles on average, at most 120 of 148",
            ruler / maps.len()
        );
        let cave: usize = maps.iter().map(shape::cave_banks).sum();
        assert!(
            cave >= 15,
            "{cave} tiles of rock against the caves' outer walls on the sweep, at least 15"
        );
    });
}

/// A bog's pools are crescents that follow the contour round the great stump, bunched, many and thin. Today 14 pools of
/// 10 tiles or more on the sweep, half of them within 30 degrees of the contour, as many as chance would leave; the
/// trial laid 33, all along it.
#[test]
fn bog_pools_follow_the_contour() {
    land(|maps| {
        let (mut pools, mut along, mut thin) = (0, 0, 0);
        for m in maps {
            let bog: Vec<bool> = (0..m.tiles.len())
                .map(|i| m.terrain[i] != 0 && shape::owner(m, i) == Some(FeatureKind::BogPool))
                .collect();
            let lie = shape::lies(m)
                .into_iter()
                .find(|l| l.zone == Zone::Plague)
                .expect("the great stump");
            for p in shape::pieces(m, &bog, false)
                .iter()
                .filter(|p| p.len() >= 10)
            {
                let (x, y) = shape::middle(m, p);
                let contour = (lie.centre.1 - y, x - lie.centre.0);
                pools += 1;
                along += usize::from(shape::off_axis(m, p, contour) <= 30.0);
                thin += usize::from(shape::elongated(m, p));
            }
        }
        assert!(
            pools >= 22 && along * 100 >= pools * 85 && thin * 100 >= pools * 85,
            "{pools} bog pools (at least 22), {along} along the contour and {thin} twice as long as wide (at least 85%)"
        );
    });
}

/// Guard, green today. The attempts are judged by `maps_come_as_often_as_before`.
#[test]
fn the_land_certifies_and_walks_as_before() {
    land(|maps| {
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
                floor >= 84.5,
                "seed {}: {floor:.1}% floor, at least 84.5",
                m.seed
            );
            // Today at most 1063 and 1004 on average; the stylers' own guard allows 1050 before the later zones build.
            let walks = shape::stretch(m);
            let mean = walks.iter().sum::<i64>() / walks.len() as i64;
            assert!(
                walks.iter().all(|&s| s <= 1080) && mean <= 1010,
                "seed {}: natural rock lengthens a spawn's walk to {:?} permille (at most 1080), {mean} on average (at \
                 most 1010)",
                m.seed,
                walks.iter().max()
            );
        }
    });
}

/// Guard, green today: 53 maps of 144 tries on `tmp/maps-1223b` @ 49115186e. Until 2026-12-23 the eight sweep seeds had 14
/// attempts between them, a limit of our own that chance alone breaks.
#[test]
fn maps_come_as_often_as_before() {
    let fixed = coliseum::grand_layout();
    shape::holds_the_rate(&Pipeline::new(&fixed).with_natural_parts(Parts::land()), 53);
}

/// Guard, green today: on the same attempt the prefix leaves the main stream where it was and the landmarks, camps and
/// chests stand where they stood; the same call gives the same map.
#[test]
fn natural_land_draws_nothing_and_moves_no_site() {
    let fixed = coliseum::grand_layout();
    let plain = Pipeline::new(&fixed);
    let natural = Pipeline::new(&fixed).with_natural_parts(Parts::land());
    let mut pairs = 0;
    for seed in SEEDS {
        for n in 0..2 {
            let (a, ta) = plain
                .styled_attempt_with_trace(seed, n, shape::options())
                .unwrap();
            let (b, tb) = natural
                .styled_attempt_with_trace(seed, n, shape::options())
                .unwrap();
            for phase in [Phase::Prefix, Phase::Landmarks] {
                let at = |t: &[rh_sim::mapgen::pipeline::Trace]| {
                    t.iter().find(|t| t.phase == phase).map(|t| t.continuation)
                };
                assert_eq!(at(&ta), at(&tb), "seed {seed} attempt {n} {phase:?}");
            }
            let (Some(a), Some(b)) = (a.map, b.map) else {
                continue;
            };
            pairs += 1;
            assert!(a.anchors == b.anchors, "seed {seed}: a landmark moved");
            let camps = |m: &GameMapData| -> Vec<_> {
                m.camps
                    .iter()
                    .map(|c| (c.id.clone(), c.x, c.y, c.chest, c.elite_spot))
                    .collect()
            };
            assert!(camps(&a) == camps(&b), "seed {seed}: a camp moved");
            assert!(
                natural
                    .styled_attempt(seed, n, shape::options())
                    .unwrap()
                    .as_ref()
                    == Some(&b)
            );
        }
    }
    assert!(pairs >= 4, "only {pairs} attempts gave a map both ways");
}

/// FNV-1a 64 of the maps' JSON.
fn digest(maps: &[GameMapData]) -> u64 {
    maps.iter()
        .flat_map(|m| serde_json::to_vec(m).expect("map JSON"))
        .fold(0xcbf2_9ce4_8422_2325, |h, b| {
            (h ^ u64::from(b)).wrapping_mul(0x0100_0000_01b3)
        })
}

/// Guard, green today: natural mode is the only door to all of this.
#[test]
fn maps_without_natural_mode_do_not_change() {
    let fixed = coliseum::grand_layout();
    let plain = Pipeline::new(&fixed);
    let make = |o: Options| -> Vec<GameMapData> {
        (1..=3)
            .map(|s| plain.generate_styled(s, None, o).unwrap())
            .collect()
    };
    let signed = digest(&make(shape::options()));
    let unsigned = digest(&make(Options::default()));
    assert_eq!(
        (signed, unsigned),
        // The first moved with P-MAP-LAVA-3 (the volcano's new plan and its yard), the second never.
        (15_556_203_960_352_541_346, 12_489_142_627_374_640_161),
        "the Grand maps of seeds 1 to 3 (signed and decor-free, then the defaults)"
    );
}
