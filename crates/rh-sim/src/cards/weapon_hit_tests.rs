//! P-AUG-HITS-1. The weapon must pay the number it shows, without multiplying an on-hit row.
//! Source: packages/server/src/sim/weapons.ts:99-117 and onHit.ts:57-68. The live numbers
//! are the approved overrides in docs/backlog/AUGMENT_ELITE_REWORK.md, Appendix A.
use crate::{
    arenas,
    build_summary::{champion_panel, PanelCode},
    cards::{grant, CardId},
    content, validate, AugmentRule, Event, FactionId, Placement, PlayerId, RawCommand, Secrets,
    Sim, SimConfig, Vec2, WeaponId,
};

fn owner() -> PlayerId {
    PlayerId(1)
}
fn target() -> PlayerId {
    PlayerId(2)
}

/// Isolate weapon damage from PvP power, faction signatures, regeneration and arena effects.
/// Holy has equal physical and magic defenses. Its target faces away with no shield.
fn duel(weapon: WeaponId, cards: &[CardId]) -> Sim {
    let distance = match weapon {
        WeaponId::Bow | WeaponId::Wand => 150.,
        _ => 40.,
    };
    let seat = |name: &str, x, w| Placement {
        profile: name.into(),
        faction: FactionId::Holy,
        bot: false,
        at: Vec2::new(x, 272.),
        hp: None,
        weapon0: Some(w),
        weapon1: None,
    };
    let mut sim = Sim::reset_active(
        SimConfig {
            quests: false,
            pvp_rules: false,
            regen: false,
            augments: AugmentRule::Rework,
            ..Default::default()
        },
        arenas::practice_arena(),
        Secrets::from_seed(7),
        &[
            seat("owner", 100., weapon),
            seat("target", 100. + distance, WeaponId::Sword),
        ],
    );
    for &card in cards {
        assert!(grant(&sim.k, &mut sim.w, owner(), card));
    }
    sim
}

fn close(actual: f64, expected: f64, what: &str) {
    assert!(
        (actual - expected).abs() <= 1e-8 * expected.abs().max(1.),
        "{what}: {actual} vs {expected}"
    );
}

fn trigger(sim: &mut Sim, down: bool) {
    let raw = if down {
        RawCommand::Attack { a: 0., t: None }
    } else {
        RawCommand::Release { a: 0., t: None }
    };
    sim.submit(owner(), validate(raw).unwrap()).unwrap();
}

/// Read what landed and the first bleed, never the pending action as a substitute for a hit.
fn shoot(sim: &mut Sim) -> (f64, Option<f64>) {
    trigger(sim, true);
    for t in 0..80 {
        if t == 1 {
            trigger(sim, false);
        }
        sim.step();
        if let Some(hit) = sim.s.landed.iter().find(|h| {
            h.by == Some(owner())
                && h.victim == target()
                && !h.passive
                && !h.derived
                && !h.dot
                && h.sig.is_none()
        }) {
            let bleed = sim.w.players[1].statuses.instances.iter().find(|s| {
                s.kind == crate::status_runtime::StatusKind::Dot && s.source.id == Some(owner())
            });
            return (hit.amount, bleed.map(|s| s.value));
        }
    }
    panic!("No landed weapon hit")
}

fn weapon_damage(weapon: WeaponId, cards: &[CardId], hit_mult: f64, speed: f64, scaled: bool) {
    let mut sim = duel(weapon, cards);
    let holy = content::faction(FactionId::Holy);
    let f = content::paced(FactionId::Holy);
    // Speed can reach the weapon's minimum interval. Use that speed's per-hit baseline.
    let base = content::damage_per_hit(&f, weapon, speed);
    let (ad, ap) =
        crate::modifiers::weapon_scaling(sim.k.kits, &sim.w.players[0].core, weapon, &f, holy.hp);
    assert_eq!(ad + ap > 0., scaled);
    let raw = (base + ad + ap) * hit_mult;
    let panel = champion_panel(&sim, owner()).unwrap();
    let figure = |code| panel.get(code).unwrap();
    close(figure(PanelCode::HitMult), hit_mult, "displayed multiplier");
    close(
        figure(PanelCode::HitPhysical) + figure(PanelCode::HitMagic) + figure(PanelCode::HitTrue),
        raw,
        "displayed weapon damage",
    );
    let (amount, _) = shoot(&mut sim);
    close(holy.armor, holy.shield, "target defenses");
    close(
        amount,
        raw * 100. / (100. + holy.armor),
        &format!("{weapon:?} landed with {cards:?}"),
    );
}

#[test]
fn machine_gun_reduces_each_swing_and_projectile() {
    for w in [WeaponId::Sword, WeaponId::Bow, WeaponId::Wand] {
        weapon_damage(w, &[CardId::MachineGun], 0.55, 2., false);
    }
}

#[test]
fn boom_multiplies_weapon_scaling_once() {
    weapon_damage(
        WeaponId::Wand,
        &[CardId::HereComesTheBoom, CardId::Ap1],
        2.6,
        0.5,
        true,
    );
    weapon_damage(
        WeaponId::Sword,
        &[CardId::HereComesTheBoom, CardId::Ad1],
        2.6,
        0.5,
        true,
    );
    weapon_damage(WeaponId::Bow, &[CardId::HereComesTheBoom], 2.6, 0.5, false);
}

#[test]
fn both_cards_keep_their_product_and_the_baseline_bleed() {
    let weapon = WeaponId::Sword;
    let plain = shoot(&mut duel(weapon, &[CardId::Hemorrhage]));
    let pair = shoot(&mut duel(
        weapon,
        &[
            CardId::Hemorrhage,
            CardId::HereComesTheBoom,
            CardId::MachineGun,
        ],
    ));
    assert!(plain.1.unwrap() > 0.);
    close(pair.1.unwrap(), plain.1.unwrap(), "Hemorrhage");
    close(pair.0, plain.0 * 2.6 * 0.55, "combined hit");
}

#[test]
fn a_planted_boom_projectile_restores_and_respects_the_cap() {
    let mut sim = duel(
        WeaponId::Wand,
        &[CardId::HereComesTheBoom, CardId::PlantYourFeet],
    );
    for _ in 0..24 {
        sim.step();
    }
    trigger(&mut sim, true);
    sim.step();
    trigger(&mut sim, false);
    let mut flying = None;
    for _ in 0..50 {
        if sim
            .step()
            .iter()
            .any(|e| matches!(e,Event::ProjectileLaunched(l) if l.owner==owner()))
        {
            flying = Some(serde_json::to_value(&sim).unwrap());
            break;
        }
    }
    let mut restored =
        Sim::restore(flying.expect("Wand launched")).expect("restore with projectile");
    let expected =
        content::damage_per_hit(&content::paced(FactionId::Holy), WeaponId::Wand, 0.5) * 2.6 * 100.
            / (100. + content::faction(FactionId::Holy).armor);
    for _ in 0..50 {
        assert_eq!(sim.step(), restored.step());
        assert_eq!(sim.state_hash(), restored.state_hash());
        if let Some(hit) = sim
            .s
            .landed
            .iter()
            .find(|h| h.by == Some(owner()) && h.victim == target())
        {
            close(hit.amount, expected, "planted Boom is capped at 2.6");
            return;
        }
    }
    panic!("No impact after restore")
}
