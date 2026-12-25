//! Player fights: the Fight goal (go for a rival worth killing, or for Sentenced's hunted name wherever he is) and the Defend
//! goal (a rival is on us: fight back, or get out). Both read only the delivered actors. The hero's Wish rides along
//! through the shared Wish policy.
use crate::bots::kite::away_point;
use crate::bots::raid::acts::Act;
use crate::bots::raid::exec::combat::shot_clear;
use crate::bots::raid::exec::travel::{move_intent, step_toward, straight_minutes};
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Step, Target};
use crate::bots::raid::percept::PlayerSeen;
use crate::bots::types::{Intent, IntentBody, IntentTiming, PRIORITY_COMBAT};
use crate::bots::wish::{WishFoe, WishModule};
use rh_sim::content::{weapon, Shape};
use rh_sim::{FactionId, Vec2, WeaponId};

/// A rival within this is close enough to be the one hitting us.
const ON_US_U: f64 = 220.;
/// A hit this recent (ms) means the fight is on.
const HIT_MS: f64 = 1_500.;
/// A rival out of sight this long (ms) ends a chase that is not the hunt.
const LOST_MS: f64 = 2_500.;
/// A chase with no hit either way this long (ms) is given up...
const DRY_MS: f64 = 9_000.;
/// ...and that rival is left alone for this long (ms).
const LEAVE_ALONE_MS: f64 = 25_000.;
/// One step of a retreat or a kite (units).
const STEP_U: f64 = 170.;
/// A rival farther than this is not on us, whatever still hurts (a burn or a disease outlives the fight it came from).
const AWAY_U: f64 = 520.;
/// In the opening peace a fight is left unless the odds are at least this good.
const PEACE_NERVE: f64 = 0.65;
/// Hunting starts this long into the raid (ms): a weapon and a few camps first.
const HUNT_FROM_MS: f64 = 90_000.;

#[derive(Default)]
pub struct Fight {
    wish: Option<WishModule>,
    /// The last sight of each rival: key, where, when, and the health share then.
    seen: Vec<(String, Vec2, f64, f64)>,
    /// When we were last hit with a rival on us, and by whom (the nearest that could reach us).
    attacker: Option<(String, f64)>,
    prev_hp: f64,
    /// The fight's last exchange (ms): a hit taken or the rival's health falling.
    exchange_at: f64,
    left_alone: Vec<(String, f64)>,
    active_from: Option<f64>,
    hunt_asked_at: f64,
}

fn reach(w: Option<WeaponId>) -> (f64, bool) {
    match weapon(w.unwrap_or(WeaponId::Fists)).shape {
        Shape::Arc { reach, .. } => (reach, false),
        Shape::Projectile { range, .. } => (range, true),
    }
}

/// The chance to win a fight to the death from what both health bars show, the farm this seat holds against what the raid's
/// age makes usual, and who holds a weapon.
fn win_chance(cx: &Cx<'_>, foe: &PlayerSeen, minutes: f64) -> f64 {
    let me = &cx.p.me;
    let stacks = cx.p.summary.as_ref().map_or(0., |s| {
        s.mob_rows.iter().map(|m| f64::from(m.stacks)).sum::<f64>()
    });
    let usual = 12. * minutes;
    let farm = ((stacks - usual) / (usual + 40.)).clamp(-1., 1.);
    let armed = |w: Option<WeaponId>| f64::from(u8::from(w.is_some_and(|w| w != WeaponId::Fists)));
    let hand = me.weapons[usize::from(me.slot.min(1))];
    let edge =
        3.2 * (me.hp_share() - foe.hp_share) + 1.6 * farm + 0.7 * (armed(hand) - armed(foe.weapon));
    1. / (1. + rh_sim::math::exp(-edge))
}

impl Fight {
    fn minutes(&self, now: f64) -> f64 {
        self.active_from.map_or(0., |t| (now - t).max(0.) / 60_000.)
    }

    fn rival<'a>(cx: &'a Cx<'_>, key: &str) -> Option<&'a PlayerSeen> {
        cx.p.players
            .iter()
            .chain(cx.p.hunted.iter())
            .find(|p| p.key == key && p.alive)
    }

    /// The rival on us: hit within `HIT_MS` while it could reach us.
    fn on_us<'a>(&self, cx: &'a Cx<'_>) -> Option<&'a PlayerSeen> {
        let (key, at) = self.attacker.as_ref()?;
        (cx.p.now - at <= HIT_MS)
            .then(|| Self::rival(cx, key))
            .flatten()
            .filter(|p| p.targetable && cx.p.dist(p.at) <= AWAY_U)
    }

    /// What killing this rival is worth (camp-equivalents).
    fn prize(cx: &Cx<'_>, key: &str) -> f64 {
        let prices = &cx.prices.fight;
        let hero = match cx.p.me.faction {
            // Sentenced: a mark and a pile of stacks, for the name he hunts or, with none, the first he hits.
            Some(FactionId::Sentenced)
                if cx.p.hunted_key.is_none() || cx.p.hunted_key.as_deref() == Some(key) =>
            {
                prices.name
            }
            // Plague: a body.
            Some(FactionId::Plague) => prices.body,
            _ => 0.,
        };
        prices.kill + hero
    }

    /// One think of fighting `foe`: close in, strike in reach, and with a ranged weapon step away from a melee rival while
    /// the next shot is not ready.
    pub(crate) fn strike(cx: &mut Cx<'_>, foe: &PlayerSeen) -> Vec<Intent> {
        let me = &cx.p.me;
        let at = me.at;
        let hand = me.weapons[usize::from(me.slot.min(1))];
        let (range, ranged) = reach(hand);
        let d = cx.p.dist(foe.at);
        let in_reach = d <= range * if ranged { 0.85 } else { 0.75 };
        let clear = !ranged || shot_clear(cx.paths, at, foe.at);
        if !(in_reach && clear) {
            return step_toward(cx.paths, at, foe.at)
                .map(|to| move_intent(to, "close in"))
                .into_iter()
                .collect();
        }
        let foe_ranged = reach(foe.weapon).1;
        if ranged && !foe_ranged && d < range * 0.45 && me.ready_at > cx.p.now + 150. {
            if let Some(to) = away_point(cx.paths, at, foe.at, STEP_U, 0.) {
                return vec![move_intent(to, "kite")];
            }
        }
        vec![Intent {
            body: IntentBody::Lock {
                target: foe.key.clone(),
                at: foe.at,
            },
            priority: PRIORITY_COMBAT,
            timing: IntentTiming::Step {},
            why: "fight".into(),
        }]
    }

    fn flee(cx: &mut Cx<'_>, foe: Vec2) -> Option<Intent> {
        away_point(cx.paths, cx.p.me.at, foe, STEP_U, 0.).map(|to| Intent {
            priority: PRIORITY_COMBAT,
            ..move_intent(to, "get out")
        })
    }
}

impl Executor for Fight {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::Fight, GoalKind::Defend]
    }
    fn reset(&mut self) {
        *self = Self::default();
    }
    fn observe(&mut self, cx: &mut Cx<'_>) {
        if !cx.prices.fight.on {
            return;
        }
        let now = cx.p.now;
        if cx.p.active && self.active_from.is_none() {
            self.active_from = Some(now);
            self.prev_hp = cx.p.me.hp_share();
        }
        let wish = self.wish.get_or_insert_with(|| {
            let mut w = WishModule::new();
            w.reset_in(cx.paths.collision_map(), cx.frost_wish);
            w
        });
        wish.absorb_hits(cx.p.hit_at, &cx.p.fighter_hits);
        wish.observe(&cx.p.base, cx.tier, cx.rng);
        let hp = cx.p.me.hp_share();
        let hurt = cx.p.hit_at.is_some() || hp < self.prev_hp - 1e-9;
        self.prev_hp = hp;
        // Named attackers first; else the nearest rival that could have reached us, when no mob is fighting beside us.
        let mob_beside = cx.p.mobs.iter().any(|m| {
            m.alive && m.engaged && cx.p.dist(m.at) <= crate::bots::raid::exec::farm::DEFEND_U
        });
        let named = cx.p.fighter_hits.last().map(|(k, _)| k.clone());
        let near = || {
            cx.p.players
                .iter()
                .filter(|p| p.alive && p.targetable)
                .filter(|p| cx.p.dist(p.at) <= (reach(p.weapon).0 + 40.).max(ON_US_U))
                .min_by(|a, b| {
                    cx.p.dist(a.at)
                        .total_cmp(&cx.p.dist(b.at))
                        .then_with(|| a.key.cmp(&b.key))
                })
                .map(|p| p.key.clone())
        };
        if hurt {
            if let Some(key) = named.or_else(|| if mob_beside { None } else { near() }) {
                self.attacker = Some((key, now));
                self.exchange_at = now;
            }
        }
        for p in cx.p.players.iter().chain(cx.p.hunted.iter()) {
            match self.seen.iter_mut().find(|s| s.0 == p.key) {
                Some(s) => {
                    if p.hp_share < s.3 - 1e-9 && cx.p.dist(p.at) <= 700. {
                        self.exchange_at = now;
                    }
                    *s = (p.key.clone(), p.at, now, p.hp_share);
                }
                None => self.seen.push((p.key.clone(), p.at, now, p.hp_share)),
            }
        }
        self.left_alone.retain(|(_, until)| *until > now);
    }
    fn urgent(&mut self, cx: &mut Cx<'_>) -> bool {
        cx.prices.fight.on
            && !matches!(cx.goal.kind, GoalKind::Defend | GoalKind::Fight)
            && self.on_us(cx).is_some()
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        let prices = cx.prices.fight;
        if !prices.on {
            return;
        }
        let now = cx.p.now;
        let minutes = self.minutes(now);
        if let Some(foe) = self.on_us(cx).cloned() {
            // Whatever we were doing is being contested: fight or leave, priced above any errand.
            out.push(Candidate {
                goal: RaidGoal::new(GoalKind::Defend, Target::Actor(foe.key)),
                value: prices.defend,
                success: 1.,
                death: 0.,
                loss: cx.prices.death_loss,
                minutes: prices.defend_seconds / 60.,
            });
        }
        let locked = cx.p.arena.is_some_and(|a| a.gates_locked);
        let rivals: Vec<PlayerSeen> =
            cx.p.players
                .iter()
                .chain(cx.p.hunted.iter())
                .filter(|p| p.alive && p.targetable)
                .cloned()
                .collect();
        let hand = cx.p.me.weapons[usize::from(cx.p.me.slot.min(1))];
        let ready = locked || (minutes * 60. >= prices.peace_seconds && hand.is_some());
        if !ready {
            return;
        }
        let mut done: Vec<String> = Vec::new();
        for foe in rivals {
            if done.contains(&foe.key)
                || (!locked && self.left_alone.iter().any(|(k, _)| *k == foe.key))
            {
                continue;
            }
            done.push(foe.key.clone());
            let win = win_chance(cx, &foe, minutes);
            // A fight can be left: only part of the lost ones end in death. Behind locked gates none can.
            let death = (1. - win) * if locked { 1. } else { prices.stuck };
            let value = Self::prize(cx, &foe.key) + if locked { prices.last_stand } else { 0. };
            out.push(Candidate {
                goal: RaidGoal::new(GoalKind::Fight, Target::Actor(foe.key.clone())),
                value,
                success: win * prices.finish,
                death,
                loss: cx.prices.death_loss,
                minutes: straight_minutes(cx.p.me.at, foe.at) + prices.fight_seconds / 60.,
            });
        }
    }
    fn start(&mut self, _goal: &RaidGoal, cx: &mut Cx<'_>) {
        self.exchange_at = cx.p.now;
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Actor(key) = &goal.target else {
            return Step::failed("fight without a rival");
        };
        let now = cx.p.now;
        let minutes = self.minutes(now);
        let hunt = cx.p.hunted_key.as_deref() == Some(key.as_str());
        let Some(foe) = Self::rival(cx, key).cloned() else {
            let last = self.seen.iter().find(|s| s.0 == *key).map(|s| (s.1, s.2));
            return match last {
                Some((at, when)) if now - when <= LOST_MS && cx.p.dist(at) > 60. => {
                    match step_toward(cx.paths, cx.p.me.at, at) {
                        Some(to) => {
                            Step::running(vec![move_intent(to, "after the rival")], "chasing")
                        }
                        None => Step::failed("no way to the rival"),
                    }
                }
                _ => Step::done("the rival is gone"),
            };
        };
        let locked = cx.p.arena.is_some_and(|a| a.gates_locked);
        let win = win_chance(cx, &foe, minutes);
        let hp = cx.p.me.hp_share();
        // Leave a fight that is being lost while there is health left to leave with.
        let nerve = cx.prices.fight.nerve + crate::bots::raid::style::nerve(cx.p.me.faction);
        let peace = !hunt && minutes * 60. < cx.prices.fight.peace_seconds;
        let leave = (win < nerve && hp < 0.75) || (peace && win < PEACE_NERVE);
        if !locked && leave && foe.hp_share > 0.15 {
            if let Some(step) = Self::flee(cx, foe.at) {
                self.left_alone.retain(|(k, _)| k != key);
                self.left_alone.push((key.clone(), now + LEAVE_ALONE_MS));
                return if cx.p.dist(foe.at) > AWAY_U {
                    Step::done("got away")
                } else {
                    Step::committed(vec![step], "getting out")
                };
            }
        }
        if goal.kind == GoalKind::Defend && self.on_us(cx).is_none() && cx.p.dist(foe.at) > 260. {
            return Step::done("the rival let go");
        }
        if !locked && now - self.exchange_at > DRY_MS && (!hunt || cx.p.dist(foe.at) < 400.) {
            self.left_alone.push((key.clone(), now + LEAVE_ALONE_MS));
            return Step::failed("a chase with no hit");
        }
        let close = cx.p.dist(foe.at) <= 420.;
        let intents = Self::strike(cx, &foe);
        if close {
            Step::committed(intents, "fighting a rival")
        } else {
            Step::running(intents, "going for a rival")
        }
    }
    fn ride_along(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        if !cx.prices.fight.on || !cx.p.active {
            return Step::none();
        }
        let mut step = Step::none();
        // Sentenced names his next rival once he is ready to go after one: someone in sight, else anyone still standing.
        let now = cx.p.now;
        if cx.p.me.faction == Some(FactionId::Sentenced)
            && cx.p.hunted_key.is_none()
            && self.active_from.is_some_and(|t| now - t >= HUNT_FROM_MS)
            && now - self.hunt_asked_at > 5_000.
        {
            let seen =
                cx.p.players
                    .iter()
                    .filter(|p| p.alive && p.targetable)
                    .min_by(|a, b| {
                        a.hp_share
                            .total_cmp(&b.hp_share)
                            .then_with(|| a.key.cmp(&b.key))
                    })
                    .map(|p| p.key.clone());
            let pick = seen.or_else(|| {
                let rest: Vec<&String> = cx.p.rivals.iter().collect();
                (!rest.is_empty()).then(|| {
                    rest[((cx.rng.next_f64() * rest.len() as f64) as usize).min(rest.len() - 1)]
                        .clone()
                })
            });
            if let Some(rival) = pick {
                self.hunt_asked_at = now;
                step.acts.push(Act::Hunt { rival });
            }
        }
        // The Wish, judged against the rival or mob the running goal fights.
        let foe = match &goal.target {
            Target::Actor(key) => Self::rival(cx, key).map(|p| WishFoe {
                id: p.key.clone(),
                x: p.at.x,
                y: p.at.y,
                mob: false,
                targetable: p.targetable,
                los: cx.paths.los(cx.p.me.at, p.at),
            }),
            _ => None,
        };
        if let Some(wish) = self.wish.as_mut() {
            step.intents = wish.intents(&cx.p.base, &[], foe.as_ref(), cx.tier, cx.rng, cx.paths);
        }
        step
    }
}
