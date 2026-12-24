//! Measurement of Fire's charged leap in fights that start charged: what `camp_bench` and `balance_lab` cannot show.
//! It changes no rule. Live pace (`SimConfig::live_content()`), 20 steps a second, commands only.
//!
//! `leap_lab camps|duels --seeds A..B [--factions fire,holy] [--jobs N]`: one CSV row per fight on stdout.
//! Every fighter first stands still for 21 s, so that a Fire player's burst is armed (it needs 20 s without combat);
//! then the fight starts and its clock runs. Copy to `crates/rh-headless/examples/` to build (see README.md).
#[allow(dead_code)]
#[path = "../src/elite_bench/duelist.rs"]
mod duelist;
#[allow(dead_code)]
#[path = "../src/elite_bench.rs"]
mod elite_bench;

use rh_headless::{load_arena, Env};
use rh_policy::bots::{HumanBot, PersonaId, TierId};
use rh_policy::scripted::Brawler;
use rh_policy::{MatchStart, Policy, PolicySpec, Seat, POLICY_CONTRACT_VERSION};
use rh_sim::content::{weapon, Shape};
use rh_sim::events::Event;
use rh_sim::mob_catalog::{elites_of, normal_types_of, MobTypeId};
use rh_sim::observe::Observation;
use rh_sim::trusted_build::{apply, TrustedBuild};
use rh_sim::{
    Arena, ArenaMode, FactionId, Placement, PlayerId, PublicCommand, Secrets, SightCache, Sim,
    SimConfig, Vec2, WeaponId, OBSERVATION_VERSION,
};
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::{Arc, Mutex};

const MAP: &str = concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../rh-sim/src/mapdata/fixtures/seed1.map.json"
);
const HOLD: u32 = 420;
const LIMIT: u32 = 1800;
const WEAPONS: [WeaponId; 2] = [WeaponId::Axe, WeaponId::Sword];

fn config() -> SimConfig {
    SimConfig {
        lifecycle: ArenaMode::Off,
        regen: false,
        quests: false,
        consumables: false,
        min_players: 1,
        lobby_seconds: 5.,
        fill_seconds: 3.,
        ..SimConfig::live_content()
    }
}

/// Adds a stop to every attack. A walk order outlives the attack, so without it two scripted fighters jog through each
/// other for the whole fight; with it they stand and trade blows, the way `camp_bench --pvp` fights.
struct Standing<P>(P);
impl<P: Policy> Policy for Standing<P> {
    fn spec(&self) -> PolicySpec {
        self.0.spec()
    }
    fn reset(&mut self, m: &MatchStart) {
        self.0.reset(m);
    }
    fn decide(&mut self, obs: &Observation) -> Vec<PublicCommand> {
        let mut out = self.0.decide(obs);
        if out
            .iter()
            .any(|c| matches!(c, PublicCommand::Attack { .. }))
        {
            out.push(PublicCommand::Stop { seq: None });
        }
        out
    }
}

/// Walks at the nearest other player and swings at 0.9 of the weapon's reach: the duelist without mobs and without Wish.
struct Rusher;
impl Policy for Rusher {
    fn spec(&self) -> PolicySpec {
        PolicySpec {
            name: "rusher".into(),
            version: "1".into(),
            contract: POLICY_CONTRACT_VERSION,
            observation_version: OBSERVATION_VERSION,
            decision_interval_ticks: 1,
        }
    }
    fn reset(&mut self, _: &MatchStart) {}
    fn decide(&mut self, obs: &Observation) -> Vec<PublicCommand> {
        let Some(me) = &obs.me else { return Vec::new() };
        let Some(t) = obs
            .visible
            .iter()
            .find(|a| a.id != me.id && a.mob_type.is_none())
        else {
            return Vec::new();
        };
        let (dx, dy) = (t.x - me.x, t.y - me.y);
        let reach = match weapon(me.weapon).shape {
            Shape::Arc { reach, .. } => reach,
            Shape::Projectile { range, .. } => range,
        };
        vec![if rh_sim::math::hypot(dx, dy) <= 0.9 * reach {
            PublicCommand::Attack {
                a: rh_sim::math::atan2(dy, dx),
                t: Some(obs.server_time - 100.),
            }
        } else {
            PublicCommand::Move {
                x: t.x,
                y: t.y,
                seq: None,
            }
        }]
    }
}

#[derive(Default, Clone)]
struct Side {
    dealt: f64,
    taken: f64,
    first_press: Option<u32>,
    first_hit: Option<u32>,
    leaps: u32,
    smash_hits: u32,
    burst: f64,
}

struct Fight {
    ticks: u32,
    early: bool,
    sides: Vec<Side>,
}

/// The fighters' minds: policies fed with plain observations, or the live bots in their policy seats.
enum Minds {
    Scripted(Env, Vec<Box<dyn Policy>>, Vec<Observation>),
    Seated(Box<Sim>, Vec<Seat>, SightCache, Vec<Event>),
}
impl Minds {
    fn sim(&self) -> &Sim {
        match self {
            Minds::Scripted(env, ..) => &env.sim,
            Minds::Seated(sim, ..) => sim,
        }
    }
    /// One step; `hold`: nobody acts.
    fn step(&mut self, hold: bool, ids: &[PlayerId]) -> Vec<Event> {
        match self {
            Minds::Scripted(env, policies, obs) => {
                let cmds: Vec<Vec<PublicCommand>> = if hold {
                    vec![Vec::new(); ids.len()]
                } else {
                    policies
                        .iter_mut()
                        .zip(obs.iter())
                        .map(|(p, o)| p.decide(o))
                        .collect()
                };
                let out = env.step(&cmds);
                *obs = out.observations;
                out.events
            }
            Minds::Seated(sim, seats, sight, last) => {
                if !hold {
                    rh_policy::drive_seats_with(sim, seats, last, sight, |_, _| {});
                }
                last.clear();
                sim.step_into(last);
                rh_policy::feed_seats(sim, seats);
                last.clone()
            }
        }
    }
}

fn scripted(sim: Sim, mut policies: Vec<Box<dyn Policy>>, seed: u64) -> Minds {
    for (i, p) in policies.iter_mut().enumerate() {
        p.reset(&MatchStart::of(&sim, sim.players()[i].id, seed));
    }
    let (env, obs) = Env::from_external_checkpoint(sim, HOLD + LIMIT + 1).expect("checkpoint");
    Minds::Scripted(env, policies, obs)
}

/// Two `HumanBot`s of the best tier and the same persona, seated as `Env::new` seats them.
fn seated(sim: Sim, seed: u64) -> Minds {
    let seats = (0..sim.players().len())
        .map(|i| {
            let start = MatchStart::of(
                &sim,
                sim.players()[i].id,
                seed.wrapping_mul(31).wrapping_add(i as u64),
            );
            let bot = HumanBot::new(TierId::Hard, PersonaId::ALL[(seed / 2 % 4) as usize]);
            let mut seat = Seat::new(&start, Box::new(bot), Box::new(rh_policy::scripted::Idle));
            seat.bind_fx(&sim).expect("new seat");
            seat
        })
        .collect();
    Minds::Seated(Box::new(sim), seats, SightCache::new(), Vec::new())
}

/// Holds, then lets the minds act each step until `over`, a death or the limit.
fn play(mut minds: Minds, mut over: impl FnMut(&Sim) -> bool) -> (Fight, Vec<bool>) {
    let ids: Vec<PlayerId> = minds.sim().players().iter().map(|p| p.id).collect();
    let mut sides = vec![Side::default(); ids.len()];
    let (mut early, mut ticks) = (false, LIMIT);
    let mut air: Vec<Option<f64>> = vec![None; ids.len()];
    for step in 0..HOLD + LIMIT {
        let events = minds.step(step < HOLD, &ids);
        let tick = step.saturating_sub(HOLD);
        let now = minds.sim().server_time();
        let mut smashed = vec![false; ids.len()];
        for e in &events {
            let seat = |id: PlayerId| ids.iter().position(|&i| i == id);
            let (victim, by, amount) = match e {
                Event::Hit {
                    victim, by, amount, ..
                }
                | Event::AbilityHit {
                    victim, by, amount, ..
                } => (*victim, *by, *amount),
                Event::SignatureHit {
                    victim, by, amount, ..
                } => (*victim, Some(*by), *amount),
                // Every melee attack announces its start; a buffered ordinary one can carry a rounding rest of a wind-up,
                // a leap reads 350 to 400 ms.
                Event::Windup { by, weapon, ms, .. }
                    if !matches!(weapon, WeaponId::Bow | WeaponId::Wand) =>
                {
                    if let Some(i) = seat(*by) {
                        sides[i].first_press.get_or_insert(tick);
                        if *ms > 100. {
                            sides[i].leaps += 1;
                            air[i] = Some(now + ms);
                        }
                    }
                    continue;
                }
                Event::Swing { by, .. } => {
                    if let Some(i) = seat(*by) {
                        smashed[i] = air[i].take().is_some();
                    }
                    continue;
                }
                _ => continue,
            };
            early |= step < HOLD;
            if let Some(i) = seat(victim) {
                sides[i].taken += amount;
            }
            if let Some(i) = by.and_then(seat).filter(|_| by != Some(victim)) {
                sides[i].dealt += amount;
                sides[i].first_hit.get_or_insert(tick + 1);
                if let Event::Hit {
                    weapon,
                    passive: false,
                    ..
                } = e
                {
                    if weapon.is_none() {
                        sides[i].burst += amount;
                    } else if std::mem::take(&mut smashed[i]) {
                        sides[i].smash_hits += 1;
                    }
                }
            }
        }
        if over(minds.sim()) || minds.sim().players().iter().any(|p| p.vitals.hp <= 0.) {
            ticks = tick + 1;
            break;
        }
    }
    let up = minds
        .sim()
        .players()
        .iter()
        .map(|p| p.vitals.hp > 0.)
        .collect();
    (
        Fight {
            ticks,
            early,
            sides,
        },
        up,
    )
}

struct Scene {
    camp: u32,
    centre: Vec2,
    types: Vec<MobTypeId>,
    start: Vec2,
}

fn floor_line(arena: &Arena, a: Vec2, b: Vec2) -> bool {
    (0..=40).all(|i| {
        let t = f64::from(i) / 40.;
        let (x, y) = (a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        arena
            .map
            .is_floor(rh_sim::map::world_to_tile(x), rh_sim::map::world_to_tile(y))
    })
}

/// `camp_bench`'s scene: the first camp of the kind, 10 tiles off on the first bearing with a straight floor line.
fn scene_for(probe: &Sim, arena: &Arena, kind: MobTypeId, elite: bool) -> Option<Scene> {
    let camp = probe.camp_rosters().iter().position(|r| {
        if elite {
            r.elite == Some(kind)
        } else {
            r.mob_type == kind && r.elite.is_none()
        }
    })? as u32;
    let members: Vec<_> = probe
        .mobs()
        .iter()
        .filter(|m| m.camp == camp && m.zombie.is_none())
        .collect();
    let n = members.len() as f64;
    let centre = Vec2::new(
        members.iter().map(|m| m.core.pos().x).sum::<f64>() / n,
        members.iter().map(|m| m.core.pos().y).sum::<f64>() / n,
    );
    let mut types: Vec<_> = members.iter().filter_map(|m| m.mob_type).collect();
    types.dedup();
    for dist in [320., 256., 192., 128.] {
        for k in 0..16 {
            let a = f64::from(k) * std::f64::consts::TAU / 16.;
            let start = Vec2::new(centre.x + a.cos() * dist, centre.y + a.sin() * dist);
            if floor_line(arena, start, centre) {
                return Some(Scene {
                    camp,
                    centre,
                    types,
                    start,
                });
            }
        }
    }
    None
}

fn place(i: usize, faction: FactionId, at: Vec2, weapon0: Option<WeaponId>) -> Placement {
    Placement {
        profile: format!("fighter{i}"),
        faction,
        bot: false,
        at,
        hp: None,
        weapon0,
        weapon1: None,
    }
}

fn row(f: &Fight, i: usize) -> String {
    let s = &f.sides[i];
    let o = |v: Option<u32>| v.map_or(String::new(), |v| v.to_string());
    format!(
        "{},{},{},{:.2},{:.2},{},{},{:.2},{}",
        f.ticks,
        o(s.first_press),
        o(s.first_hit),
        s.dealt,
        s.taken,
        s.leaps,
        s.smash_hits,
        s.burst,
        u8::from(f.early)
    )
}

type Job = Box<dyn Fn() -> String + Send + Sync>;

fn camps(seeds: std::ops::Range<u64>, factions: &[FactionId]) -> (String, Vec<Job>) {
    let arena = Arc::new(load_arena(MAP).expect("map"));
    // One probe world per seed picks the camps, as in `camp_bench`: the rosters are drawn from the match seed.
    let probes: Vec<(u64, Sim)> = seeds
        .map(|seed| {
            (
                seed,
                Sim::reset_active(
                    config(),
                    arena.clone(),
                    Secrets::from_seed(seed),
                    &[place(0, FactionId::Frost, arena.centre(), None)],
                ),
            )
        })
        .collect();
    let kinds: Vec<(MobTypeId, bool)> = FactionId::ALL
        .into_iter()
        .flat_map(|z| {
            normal_types_of(z)
                .map(|t| (t.id, false))
                .chain(elites_of(z).map(|t| (t.id, true)))
                .collect::<Vec<_>>()
        })
        .collect();
    let mut jobs: Vec<Job> = Vec::new();
    for (kind, elite) in kinds {
        for (seed, probe) in &probes {
            let seed = *seed;
            let Some(scene) = scene_for(probe, &arena, kind, elite) else {
                eprintln!("no camp of {} on seed {seed}", kind.as_str());
                continue;
            };
            let scene = Arc::new(scene);
            // An elite camp is fought with twelve banked camps (camp_bench's reference build), a normal one bare and with six.
            let builds = if elite { vec![12] } else { vec![0, 6] };
            for banked in builds {
                let build = if banked == 0 {
                    TrustedBuild::default()
                } else {
                    elite_bench::banked_camp_build(probe, seed, banked)
                };
                for &faction in factions {
                    for w in WEAPONS {
                        // camp_bench's Brawler swings from 80 units, the duelist from 0.9 of the reach.
                        for fighter in if banked == 0 {
                            vec!["duelist", "brawler"]
                        } else {
                            vec!["duelist"]
                        } {
                            let (arena, scene, build) =
                                (arena.clone(), scene.clone(), build.clone());
                            jobs.push(Box::new(move || {
                                let mut sim = Sim::reset_active(
                                    config(),
                                    arena.clone(),
                                    Secrets::from_seed(seed),
                                    &[place(0, faction, scene.start, Some(w))],
                                );
                                let me = sim.players()[0].id;
                                apply(&mut sim, me, &build).expect("build");
                                let policy: Box<dyn Policy> = if fighter == "duelist" {
                                    Box::new(Standing(duelist::Duelist::new(
                                        scene.centre,
                                        scene.types.clone(),
                                        config(),
                                    )))
                                } else {
                                    Box::new(Brawler::new(1))
                                };
                                let camp = scene.camp;
                                let cleared = move |s: &Sim| {
                                    s.camp_rosters()[camp as usize].alive == 0
                                        && !s.mobs().iter().any(|b| {
                                            b.camp == camp
                                                && b.zombie.is_none()
                                                && b.status == rh_sim::state::Status::Alive
                                        })
                                };
                                let (f, up) = play(scripted(sim, vec![policy], seed), cleared);
                                let outcome = if !up[0] {
                                    "died"
                                } else if f.ticks < LIMIT {
                                    "cleared"
                                } else {
                                    "truncated"
                                };
                                format!(
                                    "{},{},{},{},{banked},{fighter},{seed},{outcome},{}",
                                    kind.as_str(),
                                    if elite { "elite" } else { "normal" },
                                    faction.as_str(),
                                    w.as_str(),
                                    row(&f, 0)
                                )
                            }));
                        }
                    }
                }
            }
        }
    }
    ("kind,class,faction,weapon,banked,fighter,seed,outcome,ticks,first_press,first_hit,dealt,taken,leaps,smash_hits,burst,early".into(), jobs)
}

fn duels(seeds: std::ops::Range<u64>, factions: &[FactionId]) -> (String, Vec<Job>) {
    let arena = Arc::new(rh_sim::arenas::practice_arena());
    let cfg = || SimConfig {
        mob_mode: rh_sim::mob_runtime::MobMode::Off,
        initial_loot: false,
        ..config()
    };
    let mut jobs: Vec<Job> = Vec::new();
    for seed in seeds {
        for &a in factions {
            for b in FactionId::ALL {
                for w in WEAPONS {
                    for fighter in ["stander", "human"] {
                        let arena = arena.clone();
                        jobs.push(Box::new(move || {
                            // 8 to 14 tiles apart in an open lane; the seed also says who stands left.
                            let gap = 256. + (seed * 37 % 193) as f64;
                            let (l, r) = (Vec2::new(272., 272.), Vec2::new(272. + gap, 272.));
                            let (pa, pb) = if seed % 2 == 0 { (l, r) } else { (r, l) };
                            let sim = Sim::reset_active(
                                cfg(),
                                arena.clone(),
                                Secrets::from_seed(seed),
                                &[place(0, a, pa, Some(w)), place(1, b, pb, Some(w))],
                            );
                            let minds = if fighter == "stander" {
                                scripted(
                                    sim,
                                    vec![Box::new(Standing(Rusher)), Box::new(Standing(Rusher))],
                                    seed,
                                )
                            } else {
                                seated(sim, seed)
                            };
                            let (f, up) = play(minds, |_| false);
                            let outcome = match (up[0], up[1]) {
                                (true, false) => "won",
                                (false, true) => "lost",
                                (false, false) => "both",
                                _ => "truncated",
                            };
                            format!(
                                "{},{},{},{fighter},{seed},{outcome},{},{}",
                                a.as_str(),
                                b.as_str(),
                                w.as_str(),
                                row(&f, 0),
                                row(&f, 1).split(',').skip(1).collect::<Vec<_>>().join(",")
                            )
                        }));
                    }
                }
            }
        }
    }
    ("a,b,weapon,fighter,seed,outcome_a,ticks,a_press,a_hit,a_dealt,a_taken,a_leaps,a_smash_hits,a_burst,early,b_press,b_hit,b_dealt,b_taken,b_leaps,b_smash_hits,b_burst,early2".into(), jobs)
}

fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let value = |n: &str| {
        args.iter()
            .position(|a| a == n)
            .map(|i| args[i + 1].clone())
    };
    let (from, to) = value("--seeds")
        .and_then(|v| {
            v.split_once("..")
                .map(|(a, b)| (a.parse().unwrap(), b.parse().unwrap()))
        })
        .unwrap_or((1u64, 3u64));
    let factions: Vec<FactionId> = FactionId::ALL
        .into_iter()
        .filter(|f| value("--factions").is_none_or(|v| v.split(',').any(|n| n == f.as_str())))
        .collect();
    let workers: usize = value("--jobs").map_or(1, |v| v.parse().unwrap());
    let (header, jobs) = match args.first().map(String::as_str) {
        Some("camps") => camps(from..to, &factions),
        Some("duels") => duels(from..to, &factions),
        _ => panic!("leap_lab camps|duels --seeds A..B [--factions a,b] [--jobs N]"),
    };
    let (next, rows) = (
        AtomicUsize::new(0),
        Mutex::new(vec![String::new(); jobs.len()]),
    );
    std::thread::scope(|s| {
        for _ in 0..workers {
            s.spawn(|| loop {
                let i = next.fetch_add(1, Ordering::SeqCst);
                let Some(job) = jobs.get(i) else { break };
                let out = job();
                rows.lock().unwrap()[i] = out;
            });
        }
    });
    println!("{header}");
    for r in rows.into_inner().unwrap() {
        println!("{r}");
    }
}
