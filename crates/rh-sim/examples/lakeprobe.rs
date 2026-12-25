//! Every measure of docs/backlog/packets/P-MAP-LAKE-1.md for a range of seeds, made as the server's natural pool makes them.
//!
//! `cargo run --release -p rh-sim --example lakeprobe -- <first> <last> [file.csv]`: a row per seed into the file, the sums
//! on stdout.
use rh_sim::mapdata::GameMapData;
use rh_sim::mapgen::{coliseum, pipeline::Pipeline};
use std::collections::BTreeMap;
use std::fmt::Write as _;
use std::sync::{
    atomic::{AtomicI64, Ordering},
    Mutex,
};
#[path = "../tests/support/natural_lake.rs"]
mod natural_lake;
#[allow(dead_code)]
#[path = "../tests/support/natural_quests.rs"]
mod natural_quests;
#[path = "../tests/support/natural_shape.rs"]
mod natural_shape;
use natural_lake::Frost;

/// The certified attempts of one seed.
const ATTEMPTS: u64 = 16;

struct Row {
    attempts: u64,
    frost: Frost,
    refused: Vec<String>,
    spawns: usize,
    chests: usize,
    /// The longest walk round natural rock, in permille of the walk without it.
    stretch: i64,
}

fn measure(map: &GameMapData) -> Row {
    Row {
        attempts: map.attempt + 1,
        frost: Frost::read(map),
        refused: natural_quests::refusals(map),
        spawns: map.spawn_pool.len(),
        chests: map.crate_spots.len(),
        stretch: natural_shape::stretch(map).into_iter().max().unwrap_or(0),
    }
}

fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let seed = |n: usize| -> i64 {
        let word = args.get(n).expect("lakeprobe <first> <last> [file.csv]");
        word.parse().expect("a seed")
    };
    let (first, last) = (seed(0), seed(1));
    let fixed = coliseum::round_layout();
    let generator = Pipeline::new(&fixed).with_natural_geography();
    let next = AtomicI64::new(first);
    let found: Mutex<BTreeMap<i64, Option<Row>>> = Mutex::default();
    let hands = std::thread::available_parallelism().map_or(1, usize::from);
    std::thread::scope(|s| {
        for _ in 0..hands {
            s.spawn(|| loop {
                let seed = next.fetch_add(1, Ordering::Relaxed);
                if seed > last {
                    break;
                }
                let map = generator
                    .certified_styled(seed, natural_shape::options())
                    .expect("no generator error");
                let row = map.as_ref().map(measure);
                found.lock().expect("no poison").insert(seed, row);
            });
        }
    });
    let found = found.into_inner().expect("no poison");
    if let Some(path) = args.get(2) {
        std::fs::write(path, table(&found)).expect("write the rows");
    }
    print!("{}", sums(&found));
}

fn table(found: &BTreeMap<i64, Option<Row>>) -> String {
    let mut out = String::from(
        "seed,attempts,mouth_lake,dry_way,second_lake,towers,lakes,outside_ellipse,straight_shore,island,starts,ice,spawns,chests,stretch,refused\n",
    );
    for (seed, row) in found {
        let Some(r) = row else {
            let _ = writeln!(out, "{seed},lost");
            continue;
        };
        let f = &r.frost;
        let lakes: Vec<String> = f.lakes.iter().map(usize::to_string).collect();
        let _ = writeln!(
            out,
            "{seed},{},{},{},{},{},{},{:.3},{},{},{},{:.3},{},{},{},{}",
            r.attempts,
            u8::from(f.mouth_lake),
            u8::from(f.way),
            u8::from(f.second),
            f.towers,
            lakes.join(" "),
            f.bays,
            f.ruler,
            u8::from(f.island),
            f.starts,
            f.ice,
            r.spawns,
            r.chests,
            r.stretch,
            r.refused.join("; ").replace(',', ""),
        );
    }
    out
}

fn sums(found: &BTreeMap<i64, Option<Row>>) -> String {
    let maps: Vec<(i64, &Row)> = found
        .iter()
        .filter_map(|(seed, r)| Some((*seed, r.as_ref()?)))
        .collect();
    let n = maps.len().max(1);
    let share = |holds: &dyn Fn(&Row) -> bool| {
        let held = maps.iter().filter(|m| holds(m.1)).count();
        format!("{held} ({:.1}%)", 100.0 * held as f64 / n as f64)
    };
    let mean = |of: &dyn Fn(&Row) -> f64| maps.iter().map(|m| of(m.1)).sum::<f64>() / n as f64;
    let median = |of: &dyn Fn(&Row) -> f64| {
        let mut all: Vec<f64> = maps.iter().map(|m| of(m.1)).collect();
        all.sort_by(f64::total_cmp);
        all.get(all.len() / 2).copied().unwrap_or(0.0)
    };
    let both = |r: &Row| r.frost.rule() && r.frost.towers == 2;
    let size = |r: &Row| r.frost.lakes.first().map_or(0.0, |&l| l as f64);
    let mut out = String::new();
    let mut line = |name: &str, value: String| {
        let _ = writeln!(out, "{name}: {value}");
    };
    line("maps", format!("{} of {}", maps.len(), found.len()));
    line(
        "attempts a map",
        format!("{:.2}", mean(&|r| r.attempts as f64)),
    );
    let worst = maps.iter().map(|m| m.1.attempts).max().unwrap_or(ATTEMPTS);
    line("most attempts", worst.to_string());
    line("mouth lake as ruled", share(&|r| r.frost.mouth_lake));
    line("dry way", share(&|r| r.frost.way));
    line("second lake", share(&|r| r.frost.second));
    line("whole rule", share(&|r| r.frost.rule()));
    line("two watchtowers", share(&|r| r.frost.towers == 2));
    line("rule and watchtowers", share(&both));
    line("mouth lake, median tiles", format!("{:.0}", median(&size)));
    line(
        "outside its ellipse, median",
        format!("{:.3}", median(&|r| r.frost.bays)),
    );
    line(
        "longest straight shore, median",
        format!("{:.0}", median(&|r| r.frost.ruler as f64)),
    );
    line("lakes that ring dry ground", share(&|r| r.frost.island));
    line(
        "ice share, median",
        format!("{:.3}", median(&|r| r.frost.ice)),
    );
    line("nobody starts in Frost", share(&|r| r.frost.starts == 0));
    line(
        "starts in Frost a map",
        format!("{:.2}", mean(&|r| r.frost.starts as f64)),
    );
    line("spawns a map", format!("{:.2}", mean(&|r| r.spawns as f64)));
    line("chests a map", format!("{:.2}", mean(&|r| r.chests as f64)));
    line("a walk over 1080 permille", share(&|r| r.stretch > 1080));
    line("every quest accepted", share(&|r| r.refused.is_empty()));
    let mut why: BTreeMap<&str, Vec<i64>> = BTreeMap::new();
    for (seed, r) in &maps {
        for w in &r.refused {
            why.entry(w).or_default().push(*seed);
        }
    }
    for (w, seeds) in why {
        line(w, format!("{} {seeds:?}", seeds.len()));
    }
    out
}
