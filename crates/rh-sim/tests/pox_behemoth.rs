//! P-MOB-BEHEMOTH-1 oracle: the Pox Behemoth is a giant under `HitboxMode::Archetypes` (the live setting) and stays the
//! legacy creature under `HitboxMode::LegacyCircle` (parity and the "today" side of every comparison here).
//!
//! Every fight is a practice room: one hero, one Pox Behemoth from the practice console, ordinary commands only.
use rh_sim::archetype::{assign, HitboxMode, Hull, Identity};
use rh_sim::constants::{ContentVal, PLAYER_RADIUS, REGISTRY, TILE};
use rh_sim::events::Event;
use rh_sim::math::{atan2, cos, hypot, sin};
use rh_sim::mob_catalog::MobTypeId;
use rh_sim::{
    EliteRule, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};

use HitboxMode::{Archetypes, LegacyCircle};

/// The hero's half width under `Archetypes` (Fire, row 1).
const HERO_HALF: f64 = 17.;

struct Room {
    sim: Sim,
    me: PlayerId,
    foe: PlayerId,
}

fn room(mode: HitboxMode, kind: MobTypeId, tick_ms: u32) -> Room {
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
            faction_mode: FactionMode::EngagementHolyPlagueFireFrost,
            tick_ms,
            ..Default::default()
        },
        arena,
        Secrets::from_seed(12),
        &[Placement {
            profile: "hero".into(),
            faction: FactionId::Fire,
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
        .expect("the console spawned him")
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
            .expect("he lives")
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
    /// Walk to him, hit him once (that wakes him) and stand still `gap` u east of him.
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
    fn now(&self) -> f64 {
        self.sim.server_time()
    }
}

/// What he did to the hero while the hero stood still.
#[derive(Debug, Default)]
struct Beating {
    /// Announced length of each warning (ms) and the time it was given.
    warnings: Vec<(f64, f64)>,
    /// Time and size of each blow that landed.
    blows: Vec<(f64, f64)>,
    /// The disease that works beside the blows, summed.
    disease: f64,
    swings: usize,
    staggers: usize,
}

impl Beating {
    fn note(&mut self, now: f64, e: &Event, me: PlayerId, foe: PlayerId) {
        match *e {
            Event::Windup { by, ms, .. } if by == foe => self.warnings.push((now, ms)),
            Event::Swing { by, .. } if by == foe => self.swings += 1,
            Event::Stagger { id } if id == foe => self.staggers += 1,
            Event::Hit {
                victim,
                by: Some(by),
                amount,
                ..
            } if victim == me && by == foe => self.blows.push((now, amount)),
            Event::SignatureHit {
                victim, by, amount, ..
            } if victim == me && by == foe => self.disease += amount,
            _ => {}
        }
    }
    /// Seconds between two warnings, on average.
    fn pause(&self) -> f64 {
        let n = self.warnings.len();
        assert!(n >= 4, "he strikes again and again: {:?}", self.warnings);
        (self.warnings[n - 1].0 - self.warnings[0].0) / 1000. / (n - 1) as f64
    }
    fn blow(&self) -> f64 {
        self.blows.iter().map(|b| b.1).sum::<f64>() / self.blows.len().max(1) as f64
    }
    fn blows_per_second(&self) -> f64 {
        self.blow() / self.pause()
    }
}

/// Runs `seconds`, with `act` before every step, and notes what he does.
fn watch(r: &mut Room, seconds: f64, mut act: impl FnMut(&mut Room)) -> Beating {
    let mut out = Beating::default();
    let end = r.now() + seconds * 1000.;
    while r.now() < end {
        act(r);
        let events = r.sim.step();
        let now = r.now();
        for e in &events {
            out.note(now, e, r.me, r.foe);
        }
    }
    out
}

fn near(got: f64, want: f64, share: f64) -> bool {
    (got - want).abs() <= want * share
}

#[test]
fn he_has_a_giant_body_of_his_own_and_small_feet() {
    let his = assign(Archetypes, Identity::Mob(MobTypeId::PoxBehemoth));
    assert!(his.0 >= 13, "a new row at the end of the table: {his:?}");
    let row = his.get().expect("a known row");
    let Hull::Boxes {
        foot,
        body,
        body_offset,
    } = row.hull
    else {
        panic!("a boxed row")
    };
    let centre = -body_offset.1;
    assert!((41. ..=47.).contains(&body.x), "half width {}", body.x);
    assert!((50. ..=58.).contains(&body.y), "half height {}", body.y);
    assert!((43. ..=49.).contains(&centre), "centre {centre} north");
    assert_eq!(row.chest, centre);
    // Spawns, paths and clearance count with the 12 u disc: his feet must stay inside it.
    assert!(hypot(foot.x, foot.y) <= PLAYER_RADIUS);
    for t in MobTypeId::ALL {
        if t != MobTypeId::PoxBehemoth {
            assert_ne!(assign(Archetypes, Identity::Mob(t)), his, "{t:?}");
        }
    }
    assert_ne!(assign(Archetypes, Identity::Zombie), his);
}

#[test]
fn he_warns_for_more_than_a_second_and_strikes_every_two() {
    for tick_ms in [50, 25] {
        let mut r = room(Archetypes, MobTypeId::PoxBehemoth, tick_ms);
        r.meet(100.);
        let b = watch(&mut r, 16., |_| {});
        let step = f64::from(tick_ms);
        for &(at, ms) in &b.warnings {
            assert!(
                (ms - 1100.).abs() <= step + 1.,
                "warning of {ms} ms at {at}"
            );
        }
        assert!(near(b.pause(), 2.2, 0.05), "pause {} s", b.pause());
        // The blow falls when the warning ends, neither before nor long after.
        let mut landed = 0;
        for &(at, ms) in &b.warnings {
            if at + ms + 2. * step > r.now() {
                continue;
            }
            assert!(
                b.blows
                    .iter()
                    .any(|&(t, _)| (t - at - ms).abs() <= 2. * step),
                "the blow announced at {at} never fell on a hero who stood still: {b:?}"
            );
            landed += 1;
        }
        assert!(landed >= 5, "{b:?}");
    }
}

#[test]
fn one_blow_is_heavy_and_the_danger_of_standing_still_is_todays() {
    let run = |mode| {
        let mut r = room(mode, MobTypeId::PoxBehemoth, 50);
        r.meet(90.);
        let b = watch(&mut r, 12., |_| {});
        let hp = r.sim.player(r.me).unwrap().vitals.max_hp;
        (b, hp)
    };
    let (today, _) = run(LegacyCircle);
    let (giant, hp) = run(Archetypes);
    assert!(
        near(giant.blows_per_second(), today.blows_per_second(), 0.10),
        "blows: {:.2} a second, today {:.2}",
        giant.blows_per_second(),
        today.blows_per_second()
    );
    assert!(
        near(giant.disease, today.disease, 0.10),
        "disease: {:.1} in 12 s, today {:.1}",
        giant.disease,
        today.disease
    );
    assert!(
        giant.blow() >= 4. * today.blow(),
        "one blow {:.1}, today {:.1}",
        giant.blow(),
        today.blow()
    );
    let most = giant.blows.iter().map(|b| b.1).fold(0., f64::max);
    assert!(most <= hp / 3., "one blow takes {most:.0} of {hp:.0}");
}

#[test]
fn he_reaches_four_tiles_and_a_hero_who_leaves_in_time_goes_free() {
    // The hero stands east of him and steps out along the same line as soon as he sees the warning.
    let step_out = |to: f64| {
        let mut r = room(Archetypes, MobTypeId::PoxBehemoth, 50);
        r.meet(100.);
        let (mut hits, mut tries) = (0, 0);
        for _ in 0..4 {
            let b = r.him();
            r.walk(Vec2::new(b.x + 100., b.y));
            // Wait for the next warning.
            let mut seen = None;
            for _ in 0..120 {
                let e = r.sim.step();
                if e.iter()
                    .any(|e| matches!(e, Event::Windup { by, .. } if *by == r.foe))
                {
                    seen = Some(r.now());
                    break;
                }
            }
            let at = seen.expect("he strikes at a hero in his reach");
            let b = r.him();
            r.walk(Vec2::new(b.x + to, b.y));
            tries += 1;
            while r.now() < at + 1500. {
                let e = r.sim.step();
                hits += usize::from(e.iter().any(
                    |e| matches!(e, Event::Hit { victim, by: Some(by), .. } if *victim == r.me && *by == r.foe),
                ));
            }
        }
        (hits, tries)
    };
    // 128 u and the hero's half width: 137 u is inside, 137 u is outside today's 112 u.
    let inside = 128. + HERO_HALF - 8.;
    assert_eq!(step_out(inside), (4, 4), "a hero {inside} u away is hit");
    assert_eq!(
        step_out(inside + 25.),
        (0, 4),
        "a hero who walks out during the warning is missed"
    );
}

#[test]
fn he_strikes_at_a_hero_who_runs_round_him() {
    // A hero who circles at full speed leaves the point he is aimed at, not the half circle: running round him is no
    // way to be left alone, as it is none today.
    let mut r = room(Archetypes, MobTypeId::PoxBehemoth, 50);
    r.meet(90.);
    let b = watch(&mut r, 12., |r| {
        if !r.may_order() {
            return;
        }
        let (h, b) = (r.hero(), r.him());
        let a = atan2(h.y - b.y, h.x - b.x) + 0.9;
        r.walk(Vec2::new(b.x + 90. * cos(a), b.y + 90. * sin(a)));
    });
    assert!(
        b.warnings.iter().all(|w| w.1 > 1000.),
        "a full warning each time: {:?}",
        b.warnings
    );
    assert!(b.warnings.len() >= 4, "{b:?}");
    assert!(b.blows.len() >= 3, "{b:?}");
}

#[test]
fn he_walks_slowly() {
    let mut r = room(Archetypes, MobTypeId::PoxBehemoth, 50);
    r.meet(60.);
    // The hero runs off in a straight line; he follows.
    let start = r.hero();
    let centre = Vec2::new(
        f64::from(rh_sim::arenas::practice_arena().map.w) * TILE / 2.,
        f64::from(rh_sim::arenas::practice_arena().map.h) * TILE / 2.,
    );
    let d = away(start, centre).max(1.);
    let to = Vec2::new(
        start.x + (centre.x - start.x) / d * 420.,
        start.y + (centre.y - start.y) / d * 420.,
    );
    r.walk(to);
    let mut fastest = 0f64;
    let mut before = r.him();
    for _ in 0..50 {
        r.sim.step();
        let at = r.him();
        fastest = fastest.max(away(at, before) / 0.05);
        before = at;
    }
    let tiles = fastest / TILE;
    assert!((2.5..=3.0).contains(&tiles), "{tiles:.2} tiles a second");
}

#[test]
fn a_sword_does_not_stop_his_blow() {
    let mut r = room(Archetypes, MobTypeId::PoxBehemoth, 50);
    r.meet(90.);
    let b = watch(&mut r, 9., |r| {
        if r.may_order() {
            r.swing_at_him();
        }
    });
    assert_eq!(b.staggers, 0, "nothing knocks him out of a blow");
    assert!(near(b.pause(), 2.2, 0.05), "pause {} s", b.pause());
    assert!(b.swings + 1 >= b.warnings.len(), "{b:?}");
}

#[test]
fn his_numbers_are_content_and_nobody_else_changes() {
    let row = |name: &str| {
        REGISTRY
            .iter()
            .find(|e| e.name == name)
            .map(|e| match e.val {
                ContentVal::F64(v) => v,
                ContentVal::U64(v) => v as f64,
                ContentVal::I64(v) => v as f64,
            })
    };
    for (name, low, high) in [
        ("POX_BEHEMOTH_WINDUP", 1.1, 1.1),
        ("POX_BEHEMOTH_INTERVAL", 2.2, 2.2),
        ("POX_BEHEMOTH_INTERVAL_FLOOR", 2.2, 2.2),
        ("POX_BEHEMOTH_REACH", 128., 128.),
        ("POX_BEHEMOTH_MOVE_MULT", 0.5, 0.56),
    ] {
        let got = row(name).unwrap_or_else(|| panic!("{name} is a registered content row"));
        assert!((low..=high).contains(&got), "{name} = {got}");
    }
    // Nobody else's numbers change but those P-ELITE-WINDUP-1 names (the ten elites, only under `Archetypes`; its own test
    // `elite_windup.rs` holds them): an ordinary axe bearer keeps the shared timing in both modes, another big elite with
    // an axe under the legacy circle.
    for (mode, kind) in [
        (LegacyCircle, MobTypeId::MagmaBrute),
        (Archetypes, MobTypeId::MagmaBrute),
        (LegacyCircle, MobTypeId::AvalancheTroll),
    ] {
        let mut r = room(mode, kind, 50);
        r.meet(90.);
        let b = watch(&mut r, 6., |_| {});
        assert!(!b.warnings.is_empty(), "{} fights", kind.as_str());
        assert!(b.warnings.iter().all(|w| w.1 <= 251.), "{b:?}");
    }
    // The legacy circle keeps the legacy creature.
    let mut r = room(LegacyCircle, MobTypeId::PoxBehemoth, 50);
    r.meet(90.);
    let b = watch(&mut r, 6., |_| {});
    assert!(b.warnings.iter().all(|w| w.1 <= 97.), "{b:?}");
    assert!(b.pause() < 0.45, "{}", b.pause());
}
