//! Fire's leap smash (P-FIRE-LEAP-1, owner request 2026-12-23): the first melee attack of an armed Fire player flies
//! towards its aim and lands as one ordinary swing. An intentional difference from legacy, live world only.
//!
//! [`begin`] decides the landing point when the attack starts, [`fly`] moves her in the walk phase, and the pending swing
//! lands in the weapons phase as any other (`weapons.rs`). Every cancel of the swing ends the leap with it; a
//! displacement is noticed by [`broken`].
use crate::constants::{TIE_EPS_MS, TILE};
use crate::content::{Shape, WeaponId};
use crate::fighter::{FighterCore, FighterIx};
use crate::geometry::Footprint;
use crate::map::{TileMap, MASK_MOVE};
use crate::math::{cos, hypot, sin, sqrt, Vec2};
use crate::pathfind::Pathfinder;
use crate::state::{ActionKind, PendingAction, Status, World};
use crate::statics::MatchStatic;
use crate::status_runtime::cannot_move;

/// Time from the press to the smash. The owner settles it between 250 and 500 ms.
pub const FIRE_LEAP_FLIGHT_MS: f64 = 400.0;
/// Shortest way of a leap that nothing stops.
pub const FIRE_LEAP_WAY_MIN: f64 = 1.5 * TILE;
/// Longest way of a leap: what a full sprint of 8 tiles a second covers in the flight, so that leaping never brakes her.
pub const FIRE_LEAP_WAY_MAX: f64 = 3.2 * TILE;
/// Distance a leap keeps to the centre of a foe in its way.
pub const FIRE_LEAP_STOP: f64 = 0.8 * TILE;

/// A leap in flight, part of the pending swing: it ends with it, however it ends.
#[derive(Clone, Copy, Debug, PartialEq, serde::Serialize, serde::Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Leap {
    /// Where she lands: decided at the press, shortened if the ground is blocked or a root holds her on the way.
    pub to: Vec2,
    /// `Motion::displace_seq` at the press: any other value means something moved her, which breaks the leap off.
    pub displace_seq: u8,
}

/// Does this match play the leap? Only the live combat pace does; the default and every parity world keep the instant
/// legacy hit.
pub(crate) fn enabled(k: &MatchStatic) -> bool {
    k.config.combat_pace == crate::CombatPace::Raid
}

/// The leap an attack with `weapon` starting now becomes, or None for an ordinary attack. The conditions on the player
/// are those of `fire_roam::attack_started`, so every leap is marked armed.
pub(crate) fn begin(k: &MatchStatic, w: &World, ix: FighterIx, weapon: WeaponId) -> Option<Leap> {
    if !enabled(k) || !w.is_player(ix) || w.phase != crate::Phase::Active {
        return None;
    }
    let p = &w.players[ix.slot()];
    if p.vitals.faction != crate::FactionId::Fire
        || p.status != Status::Alive
        || !p.roam.ready
        || !matches!(super::weapons::weapon_shape(weapon), Shape::Arc { .. })
    {
        return None;
    }
    let from = p.pos();
    let to = if cannot_move(&p.statuses, w.server_time) {
        from
    } else {
        let (dx, dy) = (cos(p.weapon.aim), sin(p.weapon.aim));
        let v = super::movement::tick_velocity(p.body.history.as_slice());
        let way = ((v.x * dx + v.y * dy) * FIRE_LEAP_FLIGHT_MS / 1000.)
            .clamp(FIRE_LEAP_WAY_MIN, FIRE_LEAP_WAY_MAX);
        let way = way_to_a_foe(k, w, ix, (dx, dy), way);
        let held = crate::barriers::held(w);
        let map = crate::barriers::body_map(k, &held, w.rt.gates_locked);
        let free = Vec2::new(from.x + dx * way, from.y + dy * way);
        reach(map, p.foot(), from, free)
    };
    Some(Leap {
        to,
        displace_seq: p.motion.displace_seq,
    })
}

/// `way` along the unit vector (`dx`, `dy`), shortened to stop [`FIRE_LEAP_STOP`] from the first foe in the lane whom she
/// can see (targeting's own rule, which only reads). A short leap over an unseen one would show everybody that somebody
/// hides there.
fn way_to_a_foe(k: &MatchStatic, w: &World, me: FighterIx, (dx, dy): (f64, f64), way: f64) -> f64 {
    let from = w.core(me).pos();
    let mut way = way;
    for i in 0..w.fighter_count() {
        let at = w.core(FighterIx::of_slot(i)).pos();
        let (x, y) = (at.x - from.x, at.y - from.y);
        let ahead = x * dx + y * dy;
        let side = y * dx - x * dy;
        if ahead <= 0. || side.abs() >= FIRE_LEAP_STOP {
            continue;
        }
        let stop = ahead - sqrt(FIRE_LEAP_STOP * FIRE_LEAP_STOP - side * side);
        if stop < way && super::targeting::lockable_now(k, w, me.slot(), i) {
            way = stop.max(0.);
        }
    }
    way
}

/// Has something else moved her since the press, or does something hold her weapon? Then no blow comes. Warhorn and
/// Stasis never get this far: they end the swing themselves, and tell the watchers, when they are cast
/// (`effects::stop_attacking`).
pub(crate) fn broken(w: &World, p: &FighterCore, leap: &Leap) -> bool {
    leap.displace_seq != p.motion.displace_seq
        || crate::quests::board::rewards::effects::weapon_stopped(w, p.id)
}

/// One walk step of a leap in flight; false if there is none and the fighter walks as usual. The rest of the way is
/// spread evenly over the walk steps left before the smash. Her last walk order is planned again from where she is, so
/// the path is walkable from there whatever ends the leap.
pub(crate) fn fly(
    k: &MatchStatic,
    w: &mut World,
    ix: FighterIx,
    pf: &mut Pathfinder,
    dt_ms: f64,
) -> bool {
    let p = w.core(ix);
    let Some((act, leap)) = p.weapon.action.and_then(|a| Some((a, a.leap?))) else {
        return false;
    };
    if broken(w, p, &leap) {
        return true;
    }
    let from = p.pos();
    let foot = p.foot();
    let steps = ((act.lands_at - TIE_EPS_MS - w.server_time) / dt_ms).ceil();
    let next = if cannot_move(&p.statuses, w.server_time) {
        from
    } else if steps > 1. {
        between(from, leap.to, 1. / steps)
    } else {
        leap.to
    };
    let held_back = next == from;
    let held = crate::barriers::held(w);
    let map = crate::barriers::body_map(k, &held, w.rt.gates_locked);
    let at = reach(map, foot, from, next);
    let p = w.core_mut(ix);
    if held_back || at != next {
        if let Some(PendingAction { leap: Some(l), .. }) = &mut p.weapon.action {
            l.to = at;
        }
    }
    p.body.x = at.x;
    p.body.y = at.y;
    p.body.facing = act.a;
    p.motion.slip = None;
    if at != from {
        if let Some(goal) = p.motion.path.as_slice().last().copied() {
            p.motion.path.replan(pf, map, at, goal, foot);
        }
    }
    true
}

/// How far a body gets on the straight way from `from` to `to`: whatever stops a walk stops it.
fn reach(map: &TileMap, foot: Footprint, from: Vec2, to: Vec2) -> Vec2 {
    if to == from || foot.segment_clear(map, from, to, MASK_MOVE) {
        return to;
    }
    let (mut lo, mut hi) = (0., 1.);
    for _ in 0..12 {
        let mid = (lo + hi) * 0.5;
        if foot.segment_clear(map, from, between(from, to, mid), MASK_MOVE) {
            lo = mid;
        } else {
            hi = mid;
        }
    }
    between(from, to, lo)
}

fn between(a: Vec2, b: Vec2, u: f64) -> Vec2 {
    Vec2::new(a.x + (b.x - a.x) * u, a.y + (b.y - a.y) * u)
}

/// `check_world`'s rule for a player's pending action. A leap that something has just broken off waits for the next
/// weapons phase away from its way, so only an unbroken one has to land near her.
pub(crate) fn valid(k: &MatchStatic, p: &FighterCore, act: &PendingAction) -> bool {
    let Some(leap) = &act.leap else {
        return true;
    };
    let way = hypot(leap.to.x - p.body.x, leap.to.y - p.body.y);
    enabled(k)
        && act.kind == ActionKind::Swing
        && act.roam_armed
        && way.is_finite()
        && (way <= FIRE_LEAP_WAY_MAX + 1e-6 || leap.displace_seq != p.motion.displace_seq)
}

/// What the packet's oracle (`fire_leap_tests.rs`) does not reach: two save rules, and foes she cannot see.
#[cfg(test)]
mod tests {
    use super::*;
    use crate::{CombatPace, FactionId, FactionMode, RawCommand, Secrets, Sim, SimConfig};

    /// A practice room with dummies and one armed Fire player who has just left the ground.
    fn leaping() -> Sim {
        let mut sim = Sim::new(
            SimConfig {
                min_players: 1,
                lobby_seconds: 0.,
                fill_seconds: 0.,
                training: true,
                dummies: true,
                combat_pace: CombatPace::Raid,
                faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
                ..Default::default()
            },
            crate::arenas::practice_arena(),
            Secrets::from_seed(7),
        );
        let me = sim.add_player("p0", Some(FactionId::Fire), false).unwrap();
        sim.step();
        sim.w.players[0].roam.ready = true;
        let press = crate::validate(RawCommand::Attack { a: 0., t: None }).unwrap();
        sim.submit(me, press).unwrap();
        sim.step();
        assert!(leap_of(&sim).is_some(), "premise: she leaps");
        sim
    }

    fn leap_of(sim: &Sim) -> Option<Leap> {
        sim.w.players[0].weapon.action.and_then(|a| a.leap)
    }

    /// Moved far away late in a step, she keeps the leap until the next weapons phase: a save made in between restores,
    /// and the restored match breaks it off as the running one does.
    #[test]
    fn a_leap_saved_between_the_shove_and_its_end_restores() {
        let mut sim = leaping();
        let me = sim.w.players[0].id;
        let from = sim.w.players[0].pos();
        let far = Vec2::new(from.x, from.y + 2. * FIRE_LEAP_WAY_MAX);
        sim.with_cx(|cx| crate::systems::displace::apply(cx.k, cx.w, cx.pf, me, far));
        let to = leap_of(&sim).unwrap().to;
        assert!(
            hypot(to.x - far.x, to.y - far.y) > FIRE_LEAP_WAY_MAX,
            "premise: farther away than any leap goes"
        );
        let mut back = Sim::restore(serde_json::to_value(&sim).unwrap()).unwrap();
        for _ in 0..3 {
            assert_eq!(back.step(), sim.step());
            assert_eq!(back.state_hash(), sim.state_hash());
            assert!(leap_of(&sim).is_none());
        }
    }

    #[test]
    fn a_restore_refuses_a_leaping_mob() {
        let mut sim = leaping();
        let act = sim.w.players[0].weapon.action;
        let id = sim.w.mobs.iter().next().unwrap().core.id;
        sim.w.mobs.get_mut(id).unwrap().core.weapon.action = act;
        let refused = Sim::restore(serde_json::to_value(&sim).unwrap()).err();
        assert!(format!("{refused:?}").contains("a mob never leaps"));
    }

    /// Between the reveal radius of a bush (64) and the end of a standing leap plus the stop gap (73.6).
    fn foe_at() -> f64 {
        70.
    }

    /// A Fire player at `me` and a player of `foe` at `at`.
    fn pair(arena: crate::Arena, me: Vec2, foe: FactionId, at: Vec2) -> Sim {
        let seat = |profile: &str, faction, at| crate::Placement {
            profile: profile.into(),
            faction,
            bot: false,
            at,
            hp: None,
            weapon0: None,
            weapon1: None,
        };
        let mut sim = Sim::reset_active(
            SimConfig {
                combat_pace: CombatPace::Raid,
                abilities: crate::abilities::Mode::Full,
                faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
                wish_lock_ms: 0.,
                mob_mode: if arena.map.layers().is_some() {
                    crate::mob_runtime::MobMode::Pve
                } else {
                    SimConfig::default().mob_mode
                },
                initial_loot: arena.map.layers().is_some(),
                consumables: arena.map.layers().is_some(),
                ..Default::default()
            },
            arena,
            Secrets::from_seed(23),
            &[seat("me", FactionId::Fire, me), seat("foe", foe, at)],
        );
        sim.step();
        sim
    }

    fn order(sim: &mut Sim, seat: usize, raw: RawCommand) {
        let id = sim.w.players[seat].id;
        sim.submit_unbudgeted(id, crate::validate(raw).unwrap())
            .unwrap();
    }

    /// Her armed press towards `a`: the length of the leap.
    fn way(sim: &mut Sim, a: f64) -> f64 {
        sim.w.players[0].roam.ready = true;
        let from = sim.w.players[0].pos();
        order(sim, 0, RawCommand::Attack { a, t: None });
        sim.step();
        order(sim, 0, RawCommand::Release { a, t: None });
        let to = leap_of(sim).expect("premise: she leaps").to;
        hypot(to.x - from.x, to.y - from.y)
    }

    fn smash_hits(sim: &mut Sim) -> bool {
        while leap_of(sim).is_some() {
            let before = sim.w.players[1].vitals.hp;
            sim.step();
            if leap_of(sim).is_none() {
                return sim.w.players[1].vitals.hp < before;
            }
        }
        unreachable!("premise: a leap in flight")
    }

    /// (unseen, seen, nobody there): the unseen foe leaves the leap as long as an empty lane does, the seen one stops it
    /// at the gap, and the smash meets both.
    fn compare(mut unseen: Sim, mut seen: Sim, mut empty: Sim, a: f64) {
        let free = way(&mut empty, a);
        assert!((free - FIRE_LEAP_WAY_MIN).abs() < 1e-6, "premise: {free}");
        assert_eq!(way(&mut unseen, a), free, "nothing tells of the unseen foe");
        let short = way(&mut seen, a);
        assert!(
            (short - (foe_at() - FIRE_LEAP_STOP)).abs() < 1e-6,
            "a seen foe stops her at the gap, not at {short}"
        );
        assert!(smash_hits(&mut unseen), "the blow meets the unseen foe");
        assert!(smash_hits(&mut seen), "the blow meets the seen foe");
    }

    #[test]
    fn a_foe_hidden_by_a_bush_never_shortens_the_leap() {
        let export: crate::mapdata::MapExport =
            serde_json::from_str(include_str!("../mapdata/fixtures/seed1.map.json")).unwrap();
        let arena = export.validate().unwrap().into_arena().unwrap();
        // A bush tile with a free way of foe_at() to it from open ground, away from every camp.
        let (map, layers) = (&arena.map, arena.map.layers().unwrap());
        let bush = |p: Vec2| layers.bush_at_world(p.x, p.y);
        let (me, foe, a) = (0..map.w * map.h)
            .map(|i| {
                Vec2::new(
                    (f64::from(i % map.w) + 0.5) * TILE,
                    (f64::from(i / map.w) + 0.5) * TILE,
                )
            })
            .filter(|&at| bush(at) != 0)
            .flat_map(|at| {
                [0., 0.5, 1., 1.5].map(|half_turns| {
                    let a = half_turns * crate::math::PI;
                    let me = Vec2::new(at.x - cos(a) * foe_at(), at.y - sin(a) * foe_at());
                    (me, at, a)
                })
            })
            .find(|&(me, at, _)| {
                bush(me) == 0
                    && Footprint::Disc(crate::constants::PLAYER_RADIUS)
                        .segment_clear(map, me, at, MASK_MOVE)
                    && layers
                        .data()
                        .camps
                        .iter()
                        .all(|c| hypot(c.x - me.x, c.y - me.y) > 10. * TILE)
            })
            .expect("the fixture has such a bush");
        let far = arena.spawns.iter().copied();
        let far = far
            .max_by_key(|s| hypot(s.x - me.x, s.y - me.y) as i64)
            .unwrap();
        let hidden = pair(arena.clone(), me, FactionId::Holy, foe);
        let empty = pair(arena, me, FactionId::Holy, far);
        // The same foe gives itself away by an attack into the air.
        let mut seen = hidden.clone();
        order(&mut seen, 1, RawCommand::Attack { a, t: None });
        seen.step();
        order(&mut seen, 1, RawCommand::Release { a, t: None });
        seen.step();
        compare(hidden, seen, empty, a);
    }

    #[test]
    fn a_foe_hidden_by_an_ability_never_shortens_the_leap() {
        let arena = crate::arenas::practice_arena();
        // Open floor between two rows of pillars.
        let me = Vec2::new(8.5 * TILE, 9.5 * TILE);
        let foe = Vec2::new(me.x + foe_at(), me.y);
        let seen = pair(arena.clone(), me, FactionId::Plague, foe);
        let empty = pair(arena.clone(), me, FactionId::Plague, arena.spawns[3]);
        let mut hidden = seen.clone();
        order(
            &mut hidden,
            1,
            RawCommand::Cast {
                slot: crate::abilities::Slot::Wish,
                x: foe.x,
                y: foe.y,
                id: None,
                t: None,
                seq: None,
            },
        );
        for _ in 0..40 {
            let p = &hidden.w.players[1];
            if crate::status_runtime::hidden(&p.statuses.instances, hidden.w.server_time) {
                break;
            }
            hidden.step();
        }
        let p = &hidden.w.players[1];
        assert!(
            crate::status_runtime::hidden(&p.statuses.instances, hidden.w.server_time),
            "premise: the ability hides"
        );
        compare(hidden, seen, empty, 0.);
    }
}
