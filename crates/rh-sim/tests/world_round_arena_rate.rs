//! P-MAP-COLISEUM-2: the round arena takes two more tiles on each side; maps must still come out as readily as before.
//! Release only: `cargo test --release -p rh-sim --test world_round_arena_rate`.
use rh_sim::mapgen::{coliseum, pipeline};
use std::sync::atomic::{AtomicU64, Ordering};

const SEEDS: u64 = 900;
/// A seed without a map counts as the 16 attempts it used.
const ATTEMPTS: u64 = 16;

/// Attempts the seeds took and how many gave no map, worked on side by side.
fn sweep(layout: &coliseum::FixedLayout) -> (u64, u64) {
    let options = pipeline::Options {
        decor: false,
        signature: true,
        ..pipeline::Options::default()
    };
    let generator = pipeline::Pipeline::new(layout).with_natural_geography();
    let (next, attempts, none) = (AtomicU64::new(1), AtomicU64::new(0), AtomicU64::new(0));
    let workers = std::thread::available_parallelism().map_or(4, |n| n.get().min(8));
    std::thread::scope(|scope| {
        for _ in 0..workers {
            scope.spawn(|| loop {
                let seed = next.fetch_add(1, Ordering::Relaxed);
                if seed > SEEDS {
                    break;
                }
                let map = generator
                    .certified_styled(seed as i64, options)
                    .expect("the generator runs");
                if map.is_none() {
                    none.fetch_add(1, Ordering::Relaxed);
                }
                attempts.fetch_add(map.map_or(ATTEMPTS, |m| m.attempt + 1), Ordering::Relaxed);
            });
        }
    });
    (attempts.into_inner(), none.into_inner())
}

/// Both arenas on the same seeds and the same generator, so other changes to the land move both. The larger arena may take
/// up to 12 percent more attempts: the plan by itself took 9 (3066 against 2808), and one standard error of such a
/// comparison on 900 seeds is about 4. Maps are made ahead and saved, so nobody waits for the difference (coordinator,
/// 2026-12-23; the first draft asked for 4).
#[test]
#[cfg_attr(debug_assertions, ignore = "1800 maps: release only")]
fn maps_come_out_as_readily_as_round_the_older_arena() {
    let round = coliseum::round_layout();
    assert_eq!(round.co_rect.w, 40, "no round arena");
    let (now, none) = sweep(&round);
    let (before, none_before) = sweep(&coliseum::grand_layout());
    println!("round {now} attempts, {none} without a map; older {before}, {none_before}");
    assert!(
        now * 100 <= before * 112,
        "{SEEDS} seeds took {now} attempts and {none} gave no map; round the older arena {before} and {none_before}"
    );
}
