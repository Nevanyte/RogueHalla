//! P-ELITE-WINDUP-1 oracle: an elite warns in proportion to its size, and its danger over time stays what it was.
//!
//! The law (owner, 2026-12-24: "really winding up and feeling the weight"): warning = 0.50 s + 0.60 s x size, the size being
//! the cube root of the body's volume with the Pox Behemoth = 1, brought to a multiple of 0.05 s. From blow to blow at least twice
//! the warning for whoever strikes with his body, one and a half times for the three that shoot. The server steps in 0.05 s (live
//! raids in 0.025 s): a warning that ended between two steps would make the client's figure wait for the hit.
//! `LegacyCircle` keeps the legacy creatures and is "today".
use rh_sim::archetype::HitboxMode;
use rh_sim::events::Event;
use rh_sim::math::{atan2, cos, hypot, sin};
use rh_sim::mob_catalog::{mob_type_by_id, MobTypeId};
use rh_sim::state::PendingAction;
use rh_sim::{
    EliteRule, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};

use HitboxMode::{Archetypes, LegacyCircle};
use MobTypeId as M;

/// Elite, warning and pause between two blows in seconds.
const LAW: [(MobTypeId, f64, f64); 10] = [
    (M::PoxBehemoth, 1.10, 2.200),
    (M::RatOgre, 1.05, 1.600),
    (M::AvalancheTroll, 1.05, 2.100),
    (M::GlacialWarden, 1.00, 2.000),
    (M::Archon, 0.90, 1.800),
    (M::Wyrmling, 0.85, 1.700),
    (M::BloodSaint, 0.85, 1.300),
    (M::Gaoler, 0.85, 1.700),
    (M::Executioner, 0.80, 1.600),
    (M::AshDrake, 0.80, 1.200),
];

struct Room {
    sim: Sim,
    me: PlayerId,
    foe: PlayerId,
}

fn room(mode: HitboxMode, kind: MobTypeId, tick_ms: u32) -> Room {
    room_of(mode, kind, tick_ms, FactionId::Holy)
}

fn room_of(mode: HitboxMode, kind: MobTypeId, tick_ms: u32, faction: FactionId) -> Room {
    let arena = std::sync::Arc::new(rh_sim::arenas::practice_arena());
    let at = arena.centre();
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
            faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentenced,
            tick_ms,
            ..Default::default()
        },
        arena,
        Secrets::from_seed(12),
        &[Placement {
            profile: "hero".into(),
            faction,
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
    sim.submit(
        me,
        rh_sim::validate(RawCommand::Train(rh_sim::input::TrainRaw {
            command: 3,
            id: code,
            count: 0,
            options: [0; 3],
            option_count: 0,
        }))
        .unwrap(),
    )
    .unwrap();
    sim.step();
    let foe = sim
        .mobs()
        .iter()
        .find(|m| m.mob_type == Some(kind))
        .expect("the console spawned it")
        .core
        .id;
    Room { sim, me, foe }
}

fn away(a: Vec2, b: Vec2) -> f64 {
    hypot(a.x - b.x, a.y - b.y)
}

impl Room {
    fn hero(&self) -> Vec2 {
        self.sim.player(self.me).unwrap().core.pos()
    }
    fn him(&self) -> Vec2 {
        self.sim
            .mobs()
            .iter()
            .find(|m| m.core.id == self.foe)
            .expect("the elite lives")
            .core
            .pos()
    }
    fn order(&mut self, c: RawCommand) {
        self.sim
            .submit(self.me, rh_sim::validate(c).unwrap())
            .unwrap();
    }
    /// Is this a step for a fresh order? Five a second stay inside a player's order budget at either step length.
    fn may_order(&self) -> bool {
        self.now().rem_euclid(200.) < 1.
    }
    fn walk(&mut self, to: Vec2) {
        self.order(RawCommand::Move {
            x: to.x,
            y: to.y,
            seq: None,
        });
    }
    fn swing_at_him(&mut self) {
        let (h, b) = (self.hero(), self.him());
        self.order(RawCommand::Attack {
            a: atan2(b.y - h.y, b.x - h.x),
            t: None,
        });
    }
    /// Walk to the elite, hit it once (that wakes it) and stand still `gap` u east of where it stood last.
    fn meet(&mut self, gap: f64) {
        for _ in 0..200 {
            let (h, b) = (self.hero(), self.him());
            if away(h, b) < 70. {
                break;
            }
            if self.may_order() {
                self.walk(b);
            }
            self.sim.step();
        }
        self.swing_at_him();
        for _ in 0..10 {
            self.sim.step();
        }
        let a = 0.;
        self.order(RawCommand::Release { a, t: None });
        for _ in 0..80 {
            if self.may_order() {
                let b = self.him();
                self.walk(Vec2::new(b.x + gap, b.y));
            }
            self.sim.step();
        }
        self.order(RawCommand::Stop { seq: None });
        self.sim.step();
    }
    /// The blow the elite is raising, if any.
    fn blow(&self) -> Option<PendingAction> {
        let m = self.sim.mobs().iter().find(|m| m.core.id == self.foe)?;
        m.core.weapon.action
    }
    fn now(&self) -> f64 {
        self.sim.server_time()
    }
}

/// The blows raised in `seconds` against a hero who stands still, and what each did to him (by weapon, not disease).
struct Fight {
    raised: Vec<PendingAction>,
    hurt: Vec<f64>,
    staggers: usize,
}

fn fight(r: &mut Room, seconds: f64, mut act: impl FnMut(&mut Room)) -> Fight {
    let mut out = Fight {
        raised: Vec::new(),
        hurt: Vec::new(),
        staggers: 0,
    };
    let end = r.now() + seconds * 1000.;
    while r.now() < end {
        act(r);
        for e in r.sim.step() {
            match e {
                Event::Hit {
                    victim,
                    by: Some(by),
                    amount,
                    ..
                } if victim == r.me && by == r.foe => out.hurt.push(amount),
                Event::Stagger { id } if id == r.foe => out.staggers += 1,
                _ => {}
            }
        }
        if let Some(a) = r.blow() {
            if out
                .raised
                .last()
                .is_none_or(|b| b.started_at != a.started_at)
            {
                out.raised.push(a);
            }
        }
    }
    out
}

impl Fight {
    fn warning(&self) -> f64 {
        let a = self.raised.last().expect("it strikes");
        (a.lands_at - a.started_at) / 1000.
    }
    fn pause(&self) -> f64 {
        let n = self.raised.len();
        assert!(n >= 4, "only {n} blows");
        (self.raised[n - 1].started_at - self.raised[0].started_at) / 1000. / (n - 1) as f64
    }
    fn per_second(&self) -> f64 {
        // Left out: the first blow, which may have been raised before the watch began.
        let h = &self.hurt[1..];
        h.iter().sum::<f64>() / h.len() as f64 / self.pause()
    }
}

#[test]
fn every_elite_warns_by_its_size_and_a_player_can_read_it() {
    let mut wrong = Vec::new();
    for (kind, warning, pause) in LAW {
        assert!(mob_type_by_id(kind.as_str()).unwrap().elite);
        for tick_ms in [50, 25] {
            let mut r = room(Archetypes, kind, tick_ms);
            r.meet(90.);
            let f = fight(&mut r, 18., |_| {});
            if (f.warning() - warning).abs() > 0.015 || (f.pause() / pause - 1.).abs() > 0.05 {
                wrong.push(format!(
                    "{} at {tick_ms} ms: warns {:.3} s (law {warning}), pause {:.3} s (law {pause})",
                    kind.as_str(),
                    f.warning(),
                    f.pause()
                ));
            }
        }
    }
    assert!(wrong.is_empty(), "{}", wrong.join("\n"));
}

/// Announced milliseconds = steps until the hit x length of a step. The bow announces by its draw, which gives no event: there
/// the draw's own end is what the client counts to. A blow of the body hurts in that step, a shot leaves in it.
#[test]
fn a_blow_lands_on_exactly_the_step_its_warning_announced() {
    let mut wrong = Vec::new();
    for (kind, warning, _) in LAW {
        for tick_ms in [50, 25] {
            let step = f64::from(tick_ms);
            let mut r = room(Archetypes, kind, tick_ms);
            r.meet(90.);
            // Length of the announced warning in milliseconds and steps gone since it was announced.
            let mut raised: Option<(f64, u32)> = None;
            let mut before = r.blow().map(|a| a.started_at);
            let mut landed = 0;
            for _ in 0..(12_000 / tick_ms) {
                let events = r.sim.step();
                if let Some((_, steps)) = raised.as_mut() {
                    *steps += 1;
                }
                let (mut lands, mut hurts, mut shoots, mut announced) = (false, false, false, None);
                for e in &events {
                    match e {
                        Event::Swing { by, .. } if *by == r.foe => lands = true,
                        Event::ProjectileLaunched(l) if l.owner == r.foe => {
                            (lands, shoots) = (true, true);
                        }
                        Event::Hit {
                            victim,
                            by: Some(by),
                            weapon: Some(_),
                            passive: false,
                            ..
                        } if *victim == r.me && *by == r.foe => hurts = true,
                        Event::Windup { by, ms, .. } if *by == r.foe => announced = Some(*ms),
                        _ => {}
                    }
                }
                if lands {
                    if let Some((ms, steps)) = raised.take() {
                        landed += 1;
                        if ms != f64::from(steps) * step || !(hurts || shoots) {
                            wrong.push(format!(
                                "{} at {tick_ms} ms: announced {ms} ms, landed after {steps} steps, hurt: {hurts}",
                                kind.as_str()
                            ));
                        }
                    }
                }
                let blow = r.blow();
                if let Some(a) = blow.filter(|a| Some(a.started_at) != before) {
                    let ms = announced.unwrap_or(a.lands_at - r.now());
                    if ms != (warning * 1000.).round() {
                        wrong.push(format!(
                            "{} at {tick_ms} ms: announces {ms} ms, the law says {warning} s",
                            kind.as_str()
                        ));
                    }
                    raised = Some((ms, 0));
                }
                before = blow.map(|a| a.started_at);
            }
            if landed < 4 {
                wrong.push(format!("{} at {tick_ms} ms: {landed} blows", kind.as_str()));
            }
        }
    }
    assert!(wrong.is_empty(), "{}", wrong.join("\n"));
}

#[test]
fn the_danger_of_standing_still_stays_todays() {
    // Three percent, the owner's band. The practice hero stands where the elite reaches him from the first blow on.
    for (kind, _, pause) in LAW {
        let run = |mode| {
            let mut r = room(mode, kind, 50);
            r.meet(90.);
            fight(&mut r, 18., |_| {})
        };
        let (today, law) = (run(LegacyCircle), run(Archetypes));
        assert!(
            (law.pause() / pause - 1.).abs() <= 0.05,
            "{}: pause {:.3} s",
            kind.as_str(),
            law.pause()
        );
        let share = law.per_second() / today.per_second();
        assert!(
            (share - 1.).abs() <= 0.03,
            "{}: {share:.3} of today's damage a second",
            kind.as_str()
        );
    }
}

#[test]
fn no_single_blow_takes_more_than_a_third_of_a_fresh_hero() {
    for (kind, ..) in LAW {
        for faction in FactionId::ALL {
            let mut r = room_of(Archetypes, kind, 50, faction);
            r.meet(90.);
            let hp = r.sim.player(r.me).unwrap().vitals.max_hp;
            let f = fight(&mut r, 7., |_| {});
            assert!(f.hurt.len() >= 2, "{} strikes", kind.as_str());
            let most = f.hurt.iter().copied().fold(0., f64::max);
            assert!(
                most <= hp / 3.,
                "{}: one blow takes {most:.0} of {hp:.0} ({})",
                kind.as_str(),
                faction.as_str()
            );
        }
    }
}

#[test]
fn the_direction_of_a_blow_stands_after_two_thirds_of_the_warning() {
    // A hero runs round the Executioner: the blow turns with him, then stands.
    let mut r = room(Archetypes, M::Executioner, 25);
    r.meet(90.);
    let (mut early, mut late, mut blows) = (0, 0, 0);
    let mut last: Option<PendingAction> = None;
    let end = r.now() + 12_000.;
    while r.now() < end {
        if r.may_order() {
            let (h, b) = (r.hero(), r.him());
            let a = atan2(h.y - b.y, h.x - b.x) + 0.9;
            r.walk(Vec2::new(b.x + 90. * cos(a), b.y + 90. * sin(a)));
        }
        r.sim.step();
        let now = r.now();
        let blow = r.blow();
        if let (Some(a), Some(b)) = (last, blow) {
            if a.started_at == b.started_at && a.a != b.a {
                let part = (now - b.started_at) / (b.lands_at - b.started_at);
                if part > 2. / 3. + 0.08 {
                    late += 1;
                } else {
                    early += 1;
                }
            } else if a.started_at != b.started_at {
                blows += 1;
            }
        }
        last = blow.or(last);
    }
    assert!(blows >= 4, "{blows} blows at a hero who runs round it");
    assert!(
        early >= blows,
        "the blow follows him at first: {early} turns in {blows} blows"
    );
    assert_eq!(late, 0, "the direction moved after it was fixed");
}

#[test]
fn a_sword_does_not_talk_an_elite_out_of_its_blow() {
    for kind in [M::Executioner, M::Archon, M::GlacialWarden] {
        let mut r = room(Archetypes, kind, 50);
        r.meet(90.);
        let f = fight(&mut r, 8., |r| {
            if r.may_order() {
                r.swing_at_him();
            }
        });
        assert_eq!(f.staggers, 0, "{}", kind.as_str());
        assert!(f.raised.len() >= 3, "{} goes on striking", kind.as_str());
    }
}

/// Positions, facing and the hero's health of a fight with every ordinary creature, step by step. The value was
/// 35a4c2e394176879 until P-HITBOX-NEW-MODELS-1 fitted their boxes: the hero's blows meet them a step sooner or later.
#[test]
fn ordinary_creatures_do_not_change_in_a_single_bit() {
    let mut h = 0xcbf2_9ce4_8422_2325u64;
    let mut fold = |v: f64| {
        for b in v.to_bits().to_le_bytes() {
            h = (h ^ u64::from(b)).wrapping_mul(0x0000_0100_0000_01b3);
        }
    };
    let mut kinds = 0;
    for kind in MobTypeId::ALL {
        if mob_type_by_id(kind.as_str()).unwrap().elite {
            continue;
        }
        kinds += 1;
        let mut r = room(Archetypes, kind, 50);
        r.meet(90.);
        for _ in 0..160 {
            r.sim.step();
            for m in r.sim.mobs() {
                fold(m.core.pos().x);
                fold(m.core.pos().y);
                fold(m.core.body.facing);
            }
            fold(r.sim.player(r.me).unwrap().vitals.hp);
        }
    }
    assert_eq!(kinds, 20);
    assert_eq!(format!("{h:016x}"), "9f6aea17252c5f98");
}
