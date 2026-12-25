//! Compare signed maps at the same attempt. Region identity never comes from a zone slot.
use rh_sim::{
    map::{TILE_FLOOR, TILE_WALL},
    mapgen::{
        certify, coliseum,
        geography::{formation, weights, Parts},
        pipeline::{Options, Pipeline},
    },
};

#[test]
fn every_pair_has_its_own_geology_and_a_gradual_normalized_contact() {
    let mut kinds = Vec::new();
    for a in 1..=5 {
        assert!(formation(a, a).is_none());
        for b in (a + 1)..=5 {
            let kind = formation(a, b).unwrap();
            assert_eq!(formation(b, a), Some(kind));
            assert!(!kinds.contains(&kind));
            kinds.push(kind);
        }
    }
    assert_eq!(kinds.len(), 10);
    assert!(formation(0, 2).is_none() && formation(4, 6).is_none());
    let mut grid = vec![1; 160 * 160];
    for row in grid.chunks_mut(160) {
        row[80..].fill(2);
    }
    let mut last = 0u8;
    for x in 68..92 {
        let [a, b, c, d, e] = weights(&grid, x, 80).unwrap();
        assert_eq!(u16::from(a) + u16::from(b), 255);
        assert_eq!([c, d, e], [0; 3]);
        assert!(b >= last && b - last <= 60);
        assert_eq!(a, weights(&grid, 159 - x, 80).unwrap()[1]);
        last = b;
    }
    assert_eq!(last, 255);
    assert_eq!(weights(&grid, 0, 0), Some([255, 0, 0, 0, 0]));
    grid[80 * 160 + 80] = 6;
    assert!(weights(&grid, 80, 80).is_none());
    assert!(weights(&grid, 160, 0).is_none());
    assert!(weights(&grid, 0, usize::MAX).is_none());
    assert!(weights(&grid[1..], 80, 80).is_none());
}

#[test]
fn compact_outcrops_do_not_replace_landmarks_or_close_borders() {
    let fixed = coliseum::grand_layout();
    // The same land without its outcrops: borders, banks, pools and corners have their own oracle
    // (`world_natural_borders.rs`).
    let base = Pipeline::new(&fixed).with_natural_parts(Parts {
        outcrops: false,
        ..Parts::land()
    });
    let natural = Pipeline::new(&fixed).with_natural_parts(Parts::land());
    let options = Options {
        decor: false,
        signature: true,
        ..Options::default()
    };
    let mut pairs = 0;
    let mut touched = [0; 5];
    let mut maps_with_outcrops = 0;
    for seed in 1..=8 {
        let m = natural.generate_styled(seed, None, options).unwrap();
        assert_eq!(
            (m.w, m.h, m.camps.len(), m.anchors.len()),
            (160, 160, 50, 5)
        );
        let hard = certify::certify(
            &m,
            &certify::Options {
                styled: true,
                zone: true,
                strict: certify::Strict::All,
            },
        )
        .unwrap();
        assert!(hard.failures.is_empty(), "{seed} {:?}", hard.failures);
        assert!(
            natural
                .generate_styled(seed, Some(m.attempt), options)
                .unwrap()
                == m
        );
        let Ok(a) = base.generate_styled(seed, Some(m.attempt), options) else {
            continue;
        };
        pairs += 1;
        assert_eq!(a.anchors, m.anchors);
        assert_eq!(a.buildings, m.buildings);
        let mut extra = 0;
        for (t, &tile) in m.tiles.iter().enumerate() {
            if tile != TILE_WALL || a.tiles[t] != TILE_FLOOR {
                continue;
            }
            let region = m.region_grid[t];
            assert!((1..=5).contains(&region));
            assert_ne!(m.feature_grid[t], 0);
            for n in [t - 1, t + 1, t - 160, t + 160] {
                assert_eq!(region, m.region_grid[n], "seed {seed} crosses seam at {t}");
            }
            touched[usize::from(region) - 1] += 1;
            extra += 1;
        }
        assert!(extra <= 100, "seed {seed} adds {extra} tiles");
        maps_with_outcrops += usize::from(extra >= 6);
    }
    assert!(
        pairs >= 5 && maps_with_outcrops >= 5 && !touched.contains(&0),
        "matched {pairs}, with outcrops {maps_with_outcrops}, new walls {touched:?}"
    );
}

#[test]
fn unsigned_and_plain_paths_still_match() {
    let fixed = coliseum::fixed_layout();
    let base = Pipeline::new(&fixed);
    let natural = Pipeline::new(&fixed).with_natural_geography();
    let o = Options::default();
    assert!(
        natural.generate_styled(2, None, o).unwrap() == base.generate_styled(2, None, o).unwrap()
    );
    let o = Options {
        signature: true,
        ..o
    };
    assert!(
        natural.generate_plain(2, None, o).unwrap() == base.generate_plain(2, None, o).unwrap()
    );
    assert!(
        natural.generate_styled(2, None, o).unwrap() == base.generate_styled(2, None, o).unwrap()
    );
}
