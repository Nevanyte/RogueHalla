//! The nine quests P-RAID-QUESTS-REST-1 taught the RaidBot, each played in a real sim: the kill quests (The Warden, Elite
//! Slayer, A Bone to Pick, Rime Hunt), the PvP and event quests (Bounty Hunter, Gatecrasher, The Burning Crown), the
//! search (Whispers in the Brush) and the gather (Feed or Hunt).
//!
//! The harness is `tests/raid_quests.rs`'s: a `RaidBot` seated as a human on the live content world, started a short walk
//! from the quest's giver, driven by `drive_seats_with` -> `Sim::step_into` -> `feed_seats`. A quest is accepted when the
//! seat's own view shows `owner_accepted` and completed when the sim says so (`Sim::quest_attempts`, read by the test
//! only). Only the quest under test is worth anything, so the runs prove its executor and not the arbiter's taste.
use rh_policy::bots::raid::values::{ElitePrices, Prices};
use rh_policy::bots::{PersonaId, RaidBot, TierId};
use rh_policy::{drive_seats_with, feed_seats, scripted, MatchStart, Policy, Seat, SeatStats};
use rh_sim::mob_catalog::MobTypeId;
use rh_sim::trusted_build::TrustedBuild;
use rh_sim::{
    Arena, ArenaMode, ArenaRules, Event, FactionId, ItemObserver, Observation, Placement, PlayerId,
    Secrets, SightCache, Sim, SimConfig, Vec2, WeaponId,
};
use std::sync::Arc;

const START_DIST: f64 = 160.;

fn map() -> Arena {
    let path = concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../rh-sim/src/mapdata/fixtures/seed1.map.json"
    );
    let text = std::fs::read_to_string(path).expect("the seed1 fixture map");
    let file: rh_sim::mapdata::MapExport = serde_json::from_str(&text).expect("rh-map/2 json");
    file.validate()
        .expect("an admitted map")
        .into_arena()
        .expect("an arena")
}

/// `LOCAL` with only `def`'s reward left on the board, and camps and elites worth next to nothing of their own: the hunts
/// borrow the Farm and Elite executors' fights, so both stay on, but no other camp draws the seat off.
fn only(def: &'static str) -> Prices {
    let row = (def, Prices::LOCAL.reward_value(def));
    Prices {
        camp: 0.2,
        chest: 0.2,
        reward_default: 0.,
        reward_rows: Box::leak(Box::new([row])),
        elite: ElitePrices {
            share: 0.2,
            pool_pick: 0.2,
            ..ElitePrices::LOCAL
        },
        ..Prices::LOCAL
    }
}

/// One scene: the quest, what the fighter brings, and who else is there.
#[derive(Clone)]
struct Scene {
    def: &'static str,
    seed: u64,
    weapon: WeaponId,
    /// Normal camps banked before the start (12 stacks each) and large potions held.
    camps: u32,
    potions: u8,
    /// Stacks chosen for the kill instead of spread: 72 each of damage, Offense and attack speed.
    focused: bool,
    /// Idle players standing this far east of the giver on open floor: (distance, hp).
    others: Vec<(f64, Option<f64>)>,
    lifecycle: ArenaMode,
    ticks: u32,
}

impl Scene {
    fn new(def: &'static str, seed: u64) -> Self {
        Self {
            def,
            seed,
            weapon: WeaponId::Sword,
            camps: 0,
            potions: 0,
            focused: false,
            others: Vec::new(),
            lifecycle: ArenaMode::Off,
            ticks: 3_600,
        }
    }
    fn built(self, camps: u32, potions: u8) -> Self {
        Self {
            camps,
            potions,
            ..self
        }
    }
    /// A seat built to kill (18 camps' worth of stacks), with a bow and two potions.
    fn hunter(self) -> Self {
        Self {
            weapon: WeaponId::Bow,
            focused: true,
            ..self.built(0, 2)
        }
    }
    fn config(&self) -> SimConfig {
        SimConfig {
            lifecycle: self.lifecycle.clone(),
            min_players: 1,
            ..SimConfig::live_content()
        }
    }
}

fn floor_line(arena: &Arena, a: Vec2, b: Vec2) -> bool {
    (0..=40).all(|i| {
        let t = f64::from(i) / 40.;
        arena.map.is_floor(
            rh_sim::map::world_to_tile(a.x + (b.x - a.x) * t),
            rh_sim::map::world_to_tile(a.y + (b.y - a.y) * t),
        )
    })
}

/// A point `d` from `at` with a floor line to it, trying 16 directions from `turn` on.
fn beside(arena: &Arena, at: Vec2, d: f64, turn: u32) -> Vec2 {
    (0..16)
        .map(|k| {
            let a = f64::from((k + turn) % 16) * std::f64::consts::TAU / 16.;
            Vec2::new(
                at.x + rh_sim::math::cos(a) * d,
                at.y + rh_sim::math::sin(a) * d,
            )
        })
        .find(|p| floor_line(arena, *p, at))
        .expect("open floor near the giver")
}

fn fighter(name: &str, bot: bool, at: Vec2, weapon: WeaponId, hp: Option<f64>) -> Placement {
    Placement {
        profile: name.into(),
        faction: if bot {
            FactionId::Frost
        } else {
            FactionId::Holy
        },
        bot,
        at,
        hp,
        weapon0: Some(weapon),
        weapon1: None,
    }
}

fn observe(sim: &Sim, observer: &mut ItemObserver) -> Observation {
    let mut obs = Observation::default();
    observer
        .prepare_into(sim, &[], &mut obs, None)
        .expect("an observation")
        .commit();
    obs
}

/// `camps` normal camps' worth of stacks, spread over the stats the map's normal camps pay.
fn banked(sim: &Sim, camps: u32) -> TrustedBuild {
    let buffs = sim.camp_buffs();
    let pays: Vec<MobTypeId> = sim
        .camp_rosters()
        .iter()
        .enumerate()
        .filter(|(_, r)| r.elite.is_none())
        .map(|(i, r)| buffs.get(i).copied().flatten().unwrap_or(r.mob_type))
        .collect();
    let mut stacks: Vec<(MobTypeId, u64)> = Vec::new();
    for k in 0..camps as usize {
        let stat = pays[(k * 7 + 3) % pays.len()];
        match stacks.iter_mut().find(|(m, _)| *m == stat) {
            Some(e) => e.1 += 12,
            None => stacks.push((stat, 12)),
        }
    }
    TrustedBuild {
        stacks,
        ..Default::default()
    }
}

fn world(s: &Scene) -> (Sim, PlayerId) {
    let secrets = Secrets::from_seed(s.seed);
    let arena = rh_sim::quests::board::map_admission::ensure(Arc::new(map()), secrets)
        .expect("a board-admitted map");
    let probe = Sim::reset_active(
        SimConfig {
            lifecycle: ArenaMode::Off,
            ..s.config()
        },
        arena.clone(),
        secrets,
        &[fighter("probe", false, arena.centre(), s.weapon, None)],
    );
    let giver = observe(&probe, &mut ItemObserver::new(probe.players()[0].id))
        .quests
        .expect("a human seat sees the board")
        .rows
        .iter()
        .find(|r| r.def == s.def)
        .unwrap_or_else(|| panic!("seed {} deals {}", s.seed, s.def))
        .giver;
    let mut placed = vec![fighter(
        "raider",
        false,
        beside(&arena, giver, START_DIST, 0),
        s.weapon,
        None,
    )];
    for (i, (d, hp)) in s.others.iter().enumerate() {
        placed.push(fighter(
            &format!("other{i}"),
            true,
            beside(&arena, giver, *d, 8 + 3 * i as u32),
            WeaponId::Sword,
            *hp,
        ));
    }
    let mut build = banked(&probe, s.camps);
    if s.focused {
        build.stacks = [
            MobTypeId::EmberImp,
            MobTypeId::Pardoner,
            MobTypeId::PlagueRat,
        ]
        .map(|m| (m, 72))
        .to_vec();
    }
    let mut sim = Sim::reset_active(s.config(), arena, secrets, &placed);
    let me = sim.players()[0].id;
    rh_sim::trusted_build::apply(&mut sim, me, &build).expect("the declared stacks");
    if s.potions > 0 {
        let mut checkpoint = serde_json::to_value(&sim).expect("a checkpoint");
        checkpoint["world"]["players"][0]["potion_large"] = serde_json::json!(s.potions);
        sim = Sim::restore(checkpoint).expect("the declared stock is accepted");
    }
    (sim, me)
}

#[derive(Debug, Default)]
struct Run {
    /// The ticks the seat's view first showed the quest accepted, and the sim first said it was completed.
    accepted: Option<u32>,
    completed: Option<u32>,
    died: Option<u32>,
    /// Attempts begun (a row accepted again after it lapsed counts again).
    attempts: u32,
    /// Quests accepted other than the scene's.
    strays: Vec<String>,
    stats: SeatStats,
    fault: Option<rh_policy::Fault>,
    hash: u64,
    /// The last goals and reasons, one line per change.
    trail: Vec<String>,
}

fn run(s: &Scene) -> Run {
    let (mut sim, me) = world(s);
    let start = MatchStart::of(&sim, me, s.seed);
    let policy: Box<dyn Policy> =
        Box::new(RaidBot::new(TierId::Normal, PersonaId::Farmer).with_prices(only(s.def)));
    let mut seats = vec![Seat::new(&start, policy, Box::new(scripted::Idle))];
    seats[0].bind_fx(&sim).expect("a new seat binds");
    let mut sight = SightCache::new();
    let mut events: Vec<Event> = Vec::new();
    let mut reader = ItemObserver::new(me);
    let mut r = Run::default();
    let mut was = false;
    for tick in 0..s.ticks {
        drive_seats_with(&mut sim, &mut seats, &events, &mut sight, |_, _| {});
        events.clear();
        sim.step_into(&mut events);
        feed_seats(&sim, &mut seats);
        let obs = observe(&sim, &mut reader);
        let mut now = false;
        for row in obs.quests.iter().flat_map(|q| &q.rows) {
            if row.owner_accepted && row.def == s.def {
                now = true;
                r.accepted.get_or_insert(tick);
            } else if row.owner_accepted && !r.strays.contains(&row.def) {
                r.strays.push(row.def.clone());
            }
            if row.def == s.def {
                let me = sim.player(me).expect("seated");
                let line = format!(
                    "{}{} {:?}",
                    if row.owner_accepted {
                        "accepted"
                    } else {
                        "open"
                    },
                    if row.owner_ready { " ready" } else { "" },
                    row.objective,
                );
                if r.trail.last().is_none_or(|l| !l.ends_with(&line)) {
                    r.trail.push(format!(
                        "{tick}: at {:.0},{:.0} hp {:.0}/{:.0} left {:.0}s {line}",
                        me.pos().x,
                        me.pos().y,
                        me.core.vitals.hp,
                        me.core.vitals.max_hp,
                        (row.expires_at - sim.server_time()) / 1_000.,
                    ));
                }
            }
        }
        r.attempts += u32::from(now && !was);
        was = now;
        if sim
            .quest_attempts(me)
            .iter()
            .any(|a| a.completed && a.quest.definition().id == s.def)
        {
            r.completed = Some(tick);
            break;
        }
        if !sim.player(me).is_some_and(|p| p.standing()) {
            r.died = Some(tick);
            break;
        }
    }
    r.stats = seats[0].stats.clone();
    r.fault = seats[0].fault.clone();
    r.hash = sim.state_hash();
    r
}

/// Every command was taken, nothing but the scene's quest was accepted, no seat fault.
fn clean(s: &Scene, r: &Run) {
    let at = format!("{} seed {}", s.def, s.seed);
    assert!(r.fault.is_none(), "{at}: a seat fault: {r:#?}");
    assert_eq!(r.stats.fallback_decisions, 0, "{at}: {r:#?}");
    assert_eq!(r.stats.rejected, 0, "{at}: a refused command: {r:#?}");
    assert!(r.strays.is_empty(), "{at}: other quests accepted: {r:#?}");
}

/// Plays every scene; the seat must accept in all of them and complete at least `floor`.
fn completes(scenes: &[Scene], floor: usize) {
    let runs: Vec<(u64, Run)> = scenes.iter().map(|s| (s.seed, run(s))).collect();
    for (s, (_, r)) in scenes.iter().zip(&runs) {
        println!(
            "{} seed {}: accepted {:?} completed {:?} died {:?} attempts {}",
            s.def, s.seed, r.accepted, r.completed, r.died, r.attempts
        );
        if std::env::var("TRAIL").is_ok() {
            println!("{:#?}", r.trail);
        }
    }
    for (s, (_, r)) in scenes.iter().zip(&runs) {
        clean(s, r);
        assert!(
            r.accepted.is_some(),
            "{} seed {}: never accepted: {r:#?}",
            s.def,
            s.seed
        );
    }
    let done = runs.iter().filter(|(_, r)| r.completed.is_some()).count();
    assert!(
        done >= floor,
        "{} completed on {done} of {} seeds, fewer than {floor}: {runs:#?}",
        scenes[0].def,
        scenes.len()
    );
}

fn sweep(def: &'static str, seeds: &[u64], f: impl Fn(Scene) -> Scene) -> Vec<Scene> {
    seeds.iter().map(|&s| f(Scene::new(def, s))).collect()
}

#[test]
fn elite_slayer_is_accepted_and_completed() {
    completes(
        &sweep("elite_slayer", &[4, 11, 16, 28], |s| s.built(12, 2)),
        3,
    );
}

#[test]
fn a_bone_to_pick_is_accepted_and_completed_before_its_timer() {
    completes(
        &sweep("a_bone_to_pick", &[1, 2, 7, 20, 21, 22, 28], Scene::hunter),
        4,
    );
}

#[test]
fn the_warden_is_accepted_and_completed() {
    completes(
        &sweep("the_warden", &[5, 7, 8, 11, 17], |s| Scene {
            ticks: 6_000,
            ..s.hunter()
        }),
        4,
    );
}

#[test]
fn rime_hunt_is_accepted_and_completed_before_its_timer() {
    completes(
        &sweep("rime_hunt", &[1, 5, 7, 17, 18], |s| s.built(4, 1)),
        4,
    );
}

#[test]
fn whispers_in_the_brush_is_found_by_searching_the_bushes() {
    completes(
        &sweep("whispers_in_the_brush", &[2, 3, 5, 6, 7, 8], |s| s),
        5,
    );
}

#[test]
fn feed_or_hunt_feeds_the_forager() {
    completes(&sweep("feed_or_hunt", &[3, 6, 7, 9, 11], |s| s), 4);
}

#[test]
fn the_burning_crown_is_carried_home() {
    completes(&sweep("the_burning_crown", &[1, 2, 4, 6, 8], |s| s), 4);
}

#[test]
fn bounty_hunter_kills_the_marked_player() {
    completes(
        &sweep("bounty_hunter", &[1, 3, 13, 14], |s| Scene {
            // The second keeps the match going once the first is down.
            others: vec![(500., None), (300., None)],
            ..s
        }),
        4,
    );
}

/// A lock 40 s in; sudden death from 10 s into it, so the hurt opponent falls and the gates reopen.
fn early_lock() -> ArenaMode {
    ArenaMode::Source(ArenaRules {
        plan_seconds: 0.,
        first_patience_seconds: Some(40.),
        coliseum_schedule: None,
        patience_seconds: 300.,
        patience_min_seconds: 120.,
        sudden_death_seconds: 10.,
    })
}

#[test]
fn gatecrasher_hits_two_opponents_in_the_lock_and_returns() {
    completes(
        &sweep("gatecrasher", &[1, 3, 6, 8], |s| Scene {
            others: vec![(300., None), (400., None), (500., Some(60.))],
            lifecycle: early_lock(),
            ..s
        }),
        3,
    );
}

#[test]
fn a_run_replays_exactly() {
    for s in [
        Scene::new("elite_slayer", 11).built(12, 2),
        Scene::new("whispers_in_the_brush", 5),
        Scene::new("the_burning_crown", 4),
    ] {
        let (a, b) = (run(&s), run(&s));
        assert!(a.accepted.is_some(), "{}: the run takes it", s.def);
        assert_eq!(a.completed, b.completed, "{}", s.def);
        assert_eq!(a.stats, b.stats, "{}: the same proposals", s.def);
        assert_eq!(a.hash, b.hash, "{}: the same final state", s.def);
    }
}
