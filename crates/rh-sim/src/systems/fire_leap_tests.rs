//! P-FIRE-LEAP-1 oracle: an armed Fire player's first melee attack leaps towards its aim and lands as one ordinary swing.
//! An intentional difference from legacy (`packages/server/src/sim/weapons.ts` lands a player's swing in the press's own
//! tick). Every expectation reads the `FIRE_LEAP_*` constants, so the numbers can be retuned (flight 250 to 500 ms)
//! without touching this file. `guard_*` tests are green before the packet and must stay green.
use super::displace;
use super::fire_leap::*;
use super::fire_roam::Roam;
use crate::constants::{FIRE_ROAM_RAMP_MS, TIE_EPS_MS, TILE};
use crate::map::{TILE_LOW, TILE_WALL};
use crate::math::{cos, hypot, sin, PI};
use crate::state::{ActionKind, PendingAction};
use crate::status_runtime::{FieldKind, StatusApply, StatusKind, StatusSource};
use crate::{
    Arena, CombatPace, Event, FactionId, FactionMode, FrostWish, Placement, PlayerId, RawCommand,
    Secrets, Sim, SimConfig, Status, TileMap, Vec2, WeaponId,
};

const MELEE: [Option<WeaponId>; 4] = [
    None,
    Some(WeaponId::Sword),
    Some(WeaponId::Shield),
    Some(WeaponId::Axe),
];
const W: u32 = 60;
const H: u32 = 30;
/// Her start: the middle of tile (20, 15).
const START: Vec2 = Vec2 {
    x: 20.5 * TILE,
    y: 15.5 * TILE,
};
/// A place out of everybody's way.
const FAR: Vec2 = Vec2 {
    x: 50.5 * TILE,
    y: 5.5 * TILE,
};
const NEAR_EPS: f64 = 0.05;

// ---- the room ----

fn config() -> SimConfig {
    SimConfig {
        combat_pace: CombatPace::Raid,
        abilities: crate::abilities::Mode::Full,
        faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
        frost_wish: FrostWish::Wall,
        wish_lock_ms: 0.,
        consumables: false,
        ..SimConfig::default()
    }
}

/// An open room; `blocked` tiles get the given class.
fn map(blocked: &[(u32, u32, u8)]) -> TileMap {
    let mut tiles = vec![0; (W * H) as usize];
    for &(x, y, class) in blocked {
        tiles[(y * W + x) as usize] = class;
    }
    TileMap::new(W, H, tiles).unwrap()
}

type Seat = (FactionId, Option<WeaponId>, Vec2);

fn room_in(config: SimConfig, map: TileMap, seats: &[Seat]) -> Sim {
    let placements: Vec<_> = seats
        .iter()
        .enumerate()
        .map(|(i, &(faction, weapon0, at))| Placement {
            profile: format!("p{i}"),
            faction,
            bot: false,
            at,
            hp: None,
            weapon0,
            weapon1: None,
        })
        .collect();
    let arena = Arena {
        map,
        spawns: placements.iter().map(|p| p.at).collect(),
    };
    let mut sim = Sim::reset_active(config, arena, Secrets::from_seed(23), &placements);
    sim.step();
    sim
}

/// Eldra with `weapon` at [`START`], armed but without speed, and a Holy rival at `rival`.
fn duel(weapon: Option<WeaponId>, rival: Vec2) -> Sim {
    let mut sim = room_in(
        config(),
        map(&[]),
        &[
            (FactionId::Fire, weapon, START),
            (FactionId::Holy, Some(WeaponId::Sword), rival),
        ],
    );
    arm(&mut sim, 0.);
    sim
}

/// Arms seat 0's burst; `rested_ms` out of combat sets her charge (speed).
fn arm(sim: &mut Sim, rested_ms: f64) {
    sim.w.players[0].roam = Roam {
        last_combat_at: Some(sim.w.server_time - rested_ms),
        ready: true,
    };
}

fn id(sim: &Sim, i: usize) -> PlayerId {
    sim.players()[i].id
}

fn pos(sim: &Sim, i: usize) -> Vec2 {
    sim.players()[i].pos()
}

fn at(from: Vec2, a: f64, d: f64) -> Vec2 {
    Vec2::new(from.x + cos(a) * d, from.y + sin(a) * d)
}

fn dist(a: Vec2, b: Vec2) -> f64 {
    hypot(a.x - b.x, a.y - b.y)
}

fn order(sim: &mut Sim, i: usize, raw: RawCommand) {
    let who = id(sim, i);
    sim.submit_unbudgeted(who, crate::validate(raw).unwrap())
        .unwrap();
}

fn walk_to(sim: &mut Sim, to: Vec2) {
    order(
        sim,
        0,
        RawCommand::Move {
            x: to.x,
            y: to.y,
            seq: None,
        },
    );
}

/// A click: the press's own step, with the trigger let go in the step after.
fn press(sim: &mut Sim, i: usize, a: f64) -> Vec<Event> {
    order(sim, i, RawCommand::Attack { a, t: None });
    let ev = sim.step();
    order(sim, i, RawCommand::Release { a, t: None });
    ev
}

fn swings(ev: &[Event], who: PlayerId) -> usize {
    ev.iter()
        .filter(|e| matches!(e, Event::Swing { by, .. } if *by == who))
        .count()
}

fn action(sim: &Sim) -> Option<PendingAction> {
    sim.players()[0].weapon.action
}

fn leaping(sim: &Sim) -> bool {
    action(sim).is_some_and(|a| a.leap.is_some())
}

/// Steps from the press's step to the smash's.
fn flight_steps(sim: &Sim) -> usize {
    let tick = f64::from(sim.tick_ms());
    ((FIRE_LEAP_FLIGHT_MS - TIE_EPS_MS) / tick).ceil() as usize
}

/// Seat 0 presses towards `a`: she must leave the ground without a hit.
fn take_off(sim: &mut Sim, a: f64) {
    let ev = press(sim, 0, a);
    assert!(leaping(sim), "an armed Fire melee attack starts a leap");
    assert_eq!(swings(&ev, id(sim, 0)), 0, "no blow at the press");
}

/// Flies to the end; the smash's own step is the last one played. Its events.
fn land(sim: &mut Sim) -> Vec<Event> {
    let me = id(sim, 0);
    for n in 1..flight_steps(sim) {
        let ev = sim.step();
        assert_eq!(swings(&ev, me), 0, "step {n}: still in the air");
        assert!(leaping(sim), "step {n}: still in the air");
    }
    let ev = sim.step();
    assert_eq!(swings(&ev, me), 1, "one smash, when the flight is over");
    assert!(!leaping(sim), "the leap ends with the smash");
    ev
}

fn rest(sim: &mut Sim, steps: usize) -> Vec<Event> {
    (0..steps).flat_map(|_| sim.step()).collect()
}

fn hp(sim: &Sim, i: usize) -> f64 {
    sim.players()[i].vitals.hp
}

fn armed(sim: &Sim) -> bool {
    sim.players()[0].roam.ready
}

fn afflict(sim: &mut Sim, kind: StatusKind, ms: f64) {
    let (me, by) = (id(sim, 0), id(sim, 1));
    sim.with_cx(|cx| {
        let name = cx.w.roster.label(by).cloned().unwrap();
        super::status::operations::apply_with(
            cx.k,
            cx.w,
            cx.ev,
            me,
            StatusApply {
                kind,
                ms,
                source: StatusSource {
                    id: Some(by),
                    name,
                    owner_id: None,
                },
                ability: None,
                tag: None,
                value: None,
                add: None,
                data: None,
            },
            false,
            cx.stats,
        );
    });
}

// ---- when, where, how far ----

#[test]
fn an_armed_fire_melee_attack_is_announced_flies_and_lands_once() {
    for tick_ms in [50, 25] {
        for weapon in MELEE {
            let mut sim = room_in(
                SimConfig {
                    tick_ms,
                    ..config()
                },
                map(&[]),
                &[
                    (FactionId::Fire, weapon, START),
                    (FactionId::Holy, None, FAR),
                ],
            );
            arm(&mut sim, 0.);
            let me = id(&sim, 0);
            let t0 = sim.server_time() + f64::from(tick_ms);
            let ev = press(&mut sim, 0, 0.);
            let ms = ev.iter().find_map(|e| match e {
                Event::Windup { by, ms, .. } if *by == me => Some(*ms),
                _ => None,
            });
            assert_eq!(
                ms,
                Some(FIRE_LEAP_FLIGHT_MS),
                "{weapon:?}: everybody who sees her is told the flight time at the press"
            );
            assert!(leaping(&sim), "{weapon:?} at {tick_ms} ms leaps");
            let a = action(&sim).unwrap();
            assert_eq!(a.kind, ActionKind::Swing);
            assert_eq!(a.started_at, t0);
            assert_eq!(a.lands_at, t0 + FIRE_LEAP_FLIGHT_MS);
            land(&mut sim);
            let ready = sim.players()[0].weapon.ready_at;
            assert!(ready > sim.server_time(), "{weapon:?}: the cooldown runs");
            let ev = rest(&mut sim, 40);
            assert_eq!(swings(&ev, me), 0, "{weapon:?}: a click is one smash");
        }
    }
}

#[test]
fn a_standing_leap_goes_the_short_way_along_the_aim_at_an_even_speed() {
    for a in [0., 0.7, 2.5, -PI / 2., PI] {
        let mut sim = duel(Some(WeaponId::Axe), FAR);
        take_off(&mut sim, a);
        let steps = flight_steps(&sim);
        let per_step = FIRE_LEAP_WAY_MIN / (FIRE_LEAP_FLIGHT_MS / 50.);
        let mut last = START;
        for n in 1..=steps {
            let p = pos(&sim, 0);
            assert!(
                dist(last, p) <= per_step + NEAR_EPS,
                "aim {a}, step {n}: no jump in the way"
            );
            assert!(dist(last, p) > 0., "aim {a}, step {n}: she moves");
            assert!(
                (sim.players()[0].body.facing - a).abs() < 1e-9,
                "faces the aim"
            );
            last = p;
            if n < steps {
                sim.step();
            }
        }
        let end = at(START, a, FIRE_LEAP_WAY_MIN);
        assert!(dist(last, end) < NEAR_EPS, "aim {a}: {last:?} not {end:?}");
        sim.step();
        assert!(dist(pos(&sim, 0), end) < NEAR_EPS, "she stands there");
    }
}

/// The way is the larger of the short way and her own speed along the aim times the flight, never above the long way.
#[test]
fn a_running_leap_keeps_her_speed_and_a_sideways_or_backward_one_does_not() {
    for rested in [0., FIRE_ROAM_RAMP_MS] {
        // The angle between her run (east) and the aim.
        for a in [0., PI / 4., PI / 2., PI] {
            let mut sim = duel(Some(WeaponId::Sword), FAR);
            arm(&mut sim, rested);
            walk_to(&mut sim, Vec2::new(START.x + 14. * TILE, START.y));
            rest(&mut sim, 5);
            let before = pos(&sim, 0);
            sim.step();
            let from = pos(&sim, 0);
            let speed = (from.x - before.x) / 0.05;
            assert!(speed > 100., "premise: she runs ({speed})");
            take_off(&mut sim, a);
            for _ in 1..flight_steps(&sim) {
                sim.step();
            }
            let way = (speed * cos(a) * FIRE_LEAP_FLIGHT_MS / 1000.)
                .clamp(FIRE_LEAP_WAY_MIN, FIRE_LEAP_WAY_MAX);
            let end = at(from, a, way);
            assert!(
                dist(pos(&sim, 0), end) < 0.5,
                "rested {rested}, aim {a}: at {:?}, not {end:?} (way {way})",
                pos(&sim, 0)
            );
        }
    }
}

#[test]
fn walls_and_low_ground_stop_the_leap() {
    // Lava, water, holes and fences are all LOW: whatever stops a walk stops a leap.
    for class in [TILE_WALL, TILE_LOW] {
        let blocked: Vec<_> = (10..20).map(|y| (21, y, class)).collect();
        let mut sim = room_in(
            config(),
            map(&blocked),
            &[
                (FactionId::Fire, Some(WeaponId::Sword), START),
                (FactionId::Holy, None, FAR),
            ],
        );
        arm(&mut sim, 0.);
        take_off(&mut sim, 0.);
        let edge = 21. * TILE;
        for _ in 0..flight_steps(&sim) + 2 {
            let p = pos(&sim, 0);
            assert!(
                p.x <= edge - crate::constants::PLAYER_RADIUS + 0.5,
                "class {class}: {p:?}"
            );
            sim.step();
        }
        assert!(pos(&sim, 0).x > START.x + 1., "she used the free way");
    }
}

/// A Frost Wall that rises in her way after the press stops her at its edge (the ground is read on every step).
#[test]
fn a_wall_raised_in_flight_stops_the_leap() {
    let mut sim = room_in(
        config(),
        map(&[]),
        &[
            (FactionId::Fire, Some(WeaponId::Sword), START),
            (
                FactionId::Frost,
                None,
                Vec2::new(START.x - 4. * TILE, START.y),
            ),
        ],
    );
    let wall_x = START.x + 2. * TILE;
    let walls = |s: &Sim| {
        s.w.abilities.as_ref().map_or(0, |a| {
            a.fields
                .iter()
                .filter(|f| f.kind == FieldKind::Wall)
                .count()
        })
    };
    order(
        &mut sim,
        1,
        RawCommand::Cast {
            slot: crate::abilities::Slot::Wish,
            x: wall_x,
            y: START.y,
            id: None,
            t: None,
            seq: None,
        },
    );
    // Press as late as possible before the wall stands: find its step on a copy.
    let mut probe = sim.clone();
    let mut rises = 0;
    while walls(&probe) == 0 {
        probe.step();
        rises += 1;
        assert!(rises < 100, "premise: the wall rises");
    }
    rest(&mut sim, rises - 2);
    arm(&mut sim, 0.);
    // A long leap, to need the ground the wall takes.
    let v = FIRE_LEAP_WAY_MAX / FIRE_LEAP_FLIGHT_MS * 50.;
    let now = sim.server_time();
    let p = &mut sim.w.players[0];
    p.body.history.reset(crate::state::Sample {
        t: now - 50.,
        x: START.x - v,
        y: START.y,
    });
    p.body.history.record_at_step(now, START.x, START.y, 50.);
    take_off(&mut sim, 0.);
    let edge = (wall_x / TILE).floor() * TILE;
    let to = action(&sim).unwrap().leap.unwrap().to;
    assert!(
        to.x > edge,
        "premise: the way at the press crosses the wall"
    );
    for _ in 0..flight_steps(&sim) + 2 {
        sim.step();
        assert!(pos(&sim, 0).x < edge, "inside the wall: {:?}", pos(&sim, 0));
    }
    assert_eq!(walls(&sim), 1, "premise: the wall stands");
}

#[test]
fn she_lands_short_of_a_foe_in_the_way() {
    let ahead = |d: f64, side: f64| Vec2::new(START.x + d, START.y + side);
    let free = START.x + FIRE_LEAP_WAY_MIN;
    for (foe, x) in [
        // In the way: her centre stops FIRE_LEAP_STOP from the foe's.
        (ahead(50., 0.), START.x + 50. - FIRE_LEAP_STOP),
        // So close that there is no way to go: she leaps on the spot.
        (ahead(FIRE_LEAP_STOP - 4., 0.), START.x),
        // Beyond the way, beside it, behind her: no stop.
        (ahead(FIRE_LEAP_WAY_MIN + FIRE_LEAP_STOP + 4., 0.), free),
        (ahead(30., FIRE_LEAP_STOP + 4.), free),
        (ahead(-30., 0.), free),
    ] {
        let mut sim = duel(Some(WeaponId::Sword), foe);
        take_off(&mut sim, 0.);
        land(&mut sim);
        let p = pos(&sim, 0);
        assert!(
            (p.x - x).abs() < NEAR_EPS && (p.y - START.y).abs() < NEAR_EPS,
            "foe at {foe:?}: landed at {p:?}, not x {x}"
        );
    }
}

// ---- the blow ----

/// The weapon's own reach, measured from the landing point. The sender's lag does not put her back into the air.
#[test]
fn the_smash_reaches_from_the_landing_point() {
    // Sword: reach 112 plus the target's 12.
    let limit = FIRE_LEAP_WAY_MIN + 112. + 12.;
    for lag in [0., 200.] {
        for (d, hit) in [(limit - 3., true), (limit + 3., false)] {
            let mut sim = duel(Some(WeaponId::Sword), Vec2::new(START.x + d, START.y));
            rest(&mut sim, 6);
            arm(&mut sim, 0.);
            let full = hp(&sim, 1);
            let t = sim.server_time() - lag;
            order(&mut sim, 0, RawCommand::Attack { a: 0., t: Some(t) });
            sim.step();
            order(&mut sim, 0, RawCommand::Release { a: 0., t: None });
            assert!(leaping(&sim), "premise: a leap");
            land(&mut sim);
            assert_eq!(hp(&sim, 1) < full, hit, "lag {lag}, foe at {d}");
        }
    }
}

/// The smash and the burst together take exactly what the same blow takes today.
#[test]
fn the_damage_is_the_blow_plus_the_burst_as_today() {
    for weapon in MELEE {
        let foe = Vec2::new(START.x + 60., START.y);
        let mut leap = duel(weapon, foe);
        take_off(&mut leap, 0.);
        land(&mut leap);
        assert!(armed(&leap) != (hp(&leap, 1) < leap.players()[1].vitals.max_hp));
        rest(&mut leap, 4);
        let taken = leap.players()[1].vitals.max_hp - hp(&leap, 1);

        // Today's blow: the same packet, armed, landing in the next step without a flight.
        let mut plain = duel(weapon, foe);
        let now = plain.server_time();
        let kits = plain.k.kits;
        let p = &mut plain.w.players[0];
        let held = p.active_weapon();
        let packet = crate::modifiers::packet(kits, &p.core, held);
        p.weapon.action = Some(PendingAction {
            target: None,
            kind: ActionKind::Swing,
            weapon: held,
            started_at: now,
            lands_at: now + 50.,
            a: 0.,
            packet,
            roam_armed: true,
            range_mult: 1.,
            leap: None,
        });
        rest(&mut plain, 5);
        let today = plain.players()[1].vitals.max_hp - hp(&plain, 1);
        assert!(today > 0. && !armed(&plain), "premise: today's burst lands");
        assert!(
            (taken - today).abs() < 1e-6,
            "{weapon:?}: {taken} against {today}"
        );
        assert!(!armed(&leap), "{weapon:?}: the landed smash uses the burst");
    }
}

#[test]
fn a_miss_keeps_the_burst_and_costs_the_cooldown() {
    let foe = Vec2::new(START.x + 100., START.y);
    let mut sim = duel(Some(WeaponId::Sword), foe);
    take_off(&mut sim, 0.);
    let ready = sim.players()[0].weapon.ready_at;
    // The foe gets away while she is in the air.
    let rival = id(&sim, 1);
    sim.with_cx(|cx| displace::apply(cx.k, cx.w, cx.pf, rival, FAR));
    let full = hp(&sim, 1);
    land(&mut sim);
    assert_eq!(hp(&sim, 1), full);
    assert!(armed(&sim), "a missed leap keeps the burst");
    assert_eq!(sim.players()[0].weapon.ready_at, ready);
    // The next attack leaps again.
    while sim.server_time() < ready {
        sim.step();
    }
    take_off(&mut sim, 0.);
}

/// With the trigger held and an attack rate faster than the flight, nothing else starts in the smash's own step: the
/// burst is only spent later in that step, so a blow started there would read "armed" and leap a second time.
#[test]
fn a_held_trigger_never_leaps_twice_on_one_burst() {
    let mut sim = duel(None, Vec2::new(START.x + 50., START.y));
    order(&mut sim, 0, RawCommand::Attack { a: 0., t: None });
    sim.step();
    assert!(leaping(&sim), "premise: a leap");
    assert!(
        sim.players()[0].weapon.ready_at > action(&sim).unwrap().lands_at,
        "the next attack is ready after the smash, not with it"
    );
    land(&mut sim);
    assert!(!armed(&sim));
    let me = id(&sim, 0);
    let mut later = 0;
    for _ in 0..40 {
        later += swings(&sim.step(), me);
        assert!(
            !leaping(&sim),
            "the burst is spent: blows are instant again"
        );
    }
    assert!(later > 0, "the held trigger goes on striking");
}

// ---- broken off ----

#[test]
fn a_stagger_a_stun_a_shove_and_a_swap_break_the_leap_off_and_keep_the_burst() {
    for cause in ["stagger", "stun", "shove", "swap"] {
        // Out of her sword's reach for the whole test but for the one who must strike her.
        let foe = Vec2::new(START.x - 60., START.y);
        let mut sim = duel(Some(WeaponId::Sword), foe);
        let me = id(&sim, 0);
        take_off(&mut sim, 0.);
        let ready = sim.players()[0].weapon.ready_at;
        let mut ev = Vec::new();
        match cause {
            "stagger" => ev.extend(press(&mut sim, 1, 0.)),
            "stun" => afflict(&mut sim, StatusKind::Stun, 100.),
            "shove" => {
                let to = Vec2::new(START.x, START.y + 40.);
                sim.with_cx(|cx| displace::apply(cx.k, cx.w, cx.pf, me, to));
            }
            _ => order(&mut sim, 0, RawCommand::Swap { slot: Some(1) }),
        }
        ev.extend(sim.step());
        assert!(!leaping(&sim), "{cause}: the leap is over");
        let fell = pos(&sim, 0);
        let left = flight_steps(&sim) + 4;
        ev.extend(rest(&mut sim, left));
        assert_eq!(swings(&ev, me), 0, "{cause}: no smash");
        assert!(armed(&sim), "{cause}: the burst stays armed");
        assert!(
            dist(pos(&sim, 0), fell) < NEAR_EPS,
            "{cause}: she stays where it caught her"
        );
        assert!(
            sim.players()[0].weapon.ready_at >= ready,
            "{cause}: the cooldown is not given back"
        );
        if matches!(cause, "stagger" | "shove") {
            assert!(
                ev.iter().any(|e| matches!(e,
                    Event::AttackCancelled { id } | Event::Stagger { id } if *id == me)),
                "{cause}: whoever sees her is told that no blow comes"
            );
        }
    }
}

#[test]
fn a_kill_in_flight_ends_the_leap() {
    let mut sim = duel(Some(WeaponId::Axe), Vec2::new(START.x + 90., START.y));
    let me = id(&sim, 0);
    take_off(&mut sim, 0.);
    sim.w.players[0].vitals.hp = 1.;
    let mut ev = press(&mut sim, 1, PI);
    assert_ne!(sim.players()[0].status, Status::Alive, "premise: killed");
    let left = flight_steps(&sim) + 2;
    ev.extend(rest(&mut sim, left));
    assert!(!leaping(&sim));
    assert_eq!(swings(&ev, me), 0, "the dead do not smash");
}

/// A root takes the rest of the way, not the blow (as a root today stops the walk and not the weapon); a slow changes
/// nothing for a body in the air.
#[test]
fn a_root_holds_her_on_the_way_and_a_slow_does_not() {
    for kind in [StatusKind::Root, StatusKind::SlowMove] {
        let mut sim = duel(Some(WeaponId::Sword), FAR);
        take_off(&mut sim, 0.);
        sim.step();
        let held = pos(&sim, 0);
        afflict(&mut sim, kind, 2_000.);
        for _ in 2..flight_steps(&sim) {
            sim.step();
            assert!(leaping(&sim), "{kind:?}: the blow still comes");
        }
        let ev = sim.step();
        assert_eq!(swings(&ev, id(&sim, 0)), 1, "{kind:?}: and lands on time");
        let x = match kind {
            StatusKind::Root => held.x,
            _ => START.x + FIRE_LEAP_WAY_MIN,
        };
        assert!((pos(&sim, 0).x - x).abs() < NEAR_EPS, "{kind:?}");
    }
}

// ---- the walk around it ----

/// Orders given before and during the flight wait for the ground: the flight ignores them, then she walks to the goal,
/// around the wall beside which the leap set her down.
#[test]
fn walk_orders_wait_for_the_landing_and_never_cut_through_a_wall() {
    // A wall just east of her; the goal lies behind it, and the leap (south, along the wall) moves her off any path that
    // was planned from where she stood.
    let blocked: Vec<_> = (13..20).map(|y| (21, y, TILE_WALL)).collect();
    let goal = Vec2::new(START.x + 3. * TILE, START.y);
    for in_flight in [false, true] {
        let mut sim = room_in(
            config(),
            map(&blocked),
            &[
                (FactionId::Fire, Some(WeaponId::Sword), START),
                (FactionId::Holy, None, FAR),
            ],
        );
        arm(&mut sim, 0.);
        if !in_flight {
            walk_to(&mut sim, goal);
            sim.step();
        }
        let from = pos(&sim, 0);
        take_off(&mut sim, PI / 2.);
        if in_flight {
            walk_to(&mut sim, goal);
        }
        for _ in 1..flight_steps(&sim) {
            sim.step();
        }
        let p = pos(&sim, 0);
        assert!((p.x - from.x).abs() < NEAR_EPS, "no walking in the air");
        assert!(p.y > from.y + FIRE_LEAP_WAY_MIN - NEAR_EPS);
        for _ in 0..120 {
            sim.step();
            let p = pos(&sim, 0);
            assert!(
                crate::geometry::circle_clear(
                    &sim.arena().map,
                    p,
                    crate::constants::PLAYER_RADIUS - 1.,
                    crate::map::MASK_MOVE
                ),
                "in the wall at {p:?}"
            );
        }
        assert!(dist(pos(&sim, 0), goal) < 2., "she walks on to the goal");
    }
}

// ---- state ----

#[test]
fn a_leap_saved_in_mid_flight_goes_on_identically() {
    let mut sim = duel(Some(WeaponId::Axe), Vec2::new(START.x + 90., START.y));
    take_off(&mut sim, 0.3);
    for step in 0..=flight_steps(&sim) {
        let cp = serde_json::to_value(&sim).unwrap();
        let mut back = Sim::restore(cp).unwrap_or_else(|e| panic!("step {step}: {e:?}"));
        assert_eq!(back.state_hash(), sim.state_hash(), "step {step}");
        let mut on = sim.clone();
        for _ in 0..30 {
            assert_eq!(back.step(), on.step(), "from step {step}");
            assert_eq!(back.state_hash(), on.state_hash(), "from step {step}");
        }
        sim.step();
    }
    sim.check_layout().unwrap();
}

#[test]
fn the_hash_sees_every_leap_field_and_a_restore_refuses_an_impossible_leap() {
    let mut sim = duel(Some(WeaponId::Sword), FAR);
    take_off(&mut sim, 0.);
    let h = sim.state_hash();
    let with = |f: &dyn Fn(&mut PendingAction)| {
        let mut s = sim.clone();
        f(s.w.players[0].weapon.action.as_mut().unwrap());
        s
    };
    for changed in [
        with(&|a| a.leap = None),
        with(&|a| a.leap.as_mut().unwrap().to.x += 1.),
        with(&|a| a.leap.as_mut().unwrap().to.y += 1.),
        with(&|a| a.leap.as_mut().unwrap().displace_seq ^= 1),
    ] {
        assert_ne!(changed.state_hash(), h);
    }
    let refused = |s: &Sim| Sim::restore(serde_json::to_value(s).unwrap()).is_err();
    assert!(!refused(&sim));
    assert!(refused(&with(&|a| a.roam_armed = false)), "an unarmed leap");
    assert!(
        refused(&with(
            &|a| a.leap.as_mut().unwrap().to.x += 2. * FIRE_LEAP_WAY_MAX
        )),
        "a landing beyond the longest way"
    );
    let mut legacy = serde_json::to_value(&sim).unwrap();
    legacy["statics"]["config"]
        .as_object_mut()
        .unwrap()
        .remove("combat_pace");
    assert!(
        Sim::restore(legacy).is_err(),
        "a leap in a world that does not play it"
    );
}

// ---- who does not leap ----

struct Digest(u64);

impl Digest {
    fn word(&mut self, v: u64) {
        for b in v.to_le_bytes() {
            self.0 = (self.0 ^ u64::from(b)).wrapping_mul(0x0000_0100_0000_01b3);
        }
    }
}

/// A scripted 6 s fight: seat 0 runs in, strikes with the trigger held, turns and leaves. Positions, the weapon clock
/// and the times of all blows and hits (no damage numbers, so a balance change does not move it).
fn script(config: SimConfig, faction: FactionId, weapon: Option<WeaponId>, ready: bool) -> u64 {
    let mut sim = room_in(
        config,
        map(&[(26, 12, TILE_WALL), (26, 13, TILE_LOW)]),
        &[
            (faction, weapon, START),
            (
                FactionId::Holy,
                None,
                Vec2::new(START.x + 6. * TILE, START.y),
            ),
        ],
    );
    if ready {
        arm(&mut sim, 0.);
    }
    let me = id(&sim, 0);
    let mut d = Digest(0xcbf2_9ce4_8422_2325);
    walk_to(&mut sim, Vec2::new(START.x + 4. * TILE, START.y));
    for n in 0..120 {
        match n {
            15 => order(&mut sim, 0, RawCommand::Attack { a: 0., t: None }),
            60 => order(&mut sim, 0, RawCommand::Release { a: 0., t: None }),
            70 => walk_to(&mut sim, START),
            90 => order(&mut sim, 0, RawCommand::Attack { a: PI, t: None }),
            91 => order(&mut sim, 0, RawCommand::Release { a: PI, t: None }),
            _ => {}
        }
        let ev = sim.step();
        assert!(!leaping(&sim), "{faction:?} {weapon:?} armed {ready} leaps");
        for e in &ev {
            match e {
                Event::Swing { by, .. } if *by == me => d.word(1),
                Event::Hit { .. } => d.word(2),
                Event::Windup { by, ms, .. } if *by == me => {
                    d.word(3);
                    if !matches!(weapon, Some(WeaponId::Wand)) {
                        assert_eq!(*ms, 0., "only a leap announces a player's melee blow ahead");
                    }
                }
                _ => {}
            }
        }
        let p = &sim.players()[0];
        for v in [p.pos().x, p.pos().y, p.weapon.ready_at] {
            d.word((v * 1000.).round() as i64 as u64);
        }
        d.word(n);
    }
    d.0
}

/// Pinned on this packet's base (`tmp/world-merge-1223n` @ 51bc62e9a), before any leap code.
#[test]
fn guard_nobody_else_leaps_and_nothing_else_moves() {
    let mut got = Vec::new();
    for weapon in MELEE
        .into_iter()
        .chain([Some(WeaponId::Bow), Some(WeaponId::Wand)])
    {
        let mut d = Digest(0xcbf2_9ce4_8422_2325);
        for faction in FactionId::ALL {
            // Fire: unarmed. The others: the armed flag cannot stay on them, so it is not set.
            d.word(script(config(), faction, weapon, false));
        }
        got.push(d.0);
    }
    // Armed Fire with a ranged weapon, and armed Fire in a world without the leap (every parity world).
    got.push(script(config(), FactionId::Fire, Some(WeaponId::Bow), true));
    got.push(script(
        config(),
        FactionId::Fire,
        Some(WeaponId::Wand),
        true,
    ));
    let legacy = SimConfig {
        combat_pace: CombatPace::Legacy,
        ..config()
    };
    for weapon in MELEE {
        got.push(script(legacy.clone(), FactionId::Fire, weapon, true));
    }
    assert_eq!(got, PINNED, "now {got:#018x?}");
}

const PINNED: [u64; 12] = [
    0xf8fdfed9de1fc097,
    0x5272e5084a6f516f,
    0x720e82d7d1824c34,
    0x17de4bc07359e483,
    0x01caa2ac01c654d9,
    0x5ad8ba0753b2b7cd,
    0x9861753356894203,
    0xb956d73b51db8aa1,
    0x9b3b0180a7722a55,
    0x18f11a28c7632deb,
    0x8faa853cce7d0ca8,
    0x0848400d0bae9214,
];

// ---- the watchers ----

/// How often watchers are told that seat 0's announced blow does not come.
fn told(ev: &[Event], who: PlayerId) -> usize {
    ev.iter()
        .filter(|e| matches!(e, Event::AttackCancelled { id } if *id == who))
        .count()
}

/// The rest of the flight and a little more after `ev`: no blow, and exactly `n` words about it.
fn ends_with_word(sim: &mut Sim, mut ev: Vec<Event>, n: usize) {
    let me = id(sim, 0);
    ev.extend(sim.step());
    assert!(!leaping(sim), "the leap is over");
    assert_eq!(told(&ev, me), n, "at once, not when the flight would end");
    let left = flight_steps(sim) + 4;
    ev.extend(rest(sim, left));
    assert_eq!(swings(&ev, me), 0, "no smash");
    assert_eq!(told(&ev, me), n, "one end, one word");
    assert!(armed(sim), "the burst stays armed");
}

#[test]
fn a_stun_that_ends_a_leap_tells_the_watchers() {
    let mut sim = duel(Some(WeaponId::Sword), FAR);
    take_off(&mut sim, 0.);
    let before = sim.step();
    assert_eq!(told(&before, id(&sim, 0)), 0, "premise: still in the air");
    afflict(&mut sim, StatusKind::Stun, 100.);
    ends_with_word(&mut sim, Vec::new(), 1);
}

#[test]
fn a_swap_between_two_swords_that_ends_a_leap_tells_the_watchers() {
    let mut sim = duel(Some(WeaponId::Sword), FAR);
    sim.w.players[0].weapon.weapon1 = Some(WeaponId::Sword);
    take_off(&mut sim, 0.);
    order(&mut sim, 0, RawCommand::Swap { slot: Some(1) });
    ends_with_word(&mut sim, Vec::new(), 1);
    assert_eq!(sim.players()[0].weapon.slot, 1, "premise: she swapped");
}

#[test]
fn a_cannon_that_ends_a_leap_tells_the_watchers_once() {
    let mut sim = duel(Some(WeaponId::Sword), Vec2::new(START.x, START.y + 200.));
    let kind = crate::state::ContainerKind::Cannon;
    let cannon = super::items::add_container(&mut sim.w, kind, START, [None, None], 0, true);
    let row = sim.w.containers.iter_mut().find(|c| c.id == cannon);
    row.expect("the cannon stands").target = Some(FAR);
    take_off(&mut sim, 0.);
    order(
        &mut sim,
        0,
        RawCommand::Pickup {
            container_id: cannon,
        },
    );
    ends_with_word(&mut sim, Vec::new(), 1);
    assert!(
        dist(pos(&sim, 0), FAR) < TILE,
        "premise: the cannon took her"
    );
}

/// Only a leap is announced to everybody. A wand's cast and a bow's draw end as silently as they always did.
#[test]
fn guard_a_stun_or_a_swap_ends_an_ordinary_attack_without_a_word() {
    for weapon in [WeaponId::Wand, WeaponId::Bow] {
        for stun in [true, false] {
            let mut sim = duel(Some(weapon), FAR);
            sim.w.players[0].weapon.weapon1 = Some(WeaponId::Sword);
            let mut ev = press(&mut sim, 0, 0.);
            assert!(
                action(&sim).is_some_and(|a| a.leap.is_none()),
                "{weapon:?}: premise: an ordinary attack in the making"
            );
            if stun {
                afflict(&mut sim, StatusKind::Stun, 100.);
            } else {
                order(&mut sim, 0, RawCommand::Swap { slot: Some(1) });
            }
            ev.extend(sim.step());
            assert!(action(&sim).is_none(), "{weapon:?}: it is over");
            ev.extend(rest(&mut sim, 4));
            assert_eq!(told(&ev, id(&sim, 0)), 0, "{weapon:?}, stun {stun}");
        }
    }
}
