//! P-ELITE-SPEED-1 oracle: the Glacial Warden carries his ice at four tiles a second under `HitboxMode::Archetypes` (the live
//! setting). Nobody else's pace changes, and `LegacyCircle` keeps the legacy creature.
use rh_sim::archetype::HitboxMode;
use rh_sim::constants::{ContentVal, REGISTRY, TILE};
use rh_sim::math::hypot;
use rh_sim::mob_catalog::{mob_type_by_id, MobTypeId};
use rh_sim::{
    Arena, EliteRule, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim,
    SimConfig, TileMap, Vec2, WeaponId,
};

use HitboxMode::{Archetypes, LegacyCircle};

fn order(sim: &mut Sim, who: PlayerId, c: RawCommand) {
    sim.submit(who, rh_sim::validate(c).unwrap()).unwrap();
}

/// The fastest step of a creature that follows a hero across open ground, in tiles a second. The hero wakes it with one
/// stroke and runs straight away from it.
fn pace(mode: HitboxMode, kind: MobTypeId, tick_ms: u32) -> f64 {
    let at = Vec2::new(40. * TILE, 20. * TILE);
    let mut sim = Sim::reset_active(
        SimConfig {
            training: true,
            quests: false,
            consumables: false,
            min_players: 1,
            lobby_seconds: 0.,
            fill_seconds: 0.,
            hitboxes: mode,
            elites: EliteRule::Rework,
            // No faction rules: neither chill nor roaming changes anybody's speed.
            faction_mode: FactionMode::Off,
            tick_ms,
            ..Default::default()
        },
        Arena {
            map: TileMap::new(90, 40, vec![0; 90 * 40]).unwrap(),
            spawns: vec![at],
        },
        Secrets::from_seed(12),
        &[Placement {
            profile: "hero".into(),
            faction: FactionId::Holy,
            bot: false,
            at,
            hp: None,
            weapon0: Some(WeaponId::Sword),
            weapon1: None,
        }],
    );
    let me = sim.players()[0].id;
    sim.step();
    let code = MobTypeId::ALL.iter().position(|t| *t == kind).unwrap() as u32;
    order(
        &mut sim,
        me,
        RawCommand::Train(rh_sim::input::TrainRaw {
            command: 3,
            id: code,
            count: 0,
            options: [0; 3],
            option_count: 0,
        }),
    );
    sim.step();
    let him = |sim: &Sim| {
        sim.mobs()
            .iter()
            .find(|m| m.mob_type == Some(kind))
            .expect("the console spawned it")
            .core
            .pos()
    };
    // Up to it, one stroke of the sword, and away.
    let steps = |ms: u32| ms / tick_ms;
    let mut a = 0.;
    for step in 0..steps(10_000) {
        let (h, b) = (sim.players()[0].pos(), him(&sim));
        a = rh_sim::math::atan2(b.y - h.y, b.x - h.x);
        if hypot(b.x - h.x, b.y - h.y) < 70. {
            break;
        }
        if step % steps(200) == 0 {
            order(
                &mut sim,
                me,
                RawCommand::Move {
                    x: b.x,
                    y: b.y,
                    seq: None,
                },
            );
        }
        sim.step();
    }
    order(&mut sim, me, RawCommand::Attack { a, t: None });
    for _ in 0..steps(500) {
        sim.step();
    }
    order(&mut sim, me, RawCommand::Release { a, t: None });
    // Away from it, on the side with more room.
    let (h, b) = (sim.players()[0].pos(), him(&sim));
    let x = if h.x < b.x && h.x > 25. * TILE {
        2. * TILE
    } else {
        88. * TILE
    };
    order(
        &mut sim,
        me,
        RawCommand::Move {
            x,
            y: h.y,
            seq: None,
        },
    );
    let (mut fastest, mut before) = (0f64, him(&sim));
    for _ in 0..steps(3_000) {
        sim.step();
        let p = him(&sim);
        fastest = fastest.max(hypot(p.x - before.x, p.y - before.y) * 1000. / f64::from(tick_ms));
        before = p;
    }
    fastest / TILE
}

#[test]
fn the_glacial_warden_comes_on_at_four_tiles_a_second() {
    for tick_ms in [50, 25] {
        let now = pace(Archetypes, MobTypeId::GlacialWarden, tick_ms);
        assert!(
            (3.9..=4.1).contains(&now),
            "{now:.2} tiles a second at {tick_ms} ms"
        );
        let legacy = pace(LegacyCircle, MobTypeId::GlacialWarden, tick_ms);
        assert!((5.2..=5.4).contains(&legacy), "legacy: {legacy:.2}");
    }
    let row = REGISTRY
        .iter()
        .find(|e| e.name == "GLACIAL_WARDEN_MOVE_MULT")
        .map(|e| e.val);
    assert!(
        matches!(row, Some(ContentVal::F64(v)) if (0.74..=0.77).contains(&v)),
        "his pace is a registered content row"
    );
}

#[test]
fn guard_every_other_elite_keeps_its_pace() {
    for kind in MobTypeId::ALL {
        if !mob_type_by_id(kind.as_str()).unwrap().elite
            || matches!(kind, MobTypeId::GlacialWarden | MobTypeId::PoxBehemoth)
        {
            continue;
        }
        let (now, legacy) = (pace(Archetypes, kind, 50), pace(LegacyCircle, kind, 50));
        assert!(
            legacy > 3.,
            "premise: {} follows ({legacy:.2})",
            kind.as_str()
        );
        assert!(
            (now - legacy).abs() < 0.05,
            "{}: {now:.2} tiles a second, was {legacy:.2}",
            kind.as_str()
        );
    }
}
