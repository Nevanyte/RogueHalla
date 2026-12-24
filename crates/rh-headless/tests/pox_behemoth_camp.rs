//! P-MOB-BEHEMOTH-1 guard: the Pox Behemoth's camp stays as hard as it was before he became a giant. The elite bench
//! (`camp_bench --elite`, tools/balance-camps/README.md) fights his camp with the reference fighter; the two numbers
//! below are what the same fights gave on `bc7b4c710`. Green before and after: it is a fence, not the red test.
#[path = "../src/elite_bench.rs"]
#[allow(dead_code)]
mod elite_bench;

use serde_json::Value;

/// Mean clear time (s) and mean share of full health lost, columns banked_6, banked_12 and banked_18.
const CLEAR_S: f64 = 28.49;
const LOST: f64 = 0.628;
const BAND: f64 = 0.15;

#[test]
fn his_camp_is_as_hard_as_it_was() {
    let args: Vec<String> = "--elite --kind poxBehemoth --weapon sword,shield,wand --fighter duelist --seeds 2 --jobs 4"
        .split(' ')
        .map(str::to_owned)
        .collect();
    let out = elite_bench::run(&args).expect("the bench runs");
    let report: Value = serde_json::from_str(&out.json).unwrap();
    let cells: Vec<&Value> = report["cells"]
        .as_array()
        .unwrap()
        .iter()
        .filter(|c| {
            matches!(
                c["column"].as_str(),
                Some("banked_6" | "banked_12" | "banked_18")
            )
        })
        .collect();
    assert_eq!(cells.len(), 90, "5 factions, 3 weapons, 2 seeds, 3 builds");
    let mean = |v: Vec<f64>| v.iter().sum::<f64>() / v.len() as f64;
    let cleared = mean(
        cells
            .iter()
            .filter(|c| c["outcome"] == "cleared")
            .map(|c| c["ticks"].as_f64().unwrap() / 20.)
            .collect(),
    );
    let lost = mean(
        cells
            .iter()
            .map(|c| c["damage_taken"].as_f64().unwrap() / c["hp_start"].as_f64().unwrap())
            .collect(),
    );
    println!("camp cleared in {cleared:.2} s, {lost:.3} of full health lost");
    assert!(
        (cleared - CLEAR_S).abs() <= CLEAR_S * BAND,
        "cleared in {cleared:.2} s, was {CLEAR_S}"
    );
    assert!(
        (lost - LOST).abs() <= LOST * BAND,
        "{lost:.3} of full health lost, was {LOST}"
    );
}
