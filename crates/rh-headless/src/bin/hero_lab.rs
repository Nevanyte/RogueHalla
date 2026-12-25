//! Whole eight-seat raids for the hero balance pass: every seat a RaidBot, builds dealt evenly, one row per seat with what
//! decided its raid (place, farm over time, quests, kills, names, bodies, weapon). JSON lines on stdout.
//!
//! hero_lab --seeds 1..11 [--jobs 4] [--max-ticks 24000] [--set name=value,...]   (needs `--features elite-bench`)
use rh_headless::balance_lab::generated_arena;
use rh_headless::{Agent, AgentSpec, Env, EnvConfig};
use rh_policy::bots::raid::style::{style_of, STYLES};
use rh_policy::bots::{assign_seats, RaidBot};
use rh_policy::{
    InputKind, InputPreview, InputRefusal, InputRequirements, MatchStart, Policy, PolicyInput,
    PolicySpec, PolicyStats,
};
use rh_sim::mob_catalog::normal_types_of;
use rh_sim::{Event, FactionId, Observation, PublicCommand, SimConfig};
use serde_json::json;
use std::collections::BTreeMap;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};

const SEATS: usize = 8;

fn stacks(p: &rh_sim::state::Player) -> u64 {
    FactionId::ALL
        .into_iter()
        .flat_map(normal_types_of)
        .map(|m| p.farm.count(m.id))
        .sum()
}

/// What a seat's bot is doing now (`goal: why`).
type Doing = Arc<Mutex<String>>;

/// A RaidBot that says what it is doing.
struct Watched {
    bot: RaidBot,
    doing: Doing,
}

impl Policy for Watched {
    fn input_requirements(&self) -> InputRequirements {
        self.bot.input_requirements()
    }
    fn input_kind(&self) -> InputKind {
        self.bot.input_kind()
    }
    fn spec(&self) -> PolicySpec {
        self.bot.spec()
    }
    fn stats(&self) -> Option<PolicyStats> {
        self.bot.stats()
    }
    fn reset(&mut self, m: &MatchStart) {
        self.bot.reset(m);
    }
    fn decide(&mut self, obs: &Observation) -> Vec<PublicCommand> {
        self.bot.decide(obs)
    }
    fn decide_into(&mut self, obs: &Observation, out: &mut Vec<PublicCommand>) {
        self.bot.decide_into(obs, out);
    }
    fn check_input(&self, input: InputPreview<'_>) -> Result<(), InputRefusal> {
        self.bot.check_input(input)
    }
    fn decide_input_into(
        &mut self,
        input: PolicyInput<'_>,
        out: &mut Vec<PublicCommand>,
    ) -> Result<(), InputRefusal> {
        let done = self.bot.decide_input_into(input, out);
        let (goal, _, why) = self.bot.goal();
        *self.doing.lock().unwrap() = format!("{:?}: {why}", goal.kind);
        done
    }
}

#[derive(Clone, Default)]
struct Row {
    alive_ticks: u64,
    moved: u64,
    still: u64,
    farm: [Option<u64>; 4],
    kills: u32,
    killer: Option<String>,
    died_at: Option<f64>,
    place: Option<u32>,
    weapon: Option<String>,
    camps: u16,
    names: u8,
    hunts: u8,
    bodies: u8,
    last: (f64, f64),
    dealt_to_players: f64,
    /// Who landed the last hit on this seat.
    last_hit: Option<String>,
    /// Ticks spent on each thing the bot said it was doing, by minute band.
    diary: BTreeMap<(u8, String), u64>,
}

fn play(seed: u64, max_ticks: u32) -> Result<(), String> {
    let arena = generated_arena(seed)?;
    let sim = SimConfig {
        min_players: 2,
        lobby_seconds: 5.,
        fill_seconds: 3.,
        ..SimConfig::live_content()
    };
    let minute = 60_000 / sim.tick_ms;
    let seats = assign_seats(seed, SEATS);
    let faction = |i: usize| FactionId::ALL[(i + seed as usize) % 5];
    let draw = |i: usize| {
        let n = STYLES[faction(i) as usize].len();
        (((seed as usize / 5 + i / 5) % n) as f64 + 0.5) / n as f64
    };
    let doing: Vec<Doing> = (0..SEATS).map(|_| Doing::default()).collect();
    let agents = (0..SEATS)
        .map(|i| AgentSpec {
            profile: format!("bot{i}"),
            faction: faction(i),
            bot: false,
            agent: Agent::Policy {
                policy: Box::new(Watched {
                    bot: RaidBot::new(seats[i].0, seats[i].1).with_build(draw(i)),
                    doing: doing[i].clone(),
                }),
            },
        })
        .collect();
    let mut env = Env::new(
        EnvConfig {
            arena,
            sim,
            max_ticks,
            record: false,
        },
        agents,
        seed,
    );
    let ids: Vec<_> = env.sim.players().iter().map(|p| p.id).collect();
    let mut rows = vec![Row::default(); SEATS];
    let mut quests = [0u32; SEATS];
    let mut started = None;
    loop {
        let p = env.advance(&[]);
        let tick = env.sim.tick();
        if started.is_none() && env.sim.phase() == rh_sim::Phase::Active {
            started = Some(tick);
        }
        let age = started.map_or(0, |s| tick - s);
        for e in env.last_events() {
            match e {
                Event::Death { id, by, .. } => {
                    if let Some(i) = ids.iter().position(|x| x == id) {
                        rows[i].died_at = Some(f64::from(age) / f64::from(minute));
                        let by_seat = by.and_then(|b| ids.iter().position(|x| *x == b));
                        rows[i].killer = Some(match by_seat {
                            Some(k) => {
                                rows[k].kills += 1;
                                faction(k).as_str().into()
                            }
                            None if by.is_some() => "mob".into(),
                            None => "hazard".into(),
                        });
                    }
                }
                Event::Resolved { id, result, .. } => {
                    if let Some(i) = ids.iter().position(|x| x == id) {
                        rows[i].place = Some(result.place);
                    }
                }
                _ => {}
            }
        }
        for (i, id) in ids.iter().enumerate() {
            let Some(pl) = env.sim.player(*id).filter(|p| p.standing()) else {
                continue;
            };
            let r = &mut rows[i];
            r.alive_ticks += 1;
            // By minute band: 0 to 4, 5 to 9, 10 on.
            let band = (age / (5 * minute)).min(2) as u8;
            *r.diary
                .entry((band, doing[i].lock().unwrap().clone()))
                .or_default() += 1;
            let at = (pl.body.x, pl.body.y);
            if rh_sim::math::hypot(at.0 - r.last.0, at.1 - r.last.1) >= 1. {
                r.moved += 1;
            } else {
                r.still += 1;
            }
            r.last = at;
            r.weapon = Some(pl.active_weapon().as_str().into());
            r.camps = pl.camps_cleared;
            r.names = pl.credit.sentence;
            r.hunts = pl.hunt_stacks;
            r.bodies = pl.farm.corpse_stacks();
            if tick % 40 == 0 {
                quests[i] = env
                    .sim
                    .quest_attempts(*id)
                    .iter()
                    .filter(|q| q.completed)
                    .count() as u32;
            }
            for (k, m) in [5, 10, 15, 20].into_iter().enumerate() {
                if started.is_some() && age == m * minute {
                    r.farm[k] = Some(stacks(pl));
                }
            }
        }
        for h in env.sim.landed_hits() {
            let by = h.by.and_then(|b| ids.iter().position(|x| *x == b));
            let Some(v) = ids.iter().position(|x| *x == h.victim) else {
                continue;
            };
            if let Some(i) = by {
                rows[i].dealt_to_players += h.amount;
            }
            rows[v].last_hit = Some(match (by, h.by) {
                (Some(i), _) => faction(i).as_str().into(),
                (None, Some(m)) => env.sim.mobs().iter().find(|x| x.core.id == m).map_or(
                    "gone".into(),
                    |x| match (x.owner, x.mob_type) {
                        (Some(_), _) => "zombie".into(),
                        (_, Some(t)) => t.as_str().into(),
                        _ => "mob".into(),
                    },
                ),
                (None, None) => "ground or arena".into(),
            });
        }
        if p.terminated || p.truncated {
            break;
        }
    }
    let mut out = String::new();
    for (i, r) in rows.iter().enumerate() {
        let standing = env.sim.player(ids[i]).is_some_and(|p| p.standing());
        let mut diary: Vec<_> = r
            .diary
            .iter()
            .map(|((band, what), n)| (*band, what.clone(), *n))
            .collect();
        diary.sort_by_key(|d| std::cmp::Reverse(d.2));
        diary.truncate(14);
        out += &json!({
            "diary": diary,
            "seed": seed, "seat": i, "hero": faction(i).as_str(), "build": style_of(faction(i), draw(i)).id,
            "tier": seats[i].0.as_str(), "place": r.place, "standing": standing,
            "alive_min": r.alive_ticks as f64 / f64::from(minute), "still": r.still as f64 / r.alive_ticks.max(1) as f64,
            "farm": r.farm, "camps": r.camps, "quests": quests[i], "kills": r.kills, "names": r.names, "hunts": r.hunts,
            "bodies": r.bodies, "weapon": r.weapon, "killer": r.killer, "last_hit": r.last_hit, "died_at": r.died_at,
            "dealt": r.dealt_to_players.round(),
        })
        .to_string();
        out.push('\n');
    }
    print!("{out}");
    Ok(())
}

fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let value = |n: &str| {
        args.iter()
            .position(|a| a == n)
            .and_then(|i| args.get(i + 1).cloned())
    };
    if let Some(changes) = value("--set") {
        rh_sim::kits::trial::play(&changes).expect("--set");
    }
    let seeds = value("--seeds").unwrap_or_else(|| "1..3".into());
    let (a, b) = seeds.split_once("..").expect("--seeds A..B");
    let (a, b): (u64, u64) = (a.parse().expect("A"), b.parse().expect("B"));
    let jobs: usize = value("--jobs").map_or(4, |v| v.parse().expect("--jobs"));
    let max_ticks: u32 = value("--max-ticks").map_or(60_000, |v| v.parse().expect("--max-ticks"));
    let next = AtomicU64::new(a);
    std::thread::scope(|s| {
        for _ in 0..jobs {
            s.spawn(|| loop {
                let seed = next.fetch_add(1, Ordering::Relaxed);
                if seed >= b {
                    break;
                }
                if let Err(e) = play(seed, max_ticks) {
                    eprintln!("seed {seed}: {e}");
                }
            });
        }
    });
}
