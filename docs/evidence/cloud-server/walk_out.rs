//! How often is a hero who walks straight out of every warning still hit, by each of the ten elites?
//!
//! A measuring program, not a test and not part of the build. To run it, copy it to `crates/rh-sim/examples/walk_out.rs` and
//! `cargo run --release -p rh-sim --example walk_out`. It uses the public interface of the sim only, so it runs on the
//! state before these packets as well.
//!
//! One practice room for each blow, so that no wall is near and no blow hangs on the one before. The hero wakes the elite,
//! goes to his place 90 u from it and stands still; for the three that shoot also 300 u, where they like to stand (a hero
//! nearer than 160 u to a wand or 220 u to a bow makes them walk backwards while they aim). A fixed time (the reaction)
//! after the warning begins he walks away until the blow has fallen and its shot, if it is one, has ended. "Straight out"
//! is along the line from the elite, "sideways" square to it, as one dodges an arrow. From two thirds of the warning on
//! (0.53 s of 0.80 s, 0.70 s of 1.05 s) the direction of the blow stands. A shot is followed by its id, so one still in
//! flight from the blow before does not count. Spread: sixteen directions, three moments and two lengths of a step (50 and
//! 25 ms), 96 rooms a number; a room in which the elite raises no blow at him in his place within ten seconds is left out.
use rh_sim::archetype::HitboxMode;
use rh_sim::events::Event;
use rh_sim::math::{atan2, cos, hypot, sin};
use rh_sim::mob_catalog::{mob_type_by_id, MobTypeId};
use rh_sim::{
    EliteRule, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim, SimConfig,
    Vec2, WeaponId,
};

#[derive(Clone, Copy, PartialEq)]
enum Answer {
    Stands,
    /// Seconds from the first sign of the blow, and the angle to the straight way out.
    Leaves(f64, f64),
}

struct Room {
    sim: Sim,
    me: PlayerId,
    foe: PlayerId,
}

fn room(kind: MobTypeId, tick_ms: u32) -> Room {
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
            hitboxes: HitboxMode::Archetypes,
            elites: EliteRule::Rework,
            faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentenced,
            tick_ms,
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
            weapon0: Some(WeaponId::Sword),
            weapon1: None,
        }],
    );
    let me = sim.players()[0].id;
    sim.step();
    let code = MobTypeId::ALL.iter().position(|t| *t == kind).unwrap() as u32;
    let train = RawCommand::Train(rh_sim::input::TrainRaw {
        command: 3,
        id: code,
        count: 0,
        options: [0; 3],
        option_count: 0,
    });
    sim.submit(me, rh_sim::validate(train).unwrap()).unwrap();
    sim.step();
    let foe = sim
        .mobs()
        .iter()
        .find(|m| m.mob_type == Some(kind))
        .expect("spawned")
        .core
        .id;
    Room { sim, me, foe }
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
            .expect("lives")
            .core
            .pos()
    }
    fn order(&mut self, c: RawCommand) {
        let _ = self.sim.submit(self.me, rh_sim::validate(c).unwrap());
    }
    fn walk(&mut self, to: Vec2) {
        self.order(RawCommand::Move {
            x: to.x,
            y: to.y,
            seq: None,
        });
    }
    fn blow(&self) -> Option<(f64, f64)> {
        let m = self.sim.mobs().iter().find(|m| m.core.id == self.foe)?;
        m.core.weapon.action.map(|a| (a.started_at, a.lands_at))
    }
    fn now(&self) -> f64 {
        self.sim.server_time()
    }
    fn beat(&self) -> bool {
        self.now().rem_euclid(200.) < 1.
    }
    /// `r` u from the elite in direction `a`.
    fn spot(&self, a: f64, r: f64) -> Vec2 {
        let b = self.him();
        Vec2::new(b.x + r * cos(a), b.y + r * sin(a))
    }
    /// Wake the elite with one stroke, then stand `gap` u from it in direction `a`.
    fn meet(&mut self, a: f64, gap: f64, wait: f64) {
        for _ in 0..400 {
            let (h, b) = (self.hero(), self.him());
            if hypot(h.x - b.x, h.y - b.y) < 70. {
                break;
            }
            if self.beat() {
                self.walk(b);
            }
            self.sim.step();
        }
        let (h, b) = (self.hero(), self.him());
        self.order(RawCommand::Attack {
            a: atan2(b.y - h.y, b.x - h.x),
            t: None,
        });
        let end = self.now() + 500.;
        while self.now() < end {
            self.sim.step();
        }
        self.order(RawCommand::Release { a: 0., t: None });
        let end = self.now() + wait;
        while self.now() < end {
            if self.beat() {
                let to = self.spot(a, gap);
                self.walk(to);
            }
            self.sim.step();
        }
    }
}

/// One blow in a room of its own: did it hurt him? `None`: the elite raised no blow in ten seconds.
fn blow(
    kind: MobTypeId,
    gap: f64,
    tick_ms: u32,
    a: f64,
    wait: f64,
    answer: Answer,
) -> Option<bool> {
    let mut r = room(kind, tick_ms);
    r.meet(a, gap, wait);
    let near = |r: &Room| {
        let (h, b) = (r.hero(), r.him());
        (hypot(h.x - b.x, h.y - b.y) - gap).abs() < 20.
    };
    let mut last = r.blow().map(|b| b.0);
    let end = r.now() + 10_000.;
    // The first blow that begins with him in his place.
    let start = loop {
        if r.now() > end {
            return None;
        }
        if r.beat() && r.blow().is_none() {
            let to = r.spot(a, gap);
            r.walk(to);
        }
        r.sim.step();
        if let Some((start, _)) = r.blow() {
            if last != Some(start) && near(&r) {
                break start;
            }
            last = Some(start);
        }
    };
    let h = r.hero();
    r.walk(h);
    let lands = r.blow().expect("raised").1;
    let (mut left, mut shot) = (false, None);
    loop {
        if let Answer::Leaves(react, turn) = answer {
            if !left && r.now() + 1e-6 >= start + react * 1000. {
                let (h, b) = (r.hero(), r.him());
                let out = atan2(h.y - b.y, h.x - b.x) + turn;
                r.walk(Vec2::new(h.x + 400. * cos(out), h.y + 400. * sin(out)));
                left = true;
            }
        }
        let (mut hurt, mut ended) = (false, false);
        for e in r.sim.step().iter() {
            match e {
                Event::Hit {
                    victim,
                    by: Some(by),
                    weapon: Some(_),
                    passive: false,
                    ..
                } => {
                    hurt |= *victim == r.me && *by == r.foe;
                }
                Event::ProjectileLaunched(l) if l.owner == r.foe && shot.is_none() => {
                    shot = Some(l.id)
                }
                Event::ProjectileEnded { launch, .. } => ended |= shot == Some(launch.id),
                _ => {}
            }
        }
        // A shot counts by its own end, so that the one before it, still in flight, does not. A blow counts where it falls.
        match shot {
            Some(_) if ended => return Some(hurt),
            None if hurt && r.now() + 1e-6 >= lands => return Some(true),
            _ if r.now() > lands + 3000. || (shot.is_none() && r.now() > lands + 200.) => {
                return Some(false)
            }
            _ => {}
        }
    }
}

fn main() {
    let side = std::f64::consts::FRAC_PI_2;
    let answers = [
        Answer::Stands,
        Answer::Leaves(0.25, 0.),
        Answer::Leaves(0.4, 0.),
        Answer::Leaves(0.55, 0.),
        Answer::Leaves(0.4, side),
        Answer::Leaves(0.6, side),
        Answer::Leaves(0.75, side),
    ];
    println!("| elite, distance | stands still | straight out after 0.25 s | after 0.40 s | after 0.55 s | sideways after 0.40 s | after 0.60 s | after 0.75 s |");
    println!("|---|---|---|---|---|---|---|---|");
    let mut kinds = Vec::new();
    for kind in MobTypeId::ALL
        .into_iter()
        .filter(|k| mob_type_by_id(k.as_str()).unwrap().elite)
    {
        kinds.push((kind, 90.));
        if matches!(kind.as_str(), "ratOgre" | "ashDrake" | "bloodSaint") {
            kinds.push((kind, 300.));
        }
    }
    let lines: Vec<String> = std::thread::scope(|s| {
        let jobs: Vec<_> = kinds
            .iter()
            .map(|&(kind, gap)| {
                s.spawn(move || {
                    let mut line = format!("| {}, {gap} u", kind.as_str());
                    for answer in answers {
                        let (mut n, mut hit) = (0, 0);
                        for tick_ms in [50, 25] {
                            for dir in 0..16 {
                                let a = f64::from(dir) * std::f64::consts::FRAC_PI_8;
                                for wait in [3000., 3400., 3800.] {
                                    if let Some(h) = blow(kind, gap, tick_ms, a, wait, answer) {
                                        n += 1;
                                        hit += u32::from(h);
                                    }
                                }
                            }
                        }
                        line += &format!(
                            " | {:.0} % ({hit} of {n})",
                            100. * f64::from(hit) / f64::from(n.max(1))
                        );
                    }
                    line + " |"
                })
            })
            .collect();
        jobs.into_iter().map(|j| j.join().unwrap()).collect()
    });
    for l in lines {
        println!("{l}");
    }
}
