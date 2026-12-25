//! P-FIRE-LEAP-1 oracle (bots): the live fill bots (`HumanBot`) know nothing of the leap and still fight with it. Over a
//! sweep of short matches between two Fire and two Holy bots their armed melee attacks leap, most flights end in a smash,
//! some smashes hit, and nobody stands in a wall. The leap's own rules are in `crates/rh-sim/src/systems/fire_leap_tests.rs`.
use rh_headless::{Agent, AgentSpec, Env, EnvConfig};
use rh_policy::bots::{HumanBot, PersonaId, TierId};
use rh_sim::arenas::practice_arena;
use rh_sim::{
    geometry::circle_clear, map::MASK_MOVE, ArenaMode, CombatPace, Event, FactionId, PlayerId,
    SimConfig, WeaponId,
};
use std::collections::BTreeMap;

const SEEDS: u64 = 24;
const TICKS: u32 = 2_400;

#[derive(Debug, Default)]
struct Seen {
    leaps: u32,
    smashes: u32,
    hits: u32,
}

fn play(seed: u64, seen: &mut Seen) {
    let agents = (0..4)
        .map(|i| AgentSpec {
            profile: format!("bot{i}"),
            faction: [FactionId::Fire, FactionId::Holy][i % 2],
            bot: true,
            agent: Agent::Policy {
                policy: Box::new(HumanBot::new(
                    TierId::ALL[(i + seed as usize) % 3],
                    PersonaId::ALL[i % 4],
                )),
            },
        })
        .collect();
    let mut env = Env::new(
        EnvConfig {
            arena: practice_arena(),
            sim: SimConfig {
                lifecycle: ArenaMode::Off,
                combat_pace: CombatPace::Raid,
                faction_mode: rh_sim::FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
                ..SimConfig::default()
            },
            max_ticks: TICKS,
            record: false,
        },
        agents,
        seed,
    );
    // Who is in the air, and the tick of a Fire seat's last smash.
    let mut air: BTreeMap<PlayerId, f64> = BTreeMap::new();
    let mut smashed: BTreeMap<PlayerId, u32> = BTreeMap::new();
    for _ in 0..TICKS {
        let out = env.advance(&[]);
        let now = env.sim.server_time();
        for e in env.last_events() {
            match *e {
                Event::Windup { by, weapon, ms, .. }
                    if ms > 0. && !matches!(weapon, WeaponId::Bow | WeaponId::Wand) =>
                {
                    assert!(
                        air.insert(by, now + ms).is_none(),
                        "seed {seed}: a leap inside a leap"
                    );
                    seen.leaps += 1;
                }
                Event::Swing { by, .. } => {
                    if let Some(due) = air.remove(&by) {
                        assert!(now + 0.01 >= due, "seed {seed}: a smash before its time");
                        seen.smashes += 1;
                        smashed.insert(by, env.sim.tick());
                    }
                }
                Event::Hit { by: Some(by), .. } if smashed.get(&by) == Some(&env.sim.tick()) => {
                    smashed.remove(&by);
                    seen.hits += 1;
                }
                _ => {}
            }
        }
        // A flight that is overdue was broken off.
        air.retain(|_, due| now <= *due + 100.);
        for p in env.sim.players().iter().filter(|p| p.standing()) {
            assert!(
                circle_clear(&env.sim.arena().map, p.pos(), 10., MASK_MOVE),
                "seed {seed}: {:?} stands in a wall at {:?}",
                p.id,
                p.pos()
            );
        }
        if out.terminated || out.truncated {
            break;
        }
    }
}

#[test]
fn fill_bots_leap_smash_and_hit() {
    let mut seen = Seen::default();
    for seed in 0..SEEDS {
        play(seed, &mut seen);
    }
    println!("{seen:?}");
    assert!(seen.leaps >= 10, "too few leaps to say anything: {seen:?}");
    assert!(
        seen.smashes * 2 >= seen.leaps,
        "most flights end in a smash: {seen:?}"
    );
    assert!(seen.hits * 4 >= seen.smashes, "and some hit: {seen:?}");
}
