//! Every hero build against every build of the other heroes, at equal farm: the check that each stays playable. Both
//! fighters use the same scripted hands (close in, keep swinging, a ranged seat steps away from a melee one between shots,
//! the Wish when it is worth it), so the numbers compare builds, not players. Needs `--features elite-bench`.
//!
//! hero_duel [--stacks 94,201] [--jobs 4] [--marks N] [--set name=value,...]
use rh_policy::bots::build_route::FarmStat;
use rh_policy::bots::raid::style::{Style, STYLES};
use rh_sim::abilities::Slot;
use rh_sim::mob_catalog::MobTypeId as M;
use rh_sim::trusted_build::{apply, TrustedBuild};
use rh_sim::{
    validate, Arena, ArenaMode, Event, FactionId, Placement, RawCommand, Secrets, Sim, SimConfig,
    TileMap, Vec2, WeaponId,
};
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, Mutex};

fn mob_of(stat: FarmStat) -> M {
    match stat {
        FarmStat::Ad => M::Pardoner,
        FarmStat::Ap => M::FlameCaller,
        FarmStat::Armor => M::Bailiff,
        FarmStat::Shield => M::ChainWarden,
        FarmStat::MaxHp => M::MagmaBrute,
        FarmStat::AttackSpeed => M::PlagueRat,
        FarmStat::MoveSpeed => M::Bloatfly,
        FarmStat::Lifesteal => M::RotMonk,
        FarmStat::Damage => M::EmberImp,
    }
}

/// `total` stacks spread by the build's own weights, as a raid that farmed for it would hold them.
fn kit(style: &Style, total: u64) -> TrustedBuild {
    let sum: f64 = style.weights.iter().map(|(_, w)| w).sum();
    let mut stacks: Vec<(M, u64)> = style
        .weights
        .iter()
        .map(|(s, w)| (mob_of(*s), (total as f64 * w / sum).floor() as u64))
        .collect();
    let spent: u64 = stacks.iter().map(|(_, n)| n).sum();
    stacks[0].1 += total - spent;
    TrustedBuild {
        stacks,
        ..Default::default()
    }
}

#[derive(Clone, Copy)]
struct Seat {
    hero: FactionId,
    style: &'static Style,
    stacks: u64,
    marks: u8,
}

fn ranged(w: WeaponId) -> (f64, bool) {
    match rh_sim::content::weapon(w).shape {
        rh_sim::content::Shape::Arc { reach, .. } => (reach, false),
        rh_sim::content::Shape::Projectile { range, .. } => (range * 0.95, true),
    }
}

/// Signed for `a`: the health share it wins with, or minus the one it loses to; and the seconds.
fn duel(arena: &Arc<Arena>, a: Seat, b: Seat, gap: f64, phase: u32, swap: bool) -> (f64, f64) {
    let sides = if swap { [b, a] } else { [a, b] };
    let me = usize::from(swap);
    let cfg = SimConfig {
        lifecycle: ArenaMode::Off,
        mob_mode: rh_sim::mob_runtime::MobMode::Off,
        quests: false,
        consumables: false,
        initial_loot: false,
        wish_lock_ms: 0.,
        tick_ms: 25,
        ..SimConfig::live_content()
    };
    let seats: Vec<Placement> = (0..2)
        .map(|i| Placement {
            profile: format!("f{i}"),
            faction: sides[i].hero,
            bot: false,
            at: Vec2::new(1500. + gap * i as f64, 800.),
            hp: None,
            weapon0: Some(sides[i].style.weapon),
            weapon1: None,
        })
        .collect();
    let mut sim = Sim::reset_active(
        cfg,
        arena.clone(),
        Secrets::from_seed(11 + u64::from(phase)),
        &seats,
    );
    let ids = [sim.players()[0].id, sim.players()[1].id];
    for i in 0..2 {
        apply(&mut sim, ids[i], &kit(sides[i].style, sides[i].stacks)).expect("kit");
    }
    // What only a raid gives: Sentenced's marks, and one body for each Plague (his zombie).
    let mut cp = serde_json::to_value(&sim).expect("checkpoint");
    let mut bodies = Vec::new();
    for i in 0..2 {
        if sides[i].marks > 0 && sides[i].hero == FactionId::Sentenced {
            cp["world"]["players"][i]["credit"]["sentence"] = sides[i].marks.into();
        }
        if sides[i].hero == FactionId::Plague {
            let at = sim.players()[i].pos();
            bodies.push(serde_json::json!({"player": ids[1 - i], "x": at.x, "y": at.y, "owner_hatched": true}));
        }
    }
    cp["world"]["plague_corpses"] = serde_json::Value::Array(bodies);
    let mut sim = Sim::restore(cp).expect("restore");
    let mut ev = Vec::new();
    for step in 0..90_000 / 25u32 {
        for i in 0..2 {
            if (i == 1 && step < phase) || (step + i as u32) % 6 != 0 {
                continue;
            }
            let (p, e) = (&sim.players()[i], &sim.players()[1 - i]);
            let (at, foe) = (p.pos(), e.pos());
            let a = rh_sim::math::atan2(foe.y - at.y, foe.x - at.x);
            let d = rh_sim::math::hypot(foe.y - at.y, foe.x - at.x);
            let (range, shoots) = ranged(sides[i].style.weapon);
            let hurt = p.vitals.hp <= 0.45 * p.vitals.max_hp;
            let wish = p.stocks.wish_ready_at <= sim.server_time()
                && match p.faction() {
                    FactionId::Holy => hurt,
                    // A blink or a hiding swarm does nothing for a duel to the death.
                    FactionId::Fire | FactionId::Plague => false,
                    _ => d < 380.,
                };
            let mut out = vec![if d <= range {
                RawCommand::Attack { a, t: None }
            } else {
                RawCommand::Release { a, t: None }
            }];
            let stop = range * if shoots { 0.9 } else { 0.6 };
            let foe_melee = !ranged(sides[1 - i].style.weapon).1;
            out.push(if d > stop {
                RawCommand::Move {
                    x: foe.x,
                    y: foe.y,
                    seq: None,
                }
            } else if shoots
                && foe_melee
                && d < range * 0.5
                && p.weapon.ready_at > sim.server_time()
            {
                RawCommand::Move {
                    x: (at.x - rh_sim::math::cos(a) * 160.).clamp(80., 3690.),
                    y: at.y,
                    seq: None,
                }
            } else {
                RawCommand::Stop { seq: None }
            });
            if wish {
                out.push(RawCommand::Cast {
                    slot: Slot::Wish,
                    x: foe.x,
                    y: foe.y,
                    id: Some(ids[1 - i]),
                    t: None,
                    seq: None,
                });
            }
            for c in out {
                let _ = sim.submit(ids[i], validate(c).expect("a valid order"));
            }
        }
        ev.clear();
        sim.step_into(&mut ev);
        let dead = |i: usize| {
            ev.iter()
                .any(|e| matches!(e, Event::Death { id, .. } if *id == ids[i]))
        };
        let (mine, theirs) = (dead(me), dead(1 - me));
        if !(mine || theirs) {
            continue;
        }
        let share = |i: usize| {
            let v = &sim.players()[i].vitals;
            (v.hp / v.max_hp).max(1e-3)
        };
        let t = f64::from(step) * 0.025;
        return (
            match (mine, theirs) {
                (true, true) => 0.,
                (false, _) => share(me),
                _ => -share(1 - me),
            },
            t,
        );
    }
    let share = |i: usize| sim.players()[i].vitals.hp / sim.players()[i].vitals.max_hp;
    ((share(me) - share(1 - me)) * 0.5, 90.)
}

fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let value = |n: &str| {
        args.iter()
            .position(|a| a == n)
            .and_then(|i| args.get(i + 1).cloned())
    };
    if let Some(changes) = value("--set") {
        rh_sim::kits::trial::play(&changes).expect("--set");
    }
    let budgets: Vec<u64> = value("--stacks")
        .unwrap_or_else(|| "94,201".into())
        .split(',')
        .map(|v| v.parse().expect("--stacks"))
        .collect();
    let jobs: usize = value("--jobs").map_or(4, |v| v.parse().expect("--jobs"));
    let marks: u8 = value("--marks").map_or(0, |v| v.parse().expect("--marks"));
    let rows = vec![".".repeat(118); 52];
    let arena = Arc::new(Arena {
        map: TileMap::from_rows(&rows.iter().map(String::as_str).collect::<Vec<_>>()).expect("map"),
        spawns: vec![Vec2::new(320., 320.); 8],
    });
    let all: Vec<(FactionId, &'static Style)> = FactionId::ALL
        .into_iter()
        .flat_map(|f| STYLES[f as usize].iter().map(move |s| (f, s)))
        .collect();
    let mut cells = Vec::new();
    for &b in &budgets {
        for (i, x) in all.iter().enumerate() {
            for (j, y) in all.iter().enumerate() {
                if x.0 != y.0 {
                    cells.push((b, i, j));
                }
            }
        }
    }
    let next = AtomicUsize::new(0);
    let done = Mutex::new(vec![(0., 0., 0.); cells.len()]);
    std::thread::scope(|s| {
        for _ in 0..jobs {
            s.spawn(|| loop {
                let n = next.fetch_add(1, Ordering::Relaxed);
                let Some(&(b, i, j)) = cells.get(n) else {
                    break;
                };
                let seat = |k: usize| Seat {
                    hero: all[k].0,
                    style: all[k].1,
                    stacks: b,
                    marks,
                };
                let (mut win, mut margin, mut secs) = (0., 0., 0.);
                let runs = [
                    (40., 0, false),
                    (40., 7, true),
                    (500., 3, false),
                    (500., 11, true),
                ];
                for (gap, phase, swap) in runs {
                    let (m, t) = duel(&arena, seat(i), seat(j), gap, phase, swap);
                    win += if m > 0. {
                        0.25
                    } else if m == 0. {
                        0.125
                    } else {
                        0.
                    };
                    margin += m / 4.;
                    secs += t / 4.;
                }
                done.lock().unwrap()[n] = (win, margin, secs);
            });
        }
    });
    let done = done.into_inner().unwrap();
    for &b in &budgets {
        println!(
            "stacks {b}, Sentenced marks {marks}: win% (health lead) against each hero's builds"
        );
        for (i, x) in all.iter().enumerate() {
            print!("{:18}", x.1.id);
            let (mut w, mut m, mut t, mut n) = (0., 0., 0., 0.);
            for f in FactionId::ALL {
                let c: Vec<_> = cells
                    .iter()
                    .zip(&done)
                    .filter(|((cb, ci, cj), _)| *cb == b && *ci == i && all[*cj].0 == f)
                    .map(|(_, r)| *r)
                    .collect();
                if c.is_empty() {
                    print!(" {:>14}", "-");
                    continue;
                }
                let k = c.len() as f64;
                let (cw, cm) = (
                    c.iter().map(|r| r.0).sum::<f64>() / k,
                    c.iter().map(|r| r.1).sum::<f64>() / k,
                );
                print!(" {:>4.0}%({:+4.0}){:>3}", cw * 100., cm * 100., "");
                w += cw;
                m += cm;
                t += c.iter().map(|r| r.2).sum::<f64>() / k;
                n += 1.;
            }
            println!(
                " | all {:3.0}% ({:+3.0}) {:4.1}s",
                w / n * 100.,
                m / n * 100.,
                t / n
            );
        }
    }
}
