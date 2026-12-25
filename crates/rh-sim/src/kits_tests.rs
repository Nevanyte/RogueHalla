//! The hero balance pass (`kits.rs`): each new rule, in a real step where it acts in one, and the legacy table's identity.
use super::*;
use crate::arenas::practice_arena;
use crate::mob_catalog::MobTypeId as M;
use crate::status_runtime::StatusKind;
use crate::{
    validate, Event, FactionId, KitRule, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};

fn sim(rule: KitRule, seats: &[(FactionId, WeaponId)]) -> Sim {
    let seats: Vec<_> = seats
        .iter()
        .enumerate()
        .map(|(i, (faction, weapon))| Placement {
            profile: format!("p{i}"),
            faction: *faction,
            bot: false,
            // The third seat stands behind the first, out of its swing.
            at: Vec2::new([400., 440., 240.][i], 320.),
            hp: None,
            weapon0: Some(*weapon),
            weapon1: None,
        })
        .collect();
    Sim::reset_active(
        SimConfig {
            kits: rule,
            lifecycle: crate::ArenaMode::Off,
            mob_mode: crate::mob_runtime::MobMode::Off,
            quests: false,
            initial_loot: false,
            wish_lock_ms: 0.,
            ..SimConfig::live_content()
        },
        practice_arena(),
        Secrets::from_seed(3),
        &seats,
    )
}

fn farm(s: &mut Sim, i: usize, mob: M, stacks: u64) {
    let id = s.w.players[i].id;
    assert_eq!(
        crate::modifiers::grant_mob_stat(&s.k, &mut s.w, id, mob, stacks),
        stacks
    );
}

fn attack(s: &mut Sim, i: usize, a: f64) {
    let id = s.w.players[i].id;
    s.submit(id, validate(RawCommand::Attack { a, t: None }).unwrap())
        .unwrap();
}

/// Steps until seat 1 is down, seat 0 swinging at it (its health is set low first), and returns the events.
fn kill_seat_1(s: &mut Sim) -> Vec<Event> {
    s.w.players[1].core.vitals.hp = 1.;
    let mut all = Vec::new();
    attack(s, 0, 0.);
    for _ in 0..80 {
        all.extend(s.step());
        if !s.w.players[1].standing() {
            return all;
        }
    }
    panic!("seat 1 never fell");
}

const SENTENCED: (FactionId, WeaponId) = (FactionId::Sentenced, WeaponId::Sword);
const HOLY: (FactionId, WeaponId) = (FactionId::Holy, WeaponId::Sword);

#[test]
fn the_legacy_table_is_the_ported_numbers_and_only_live_matches_play_the_rework() {
    assert_eq!(SimConfig::default().kits, KitRule::Legacy);
    assert_eq!(SimConfig::live_content().kits, KitRule::Rework);
    assert_eq!(
        LEGACY.wand_ap,
        crate::modifiers::DEFINITION.weapon_scaling[2][1]
    );
    assert_eq!(
        LEGACY.mark_per_stat,
        crate::modifiers::DEFINITION.mark_bonus
    );
    assert_eq!(LEGACY.burn_soul, crate::modifiers::DEFINITION.ap_dot_ratio);
    assert_eq!(
        LEGACY.burn_offense,
        crate::modifiers::DEFINITION.fire_ad_ratio
    );
    assert_eq!(
        LEGACY.disease_soul,
        crate::modifiers::DEFINITION.plague_ap_per_hit
    );
    assert_eq!(
        LEGACY.backlash_per_defense,
        crate::modifiers::DEFINITION.fire_defense_ratio
    );
    for hp in [0., 0.3, 1.] {
        assert_eq!(
            LEGACY.holy_leech(hp, 500., 3000.),
            crate::content::holy_lifesteal_fraction(hp)
        );
    }
}

#[test]
fn sentenceds_mark_reads_no_farmed_stat_in_the_rework() {
    let pulse = |rule| {
        let mut s = sim(rule, &[SENTENCED, HOLY]);
        let read = |s: &Sim| {
            crate::modifiers::mark_pulse(s.k.kits, &s.w.players[0], WeaponId::Sword, 1000., true)
        };
        let before = read(&s);
        for mob in [M::Pardoner, M::FlameCaller, M::Bailiff, M::ChainWarden] {
            farm(&mut s, 0, mob, 40);
        }
        (before, read(&s))
    };
    let (before, after) = pulse(KitRule::Rework);
    assert_eq!(before, after);
    let (before, after) = pulse(KitRule::Legacy);
    assert!(after > 1.5 * before);
}

#[test]
fn a_kill_closes_one_name_and_pays_the_stat_sentenced_farmed_most() {
    let mut s = sim(KitRule::Rework, &[SENTENCED, HOLY, HOLY]);
    farm(&mut s, 0, M::PlagueRat, 12);
    farm(&mut s, 0, M::Pardoner, 3);
    let ev = kill_seat_1(&mut s);
    let p = &s.w.players[0];
    // The first rival he hit became his hunt, so the kill and the hunt are one name, not two.
    assert_eq!(p.credit.sentence, 1);
    assert_eq!(p.hunt_stacks, 1);
    assert_eq!(p.farm.count(M::PlagueRat), 12 + REWORK.name_stacks);
    assert_eq!(p.farm.count(M::Pardoner), 3);
    assert!(ev
        .iter()
        .any(|e| matches!(e, Event::Toast { text, .. } if text.starts_with("Watched"))));
}

#[test]
fn a_hunted_rival_pays_whoever_lands_the_kill_and_names_stop_at_four() {
    let mut s = sim(KitRule::Rework, &[HOLY, HOLY, SENTENCED]);
    let prey = s.w.players[1].id;
    s.w.players[2].set_hunt_target(Some(prey));
    s.w.players[2].credit.sentence = NAMES;
    kill_seat_1(&mut s);
    let sentenced = &s.w.players[2];
    assert_eq!(sentenced.credit.sentence, NAMES, "four marks at most");
    assert_eq!(
        sentenced.farm.count(M::Pardoner),
        REWORK.name_stacks,
        "the sword's stat"
    );
}

#[test]
fn the_four_marks_cut_defense_healing_speed_and_damage_over_time() {
    // Damage dealt to seat 1 over a few swings with `names` closed.
    let dealt = |names: u8| {
        let mut s = sim(KitRule::Rework, &[SENTENCED, HOLY]);
        s.w.players[0].credit.sentence = names;
        farm(&mut s, 1, M::Bailiff, 80);
        attack(&mut s, 0, 0.);
        for _ in 0..40 {
            s.step();
        }
        s
    };
    let lost = |s: &Sim| s.w.players[1].vitals.max_hp - s.w.players[1].vitals.hp;
    let (none, watched) = (dealt(0), dealt(1));
    assert!(
        lost(&watched) > 1.05 * lost(&none),
        "Watched ignores defense"
    );
    let has = |s: &Sim, kind| {
        s.w.players[1]
            .statuses
            .instances
            .iter()
            .any(|st| st.kind == kind)
    };
    assert!(!has(&watched, StatusKind::AntiHeal));
    assert!(has(&dealt(2), StatusKind::AntiHeal), "Held fast");
    // Stay takes the bonus speed only: a rival with none is not slowed.
    assert!(!has(&dealt(3), StatusKind::SlowMove));
    let mut s = sim(KitRule::Rework, &[SENTENCED, HOLY]);
    s.w.players[0].credit.sentence = 3;
    farm(&mut s, 1, M::Bloatfly, 60);
    attack(&mut s, 0, 0.);
    for _ in 0..8 {
        s.step();
    }
    let slow =
        crate::status_runtime::move_multiplier(&s.w.players[1].statuses, s.w.server_time, 0., 0.);
    let speed = crate::modifiers::speed_mult(&s.w.players[1]);
    assert!(speed > 1.2);
    assert!((slow * speed - 1.).abs() < 0.02, "{slow} x {speed}");
    // Pay.
    let sentenced = s.w.players[0].id;
    assert_eq!(
        crate::systems::sentenced_hunt::dot_kept(&s.k, &s.w, sentenced),
        1.
    );
    s.w.players[0].credit.sentence = 4;
    assert_eq!(
        crate::systems::sentenced_hunt::dot_kept(&s.k, &s.w, sentenced),
        1. - REWORK.pay_dot_cut
    );
    // The state a mark leaves restores and plays on the same.
    let copy = Sim::restore(serde_json::to_value(&s).unwrap()).expect("a marked world restores");
    assert_eq!(copy.state_hash(), s.state_hash());
}

#[test]
fn holys_offense_reads_missing_health_and_her_soul_offence_total_health() {
    let mut s = sim(KitRule::Rework, &[HOLY, SENTENCED]);
    farm(&mut s, 0, M::Pardoner, 60);
    let hit = |s: &Sim| {
        let p = crate::modifiers::packet(s.k.kits, &s.w.players[0].core, WeaponId::Sword);
        (p.raw * p.phys, p.raw * p.magic)
    };
    let full = hit(&s).0;
    let max = s.w.players[0].vitals.max_hp;
    s.w.players[0].core.vitals.hp = 0.5 * max;
    let hurt = hit(&s).0;
    assert!(hurt > 1.1 * full, "{full} then {hurt}");
    let mut s = sim(KitRule::Rework, &[HOLY, SENTENCED]);
    farm(&mut s, 0, M::FlameCaller, 60);
    let small = hit(&s).1;
    farm(&mut s, 0, M::MagmaBrute, 60);
    assert!(
        hit(&s).1 > 1.05 * small,
        "more health, more Soul Offence damage"
    );
    let leech = |hp| REWORK.holy_leech(1., 60., hp);
    assert!(leech(2000.) > leech(1145.) && leech(1145.) > REWORK.holy_leech_base);
    assert_eq!(
        leech(1e9),
        REWORK.holy_leech_base + REWORK.holy_soul_leech_cap
    );
}

#[test]
fn camp_pace_is_neutral_in_the_ported_game_and_frosts_comes_from_his_defenses() {
    for hero in FactionId::ALL {
        assert_eq!(LEGACY.camp_damage(hero), 1.);
    }
    assert_eq!(REWORK.camp_damage(FactionId::Frost), 1.);
    // Fire still out-farms the rest through her roaming speed and burn; this only keeps it from deciding every raid.
    assert!(REWORK.camp_damage(FactionId::Fire) < 1.);
    assert!(REWORK.camp_damage(FactionId::Holy) > 1.);
    // Fresh he deals what he always did; Defense and Soul Defense both add, up to the cap; other heroes gain nothing.
    let pace = |rule, hero, armor, shield| {
        let mut s = sim(rule, &[(hero, WeaponId::Shield), HOLY]);
        for (mob, stacks) in [(M::Bailiff, armor), (M::ChainWarden, shield)] {
            if stacks > 0 {
                farm(&mut s, 0, mob, stacks);
            }
        }
        Kits::of(rule).camp_pace(&s.w.players[0])
    };
    let frost = |armor, shield| pace(KitRule::Rework, FactionId::Frost, armor, shield);
    assert_eq!(frost(0, 0), 1.);
    assert!(frost(20, 0) > 1. && frost(0, 20) > 1.);
    assert!(frost(20, 20) > frost(20, 0));
    assert!((frost(5000, 5000) - 1. - REWORK.camp_frost_cap).abs() < 1e-9);
    assert_eq!(pace(KitRule::Legacy, FactionId::Frost, 20, 20), 1.);
    assert_eq!(
        pace(KitRule::Rework, FactionId::Holy, 20, 20),
        REWORK.camp_damage(FactionId::Holy)
    );
}

#[test]
fn last_stand_clears_what_hurts_her() {
    let stunned_then_cast = |rule| {
        let mut s = sim(rule, &[HOLY, SENTENCED]);
        let (me, by) = (s.w.players[0].id, s.w.players[1].id);
        let name = s.w.roster.label(by).cloned().unwrap();
        crate::systems::status::operations::apply_with(
            &s.k,
            &mut s.w,
            &mut Vec::new(),
            me,
            crate::status_runtime::StatusApply {
                kind: StatusKind::SlowMove,
                ms: 4000.,
                source: crate::status_runtime::StatusSource {
                    id: Some(by),
                    name,
                    owner_id: None,
                },
                ability: None,
                tag: None,
                value: Some(0.4),
                add: None,
                data: None,
            },
            false,
            crate::status_runtime::stats::Inputs::default(),
        );
        let cast = RawCommand::Cast {
            slot: crate::abilities::Slot::Wish,
            x: 400.,
            y: 320.,
            id: None,
            t: None,
            seq: None,
        };
        s.submit(me, validate(cast).unwrap()).unwrap();
        for _ in 0..4 {
            s.step();
        }
        let has = |kind| {
            s.w.players[0]
                .statuses
                .instances
                .iter()
                .any(|x| x.kind == kind)
        };
        assert!(has(StatusKind::DeathFloor), "Last Stand landed");
        has(StatusKind::SlowMove)
    };
    assert!(stunned_then_cast(KitRule::Legacy));
    assert!(!stunned_then_cast(KitRule::Rework));
}

#[test]
fn the_zombie_is_worth_raising_and_a_health_build_raises_the_best_one() {
    let stats = |kits: &Kits, health: u64| {
        let mut s = sim(
            KitRule::Rework,
            &[(FactionId::Plague, WeaponId::Wand), SENTENCED],
        );
        if health > 0 {
            farm(&mut s, 0, M::MagmaBrute, health);
        }
        crate::systems::plague_zombies::stats(kits, &s.w.players[0])
    };
    let (old, new, tank) = (stats(&LEGACY, 0), stats(&REWORK, 0), stats(&REWORK, 60));
    assert!(
        new.0 >= 1.5 * old.0 && new.1 >= 2. * old.1,
        "{old:?} -> {new:?}"
    );
    assert!(
        tank.0 > 3. * new.0 && tank.1 > 2. * new.1,
        "{new:?} -> {tank:?}"
    );
}

#[test]
fn the_hunt_speeds_sentenced_up_most_beside_his_rival() {
    let near = crate::systems::sentenced_hunt::hunt_speed(&REWORK, 0.);
    let half = crate::systems::sentenced_hunt::hunt_speed(&REWORK, crate::constants::WORLD_W / 2.);
    assert_eq!((near, half), (0.1, 0.05));
    assert_eq!(crate::systems::sentenced_hunt::hunt_speed(&REWORK, 1e6), 0.);
    assert_eq!(
        crate::systems::sentenced_hunt::hunt_speed(&LEGACY, 4000.),
        0.05
    );
    let _ = PlayerId(1);
}

/// The camp pace is paid once: an Overkill splash onto a monster takes what the same blow takes landing on it directly.
#[test]
fn an_overkill_splash_pays_the_camp_pace_once() {
    let map = concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/src/mapdata/fixtures/seed1.map.json"
    );
    let file: crate::mapdata::MapExport =
        serde_json::from_str(&std::fs::read_to_string(map).expect("the fixture map")).unwrap();
    let arena = file.validate().unwrap().into_arena().unwrap();
    let blow = 40.;
    for hero in FactionId::ALL {
        let taken = |splash: bool| {
            let at = arena.centre();
            let mut s = Sim::reset_active(
                SimConfig {
                    lifecycle: crate::ArenaMode::Off,
                    ..SimConfig::live_content()
                },
                std::sync::Arc::new(arena.clone()),
                Secrets::from_seed(3),
                &[Placement {
                    profile: "p".into(),
                    faction: hero,
                    bot: false,
                    at,
                    hp: None,
                    weapon0: None,
                    weapon1: None,
                }],
            );
            let me = s.w.players[0].id;
            assert!(crate::cards::grant(
                &s.k,
                &mut s.w,
                me,
                crate::cards::CardId::Overkill
            ));
            let mobs: Vec<(PlayerId, Vec2)> =
                s.w.mobs
                    .iter()
                    .filter(|m| !m.elite)
                    .map(|m| (m.core.id, m.core.pos()))
                    .collect();
            let gap = |a: Vec2, b: Vec2| crate::math::hypot(a.x - b.x, a.y - b.y);
            let (hit, near) = mobs
                .iter()
                .flat_map(|a| mobs.iter().map(move |b| (a, b)))
                .filter(|(a, b)| a.0 != b.0)
                .min_by(|x, y| gap(x.0 .1, x.1 .1).total_cmp(&gap(y.0 .1, y.1 .1)))
                .map(|(a, b)| (a.0, b.0))
                .unwrap();
            let hp = |s: &Sim, id| {
                s.w.mobs
                    .iter()
                    .find(|m| m.core.id == id)
                    .unwrap()
                    .core
                    .vitals
                    .hp
            };
            if splash {
                let m = s.w.mobs.iter_mut().find(|m| m.core.id == hit).unwrap();
                m.core.vitals.hp = 1e-6;
            }
            let full = hp(&s, near);
            s.w.deferred.defer_hit(crate::systems::ledger::Entry {
                terrain: false,
                dot: false,
                ability: None,
                arena: false,
                source: None,
                critical: false,
                critical_mult: None,
                sig: None,
                execute: false,
                victim: if splash { hit } else { near },
                by: Some(me),
                packet: crate::state::Packet {
                    raw: blow,
                    phys: 0.,
                    magic: 0.,
                    true_: 1.,
                },
                weapon: None,
                stagger: false,
                projectile: None,
                scale: 1.,
                derived: false,
                passive: false,
            });
            for _ in 0..3 {
                s.step();
            }
            full - hp(&s, near)
        };
        let (direct, splash) = (taken(false), taken(true));
        assert!(
            (direct - blow * REWORK.camp_damage(hero)).abs() < 1e-3,
            "{hero:?}: a direct blow took {direct}"
        );
        assert!(
            (splash - direct).abs() < 1e-3,
            "{hero:?}: the splash took {splash}, the blow {direct}"
        );
    }
}
