//! P-ZOMBIE-RISE-1, found in review: the rising in the live map, which the oracle's rooms are not. A restore refuses an
//! impossible rising there too, and the Coliseum's gates do not shut a rising companion out.
use super::plague_zombies::zombie_of;
use crate::constants::*;
use crate::hooks::{fire, HookArgs, Hx};
use crate::math::hypot;
use crate::mob_runtime::Mob;
use crate::state::PlagueCorpse;
use crate::{
    Arena, CombatPace, FactionId, FactionMode, Placement, PlayerId, Secrets, Sim, SimConfig,
    Status, TileMap, Vec2,
};

const OWNER: Vec2 = Vec2 {
    x: 20.5 * TILE,
    y: 15.5 * TILE,
};
const BODY: Vec2 = Vec2 {
    x: OWNER.x + 16.,
    y: OWNER.y + 16.,
};

fn plain() -> Arena {
    Arena {
        map: TileMap::new(60, 30, vec![0; 1800]).unwrap(),
        spawns: vec![OWNER, Vec2::new(55. * TILE, 25. * TILE)],
    }
}

/// The live map: `SimConfig::live_content()` takes no other kind.
fn seed1() -> Arena {
    let export: crate::mapdata::MapExport =
        serde_json::from_str(include_str!("../mapdata/fixtures/seed1.map.json")).unwrap();
    export.validate().unwrap().into_arena().unwrap()
}

/// A Plague seat and a far one whose body he has just consumed: the companion rises.
fn rising_in(config: SimConfig, arena: Arena) -> (Sim, PlayerId) {
    let seats = [
        (FactionId::Plague, arena.spawns[0]),
        (FactionId::Holy, arena.spawns[1]),
    ]
    .map(|(faction, at)| Placement {
        profile: format!("{faction:?}"),
        faction,
        bot: false,
        at,
        hp: None,
        weapon0: None,
        weapon1: None,
    });
    let config = SimConfig {
        combat_pace: CombatPace::Raid,
        faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
        min_players: 1,
        lobby_seconds: 0.,
        fill_seconds: 0.,
        ..config
    };
    let mut sim = Sim::reset_active(config, arena, Secrets::from_seed(31), &seats);
    sim.step();
    let (owner, other) = (sim.players()[0].id, sim.players()[1].id);
    sim.w.plague_corpses.push(PlagueCorpse {
        player: other,
        x: seats[0].at.x + 16.,
        y: seats[0].at.y + 16.,
        owner_hatched: false,
    });
    sim.step();
    assert!(clock(&sim, owner).is_some(), "premise: he rises");
    (sim, owner)
}

fn companion(sim: &Sim, owner: PlayerId) -> &Mob {
    let zid = zombie_of(&sim.w, owner).expect("a companion");
    sim.w.mobs.get(zid).unwrap()
}

fn clock(sim: &Sim, owner: PlayerId) -> Option<f64> {
    companion(sim, owner).zombie.as_ref().unwrap().rising_until
}

#[test]
fn the_live_map_refuses_an_impossible_rising_too() {
    // Without the lobby and the final circle, which this room does not play.
    let live = SimConfig {
        lifecycle: crate::ArenaMode::Off,
        quests: false,
        ..SimConfig::live_content()
    };
    let (sim, owner) = rising_in(live, seed1());
    let zid = companion(&sim, owner).core.id;
    let refused = |f: &dyn Fn(&mut Mob)| {
        let mut s = sim.clone();
        f(s.w.mobs.get_mut(zid).unwrap());
        Sim::restore(serde_json::to_value(&s).unwrap())
            .err()
            .map(|e| format!("{e:?}"))
    };
    let clock = |m: &mut Mob, at: Option<f64>| m.zombie.as_mut().unwrap().rising_until = at;
    assert_eq!(refused(&|_| {}), None, "a real one is restored");
    for (what, said) in [
        ("standing", refused(&|m| m.status = Status::Alive)),
        ("no clock", refused(&|m| clock(m, None))),
        ("too long", refused(&|m| clock(m, Some(1e9)))),
    ] {
        let said = said.unwrap_or_else(|| panic!("{what} was restored"));
        assert!(said.contains("impossible rising"), "{what}: {said}");
    }
}

#[test]
fn the_teleport_into_the_coliseum_does_not_leave_a_rising_companion_behind() {
    let (mut sim, owner) = rising_in(SimConfig::default(), plain());
    // As `coliseum::teleport` does it: a new place, no displacement, then the hook.
    let far = Vec2::new(45. * TILE, 8. * TILE);
    let i = sim.w.idx(owner).unwrap();
    let seq = sim.w.players[i].motion.displace_seq;
    (sim.w.players[i].body.x, sim.w.players[i].body.y) = (far.x, far.y);
    sim.with_cx(|cx| {
        fire(
            &mut Hx {
                k: cx.k,
                w: cx.w,
                ev: cx.ev,
                stats: cx.stats,
                fx: None,
            },
            HookArgs::Teleported,
        );
    });
    while clock(&sim, owner).is_some() {
        assert_eq!(
            companion(&sim, owner).core.pos(),
            BODY,
            "he rises where he lay"
        );
        sim.step();
    }
    sim.step();
    sim.step();
    assert_eq!(
        sim.w.players[i].motion.displace_seq, seq,
        "premise: nothing else displaced the owner"
    );
    let at = companion(&sim, owner).core.pos();
    assert!(
        hypot(at.x - far.x, at.y - far.y) < 2. * TILE,
        "beside his owner, not at the body: {at:?}"
    );
}
