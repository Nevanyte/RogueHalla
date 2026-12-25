//! P-ZOMBIE-RISE-1 oracle: in the live world the Plague companion rises at the consumed body, idle and untouchable for
//! `PLAGUE_RISE_MS`, and winds his blow up for `PLAGUE_RAID_WINDUP_MS` at the same damage per second. An intentional
//! difference from legacy (`packages/server/src/sim/plagueZombies.ts` raises him at once beside the owner), which the
//! `corpse_*` parity fixtures keep pinning for the default world. The numbers can be retuned (rising 1.0 to 2.0 s,
//! wind-up 0.45 to 0.55 s) without touching this file.
use super::displace;
use super::plague_zombies::*;
use crate::constants::*;
use crate::map::{MASK_MOVE, TILE_WALL};
use crate::math::hypot;
use crate::mob_runtime::Mob;
use crate::observe::{observe, ActorKind};
use crate::state::PlagueCorpse;
use crate::{
    Arena, CombatPace, Event, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets,
    Sim, SimConfig, Status, TileMap, Vec2, WeaponId,
};

/// The Plague seat.
const OWNER: Vec2 = Vec2 {
    x: 20.5 * TILE,
    y: 15.5 * TILE,
};
/// A body at the edge of the owner's reach (24), away from every place beside him.
const BODY: Vec2 = Vec2 {
    x: OWNER.x + 16.,
    y: OWNER.y + 16.,
};
/// A Holy seat within everybody's blow of the body.
const RIVAL: Vec2 = Vec2 {
    x: BODY.x + 50.,
    y: BODY.y,
};

fn config(tick_ms: u32) -> SimConfig {
    SimConfig {
        tick_ms,
        combat_pace: CombatPace::Raid,
        faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
        ..SimConfig::default()
    }
}

/// Seats: the Plague owner, a Holy rival, and a third one far away whose bodies are the ones consumed.
fn room_in(config: SimConfig, blocked: &[(u32, u32)], rival: Vec2) -> Sim {
    let (w, h) = (60u32, 30u32);
    let mut tiles = vec![0; (w * h) as usize];
    for &(x, y) in blocked {
        tiles[(y * w + x) as usize] = TILE_WALL;
    }
    let seats: Vec<_> = [
        (FactionId::Plague, None, OWNER),
        (FactionId::Holy, Some(WeaponId::Axe), rival),
        (FactionId::Holy, None, Vec2::new(55. * TILE, 25. * TILE)),
    ]
    .into_iter()
    .enumerate()
    .map(|(i, (faction, weapon0, at))| Placement {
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
        map: TileMap::new(w, h, tiles).unwrap(),
        spawns: seats.iter().map(|p| p.at).collect(),
    };
    let mut sim = Sim::reset_active(config, arena, Secrets::from_seed(31), &seats);
    sim.step();
    sim
}

fn room(rival: Vec2) -> Sim {
    room_in(config(50), &[], rival)
}

fn id(sim: &Sim, i: usize) -> PlayerId {
    sim.players()[i].id
}

/// Lays a body at `at`; the owner consumes it in this step if he is within reach.
fn body(sim: &mut Sim, at: Vec2) -> Vec<Event> {
    let player = id(sim, 2);
    sim.w.plague_corpses.push(PlagueCorpse {
        player,
        x: at.x,
        y: at.y,
        owner_hatched: false,
    });
    let ev = sim.step();
    assert!(sim.w.plague_corpses.is_empty(), "premise: consumed");
    ev
}

fn companion(sim: &Sim) -> &Mob {
    let zid = zombie_of(&sim.w, id(sim, 0)).expect("a companion");
    sim.w.mobs.get(zid).unwrap()
}

fn rising(sim: &Sim) -> bool {
    let m = companion(sim);
    let up = m.zombie.as_ref().unwrap().rising_until.is_none();
    assert_eq!(
        up,
        m.status == Status::Alive || m.core.vitals.hp == 0.,
        "rising is Dead with health"
    );
    !up
}

/// Lays the body at [`BODY`] and checks that he rises.
fn raise(sim: &mut Sim) {
    body(sim, BODY);
    assert!(rising(sim), "a consumed body starts a rising");
}

/// Steps until he stands.
fn stand_up(sim: &mut Sim) {
    let tick = f64::from(sim.tick_ms());
    for _ in 0..(2. * PLAGUE_RISE_MS / tick) as usize {
        if !rising(sim) {
            return;
        }
        sim.step();
    }
    panic!("he never stands up");
}

fn order(sim: &mut Sim, i: usize, raw: RawCommand) {
    let who = id(sim, i);
    sim.submit_unbudgeted(who, crate::validate(raw).unwrap())
        .unwrap();
}

fn dist(a: Vec2, b: Vec2) -> f64 {
    hypot(a.x - b.x, a.y - b.y)
}

fn kill_companion(sim: &mut Sim) {
    let zid = companion(sim).core.id;
    let mut ev = Vec::new();
    hurt(&sim.k, &mut sim.w, &mut ev, zid, 1e9);
    assert_eq!(companion(sim).status, Status::Dead);
    assert_eq!(companion(sim).core.vitals.hp, 0.);
}

// ---- where and how long ----

#[test]
fn he_rises_at_the_body_and_stands_when_the_time_is_over() {
    for tick_ms in [50, 25] {
        let mut sim = room_in(config(tick_ms), &[], Vec2::new(900., 200.));
        raise(&mut sim);
        let start = sim.server_time();
        let end = start + PLAGUE_RISE_MS;
        let to_owner = crate::math::atan2(OWNER.y - BODY.y, OWNER.x - BODY.x);
        while sim.server_time() + TIE_EPS_MS < end {
            let m = companion(&sim);
            assert!(
                rising(&sim),
                "{tick_ms} ms: too early at {}",
                sim.server_time()
            );
            assert_eq!(m.status, Status::Dead);
            assert_eq!(m.core.vitals.hp, m.core.vitals.max_hp);
            assert_eq!(m.core.pos(), BODY, "{tick_ms} ms: at the body");
            assert!(
                (m.core.body.facing - to_owner).abs() < 1e-9,
                "{tick_ms} ms: facing the owner"
            );
            sim.step();
        }
        let m = companion(&sim);
        assert_eq!(m.status, Status::Alive, "{tick_ms} ms: he stands on time");
        assert!(!rising(&sim));
        assert_eq!(m.core.vitals.hp, m.core.vitals.max_hp);
        assert!(dist(m.core.pos(), BODY) < 12., "he starts from the body");
        let owner = id(&sim, 0);
        assert_eq!(
            sim.w.mobs.iter().filter(|m| m.owner == Some(owner)).count(),
            1
        );
    }
}

#[test]
fn a_body_in_a_tight_place_raises_him_on_the_nearest_free_ground() {
    // The body lies 4 units from a wall (a later wall, a shove): no fighter fits there.
    let wall: Vec<_> = (10..20).map(|y| (21, y)).collect();
    let mut sim = room_in(config(50), &wall, Vec2::new(900., 200.));
    let at = Vec2::new(21. * TILE - 4., OWNER.y);
    body(&mut sim, at);
    assert!(rising(&sim), "he rises");
    let p = companion(&sim).core.pos();
    assert!(crate::geometry::circle_clear(
        &sim.arena().map,
        p,
        PLAYER_RADIUS,
        MASK_MOVE
    ));
    assert!(p.x < 21. * TILE, "on the owner's side of the wall");
    // 8 units would do; the search may go in steps, but not to the far side of the owner.
    assert!(dist(p, at) <= 24., "near the body, not {p:?}");
}

// ---- idle and untouchable ----

#[test]
fn while_he_rises_he_neither_walks_nor_strikes_nor_can_be_hurt() {
    let mut sim = room(RIVAL);
    raise(&mut sim);
    let zid = companion(&sim).core.id;
    let zix = sim.w.fighter_idx(zid).unwrap();
    assert!(!sim.w.standing(zix), "nobody can target him");
    // The rival strikes at the body all the time; the owner strikes the rival (a call for help) and walks off.
    let west = crate::math::PI;
    order(&mut sim, 1, RawCommand::Attack { a: west, t: None });
    let a = crate::math::atan2(RIVAL.y - OWNER.y, RIVAL.x - OWNER.x);
    order(&mut sim, 0, RawCommand::Attack { a, t: None });
    let facing = companion(&sim).core.body.facing;
    let mut owner_hits = 0;
    let mut n = 0;
    while rising(&sim) {
        n += 1;
        if n == 4 {
            order(&mut sim, 0, RawCommand::Release { a, t: None });
            order(
                &mut sim,
                0,
                RawCommand::Move {
                    x: OWNER.x - 6. * TILE,
                    y: OWNER.y,
                    seq: None,
                },
            );
        }
        let mut dealt = Vec::new();
        let got = hurt(&sim.k, &mut sim.w, &mut dealt, zid, 50.);
        assert_eq!(got, 0., "damage finds nobody");
        for e in sim.step() {
            match e {
                Event::Hit { victim, by, .. } => {
                    assert_ne!(victim, zid, "he was hit");
                    assert_ne!(by, Some(zid), "he struck");
                    owner_hits += usize::from(by == Some(id(&sim, 0)));
                }
                Event::Windup { by, .. } | Event::Swing { by, .. } => assert_ne!(by, zid),
                Event::Death { id, .. } => assert_ne!(id, zid),
                _ => {}
            }
        }
        if rising(&sim) {
            assert_eq!(companion(&sim).core.pos(), BODY, "he stays at the body");
            assert_eq!(
                companion(&sim).core.body.facing,
                facing,
                "and does not turn"
            );
        }
        assert!(n < 100);
    }
    assert!(owner_hits > 0, "premise: the owner called for help");
    let m = companion(&sim);
    assert_eq!(m.core.vitals.hp, m.core.vitals.max_hp);
    // Now he can be hurt.
    let mut ev = Vec::new();
    assert_eq!(hurt(&sim.k, &mut sim.w, &mut ev, zid, 5.), 5.);
}

#[test]
fn an_owner_who_is_moved_away_does_not_take_the_rising_with_him() {
    let mut sim = room(Vec2::new(900., 200.));
    raise(&mut sim);
    let (owner, far) = (id(&sim, 0), Vec2::new(OWNER.x, OWNER.y - 8. * TILE));
    sim.with_cx(|cx| displace::apply(cx.k, cx.w, cx.pf, owner, far));
    while rising(&sim) {
        assert_eq!(companion(&sim).core.pos(), BODY);
        sim.step();
    }
    for _ in 0..60 {
        sim.step();
    }
    assert!(
        dist(companion(&sim).core.pos(), far) < 3. * TILE,
        "then he joins the owner"
    );
}

#[test]
fn an_owner_who_dies_takes_the_rising_with_him() {
    let mut sim = room(Vec2::new(900., 200.));
    raise(&mut sim);
    let owner = id(&sim, 0);
    let mut ev = Vec::new();
    super::settle::down_player(&sim.k, &mut sim.w, &mut ev, None, 0, crate::Outcome::Died);
    sim.step();
    assert_eq!(zombie_of(&sim.w, owner), None);
}

// ---- further bodies, and his next life ----

#[test]
fn a_further_body_makes_him_stronger_without_a_second_rising() {
    // During the rising: the clock and the place stay.
    let mut sim = room(Vec2::new(900., 200.));
    raise(&mut sim);
    let end = sim.server_time() + PLAGUE_RISE_MS;
    let small = companion(&sim).core.vitals.max_hp;
    for _ in 0..5 {
        sim.step();
    }
    body(&mut sim, Vec2::new(OWNER.x - 10., OWNER.y));
    assert!(rising(&sim));
    assert_eq!(companion(&sim).core.pos(), BODY);
    stand_up(&mut sim);
    let late = sim.server_time() - end;
    assert!(late.abs() < 50., "one rising, on its first clock ({late})");
    let m = companion(&sim);
    assert!(m.core.vitals.max_hp > small);
    assert_eq!(m.core.vitals.hp, m.core.vitals.max_hp);

    // While he lives: stronger at once, where he is, and never helpless.
    let before = companion(&sim).core.vitals.max_hp;
    let here = companion(&sim).core.pos();
    body(&mut sim, OWNER);
    assert!(!rising(&sim));
    assert_eq!(companion(&sim).status, Status::Alive);
    assert!(companion(&sim).core.vitals.max_hp > before);
    assert!(dist(companion(&sim).core.pos(), here) < 20.);
}

#[test]
fn after_his_death_the_next_body_raises_him_there_the_same_way() {
    let mut sim = room(Vec2::new(900., 200.));
    raise(&mut sim);
    let zid = companion(&sim).core.id;
    stand_up(&mut sim);
    kill_companion(&mut sim);
    for _ in 0..60 {
        sim.step();
        assert!(!rising(&sim), "a fallen companion stays down");
        assert_eq!(companion(&sim).status, Status::Dead);
    }
    let next = Vec2::new(OWNER.x - 14., OWNER.y - 14.);
    body(&mut sim, next);
    let start = sim.server_time();
    assert!(rising(&sim), "the next body raises him again");
    assert_eq!(companion(&sim).core.id, zid, "the same one");
    assert_eq!(companion(&sim).core.pos(), next, "at the new body");
    stand_up(&mut sim);
    let took = sim.server_time() - start;
    assert!((0. ..50.).contains(&(took - PLAGUE_RISE_MS)), "{took}");
    let m = companion(&sim);
    assert_eq!(m.core.vitals.hp, m.core.vitals.max_hp);
}

// ---- the blow ----

/// Plays `ms` with a standing companion helping against the rival. His wind-ups and his damage.
fn fight(config: SimConfig, ms: f64) -> (Vec<f64>, usize, f64) {
    let mut sim = room_in(config, &[], RIVAL);
    body(&mut sim, BODY);
    if rises(&sim.k) {
        stand_up(&mut sim);
    }
    let (zid, rival) = (companion(&sim).core.id, id(&sim, 1));
    let end = sim.server_time() + ms;
    let (mut windups, mut hits, mut damage) = (Vec::new(), 0, 0.);
    while sim.server_time() < end {
        // A lasting call for help, without the owner's own blows.
        let z = sim.w.mobs.get_mut(zid).unwrap().zombie.as_mut().unwrap();
        z.target = Some(rival);
        z.assist_until = f64::MAX / 4.;
        for e in sim.step() {
            match e {
                Event::Windup { by, ms, .. } if by == zid => windups.push(ms),
                Event::Hit {
                    by: Some(by),
                    amount,
                    weapon: Some(_),
                    ..
                } if by == zid => {
                    hits += 1;
                    damage += amount;
                }
                _ => {}
            }
        }
    }
    (windups, hits, damage)
}

#[test]
fn his_blow_is_announced_longer_and_his_damage_per_second_stays() {
    let (interval, windup) = (PLAGUE_ZOMBIE_INTERVAL_MS, PLAGUE_RAID_WINDUP_MS);
    assert!(interval >= 1.75 * windup, "the wind-up fits the interval");
    let (windups, hits, damage) = fight(config(50), 20_000.);
    assert!(hits >= 17, "premise: he fights ({hits})");
    for ms in windups {
        assert!(
            (ms - PLAGUE_RAID_WINDUP_MS).abs() < 50.,
            "the wind-up is told: {ms}"
        );
    }
    assert!((19..=21).contains(&(hits + 1)), "one blow a second: {hits}");
    // The same packet for each blow as `stats` gives.
    let sim = {
        let mut sim = room(Vec2::new(900., 200.));
        raise(&mut sim);
        sim
    };
    let (_, blow) = stats(sim.k.kits, &sim.w.players[0]);
    assert!(damage > 0. && damage / hits as f64 <= blow + 1e-9);
}

#[test]
fn who_leaves_the_area_during_the_wind_up_is_not_hit() {
    let mut sim = room(RIVAL);
    raise(&mut sim);
    stand_up(&mut sim);
    let (zid, rival) = (companion(&sim).core.id, id(&sim, 1));
    let full = sim.players()[1].vitals.hp;
    let z = sim.w.mobs.get_mut(zid).unwrap().zombie.as_mut().unwrap();
    z.target = Some(rival);
    z.assist_until = f64::MAX / 4.;
    let mut wound = false;
    for _ in 0..60 {
        wound |= sim
            .step()
            .iter()
            .any(|e| matches!(e, Event::Windup { by, .. } if *by == zid));
        if wound {
            break;
        }
    }
    assert!(wound, "premise: he winds up");
    // Two thirds of the way through, the rival is gone.
    for _ in 0..(PLAGUE_RAID_WINDUP_MS * 0.6 / 50.) as usize {
        sim.step();
    }
    assert_eq!(sim.players()[1].vitals.hp, full, "no blow before the end");
    let away = Vec2::new(RIVAL.x + 10. * TILE, RIVAL.y);
    sim.with_cx(|cx| displace::apply(cx.k, cx.w, cx.pf, rival, away));
    let mut swung = false;
    for _ in 0..8 {
        swung |= sim
            .step()
            .iter()
            .any(|e| matches!(e, Event::Swing { by, .. } if *by == zid));
    }
    assert!(swung, "the blow falls");
    assert_eq!(sim.players()[1].vitals.hp, full, "on nobody");
}

// ---- who sees what ----

#[test]
fn everybody_in_sight_sees_him_rise_and_the_row_tells_it_from_a_fallen_one() {
    let mut sim = room(RIVAL);
    let row = |sim: &Sim, i: usize| {
        observe(sim, id(sim, i), &[])
            .visible
            .iter()
            .find(|a| a.kind == ActorKind::Zombie)
            .map(|a| (a.status, a.hp_frac, a.x, a.y))
    };
    assert_eq!(row(&sim, 1), None);
    raise(&mut sim);
    for i in [0, 1] {
        let (status, hp, x, y) = row(&sim, i).expect("seen");
        assert_eq!(status, Status::Dead, "seat {i}");
        assert!(hp > 0., "seat {i}: Dead with health is a rising");
        assert_eq!((x, y), (BODY.x, BODY.y), "seat {i}: the place");
    }
    stand_up(&mut sim);
    for i in [0, 1] {
        assert_eq!(row(&sim, i).unwrap().0, Status::Alive);
    }
    kill_companion(&mut sim);
    let (status, hp, ..) = row(&sim, 1).expect("the fallen one is still sent");
    assert_eq!((status, hp), (Status::Dead, 0.), "a fallen one has none");
}

// ---- state ----

#[test]
fn a_rising_saved_half_way_goes_on_identically() {
    let mut sim = room(RIVAL);
    raise(&mut sim);
    let mut n = 0;
    while rising(&sim) {
        if n % 5 == 0 {
            let cp = serde_json::to_value(&sim).unwrap();
            let mut back = Sim::restore(cp).unwrap_or_else(|e| panic!("step {n}: {e:?}"));
            assert_eq!(back.state_hash(), sim.state_hash());
            let mut on = sim.clone();
            for _ in 0..50 {
                assert_eq!(back.step(), on.step(), "from step {n}");
                assert_eq!(back.state_hash(), on.state_hash(), "from step {n}");
            }
        }
        sim.step();
        n += 1;
    }
    sim.check_layout().unwrap();
}

#[test]
fn the_hash_sees_the_clock_and_a_restore_refuses_an_impossible_rising() {
    let mut sim = room(RIVAL);
    raise(&mut sim);
    let zid = companion(&sim).core.id;
    let with = |f: &dyn Fn(&mut Mob)| {
        let mut s = sim.clone();
        f(s.w.mobs.get_mut(zid).unwrap());
        s
    };
    let clock = |m: &mut Mob, d: f64| {
        let z = m.zombie.as_mut().unwrap();
        z.rising_until = z.rising_until.map(|t| t + d);
    };
    let refused = |s: &Sim| Sim::restore(serde_json::to_value(s).unwrap()).is_err();
    assert!(!refused(&sim));
    let earlier = with(&|m| clock(m, -50.));
    assert_ne!(earlier.state_hash(), sim.state_hash());
    assert!(!refused(&earlier));
    assert!(refused(&with(&|m| clock(m, 60_000.))), "too long");
    assert!(refused(&with(&|m| m.status = Status::Alive)), "standing");
    assert!(refused(&with(&|m| m.core.vitals.hp = 0.)), "no health");
    assert!(
        refused(&with(&|m| m.zombie.as_mut().unwrap().rising_until = None)),
        "Dead with health and no clock"
    );
    let mut legacy = serde_json::to_value(&sim).unwrap();
    legacy["statics"]["config"]
        .as_object_mut()
        .unwrap()
        .remove("combat_pace");
    assert!(Sim::restore(legacy).is_err(), "a world without risings");
}

// ---- the default world ----

#[test]
fn guard_the_default_world_raises_him_at_once_beside_the_owner() {
    let legacy = SimConfig {
        combat_pace: CombatPace::Legacy,
        ..config(50)
    };
    let mut sim = room_in(legacy.clone(), &[], Vec2::new(900., 200.));
    body(&mut sim, BODY);
    let m = companion(&sim);
    assert_eq!(m.status, Status::Alive);
    assert!(m.zombie.as_ref().unwrap().rising_until.is_none());
    assert!((dist(m.core.pos(), OWNER) - 32.).abs() < 20.);
    let (windups, hits, _) = fight(legacy, 5_000.);
    assert!(hits >= 3);
    assert!(windups
        .iter()
        .all(|ms| (ms - PLAGUE_ZOMBIE_WINDUP_MS).abs() < 50.));
}
