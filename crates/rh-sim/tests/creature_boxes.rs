//! P-HITBOX-NEW-MODELS-1 oracle: under `HitboxMode::Archetypes` a creature is hit where its figure is drawn.
//!
//! `fixtures/creature-bodies.json` holds the measured bodies: for each creature a grid of 4 x 4 u cells around its feet, north
//! row first; the digit is the share (0 to 9) of standing and walking poses in eight directions that show body in the cell.
//! Weapons, wings, tails, loose cloth and hair are left out. Made by `tools/hitbox-measure/figures.py`. A box is judged by two
//! shares: how much of the body lies outside it, and how much of it is air.
use rh_sim::archetype::{assign, HitboxMode, Hull, Identity, ARCHETYPES};
use rh_sim::events::Event;
use rh_sim::math::atan2;
use rh_sim::mob_catalog::MobTypeId;
use rh_sim::{
    EliteRule, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};
use serde_json::Value;

/// Body outside the box, and air inside it, in percent.
const OUTSIDE: f64 = 30.;
const AIR: f64 = 55.;
/// No box is narrower than the feet that carry its owner along walls, or lower than a hero's shot flies above its ground line
/// (bots aim at the ground a creature stands on). For the floating eye, 14 u across, that leaves more air.
const FEET_HALF: f64 = 10.;
const SHOT_HEIGHT: f64 = 30.;
const AIR_OF_THE_EYE: f64 = 75.;
/// The table travels in the Welcome; every decoder refuses more rows than this (`rh_protocol::archetype::MAX_ARCHETYPES`).
const WIRE_ROWS: usize = 32;

fn bodies() -> Value {
    serde_json::from_str(include_str!("fixtures/creature-bodies.json")).unwrap()
}

fn identity(name: &str) -> Identity {
    if name == "companion" {
        return Identity::Zombie;
    }
    Identity::Mob(
        *MobTypeId::ALL
            .iter()
            .find(|t| t.as_str() == name)
            .unwrap_or_else(|| panic!("no creature {name}")),
    )
}

/// Half width, south edge and north edge of the box, seen from the feet (north is up).
fn edges(id: Identity) -> (f64, f64, f64) {
    match assign(HitboxMode::Archetypes, id).row().hull {
        Hull::Boxes {
            body, body_offset, ..
        } => (body.x, -body_offset.1 - body.y, -body_offset.1 + body.y),
        Hull::Circle { .. } => panic!("a creature has a box"),
    }
}

/// (body outside the box, air inside the box), in percent.
fn shares(grid: &[Value], (half, south, north): (f64, f64, f64)) -> (f64, f64) {
    let (mut body, mut inside, mut cells) = (0., 0., 0.);
    for (r, row) in grid.iter().enumerate() {
        let n = -24. + 4. * (grid.len() - 1 - r) as f64 + 2.;
        for (c, digit) in row.as_str().unwrap().bytes().enumerate() {
            let x = -68. + 4. * c as f64 + 2.;
            let v = f64::from(digit - b'0') / 9.;
            body += v;
            if x.abs() < half && n > south && n < north {
                inside += v;
                cells += 1.;
            }
        }
    }
    (100. * (1. - inside / body), 100. * (1. - inside / cells))
}

#[test]
fn every_creature_is_hit_on_its_body_and_not_through_air() {
    let all = bodies();
    let all = all["bodies"].as_object().unwrap();
    assert_eq!(
        all.len(),
        30,
        "29 creatures (the giant has his own packet) and the companion"
    );
    let mut wrong = Vec::new();
    for (name, grid) in all {
        let (outside, air) = shares(grid.as_array().unwrap(), edges(identity(name)));
        let limit = if name == "seraphShard" {
            AIR_OF_THE_EYE
        } else {
            AIR
        };
        if outside > OUTSIDE || air > limit {
            wrong.push(format!(
                "{name}: {outside:.0}% of the body outside, {air:.0}% air"
            ));
        }
    }
    assert!(
        wrong.is_empty(),
        "{} of {}:\n{}",
        wrong.len(),
        all.len(),
        wrong.join("\n")
    );
}

#[test]
fn no_box_is_smaller_than_feet_and_shots_need_and_the_table_fits_the_wire() {
    for name in bodies()["bodies"].as_object().unwrap().keys() {
        let (half, south, north) = edges(identity(name));
        assert!(half >= FEET_HALF, "{name}");
        assert!(
            (-10. ..=0.).contains(&south) && north >= SHOT_HEIGHT,
            "{name}: {south} to {north}"
        );
    }
    assert!(ARCHETYPES.len() > 14, "the fitted rows are appended");
    assert!(ARCHETYPES.len() <= WIRE_ROWS);
}

/// Ids are append-only, and heroes, dummies, quest givers and the giant keep their rows.
#[test]
fn guard_old_rows_heroes_and_the_legacy_circle_stay() {
    let old = [
        (0., 0., 0.),
        (17., 35., 30.),
        (13., 35., 33.),
        (16., 28., 25.),
        (14., 28., 27.),
        (12., 37., 35.),
        (15., 22., 19.),
        (18., 40., 31.),
        (11., 18., 16.),
        (18., 18., 11.),
        (13., 24., 21.),
        (13., 23., 21.),
        (9., 21., 21.),
    ];
    for (row, want) in ARCHETYPES.iter().zip(old) {
        let got = match row.hull {
            Hull::Circle { .. } => (0., 0., 0.),
            Hull::Boxes {
                body, body_offset, ..
            } => (body.x, body.y, -body_offset.1),
        };
        assert_eq!(got, want, "{}", row.key);
    }
    for (faction, id) in [
        (FactionId::Fire, 1),
        (FactionId::Sentenced, 1),
        (FactionId::Frost, 2),
        (FactionId::Plague, 3),
        (FactionId::Holy, 4),
    ] {
        assert_eq!(
            assign(HitboxMode::Archetypes, Identity::Player(faction.into())).0,
            id
        );
    }
    assert_eq!(assign(HitboxMode::Archetypes, Identity::Dummy).0, 5);
    assert_eq!(assign(HitboxMode::Archetypes, Identity::QuestGiver).0, 1);
    for t in MobTypeId::ALL {
        assert_eq!(assign(HitboxMode::LegacyCircle, Identity::Mob(t)).0, 0);
    }
}

// ---- the same in a running match ----

/// A practice room with one sleeping creature; a hero 160 u west of it shoots one ball or arrow so that it is drawn through
/// the point `north` units above the creature's feet. Did it hit?
fn shot(kind: MobTypeId, weapon: WeaponId, north: f64) -> bool {
    // Open ground: nothing but the two of them.
    let at = Vec2::new(960., 640.);
    let arena = rh_sim::Arena {
        map: rh_sim::TileMap::new(60, 40, vec![0; 60 * 40]).unwrap(),
        spawns: vec![at],
    };
    let mut sim = Sim::reset_active(
        SimConfig {
            training: true,
            quests: false,
            consumables: false,
            min_players: 1,
            lobby_seconds: 0.,
            fill_seconds: 0.,
            hitboxes: HitboxMode::Archetypes,
            elites: EliteRule::Rework,
            faction_mode: FactionMode::EngagementHolyPlagueFireFrost,
            ..Default::default()
        },
        arena,
        Secrets::from_seed(12),
        &[Placement {
            profile: "hero".into(),
            faction: FactionId::Holy,
            bot: false,
            at,
            hp: None,
            weapon0: Some(weapon),
            weapon1: None,
        }],
    );
    let me: PlayerId = sim.players()[0].id;
    let order =
        |sim: &mut Sim, c: RawCommand| sim.submit(me, rh_sim::validate(c).unwrap()).unwrap();
    sim.step();
    let code = MobTypeId::ALL.iter().position(|t| *t == kind).unwrap() as u32;
    order(
        &mut sim,
        RawCommand::Train(rh_sim::input::TrainRaw {
            command: 3,
            id: code,
            count: 0,
            options: [0; 3],
            option_count: 0,
        }),
    );
    sim.step();
    let (foe, feet) = sim
        .mobs()
        .iter()
        .find(|m| m.mob_type == Some(kind))
        .map(|m| (m.core.id, m.core.pos()))
        .expect("the console spawned it");
    let stand = Vec2::new(feet.x - 160., feet.y);
    order(
        &mut sim,
        RawCommand::Move {
            x: stand.x,
            y: stand.y,
            seq: None,
        },
    );
    for _ in 0..60 {
        sim.step();
    }
    let from = sim.players()[0].pos();
    let feet = sim
        .mobs()
        .iter()
        .find(|m| m.core.id == foe)
        .unwrap()
        .core
        .pos();
    let gap = feet.x - from.x;
    assert!(
        (100. ..=230.).contains(&gap),
        "premise: a free shot from the west ({gap})"
    );
    // A hero's shot is drawn 30 u above its ground line.
    let a = atan2(feet.y - north + 30. - from.y, gap);
    order(&mut sim, RawCommand::Attack { a, t: None });
    sim.step();
    order(&mut sim, RawCommand::Release { a, t: None });
    (0..40).any(|_| {
        sim.step()
            .iter()
            .any(|e| matches!(e, Event::Hit { victim, weapon: Some(_), .. } if *victim == foe))
    })
}

#[test]
fn a_ball_at_the_shoulders_of_the_ogre_hits_and_an_arrow_over_the_archon_flies_on() {
    // Both figures' middles are hit today and tomorrow.
    assert!(shot(MobTypeId::RatOgre, WeaponId::Wand, 20.), "premise");
    assert!(shot(MobTypeId::Archon, WeaponId::Bow, 20.), "premise");
    // His shoulders are drawn 44 u above the feet; today's box ends at 34.
    assert!(
        shot(MobTypeId::RatOgre, WeaponId::Wand, 44.),
        "the ball hits what it is drawn on"
    );
    // The head ends at 50 u; today's box at 68, and an arrow is 7 u thick.
    assert!(
        !shot(MobTypeId::Archon, WeaponId::Bow, 60.),
        "the arrow is drawn over the head"
    );
}
