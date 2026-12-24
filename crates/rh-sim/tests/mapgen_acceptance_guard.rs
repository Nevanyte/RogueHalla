//! P-MAP-ACCEPT-1 guard: judging a finished map in one place changes no generated map. Green before and after.
//!
//! A packet that means to change the maps makes this red. The coordinator then takes the new numbers from
//! `cargo test -p rh-sim --test mapgen_acceptance_guard -- --ignored --nocapture` in an `oracle-amend:` commit.
use rh_sim::mapdata::GameMapData;
use rh_sim::mapgen::{coliseum, pipeline};

/// Seeds 1 to `SEEDS`, and for each the first `ATTEMPTS` attempts with why they were refused.
const SEEDS: i64 = 12;
const ATTEMPTS: u64 = 3;

fn fold(h: u64, bytes: &[u8]) -> u64 {
    bytes
        .iter()
        .fold(h, |h, &b| (h ^ u64::from(b)).wrapping_mul(0x0100_0000_01b3))
}

/// FNV-1a 64 over every attempt: the map's JSON, or the refusal. The last gates' order decides which refusal is named.
fn digest(natural: bool, options: pipeline::Options) -> u64 {
    // Natural maps as the server makes them; the others as their own pins do.
    let fixed = if natural {
        coliseum::round_layout()
    } else {
        coliseum::grand_layout()
    };
    let plain = pipeline::Pipeline::new(&fixed);
    let generator = if natural {
        plain.with_natural_geography()
    } else {
        plain
    };
    let mut h = 0xcbf2_9ce4_8422_2325;
    for seed in 1..=SEEDS {
        for n in 0..ATTEMPTS {
            let (report, _) = generator
                .styled_attempt_with_trace(seed, n, options)
                .unwrap();
            let map: Option<&GameMapData> = report.map.as_ref();
            h = match map {
                Some(map) => fold(h, &serde_json::to_vec(map).unwrap()),
                None => fold(h, format!("{:?}", report.refusal).as_bytes()),
            };
        }
    }
    h
}

fn digests() -> [u64; 3] {
    let signed = pipeline::Options {
        decor: false,
        signature: true,
        ..Default::default()
    };
    std::thread::scope(|s| {
        [
            s.spawn(move || digest(true, signed)),
            s.spawn(move || digest(false, signed)),
            s.spawn(|| digest(false, pipeline::Options::default())),
        ]
        .map(|h| h.join().unwrap())
    })
}

#[test]
fn no_generated_map_and_no_refusal_changes() {
    assert_eq!(
        digests(),
        [
            14404092339505963419,
            13759579616057338115,
            17032700284416767342
        ],
        "natural maps, maps with landmarks, maps without them"
    );
}

/// Not a check: prints the numbers above.
#[test]
#[ignore = "prints the digests for a packet that changes the maps on purpose"]
fn print_the_digests() {
    println!("{:?}", digests());
}
