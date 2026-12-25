//! Kill quests: The Warden, Elite Slayer, A Bone to Pick (an elite each) and Rime Hunt (a camp of three sentries).
//!
//! **The fight is not this file's.** The Elite and Farm executors already price, fight and leave camps, and Sustain and the
//! spell rules read their goals. So a hunt is three steps: accept at the giver (`GoalKind::QuestHunt`), *raise the price of
//! the camp fight* those executors propose for the quest's target (the same Elite or Farm goal, pushed again with the
//! reward added), and walk back to turn in (`QuestHunt` again). A camp they decline (given up on, too dangerous, its elite
//! dead) is therefore never hunted either. This needs them ahead of this executor in `exec::registry`.
//!
//! Which camp: The Warden's and Rime Hunt's camps are named on the public map (`PlanCamp::id`), Elite Slayer takes any
//! Scorch elite, and the Barrow Archer is a Warren Rat Ogre: any of them before accepting, the one the quest's pin stands at
//! after.
use crate::bots::raid::exec::elite::elite_mob;
use crate::bots::raid::exec::travel::straight_minutes;
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Step, Target};
use crate::bots::raid::percept::{CampSeen, CAMP_JOIN_RADIUS};
use crate::bots::raid::quest::decide::reach_chance;
use crate::bots::raid::quest::desk::{self, dist, objectives, point, Desk, BAN_MS};
use crate::bots::raid::quest::walk_death;
use rh_protocol::state::WireQuestRow;
use rh_sim::content::Shape;
use rh_sim::mapdata::Zone;
use rh_sim::mob_catalog::MobTypeId;
use rh_sim::Vec2;

const WARDEN: &str = "the_warden";
const SLAYER: &str = "elite_slayer";
const BONE: &str = "a_bone_to_pick";
const RIME: &str = "rime_hunt";
pub const HUNT: [&str; 4] = [WARDEN, SLAYER, BONE, RIME];

/// The camps two of the quests add to the public map (`quests/board/attempts/targets.rs`).
const WARDEN_CAMP: &str = "quest-target-the-warden";
const RIME_CAMP: &str = "quest-target-rime-hunt";
/// The Warden has three times a Gaoler's health (the quest text says so).
const WARDEN_HEALTH: f64 = 3.;
/// How long a kill takes (s), against the quest's timer and in the trip's minutes: the lab's medians for eight RaidBots over
/// seeds 1..7 before this executor (19 s over 81 elite kills with a bow or a wand, 34 s over 18 with anything else) and the field's median normal camp in the first five minutes (`docs/evidence/quest-elite-balance`).
const RANGED_KILL_S: f64 = 20.;
const MELEE_KILL_S: f64 = 34.;
const CAMP_KILL_S: f64 = 13.3;

/// Stages of the goal's target.
const STAGE_ACCEPT: u8 = 0;
const STAGE_SEEK: u8 = 1;
const STAGE_RETURN: u8 = 2;

#[derive(Default)]
pub struct Hunt {
    desk: Desk,
}

/// Is `camp` one the kill for `def` can come from? `pin` is the target's place once the quest is accepted.
fn is_target(cx: &Cx<'_>, def: &str, camp: &CampSeen, pin: Option<Vec2>) -> bool {
    let named = |id: &str| {
        cx.plan
            .camps
            .get(camp.index as usize)
            .is_some_and(|c| c.id == id)
    };
    match def {
        WARDEN => named(WARDEN_CAMP),
        RIME => named(RIME_CAMP),
        SLAYER => camp.zone == Zone::Fire && camp.elite.is_some(),
        BONE => {
            camp.zone == Zone::Plague
                && camp.elite == Some(MobTypeId::RatOgre)
                && pin.is_none_or(|at| dist(at, camp.at) <= CAMP_JOIN_RADIUS)
        }
        _ => false,
    }
}

/// The fight `c` proposes, when it is one for `def`.
fn fight_camp<'a>(
    cx: &'a Cx<'_>,
    def: &str,
    pin: Option<Vec2>,
    c: &Candidate,
) -> Option<&'a CampSeen> {
    let (GoalKind::Elite | GoalKind::Farm, Target::Camp(i)) = (c.goal.kind, &c.goal.target) else {
        return None;
    };
    cx.p.camp(*i).filter(|camp| is_target(cx, def, camp, pin))
}

impl Hunt {
    /// The same fight with the quest's reward on top, and the chance to be back in time: the walk back is added to its
    /// minutes, and the reward counts only as far as the timer leaves room for the kill and the walk back.
    fn raised(
        cx: &Cx<'_>,
        row: &WireQuestRow,
        fight: &Candidate,
        camp: &CampSeen,
        from: Vec2,
    ) -> (Candidate, f64) {
        let giver = point(row.giver);
        let def = row.def.as_str();
        let (there, back) = (
            straight_minutes(from, camp.at),
            straight_minutes(camp.at, giver),
        );
        let elite_left = camp
            .elite
            .and_then(|kind| elite_mob(cx, kind, camp.at))
            .map_or(1., |m| m.hp_share.clamp(0., 1.));
        let kill_s = if camp.elite.is_some() {
            elite_kill_s(cx) * elite_left * if def == WARDEN { WARDEN_HEALTH } else { 1. }
        } else {
            CAMP_KILL_S
        };
        let left_s = if row.owner_accepted {
            desk::time_left_s(cx, row)
        } else {
            timer_s(def, there + back).min(desk::lock_in_s(cx))
        };
        let in_time = reach_chance(left_s, there + back + kill_s / 60.);
        let mut c = fight.clone();
        c.value += desk::gain(cx, def) * in_time;
        c.minutes += back;
        if camp.elite.is_some() {
            // The measured kill in place of the Elite executor's flat one.
            c.minutes += (kill_s - cx.prices.elite.fight_seconds * elite_left) / 60.;
        }
        if def == WARDEN {
            // Three healths to get through: more chances to have to leave (Sustain and the Elite executor do that in time, so
            // the death term stays one fight's).
            let once = 1. - c.death;
            c.success *= once * once;
        }
        (c, in_time)
    }

    fn propose_row(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow, out: &mut Vec<Candidate>) {
        let def = row.def.as_str();
        let value = desk::gain(cx, def);
        if value <= 0. {
            return;
        }
        let me = cx.p.me.at;
        let giver = point(row.giver);
        if row.owner_ready {
            let minutes = straight_minutes(me, giver);
            out.push(Candidate {
                goal: desk::goal(GoalKind::QuestHunt, def, STAGE_RETURN),
                value,
                success: reach_chance(desk::time_left_s(cx, row), minutes),
                death: walk_death(cx, def, &[giver]),
                loss: cx.prices.death_loss,
                minutes,
            });
            return;
        }
        let pin = objectives(cx, row).first().copied();
        let fights: Vec<(Candidate, &CampSeen)> = out
            .iter()
            .filter_map(|c| Some((c.clone(), fight_camp(cx, def, pin, c)?)))
            .collect();
        if row.owner_accepted {
            for (fight, camp) in &fights {
                out.push(Self::raised(cx, row, fight, camp, me).0);
            }
            if let Some(at) = pin.filter(|_| fights.is_empty() && def != RIME) {
                self.propose_seek(cx, row, at, out);
            }
            return;
        }
        if desk::against_the_clock(cx, def) {
            return;
        }
        // Not accepted: the whole trip, by the best of the fights on offer. The fight's own minutes hold the walk from the
        // seat to the camp; the trip goes by the giver instead.
        let rate = |c: &Candidate| (c.value * c.success - c.death * c.loss) / c.minutes;
        let best = fights
            .iter()
            .filter_map(|(fight, camp)| {
                let (mut c, in_time) = Self::raised(cx, row, fight, camp, giver);
                c.minutes += straight_minutes(me, giver) + straight_minutes(giver, camp.at)
                    - straight_minutes(me, camp.at);
                // A timer the kill does not fit leaves the fight's own worth only: no reason to accept.
                (in_time > 0.).then_some(c)
            })
            .max_by(|a, b| rate(a).total_cmp(&rate(b)));
        if let Some(c) = best {
            out.push(Candidate {
                goal: desk::goal(GoalKind::QuestHunt, def, STAGE_ACCEPT),
                ..c
            });
        }
    }

    /// The target lives but nobody proposes its fight: the elite is out of sight in a camp someone has touched, so the
    /// Elite executor cannot tell it stands. Go and look; one that stays declined in plain sight is left alone.
    fn propose_seek(
        &mut self,
        cx: &mut Cx<'_>,
        row: &WireQuestRow,
        at: Vec2,
        out: &mut Vec<Candidate>,
    ) {
        if crate::bots::view::in_view_at(cx.p.me.at, at, 0.) {
            self.desk.ban(&row.def, cx.p.now, BAN_MS);
            return;
        }
        if cx.p.me.hp_share() < cx.prices.sustain.ready_hp {
            return;
        }
        let back = straight_minutes(at, point(row.giver));
        let walk = straight_minutes(cx.p.me.at, at) + elite_kill_s(cx) / 60. + back;
        out.push(Candidate {
            goal: desk::goal(GoalKind::QuestHunt, &row.def, STAGE_SEEK),
            value: desk::gain(cx, &row.def),
            success: reach_chance(desk::time_left_s(cx, row), walk) * cx.prices.pick_success,
            death: walk_death(cx, &row.def, &[at]),
            loss: cx.prices.death_loss,
            minutes: walk,
        });
    }
}

/// Seconds an elite takes with the weapon in hand.
fn elite_kill_s(cx: &Cx<'_>) -> f64 {
    let in_hand = cx.p.me.weapons[usize::from(cx.p.me.slot.min(1))];
    match in_hand.map(|w| rh_sim::content::weapon(w).shape) {
        Some(Shape::Projectile { .. }) => RANGED_KILL_S,
        _ => MELEE_KILL_S,
    }
}

/// The shortest timer the server sets for `def` when the round trip takes `walk_minutes`: the catalog's floor, or the
/// published pace over the walk plus slack. Infinite for a quest without one.
fn timer_s(def: &str, walk_minutes: f64) -> f64 {
    let rules = rh_sim::quests::public_rules();
    desk::definition(def)
        .and_then(|d| d.route_timer_ms)
        .map_or(f64::INFINITY, |ms| {
            (ms as f64).max(walk_minutes * 60. * rules.route_pace + rules.route_slack_ms) / 1_000.
        })
}

impl Executor for Hunt {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::QuestHunt]
    }
    fn reset(&mut self) {
        *self = Self::default();
    }
    fn observe(&mut self, cx: &mut Cx<'_>) {
        self.desk.watch(cx, &HUNT);
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        if !cx.p.active || desk::closed(cx) {
            return;
        }
        for def in HUNT {
            if self.desk.banned(def, cx.p.now) {
                continue;
            }
            if let Some(row) = desk::row(cx, def) {
                self.propose_row(cx, &row, out);
            }
        }
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Quest { def, stage } = &goal.target else {
            return Step::failed("a hunt without a quest");
        };
        if desk::closed(cx) {
            return Step::failed("the board is locked");
        }
        let Some(row) = desk::row(cx, def) else {
            return Step::done("the hunt is over");
        };
        if row.owner_ready {
            return self.desk.turn_in(cx, &row);
        }
        if !row.owner_accepted {
            return if *stage == STAGE_ACCEPT {
                self.desk.accept(cx, &row)
            } else {
                Step::done("the attempt is over")
            };
        }
        if *stage != STAGE_SEEK {
            return Step::done("accepted");
        }
        let Some(at) = objectives(cx, &row).first().copied() else {
            return Step::done("the target is down");
        };
        if crate::bots::view::in_view_at(cx.p.me.at, at, 0.) {
            return Step::done("the target is in sight");
        }
        let step = desk::go(cx, at, "to the hunt's target", false);
        self.desk.settle(def, cx.p.now, step)
    }
}
