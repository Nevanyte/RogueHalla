// The numbers behind the scenes of `crates/rh-policy/tests/raid_sustain.rs`: a measuring function, not a test and not part of the build. It needs that
// file's helpers, so append it to a copy of the file:
//   cat crates/rh-policy/tests/raid_sustain.rs docs/evidence/cloud-server/sustain_numbers.rs > crates/rh-policy/tests/raid_sustain_numbers.rs
//   cargo test --release -p rh-policy --test raid_sustain_numbers -- --nocapture numbers
// and remove the copy afterwards. "-0.0 s (inf to 0.0)" in the output means that nobody cleared the camp.
/// The numbers behind the three scenes above, over 40 seeds instead of 8 and 14. Prints, asserts nothing.
#[test]
fn numbers() {
    const WIDE: std::ops::RangeInclusive<u64> = 1..=40;
    println!("scene | cleared | died | clear time, mean (least to most) | lost fights left within 1 s");
    for (name, members, hp, potions, prices) in [
        ("drink: 4 creatures, full health, 3 potions, sustain off", 4, 1.0, 3, reckless()),
        ("drink: 4 creatures, full health, 3 potions, sustain on", 4, 1.0, 3, sustained(reckless())),
        ("leave: 5 creatures, 70 % health, no potion, sustain off", 5, 0.7, 0, reckless()),
        ("leave: 5 creatures, 70 % health, no potion, sustain on", 5, 0.7, 0, sustained(reckless())),
        ("clear: 5 creatures, full health, 3 potions, sustain off", 5, 1.0, 3, control()),
        ("clear: 5 creatures, full health, 3 potions, sustain on", 5, 1.0, 3, sustained(control())),
        ("clear: 4 creatures, full health, 3 potions, sustain off", 4, 1.0, 3, control()),
        ("clear: 4 creatures, full health, 3 potions, sustain on", 4, 1.0, 3, sustained(control())),
    ] {
        let rows = runs_at(members, hp, 100., potions, WIDE, prices);
        let times: Vec<f64> = rows
            .iter()
            .filter_map(|(_, r)| r.cleared)
            .map(|t| f64::from(t) / 20.)
            .collect();
        let turned: Vec<_> = rows.iter().filter(|(_, r)| r.turned.is_some()).collect();
        println!(
            "{name} | {} of 40 | {} of 40 | {:.1} s ({:.1} to {:.1}) | {} of {}",
            times.len(),
            rows.iter().filter(|(_, r)| r.died.is_some()).count(),
            times.iter().sum::<f64>() / times.len().max(1) as f64,
            times.iter().copied().fold(f64::INFINITY, f64::min),
            times.iter().copied().fold(0., f64::max),
            turned.iter().filter(|(_, r)| r.away_1s.is_some_and(|d| d >= 30.)).count(),
            turned.len(),
        );
    }
}
