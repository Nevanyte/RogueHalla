//! P-ZOMBIE-RISE-2 oracle (sim): what the row of a Plague companion tells everybody who sees him: his stage of growth, that
//! another body joined him, and the tick in which his rising began. Never how many bodies: that is his owner's own fact.
use super::plague_zombies::*;
use crate::constants::TILE;
use crate::observe::{observe, ActorKind, CompanionRow};
use crate::state::PlagueCorpse;
use crate::{
    Arena, CombatPace, FactionId, FactionMode, Placement, PlayerId, Secrets, Sim, SimConfig,
    Status, TileMap, Vec2,
};

fn at(x: f64) -> Vec2 {
    Vec2::new(x, 15.5 * TILE)
}

/// Seats: the Plague owner, a Holy watcher in sight, a third one far away whose bodies are consumed.
fn room(pace: CombatPace) -> Sim {
    let seats: Vec<_> = [
        (FactionId::Plague, 600.),
        (FactionId::Holy, 760.),
        (FactionId::Holy, 1850.),
    ]
    .into_iter()
    .enumerate()
    .map(|(i, (faction, x))| Placement {
        profile: format!("p{i}"),
        faction,
        bot: false,
        at: at(x),
        hp: None,
        weapon0: None,
        weapon1: None,
    })
    .collect();
    let arena = Arena {
        map: TileMap::new(60, 30, vec![0; 1800]).unwrap(),
        spawns: seats.iter().map(|p| p.at).collect(),
    };
    let config = SimConfig {
        combat_pace: pace,
        faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
        ..SimConfig::default()
    };
    let mut sim = Sim::reset_active(config, arena, Secrets::from_seed(31), &seats);
    sim.step();
    sim
}

fn id(sim: &Sim, i: usize) -> PlayerId {
    sim.players()[i].id
}

/// The owner consumes a body at his feet; the tick in which that happened.
fn body(sim: &mut Sim) -> u32 {
    let (player, p) = (id(sim, 2), sim.players()[0].pos());
    sim.w.plague_corpses.push(PlagueCorpse {
        player,
        x: p.x,
        y: p.y,
        owner_hatched: false,
    });
    sim.step();
    assert!(sim.w.plague_corpses.is_empty(), "premise: consumed");
    sim.tick()
}

fn row(sim: &Sim, viewer: usize) -> (Status, Option<CompanionRow>) {
    observe(sim, id(sim, viewer), &[])
        .visible
        .iter()
        .find(|a| a.kind == ActorKind::Zombie)
        .map(|a| (a.status, a.companion()))
        .expect("the companion is in sight")
}

fn stand_up(sim: &mut Sim) {
    for _ in 0..(2. * PLAGUE_RISE_MS / 50.) as usize {
        if row(sim, 0).0 == Status::Alive {
            return;
        }
        sim.step();
    }
    panic!("he never stands up");
}

#[test]
fn his_stage_grows_with_the_named_bodies_and_each_body_is_told() {
    let mut sim = room(CombatPace::Raid);
    let mut told = Vec::new();
    for n in 1..=8u16 {
        body(&mut sim);
        stand_up(&mut sim);
        let want = 1 + PLAGUE_STAGE_BODIES.iter().filter(|b| n >= **b).count() as u8;
        for viewer in [0, 1] {
            let c = row(&sim, viewer).1.expect("a companion's row tells it");
            assert_eq!(c.stage, want, "{n} bodies, viewer {viewer}");
            assert_eq!(u16::from(c.bodies), n % 4, "{n} bodies, viewer {viewer}");
            assert_eq!(c.rise_tick, None, "he stands");
        }
        told.push(row(&sim, 1).1.unwrap().bodies);
    }
    assert!(told.windows(2).all(|w| w[0] != w[1]), "{told:?}");
}

#[test]
fn whoever_comes_into_sight_half_way_learns_when_the_rising_began() {
    let mut sim = room(CombatPace::Raid);
    let called = body(&mut sim);
    let steps = (PLAGUE_RISE_MS / 50.) as u32;
    let mut seen = 0;
    while row(&sim, 0).0 == Status::Dead {
        for viewer in [0, 1] {
            let c = row(&sim, viewer).1.expect("a companion's row tells it");
            assert_eq!(c.rise_tick, Some(called), "the same at every moment");
        }
        seen += 1;
        sim.step();
    }
    assert!((steps - 1..=steps + 1).contains(&seen), "{seen} steps");
    assert_eq!(row(&sim, 1).1.unwrap().rise_tick, None, "over");

    // His next life tells its own beginning, and keeps his growth.
    let zid = zombie_of(&sim.w, id(&sim, 0)).unwrap();
    hurt(&sim.k, &mut sim.w, &mut Vec::new(), zid, 1e9);
    let (status, fallen) = row(&sim, 1);
    assert_eq!(status, Status::Dead);
    assert_eq!(
        fallen.unwrap().rise_tick,
        None,
        "a fallen one does not rise"
    );
    for _ in 0..7 {
        sim.step();
    }
    let again = body(&mut sim);
    let c = row(&sim, 1).1.unwrap();
    assert_eq!((c.rise_tick, c.bodies), (Some(again), 2));
}

#[test]
fn guard_nobody_else_and_no_other_world_carries_it() {
    let mut sim = room(CombatPace::Raid);
    body(&mut sim);
    for a in observe(&sim, id(&sim, 1), &[]).visible {
        assert!(a.kind == ActorKind::Zombie || a.companion().is_none());
    }
    // The default world raises him at once, as legacy, and its observations stay as they are.
    let mut sim = room(CombatPace::Legacy);
    body(&mut sim);
    assert_eq!(row(&sim, 1), (Status::Alive, None));
}
