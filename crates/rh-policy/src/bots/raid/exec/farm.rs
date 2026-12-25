//! Farm (P-RAID-0): clearing a camp with the mob_hunt rules and a lock/attack loop (HumanBot's compatibility combat,
//! `bots/bot.rs`). Candidates are the camps with members alive and no elite (elite camps are P-RAID-E's), priced by
//! the shared planning duel (`planning::matchup_share`) against the owner's hp. Only regional mobs are targets: quest
//! givers are not in `RaidPercept::mobs`, and players are never farmed.
use crate::bots::mob_hunt::best_slot_vs_mob;
use crate::bots::planning::{matchup_share, zone_faction};
use crate::bots::raid::exec::combat::{Engage, Reach};
use crate::bots::raid::exec::held::{hp_held, HotWatch};
use crate::bots::raid::exec::travel::{self, eta_minutes, move_intent, straight_minutes};
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Status, Step, Target};
use crate::bots::raid::percept::{CampSeen, MobClass, MobSeen};
use crate::bots::raid::values::DeathModel;
use crate::bots::types::{Intent, IntentBody, IntentTiming, OwnerLock, PRIORITY_COMBAT};
use rh_sim::{FactionId, Vec2, WeaponId};

#[cfg(feature = "strategy-route-lab")]
mod lab_route;

/// A melee lock is clicked inside this (HumanBot's compatibility front end).
pub const MELEE_LOCK_U: f64 = 40.;
/// Swing from this share of the weapon's own reach: walking on to `MELEE_LOCK_U` with a sword that reaches 112 only gives
/// the mob free hits.
const MELEE_REACH_SHARE: f64 = 0.7;
/// A mob of another camp this close that is fighting is fought first: it is on us.
pub const DEFEND_U: f64 = 96.;
/// A living member of the camp this close means the fight is on (an aggroed camp chases).
pub const FIGHT_U: f64 = 240.;
/// Standing at the camp with no member in sight this long fails the goal...
const EMPTY_MS: f64 = 3_000.;
/// ...and the camp is not proposed again for this long.
const FAILED_BAN_MS: f64 = 20_000.;
/// A member of the camp in sight this long with no contact (no hit dealt to the camp, none taken) gives the camp up for
/// `FAILED_BAN_MS` (P-RAID-REACH-1-fix): the sim's own mob gives up 20 s after its last contact
/// (`MOB_GIVE_UP_SECONDS`), so a fight with no contact for as long is not a fight.
const NO_CONTACT_MS: f64 = 20_000.;
/// With no held lock on a mob it may keep, a member is the same one next think when it stands within this of where the
/// last one was (npc keys live one frame).
const TRACK_U: f64 = 80.;

/// Experimental camp choice. Only built into explicit headless lab runs.
#[cfg(feature = "strategy-route-lab")]
#[derive(Clone, Copy, Debug)]
pub enum LabRoute {
    TargetBuild(usize),
    CalibratedBuild(usize),
    SafeTargetBuild(usize),
    FocusRoute,
    FocusRiskControl,
    FocusStatRisk(usize),
    LocalTarget(usize),
    Nearest,
    RandomNearby(u64),
}

/// The share of max hp clearing `members` members costs, each a duel the bot keeps `share` of its hp in. `members` is
/// in whole members' worth of hp (a member at half hp counts one half). Priced by `model` (`Prices::death`).
pub fn hp_needed(share: f64, members: f64, model: &DeathModel) -> f64 {
    let n = members.max(0.);
    (1. - share.clamp(0., 1.)) * n * (n + 1.) / 2. * model.fight_weight
}

/// The chance to die clearing `members` members' worth of hp from `hp` share of max hp, by `model` (`Prices::death`,
/// until P-RAID-C and P-RAID-V price sustain and the real fight). Clamped to 0.02..=0.98.
pub fn death_chance(hp: f64, share: f64, members: f64, model: &DeathModel) -> f64 {
    let ratio = hp_needed(share, members, model) / hp.max(0.05);
    (model.death_per_ratio * (ratio - model.safe_ratio)).clamp(0.02, 0.98)
}

/// The camp's members in whole members' worth of hp: those alive, less what the visible ones have lost.
pub fn members_left(p: &crate::bots::raid::percept::RaidPercept, camp: &CampSeen) -> f64 {
    let lost: f64 = p
        .mobs
        .iter()
        .filter(|m| m.alive && m.class == MobClass::Regional && m.camp == Some(camp.index))
        .map(|m| 1. - m.hp_share.clamp(0., 1.))
        .sum();
    (f64::from(camp.alive) - lost).max(0.)
}

/// The Farm goal: walk to the camp, keep the camp member it fights (the owner's held lock, else by position), else take
/// the nearest living regional member (or one fighting at our side), lock it inside weapon reach, else walk to it,
/// holding the better weapon slot (`mob_hunt::best_slot_vs_mob`). Its state: the duel shares it computed, where the
/// member it fights stood, the camps it gave up on.
#[derive(Default)]
pub struct Farm {
    #[cfg(feature = "strategy-route-lab")]
    lab_route: Option<LabRoute>,
    #[cfg(feature = "strategy-route-lab")]
    random_pick: Option<u32>,
    #[cfg(feature = "strategy-route-lab")]
    focus_origin: Option<u32>,
    shares: Vec<((FactionId, FactionId), f64)>,
    /// Where the member it fights stood at the last think.
    target: Option<Vec2>,
    empty_since: Option<f64>,
    banned: Vec<(u32, f64)>,
    /// The shares of the heals running, for the hp held (`held::hp_held`, P-RAID-E-leave).
    hots: HotWatch,
    /// The approach to a member: the points the camp may be fought from, the walk to them (P-RAID-REACH-1-fix).
    reach: Reach,
    /// The contact bound on the held camp (P-RAID-REACH-1-fix).
    quiet: Option<Quiet>,
}

/// The held Farm goal's last contact with its camp: the camp, the server ms of the last contact (or of the first think
/// that held the goal with a member in sight), and the camp's members left at the last frame (`members_left`).
#[derive(Clone, Copy, Debug)]
struct Quiet {
    camp: u32,
    since: f64,
    left: f64,
}

impl Farm {
    #[cfg(feature = "strategy-route-lab")]
    pub fn with_lab_route(route: LabRoute) -> Self {
        Self {
            lab_route: Some(route),
            ..Self::default()
        }
    }
    /// The shared planning duel's share (public content, exact): the lab's player prices camps by the rules, not by
    /// Knowledge's per-bot error (which swings a three-member camp's death term several-fold).
    fn share(&mut self, me: FactionId, region: FactionId) -> f64 {
        if let Some((_, s)) = self.shares.iter().find(|(k, _)| *k == (me, region)) {
            return *s;
        }
        let s = matchup_share(me, region, false);
        self.shares.push(((me, region), s));
        s
    }

    fn eligible(&self, camp: &CampSeen, now: f64) -> bool {
        camp.alive > 0
            && camp.elite.is_none()
            && !self
                .banned
                .iter()
                .any(|(c, until)| *c == camp.index && *until > now)
    }

    /// A living regional mob the farm on camp `camp` may keep fighting. `MobSeen::camp` labels a mob by where it stands
    /// (the nearest camp within `CAMP_JOIN_RADIUS`), not by the camp it belongs to, so a member chasing us away from home
    /// is relabelled: it is kept while it reads as this camp, as no camp, or as any camp while it fights within
    /// `DEFEND_U` of us. Only a resting mob labelled with another camp is refused. The gap left: a member that chases
    /// without being engaged (cooldown idle, bow not drawn) and stands nearer a neighbour camp is still dropped.
    fn keepable(cx: &Cx<'_>, m: &MobSeen, camp: u32) -> bool {
        m.alive
            && m.class == MobClass::Regional
            && (m.camp == Some(camp)
                || m.camp.is_none()
                || (m.engaged && cx.p.dist(m.at) <= DEFEND_U))
    }

    /// The mob the owner holds a lock on in this frame, if the farm on camp `camp` may keep it (`keepable`). A held
    /// lock whose actor is not in the frame (`target: None`) is none.
    fn locked<'a>(cx: &'a Cx<'_>, camp: u32) -> Option<&'a MobSeen> {
        let Some(OwnerLock::Held { target: Some(key) }) = &cx.p.base.self_view.owner_lock else {
            return None;
        };
        cx.p.mobs
            .iter()
            .find(|m| m.key == *key && Self::keepable(cx, m, camp))
    }

    /// The member to fight: a living regional mob of the camp, or a fighting one on top of us; the nearest.
    fn pick<'a>(cx: &'a Cx<'_>, camp: u32) -> Option<&'a MobSeen> {
        let at = cx.p.me.at;
        cx.p.mobs
            .iter()
            .filter(|m| m.alive && m.class == MobClass::Regional)
            .filter(|m| m.camp == Some(camp) || (m.engaged && cx.p.dist(m.at) <= DEFEND_U))
            .min_by(|a, b| {
                let (da, db) = (dist(at, a.at), dist(at, b.at));
                da.total_cmp(&db).then_with(|| a.key.cmp(&b.key))
            })
    }
}

/// How much of a camp's worth this seat's build gets out of it, about 1 on average: more for a stat it wants, a little less
/// for one it does not (any stack still paces player damage, and an off-build camp must stay worth its risk), and a bonus
/// for a zone whose mobs drop the build's weapon while the seat does not hold it.
fn build_worth(cx: &Cx<'_>, camp: u32, zone: rh_sim::mapdata::Zone) -> f64 {
    let prices = &cx.prices.fight;
    if !prices.on {
        return 1.;
    }
    let weight =
        cx.p.camp(camp)
            .and_then(|c| c.reward_stat)
            .and_then(crate::bots::raid::style::stat_of)
            .map_or(1., |s| cx.style.weight(s));
    let armed = cx.p.me.weapons.contains(&Some(cx.style.weapon));
    let drops = zone_weapon(zone_faction(zone)) == cx.style.weapon;
    let stray = crate::bots::raid::style::STRAY;
    prices.off_build
        + (prices.on_build - prices.off_build) * (weight - stray) / (1. - stray)
        + if drops && !armed { prices.weapon } else { 0. }
}

/// The weapon a zone's mobs carry (each warden swears by one).
fn zone_weapon(zone: FactionId) -> WeaponId {
    match zone {
        FactionId::Fire => WeaponId::Axe,
        FactionId::Sentenced => WeaponId::Sword,
        FactionId::Plague => WeaponId::Bow,
        FactionId::Frost => WeaponId::Shield,
        FactionId::Holy => WeaponId::Wand,
    }
}

pub(crate) fn dist(a: Vec2, b: Vec2) -> f64 {
    rh_sim::math::hypot(a.x - b.x, a.y - b.y)
}

/// The distance a lock is clicked at with `weapon` in hand.
pub(super) fn lock_range(weapon: Option<WeaponId>) -> f64 {
    match weapon.map(|w| rh_sim::content::weapon(w).shape) {
        Some(rh_sim::content::Shape::Projectile { range, .. }) => range * 0.8,
        Some(rh_sim::content::Shape::Arc { reach, .. }) => reach * MELEE_REACH_SHARE,
        None => MELEE_LOCK_U,
    }
}

impl Executor for Farm {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::Farm]
    }
    fn reset(&mut self) {
        #[cfg(feature = "strategy-route-lab")]
        let route = self.lab_route;
        *self = Self::default();
        #[cfg(feature = "strategy-route-lab")]
        {
            self.lab_route = route;
        }
    }
    fn observe(&mut self, cx: &mut Cx<'_>) {
        // Contact with the held camp, every frame: a hit taken, or the camp's members left falling (a hit dealt or a
        // member killed).
        if let (GoalKind::Farm, Target::Camp(index)) = (cx.goal.kind, &cx.goal.target) {
            if let (Some(q), Some(camp)) = (
                self.quiet.as_mut().filter(|q| q.camp == *index),
                cx.p.camp(*index),
            ) {
                let left = members_left(cx.p, camp);
                if cx.p.hit_at.is_some() || left < q.left - 1e-9 {
                    q.since = cx.p.now;
                }
                q.left = left;
            }
        }
        if cx.prices.sustain.on && cx.p.active {
            let me = &cx.p.me;
            self.hots.watch(
                &cx.prices.sustain,
                me.potion_large,
                me.potion_small,
                me.potions_healing,
            );
        }
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        let now = cx.p.now;
        self.banned.retain(|(_, until)| *until > now);
        let Some(me) = cx.p.me.faction else {
            return;
        };
        let at = cx.p.me.at;
        // The hp the model prices with: what is held plus what the potions held and the heals running will give back
        // (sustain on; the one count Sustain and Elite use).
        let me_now = &cx.p.me;
        let hp = hp_held(
            &cx.prices.sustain,
            me_now.hp_share(),
            me_now.potion_large,
            me_now.potion_small,
            me_now.potions_healing,
            me_now.healing_until,
            now,
            self.hots.shares(),
        );
        // Path searches for the nearest few (the tier's route horizon); straight estimates beyond it.
        let mut order: Vec<(f64, &CampSeen)> =
            cx.p.camps
                .iter()
                .filter(|c| self.eligible(c, now))
                .map(|c| (dist(at, c.at), c))
                .collect();
        order.sort_by(|a, b| a.0.total_cmp(&b.0).then(a.1.index.cmp(&b.1.index)));
        #[cfg(feature = "strategy-route-lab")]
        self.choose_lab(cx, &mut order, at, me, now);
        let horizon = cx.tier_params().route.horizon as usize;
        let camps: Vec<(usize, u32, Vec2, rh_sim::mapdata::Zone, u32, f64)> = order
            .iter()
            .enumerate()
            .map(|(n, (_, c))| (n, c.index, c.at, c.zone, c.alive, members_left(cx.p, c)))
            .collect();
        for (n, index, camp_at, zone, alive, left) in camps {
            // A failed search (a camp spot or the bot's own spot against a wall) falls back to the straight estimate:
            // the walk itself finds the way, and dropping the camp would abandon a fight in progress.
            let walk = if n < horizon {
                eta_minutes(cx.paths, at, camp_at).unwrap_or_else(|| straight_minutes(at, camp_at))
            } else {
                straight_minutes(at, camp_at)
            };
            let share = self.share(me, zone_faction(zone));
            let death = death_chance(hp, share, left, &cx.prices.death);
            let candidate = Candidate {
                goal: RaidGoal::new(GoalKind::Farm, Target::Camp(index)),
                value: cx.prices.camp * f64::from(alive) / cx.prices.death.typical_members
                    * build_worth(cx, index, zone),
                success: 1. - death,
                death,
                loss: cx.prices.death_loss,
                minutes: walk + left * cx.prices.kill_seconds / 60.,
            };
            #[cfg(feature = "strategy-route-lab")]
            let mut candidate = candidate;
            #[cfg(feature = "strategy-route-lab")]
            if let Some(route) = self.lab_route {
                if let Some(camp) = cx.p.camp(index) {
                    if matches!(route, LabRoute::FocusRoute)
                        && camp.reward_stat == lab_route::focus_code(me)
                    {
                        candidate.value *= if self.focus_origin.is_some_and(|c| c != index) {
                            2.0 // six actual stacks instead of three at a distinct focus camp
                        } else if self.focus_origin.is_none() {
                            1.25 // small option value of arming a follow-on route
                        } else {
                            1.0
                        };
                    } else if let LabRoute::FocusStatRisk(build) = route {
                        use crate::bots::build_route::{BUILD_GOALS, STAT_FLOOR};
                        let weight = camp.reward_stat.and_then(lab_route::farm_stat).map_or(
                            STAT_FLOOR,
                            |s| {
                                BUILD_GOALS[me as usize][build.min(1)]
                                    .weight(s)
                                    .max(STAT_FLOOR)
                            },
                        );
                        candidate.value *= weight;
                    }
                }
            }
            out.push(candidate);
        }
    }
    fn start(&mut self, _goal: &RaidGoal, _cx: &mut Cx<'_>) {
        self.target = None;
        self.empty_since = None;
        self.quiet = None;
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Camp(index) = goal.target else {
            return Step::failed("farm without a camp");
        };
        let Some(camp) = cx.p.camp(index) else {
            return Step::failed("camp not delivered");
        };
        if camp.alive == 0 {
            #[cfg(feature = "strategy-route-lab")]
            if matches!(
                self.lab_route,
                Some(
                    LabRoute::FocusRoute | LabRoute::FocusRiskControl | LabRoute::FocusStatRisk(_)
                )
            ) && camp.elite.is_none()
                && dist(cx.p.me.at, camp.at) <= rh_sim::constants::CAMP_HEAL_RANGE
            {
                self.focus_origin = Some(index);
            }
            return Step::done("camp cleared");
        }
        let camp_at = camp.at;
        let now = cx.p.now;
        // Keep the member we fight while it lives: the one the owner holds a lock on (its key names it in this frame),
        // else the one standing nearest where the last one stood (npc keys live one frame); never a resting mob of
        // another camp (`keepable`). Nothing kept: the nearest (`pick`).
        let kept = Self::locked(cx, index).or_else(|| {
            self.target.and_then(|was| {
                cx.p.mobs
                    .iter()
                    .filter(|m| Self::keepable(cx, m, index) && dist(m.at, was) <= TRACK_U)
                    .min_by(|a, b| {
                        dist(a.at, was)
                            .total_cmp(&dist(b.at, was))
                            .then_with(|| a.key.cmp(&b.key))
                    })
            })
        });
        let Some(mob) = kept.or_else(|| Self::pick(cx, index)).cloned() else {
            self.target = None;
            // Walking to the camp or waiting at it is not a fight without contact (`EMPTY_MS` bounds the wait).
            self.quiet = None;
            let step = travel::walk(cx, camp_at, "to camp");
            if step.status == Status::Running {
                self.empty_since = None;
                return step;
            }
            // At the camp with nobody in sight: wait a moment, then give the camp up for a while.
            let since = *self.empty_since.get_or_insert(now);
            if now - since >= EMPTY_MS {
                self.banned.push((index, now + FAILED_BAN_MS));
                return Step::failed("no member in sight at the camp");
            }
            return Step::running(Vec::new(), "waiting at the camp");
        };
        self.empty_since = None;
        self.target = Some(mob.at);
        // A member in sight and no contact with the camp for `NO_CONTACT_MS`: give the camp up for a while. The clock
        // starts on the first think that holds the goal with a member in sight (with or without `start`).
        let quiet = match self.quiet.filter(|q| q.camp == index) {
            Some(q) => q,
            None => Quiet {
                camp: index,
                since: now,
                left: members_left(cx.p, camp),
            },
        };
        self.quiet = Some(quiet);
        if now - quiet.since >= NO_CONTACT_MS {
            self.quiet = None;
            self.banned.push((index, now + FAILED_BAN_MS));
            return Step::failed("no contact with the camp");
        }
        let mut intents = Vec::new();
        let slots = cx.p.me.weapons;
        let slot = match slots.iter().position(|w| *w == Some(cx.style.weapon)) {
            Some(i) if cx.prices.fight.on => i as u8,
            _ => best_slot_vs_mob(slots, cx.p.me.slot, mob.weapon),
        };
        if slot != cx.p.me.slot.min(1) {
            intents.push(Intent {
                body: IntentBody::Swap { slot },
                priority: PRIORITY_COMBAT,
                timing: IntentTiming::Step {},
                why: "best slot vs the mob".into(),
            });
        }
        let in_hand = slots[usize::from(cx.p.me.slot.min(1))];
        // A fight is on once a member of the camp is close or a mob is fighting next to us: they follow if we leave.
        let fighting = cx.p.mobs.iter().any(|m| {
            m.alive
                && m.class == MobClass::Regional
                && ((m.camp == Some(index) && cx.p.dist(m.at) <= FIGHT_U)
                    || (m.engaged && cx.p.dist(m.at) <= DEFEND_U))
        });
        // A ranged seat that may not fight from where it stands walks to the nearest place it may (P-RAID-REACH-1-fix);
        // with none, no known way there, or a walk that stops, it fights from where it stands.
        match self.reach.engage(cx, index, false, &mob, in_hand) {
            Engage::Lock => intents.push(Intent {
                body: IntentBody::Lock {
                    target: mob.key.clone(),
                    at: mob.at,
                },
                priority: PRIORITY_COMBAT,
                timing: IntentTiming::Step {},
                why: "farm engage".into(),
            }),
            Engage::Move(next) => intents.push(move_intent(next, "farm approach")),
            Engage::Stand => {}
        }
        if fighting {
            Step::committed(intents, "fighting")
        } else {
            Step::running(intents, "approaching")
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::bots::raid::values::Prices;

    #[test]
    fn death_chance_grows_with_the_fight_and_falls_with_hp() {
        assert!(
            death_chance(1., 0.965, 1., &Prices::LOCAL.death)
                < death_chance(1., 0.965, 4., &Prices::LOCAL.death)
        );
        assert!(
            death_chance(1., 0.9, 3., &Prices::LOCAL.death)
                > death_chance(1., 0.965, 3., &Prices::LOCAL.death)
        );
        assert!(
            death_chance(0.3, 0.965, 2., &Prices::LOCAL.death)
                > death_chance(1., 0.965, 2., &Prices::LOCAL.death)
        );
        assert_eq!(death_chance(1., 1., 0., &Prices::LOCAL.death), 0.02);
        // A fresh fighter: a three-member camp is a small risk, a five-member camp a likely death (Holy vs Fire share).
        assert!(death_chance(1., 0.965, 3., &Prices::LOCAL.death) < 0.1);
        assert!(death_chance(1., 0.965, 5., &Prices::LOCAL.death) > 0.3);
        // A camp worn down is cheaper to finish than a fresh one.
        assert!(
            death_chance(0.6, 0.965, 1.6, &Prices::LOCAL.death)
                < death_chance(0.6, 0.965, 3., &Prices::LOCAL.death)
        );
    }
}
