#![allow(clippy::all, clippy::disallowed_types)]
// lakeprobe LO HI [mode letters: s signature only, f fixed layout, p no pools, b no borders]  -> CSV on stdout
use rh_sim::mapdata::{FeatureKind as K, GameMapData, Zone};
use rh_sim::mapgen::landmarks::signature::frame::LandmarkFrame;
use rh_sim::mapgen::style_rime::*;
use rh_sim::mapgen::{attempt, coliseum, geography::Parts, pipeline::*};
use std::collections::BTreeMap;
use std::sync::{
    atomic::{AtomicI64, Ordering},
    Mutex,
};
#[path = "../tests/support/natural_lake.rs"]
mod natural_lake;
fn frame(
    fixed: &coliseum::FixedLayout,
    m: &GameMapData,
    seed: i64,
    n: u64,
) -> (LandmarkFrame, usize) {
    let c = attempt::AttemptContext::new(fixed);
    let p = attempt::begin_attempt_signature(&c, seed, n, true)
        .unwrap()
        .unwrap();
    let anchor = m
        .anchors
        .iter()
        .find(|a| a.zone == Zone::Frost)
        .unwrap()
        .clone();
    (
        LandmarkFrame {
            anchor,
            landing: None,
            marks: vec![],
            features: vec![],
            cells: vec![],
        },
        p.state.fans.len(),
    )
}
fn bodies(m: &GameMapData) -> Vec<Vec<usize>> {
    let w = m.w as usize;
    let cave = m.features.iter().position(|f| f.kind == K::Cave).unwrap() + 1;
    let ice: Vec<bool> = (0..m.tiles.len())
        .map(|i| {
            m.tiles[i] == 0
                && m.terrain[i] == 6
                && m.region_grid[i] == Zone::Frost.code()
                && m.feature_grid[i] as usize != cave
        })
        .collect();
    let mut seen = vec![false; ice.len()];
    let mut out = vec![];
    for s in 0..ice.len() {
        if !ice[s] || seen[s] {
            continue;
        }
        seen[s] = true;
        let mut b = vec![s];
        let mut h = 0;
        while h < b.len() {
            let i = b[h];
            h += 1;
            for j in [i - 1, i + 1, i - w, i + w] {
                if ice[j] && !seen[j] {
                    seen[j] = true;
                    b.push(j);
                }
            }
        }
        out.push(b);
    }
    out.sort_by_key(|b| std::cmp::Reverse(b.len()));
    out
}
/// Watchtowers with a Frost tile in their box that the arena's centre reaches.
fn towers(m: &GameMapData) -> usize {
    let w = m.w as usize;
    let c = (m.coliseum.centre.y / 32.0) as usize * w + (m.coliseum.centre.x / 32.0) as usize;
    let c = (0..m.tiles.len())
        .filter(|&i| m.tiles[i] == 0)
        .min_by_key(|&i| (i % w).abs_diff(c % w) + (i / w).abs_diff(c / w))
        .unwrap();
    let mut seen = vec![false; m.tiles.len()];
    seen[c] = true;
    let mut q = vec![c];
    while let Some(i) = q.pop() {
        for j in [i - 1, i + 1, i - w, i + w] {
            if m.tiles[j] == 0 && !seen[j] {
                seen[j] = true;
                q.push(j);
            }
        }
    }
    m.features
        .iter()
        .filter(|f| {
            f.zone == Zone::Frost
                && f.variant == "watchtower"
                && (f.bbox.y..f.bbox.y + f.bbox.h as i32).any(|y| {
                    (f.bbox.x..f.bbox.x + f.bbox.w as i32).any(|x| {
                        let i = y as usize * w + x as usize;
                        seen[i] && m.region_grid[i] == Zone::Frost.code()
                    })
                })
        })
        .count()
}
fn rocks(m: &GameMapData) -> usize {
    m.features
        .iter()
        .filter(|f| matches!(f.kind, K::Spire | K::Headland))
        .count()
}
fn main() {
    let a: Vec<String> = std::env::args().collect();
    let (lo, hi): (i64, i64) = (a[1].parse().unwrap(), a[2].parse().unwrap());
    let mode = a.get(3).map_or("n", |s| s.as_str()).to_string();
    let o = Options {
        decor: false,
        signature: true,
        ..Options::default()
    };
    let next = AtomicI64::new(lo);
    let rows: Mutex<BTreeMap<i64, String>> = Mutex::default();
    let refuse: Mutex<BTreeMap<String, usize>> = Mutex::default();
    std::thread::scope(|s| {
        for _ in 0..4 {
            s.spawn(|| {
        let fixed = if mode.contains('f') { coliseum::fixed_layout() } else { coliseum::grand_layout() };
        let g = Pipeline::new(&fixed);
        let mut parts = Parts::all();
        if mode.contains('p') { parts.pools = false; }
        if mode.contains('b') { parts.borders = false; }
        let g = if mode.contains('s') { g } else { g.with_natural_parts(parts) };
        loop {
            let seed = next.fetch_add(1, Ordering::Relaxed);
            if seed > hi { break; }
            let mut row = format!("{seed},,0");
            for n in 0..16 {
                let (r, _) = g.styled_attempt_with_trace(seed, n, o).unwrap();
                let mut t: Vec<(&str, i64)> = vec![];
                let Some(m) = r.map else {
                    *refuse.lock().unwrap().entry(format!("{:?}", r.refusal.unwrap()).chars().take(70).filter(|c| !c.is_ascii_digit()).collect()).or_insert(0) += 1;
                    continue;
                };
                if let Ok(dir) = std::env::var("DUMP") {
                    let w = m.w as usize;
                    let line = |v: &dyn Fn(usize) -> String| (0..m.tiles.len()).map(|i| v(i)).collect::<Vec<_>>().join(" ");
                    let kind = |i: usize| (m.feature_grid[i] as usize).checked_sub(1).map_or(0, |k| match m.features[k].kind { K::Cave => 1, K::Spire | K::Headland => 2, K::Landmark => 3, K::Mere => 4, _ => 5 });
                    let mut t = [line(&|i| m.tiles[i].to_string()), line(&|i| m.terrain[i].to_string()), line(&|i| m.region_grid[i].to_string()), line(&|i| kind(i).to_string())].join("\n");
                    let pt = |x: f64, y: f64| format!("{} ", (y / 32.0) as usize * w + (x / 32.0) as usize);
                    t += "\n"; t += &m.camps.iter().map(|c| pt(c.x, c.y)).collect::<String>();
                    t += "\n"; t += &m.spawn_pool.iter().map(|c| pt(c.x, c.y)).collect::<String>();
                    t += "\n"; t += &m.features.iter().filter(|f| f.variant == "watchtower").map(|f| format!("{},{},{},{} ", f.bbox.x, f.bbox.y, f.bbox.w, f.bbox.h)).collect::<String>();
                    t += "\n"; t += &m.anchors.iter().filter(|a| a.zone == Zone::Frost).flat_map(|a| &a.entrance).map(|p| format!("{} ", p.y as usize * w + p.x as usize)).collect::<String>();
                    std::fs::write(format!("{dir}/{seed}.txt"), t).unwrap();
                }
                let (f, fans) = frame(&fixed, &m, seed, n);
                let b = bodies(&m);
                let mouth: Vec<(i32,i32)> = f.anchor.entrance.iter().map(|p| (p.x, p.y)).collect();
                let w = m.w as i32;
                let gap = b.first().map_or(99, |b| b.iter().flat_map(|&i| mouth.iter().map(move |q| ((i as i32 % w) - q.0).abs().max((i as i32 / w - q.1).abs()))).min().unwrap() - 1);
                let sz: Vec<String> = b.iter().skip(1).map(|b| b.len().to_string()).collect();
                let (x, y, z) = (mouth_lake_holds(&m, &f), dry_way_holds(&m, &f), second_lake_holds(&m, &f));
                let (mut sx, mut sy) = (0.0, 0.0);
                let l = b.first().cloned().unwrap_or_default();
                for &i in &l { sx += (i as i32 % w) as f64; sy += (i as i32 / w) as f64; }
                let nn = l.len().max(1) as f64;
                let mx = mouth.iter().map(|p| p.0 as f64).sum::<f64>() / mouth.len() as f64;
                let my = mouth.iter().map(|p| p.1 as f64).sum::<f64>() / mouth.len() as f64;
                let c = ((m.coliseum.centre.x / 32.0).floor(), (m.coliseum.centre.y / 32.0).floor());
                let d = ((c.0 - mx).powi(2) + (c.1 - my).powi(2)).sqrt();
                let off = ((sx / nn - mx) * (c.1 - my) - (sy / nn - my) * (c.0 - mx)) / d;
                let nf = natural_lake::Frost::read(&m);
                assert_eq!(nf.towers, towers(&m)); assert_eq!(nf.rule(), x && y && z);
                t.push(("bays", (nf.bays * 1000.0) as i64)); t.push(("ruler", nf.ruler as i64)); t.push(("island", nf.island as i64));
                row = format!("{seed},{n},1,{},{gap},{off:.1},{},{},{},{},{},{},{},{},{},{},{},{fans},{},{}", l.len(), sz.join("/"),
                    x as u8, y as u8, z as u8, (x && y && z) as u8, towers(&m), rocks(&m), m.spawn_pool.iter().filter(|p| m.region_grid[(p.y / 32.0) as usize * w as usize + (p.x / 32.0) as usize] == Zone::Frost.code()).count(), m.spawn_pool.len(), m.crate_spots.len(), m.camps.len(), d as i32, t.iter().map(|(k, v)| format!("{k}={v}")).collect::<Vec<_>>().join(" "));
                break;
            }
            rows.lock().unwrap().insert(seed, row);
        }
    });
        }
    });
    println!("seed,attempt,ok,lake,gap,off,others,mouth,way,second,whole,towers,rocks,frostspawns,spawns,chests,camps,fans,reach,trace");
    for r in rows.into_inner().unwrap().values() {
        println!("{r}");
    }
    eprintln!("refused {:?}", refuse.into_inner().unwrap());
}
