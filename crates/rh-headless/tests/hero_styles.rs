//! Hero play styles in one real live-content raid (`rh_policy::bots::raid::{style, exec::fight, exec::gather}`): eight
//! RaidBots on the seed-1 map. Loose on purpose: it proves each habit happens, not how well it pays.
use rh_headless::{load_arena, Agent, AgentSpec, Env, EnvConfig};
use rh_policy::bots::{assign_seats, RaidBot};
use rh_sim::{Event, FactionId, SimConfig};

const MAP: &str = concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../rh-sim/src/mapdata/fixtures/seed1.map.json"
);

#[test]
fn sentenced_names_a_rival_plague_eats_a_body_and_players_fight() {
    let sim = SimConfig {
        min_players: 2,
        lobby_seconds: 5.,
        fill_seconds: 3.,
        ..SimConfig::live_content()
    };
    let minute = 60_000 / sim.tick_ms;
    let heroes = [
        FactionId::Sentenced,
        FactionId::Plague,
        FactionId::Fire,
        FactionId::Holy,
        FactionId::Plague,
        FactionId::Frost,
        FactionId::Sentenced,
        FactionId::Holy,
    ];
    let seats = assign_seats(7, heroes.len());
    let agents = heroes
        .iter()
        .enumerate()
        .map(|(i, faction)| AgentSpec {
            profile: format!("bot{i}"),
            faction: *faction,
            bot: false,
            agent: Agent::Policy {
                policy: Box::new(RaidBot::new(seats[i].0, seats[i].1)),
            },
        })
        .collect();
    let mut env = Env::new(
        EnvConfig {
            arena: load_arena(MAP).expect("the fixture map"),
            sim,
            max_ticks: 16 * minute,
            record: false,
        },
        agents,
        7,
    );
    let ids: Vec<_> = env.sim.players().iter().map(|p| p.id).collect();
    let (mut hunted, mut bodies, mut kills, mut farmed) = (false, 0, 0, 0);
    loop {
        let p = env.advance(&[]);
        for e in env.last_events() {
            if let Event::Death { id, by, .. } = e {
                kills += u32::from(ids.contains(id) && by.is_some_and(|b| ids.contains(&b)));
            }
        }
        for p in env.sim.players().iter().filter(|p| p.standing()) {
            hunted |= p.hunt_target().is_some();
            bodies = bodies.max(p.farm.corpse_stacks());
            farmed = farmed.max(p.camps_cleared);
        }
        if p.terminated || p.truncated || (hunted && bodies > 0 && kills > 0 && farmed > 2) {
            break;
        }
    }
    assert!(hunted, "no Sentenced named a rival");
    assert!(kills > 0, "no player fight ended in a kill");
    assert!(bodies > 0, "no Plague ate a body");
    assert!(farmed > 2, "nobody farmed");
}
