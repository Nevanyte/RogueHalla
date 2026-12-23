//! P-MAP-ATLAS-1 review note: a server process plays one match, so its first draw is often its only one.
use super::atlas::Deck;

/// SplitMix64.
fn entropy(seed: u64) -> Box<dyn FnMut() -> u64 + Send> {
    let mut state = seed;
    Box::new(move || {
        state = state.wrapping_add(0x9e37_79b9_7f4a_7c15);
        let mut z = state;
        z = (z ^ (z >> 30)).wrapping_mul(0xbf58_476d_1ce4_e5b9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94d0_49bb_1331_11eb);
        z ^ (z >> 31)
    })
}

#[test]
fn every_map_can_come_first_and_about_as_often() {
    for len in [2usize, 6, 50] {
        let each = 2_000;
        let mut first = vec![0usize; len];
        for k in 0..len * each {
            // Far apart, so the streams of neighbouring decks do not overlap.
            first[Deck::new(len, entropy((k as u64) << 32)).draw()] += 1;
        }
        let fair = each * 85 / 100..=each * 115 / 100;
        assert!(
            first.iter().all(|n| fair.contains(n)),
            "len {len}: {first:?}"
        );
    }
}

#[test]
fn a_reshuffle_never_repeats_the_map_just_served() {
    for len in [2usize, 6, 50] {
        for k in 0..500u64 {
            let mut deck = Deck::new(len, entropy(k << 32));
            let drawn: Vec<_> = (0..len * 4).map(|_| deck.draw()).collect();
            assert!(drawn.windows(2).all(|w| w[0] != w[1]), "len {len} deck {k}");
        }
    }
}
