//! Paired maps. Measure ground proximity to real shelter separately from the placement code.
use rh_sim::{
    map::TILE_WALL,
    mapdata::{CampDef, GameMapData, WorldPt},
    mapgen::{
        certify, coliseum,
        pipeline::{Options, Pipeline},
    },
};

fn near_wall(map: &GameMapData, p: WorldPt) -> bool {
    let (x, y) = ((p.x / 32.) as usize, (p.y / 32.) as usize);
    (y.saturating_sub(3)..=(y + 3).min(159)).any(|row| {
        (x.saturating_sub(3)..=(x + 3).min(159)).any(|col| {
            let i = row * 160 + col;
            map.tiles[i] == TILE_WALL && (1..=5).contains(&map.region_grid[i])
        })
    })
}

fn distance2(a: WorldPt, b: WorldPt) -> f64 {
    let (dx, dy) = (a.x - b.x, a.y - b.y);
    dx * dx + dy * dy
}

fn nearest(c: &CampDef, p: WorldPt) -> f64 {
    c.spots
        .iter()
        .map(|s| distance2(*s, p))
        .fold(f64::INFINITY, f64::min)
}

fn compare(before: &GameMapData, after: &GameMapData) -> (usize, usize) {
    assert_eq!((after.w, after.h), (160, 160));
    let hard = certify::certify(
        after,
        &certify::Options {
            styled: true,
            zone: true,
            strict: certify::Strict::All,
        },
    )
    .unwrap();
    assert!(hard.failures.is_empty(), "{:?}", hard.failures);
    let mut normalized = after.clone();
    let mut counts = (0, 0);
    for (a, b) in before.camps.iter().zip(&mut normalized.camps) {
        assert_eq!(a.spots.len(), b.spots.len());
        if a.elite_spot >= 0 {
            assert_eq!(a, b);
            continue;
        }
        let ca = a.spots.iter().filter(|p| near_wall(before, **p)).count();
        let cb = b.spots.iter().filter(|p| near_wall(after, **p)).count();
        assert!(cb >= ca);
        counts.0 += ca;
        counts.1 += cb;
        for (i, &p) in a.spots.iter().enumerate() {
            let q = b.spots[i];
            assert_eq!(distance2(p, a.chest), distance2(q, b.chest));
            for j in 0..i {
                assert_eq!(distance2(p, a.spots[j]), distance2(q, b.spots[j]));
            }
        }
        for s in &before.spawn_pool {
            let p = WorldPt { x: s.x, y: s.y };
            assert!(nearest(b, p) >= nearest(a, p).min(320. * 320.));
        }
        b.spots.clone_from(&a.spots);
    }
    for (a, b) in before.regions.iter().zip(&mut normalized.regions) {
        for (old, new) in a.mob_camps.iter().zip(&mut b.mob_camps) {
            new.spots.clone_from(&old.spots);
        }
    }
    assert!(
        before == &normalized,
        "non-spot drift on seed {}",
        before.seed
    );
    counts
}

#[test]
fn shelter_improves_on_grand_without_moving_camps_or_changing_pack_geometry() {
    let fixed = coliseum::grand_layout();
    let base = Pipeline::new(&fixed);
    let natural = Pipeline::new(&fixed).with_sheltered_camps();
    let options = Options {
        decor: false,
        signature: true,
        ..Options::default()
    };
    let mut scores = (0, 0);
    // P-MAP-LAVA-1: seeds 1-20 at the old average gain (4 a seed, was 20 over seeds 1-5, which swung between 16 and 41
    // from five seeds to the next). Gain here: 122 at the packet's base c4d3293ea, 97 with the lava field.
    for seed in 1..=20 {
        let (a, ta) = base.styled_attempt_with_trace(seed, 0, options).unwrap();
        let (b, tb) = natural.styled_attempt_with_trace(seed, 0, options).unwrap();
        assert_eq!(ta, tb);
        assert_eq!(a.refusal, b.refusal);
        let original = a
            .map
            .unwrap_or_else(|| base.generate_styled(seed, None, options).unwrap());
        let changed = b
            .map
            .unwrap_or_else(|| natural.generate_styled(seed, None, options).unwrap());
        let repeat = natural
            .generate_styled(seed, Some(original.attempt), options)
            .unwrap();
        assert!(repeat == changed);
        let pair = compare(&original, &changed);
        scores.0 += pair.0;
        scores.1 += pair.1;
    }
    assert!(
        scores.1 >= scores.0 + 80,
        "twenty Grand maps, ordinary spots with a wall within three tiles {scores:?}"
    );
}

#[test]
fn no_opt_in_effect_on_plain_or_non_signature_maps() {
    let fixed = coliseum::fixed_layout();
    let a = Pipeline::new(&fixed);
    let b = Pipeline::new(&fixed).with_sheltered_camps();
    let o = Options::default();
    assert!(a.generate_styled(1, None, o).unwrap() == b.generate_styled(1, None, o).unwrap());
    let s = Options {
        signature: true,
        ..o
    };
    assert!(a.generate_plain(1, None, s).unwrap() == b.generate_plain(1, None, s).unwrap());
}
