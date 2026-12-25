//! PvP and event quests: Bounty Hunter, Gatecrasher and The Burning Crown (`GoalKind::QuestPvp`).
//!
//! * **Bounty Hunter** (`bounty_hunter`): accept, then kill whoever wears the public bounty mark; the quest's pin follows
//!   them. While somebody has a real bounty the server shows no mark and no pin: then any bountied player in sight will do.
//! * **Gatecrasher** (`gatecrasher`): accept any time before a coliseum lock. During the lock, land a hit on two different
//!   opponents (`owner_progress` counts them), then stay out of reach until the gates reopen, and turn in.
//! * **The Burning Crown** (`the_burning_crown`): accept, take the crown where the pin shows it, and carry it home. Each
//!   second carried is +1% damage and burns 1% of max hp, so the seat holds it short of the giver until it is worth
//!   `CROWN_FULL` or its own hp, an enemy or the coming lock says go. Somebody else's crown is left to them.
//!
//! The blows are the player-fight executor's (`exec/fight.rs`, `Fight::strike`); this file breaks off below `FLEE_HP`. A target that is not caught or not hurt in `CHASE_MS` is let go.
use crate::bots::kite::away_point;
use crate::bots::raid::exec::fight::Fight;
use crate::bots::raid::exec::travel::{move_intent, straight_minutes};
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Status, Step, Target};
use crate::bots::raid::percept::PlayerSeen;
use crate::bots::raid::quest::decide::reach_chance;
use crate::bots::raid::quest::desk::{self, dist, objectives, point, Desk, BAN_MS};
use crate::bots::raid::quest::walk_death;
use crate::bots::types::{Intent, PRIORITY_COMBAT};
use rh_protocol::state::{WireQuestRow, FIELD_KIND_QUEST_BOUNTY, FIELD_KIND_QUEST_CROWN};
use rh_sim::Vec2;

const BOUNTY: &str = "bounty_hunter";
const GATE: &str = "gatecrasher";
const CROWN: &str = "the_burning_crown";
pub const PVP: [&str; 3] = [BOUNTY, GATE, CROWN];

/// Stages of the goal's target: going to the giver, the quest's own work, the way back.
const STAGE_ACCEPT: u8 = 0;
const STAGE_WORK: u8 = 1;
const STAGE_RETURN: u8 = 2;

/// Break off a player fight below this hp share.
const FLEE_HP: f64 = 0.35;
/// One step of getting away, and how far off an enemy stops mattering.
const STEP_U: f64 = 192.;
const CLEAR_U: f64 = 420.;
/// A player this near the bounty mark is the one who wears it (the mark and the player come in the same frame).
const MARK_U: f64 = 48.;
/// A chase in which the target's hp does not fall for this long is given up.
const CHASE_MS: f64 = 20_000.;
/// How long one player fight is priced at (min).
const FIGHT_MIN: f64 = 0.5;
/// ...and one blow of the lock (min): Gatecrasher wants two rivals hit, not killed.
const BLOW_MIN: f64 = 0.06;
/// Accept Gatecrasher only with this much time (s) left before the lock beyond the walk.
const LOCK_MARGIN_S: f64 = 5.;

/// The crown's power is full at this many seconds (the quest text: "up to 48%").
const CROWN_FULL_S: f64 = 48.;
/// Below this hp share the crown goes home at once: the burn is 1% of max hp a second and the walk still has to be paid.
const CROWN_HP: f64 = 0.5;
/// The seat waits this far from the giver (contact is 64 u: nearer turns the crown in).
const CROWN_WAIT_U: f64 = 160.;
/// An enemy player this near sends the crown home.
const CROWN_DANGER_U: f64 = 420.;
/// Home this many seconds before a lock.
const CROWN_LOCK_S: f64 = 15.;

/// The chase of one player: the key, their hp share and when it last fell.
#[derive(Clone, Debug, PartialEq)]
struct Chase {
    key: String,
    hp: f64,
    since: f64,
}

#[derive(Default)]
pub struct Pvp {
    desk: Desk,
    chase: Option<Chase>,
    /// Gatecrasher: who was hit during this lock, and the progress that showed it.
    hit: Vec<String>,
    hits: u32,
    /// Who the last strike of the lock was aimed at.
    struck: Option<String>,
    /// Since when the seat has carried the crown (ms), and where it waits with it.
    carrying: Option<f64>,
    wait_at: Option<Vec2>,
}

fn enemies<'a>(cx: &'a Cx<'_>) -> impl Iterator<Item = &'a PlayerSeen> {
    cx.p.players
        .iter()
        .filter(|o| o.alive && o.key != cx.p.self_key)
}

fn nearest_enemy<'a>(cx: &'a Cx<'_>) -> Option<&'a PlayerSeen> {
    enemies(cx).min_by(|a, b| {
        cx.p.dist(a.at)
            .total_cmp(&cx.p.dist(b.at))
            .then_with(|| a.key.cmp(&b.key))
    })
}

/// The public marks of `kind` this frame.
fn mark(cx: &Cx<'_>, kind: u8) -> Option<Vec2> {
    cx.p.fields
        .iter()
        .find(|f| f.kind == kind)
        .map(|f| Vec2::new(f64::from(f.x), f64::from(f.y)))
}

/// A step away from the nearest enemy player within `CLEAR_U`; `None` when none is that near or no way is open.
fn step_away(cx: &Cx<'_>) -> Option<Intent> {
    let from = nearest_enemy(cx)
        .map(|o| o.at)
        .filter(|at| cx.p.dist(*at) <= CLEAR_U)?;
    let to = away_point(cx.paths, cx.p.me.at, from, STEP_U, 0.)?;
    let mut mv = move_intent(to, "out of the fight");
    mv.priority = PRIORITY_COMBAT;
    Some(mv)
}

/// The chance to win a fight against somebody at `their_hp` of their health: even at even health.
fn win_chance(cx: &Cx<'_>, their_hp: f64) -> f64 {
    (0.5 + 0.5 * (cx.p.me.hp_share() - their_hp)).clamp(0.05, 0.95)
}

impl Pvp {
    /// The seat carries the crown: the public mark stands on it.
    fn carries(cx: &Cx<'_>) -> bool {
        mark(cx, FIELD_KIND_QUEST_CROWN).is_some_and(|at| cx.p.dist(at) <= 8.)
    }

    /// The crown can go on earning: not full, hp to burn beyond the walk home, nobody near, no lock coming.
    fn crown_waits(&self, cx: &Cx<'_>, home: Vec2) -> bool {
        let walk_s = straight_minutes(cx.p.me.at, home) * 60.;
        let held_s = self.carrying.map_or(0., |t| (cx.p.now - t) / 1_000.);
        held_s + walk_s < CROWN_FULL_S
            && cx.p.me.hp_share() - walk_s / 100. > CROWN_HP
            && desk::lock_in_s(cx) > walk_s + CROWN_LOCK_S
            && enemies(cx).all(|o| cx.p.dist(o.at) > CROWN_DANGER_U)
    }

    /// The player the bounty pin stands on, when in sight and open to attack.
    fn wanted<'a>(cx: &'a Cx<'_>, pin: Vec2) -> Option<&'a PlayerSeen> {
        enemies(cx)
            .filter(|o| dist(o.at, pin) <= MARK_U)
            .min_by(|a, b| dist(a.at, pin).total_cmp(&dist(b.at, pin)))
    }

    /// Where the bounty is: the quest's pin, else the nearest player in sight with a real bounty.
    fn bounty_at(cx: &Cx<'_>, row: &WireQuestRow) -> Option<Vec2> {
        objectives(cx, row).first().copied().or_else(|| {
            enemies(cx)
                .filter(|o| o.bounty > 0)
                .min_by(|a, b| {
                    cx.p.dist(a.at)
                        .total_cmp(&cx.p.dist(b.at))
                        .then_with(|| a.key.cmp(&b.key))
                })
                .map(|o| o.at)
        })
    }

    /// The nearest opponent not hit yet in this lock.
    fn fresh<'a>(&self, cx: &'a Cx<'_>) -> Option<&'a PlayerSeen> {
        enemies(cx)
            .filter(|o| o.targetable && !self.hit.contains(&o.key))
            .min_by(|a, b| {
                cx.p.dist(a.at)
                    .total_cmp(&cx.p.dist(b.at))
                    .then_with(|| a.key.cmp(&b.key))
            })
    }

    fn priced(
        cx: &Cx<'_>,
        def: &str,
        stage: u8,
        success: f64,
        minutes: f64,
        points: &[Vec2],
    ) -> Candidate {
        Candidate {
            goal: desk::goal(GoalKind::QuestPvp, def, stage),
            value: desk::gain(cx, def),
            success,
            death: walk_death(cx, def, points),
            loss: cx.prices.death_loss,
            minutes,
        }
    }

    /// An unaccepted quest: the walk to its giver and what follows it, when it can follow.
    fn accept_candidate(cx: &Cx<'_>, row: &WireQuestRow) -> Option<Candidate> {
        let me = cx.p.me.at;
        let giver = point(row.giver);
        if row.def != GATE && desk::against_the_clock(cx, &row.def) {
            return None;
        }
        let to_giver = straight_minutes(me, giver);
        let lock_s = desk::lock_in_s(cx) - to_giver * 60.;
        let (success, rest) = match row.def.as_str() {
            BOUNTY => {
                // Whoever is marked now may be this seat, which hunting moves the mark off: then nothing is known of the
                // next one, and the giver's side of the map is as good a guess as any.
                let at = mark(cx, FIELD_KIND_QUEST_BOUNTY)?;
                let trip = 2. * straight_minutes(giver, at) + FIGHT_MIN;
                (win_chance(cx, 1.) * reach_chance(lock_s, trip), trip)
            }
            // The lock brings the opponents, so waiting for it costs nothing; only the walks do.
            GATE if lock_s.is_finite() && lock_s > LOCK_MARGIN_S => {
                (cx.prices.pick_success * cx.p.me.hp_share(), to_giver)
            }
            CROWN if mark(cx, FIELD_KIND_QUEST_CROWN).is_none() => {
                // The crown starts at an elite's place in the Scorch; the nearest such camp stands for it.
                let at =
                    cx.p.camps
                        .iter()
                        .filter(|c| c.zone == rh_sim::mapdata::Zone::Fire && c.elite.is_some())
                        .map(|c| c.at)
                        .min_by(|a, b| dist(*a, giver).total_cmp(&dist(*b, giver)))?;
                let trip = straight_minutes(giver, at)
                    + straight_minutes(at, giver).max(CROWN_FULL_S / 60.);
                (cx.prices.pick_success * reach_chance(lock_s, trip), trip)
            }
            _ => return None,
        };
        (success > 0.).then(|| {
            Self::priced(
                cx,
                &row.def,
                STAGE_ACCEPT,
                success,
                to_giver + rest,
                &[giver],
            )
        })
    }

    /// An accepted quest whose own work can be done now.
    fn work_candidate(&self, cx: &Cx<'_>, row: &WireQuestRow) -> Option<Candidate> {
        let me = cx.p.me.at;
        let giver = point(row.giver);
        let lock_s = desk::lock_in_s(cx);
        let (success, minutes, at) = match row.def.as_str() {
            BOUNTY => {
                let at = Self::bounty_at(cx, row)?;
                if cx.p.me.hp_share() < FLEE_HP {
                    return None;
                }
                let foe = Self::wanted(cx, at).map_or(1., |o| o.hp_share);
                let trip = straight_minutes(me, at) + FIGHT_MIN * foe + straight_minutes(at, giver);
                (win_chance(cx, foe) * reach_chance(lock_s, trip), trip, at)
            }
            CROWN if Self::carries(cx) => (1., straight_minutes(me, giver), giver),
            CROWN => {
                let at = objectives(cx, row).first().copied()?;
                let home = straight_minutes(at, giver);
                let trip = straight_minutes(me, at) + home.max(CROWN_FULL_S / 60.);
                // Enough health left to carry it, and the time to.
                let hp = cx.p.me.hp_share() - home * 60. / 100. > CROWN_HP;
                (
                    f64::from(u8::from(hp)) * reach_chance(lock_s, trip),
                    trip,
                    at,
                )
            }
            _ => return None,
        };
        (success > 0.).then(|| Self::priced(cx, &row.def, STAGE_WORK, success, minutes, &[at]))
    }

    /// Gatecrasher inside the lock: an opponent left to hit, or, once two are hit, an enemy to keep away from.
    fn lock_candidate(&self, cx: &Cx<'_>, row: &WireQuestRow) -> Option<Candidate> {
        let at = if row.owner_progress < 2 {
            self.fresh(cx)?.at
        } else {
            nearest_enemy(cx).filter(|o| cx.p.dist(o.at) <= CLEAR_U)?.at
        };
        let minutes = straight_minutes(cx.p.me.at, at)
            + if row.owner_progress < 2 {
                BLOW_MIN
            } else {
                FIGHT_MIN
            };
        Some(Self::priced(cx, GATE, STAGE_WORK, 1., minutes, &[]))
    }

    /// The target's hp has not fallen for `CHASE_MS`.
    fn chase_stale(&mut self, foe: &PlayerSeen, now: f64) -> bool {
        match self.chase.as_mut().filter(|c| c.key == foe.key) {
            Some(c) => {
                if foe.hp_share < c.hp {
                    c.since = now;
                }
                c.hp = foe.hp_share;
                now - c.since >= CHASE_MS
            }
            None => {
                self.chase = Some(Chase {
                    key: foe.key.clone(),
                    hp: foe.hp_share,
                    since: now,
                });
                false
            }
        }
    }

    fn hunt_bounty(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let Some(pin) = Self::bounty_at(cx, row) else {
            return Step::done("nobody is marked");
        };
        if cx.p.me.hp_share() < FLEE_HP {
            return match step_away(cx) {
                Some(mv) => Step::committed(vec![mv], "breaking off"),
                None => {
                    self.desk.ban(BOUNTY, now, BAN_MS);
                    Step::failed("too hurt to hunt")
                }
            };
        }
        let Some(foe) = Self::wanted(cx, pin).cloned() else {
            return desk::go(cx, pin, "to the marked player", false);
        };
        if self.chase_stale(&foe, now) {
            self.chase = None;
            self.desk.ban(BOUNTY, now, BAN_MS);
            return Step::failed("the marked player got away");
        }
        if !foe.targetable {
            return Step::running(Vec::new(), "the marked player is protected");
        }
        Step::committed(Fight::strike(cx, &foe), "fighting the marked player")
    }

    fn crash_gate(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        if row.owner_progress >= 2 {
            return match step_away(cx) {
                Some(mv) => Step::running(vec![mv], "staying alive until the gates open"),
                None => Step::done("nobody near"),
            };
        }
        let Some(foe) = self.fresh(cx).cloned() else {
            return Step::done("nobody left to hit");
        };
        self.struck = Some(foe.key.clone());
        Step::committed(Fight::strike(cx, &foe), "hitting a fresh opponent")
    }

    fn crown(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let giver = point(row.giver);
        if !Self::carries(cx) {
            let Some(at) = objectives(cx, row).first().copied() else {
                return Step::done("somebody else has the crown");
            };
            let mut step = desk::go(cx, at, "to the crown", true);
            for target in desk::contacts(cx, row) {
                step.acts.extend(self.desk.contact(CROWN, target, now));
            }
            return step;
        }
        if !self.crown_waits(cx, giver) {
            return desk::go(cx, giver, "bringing the crown home", true);
        }
        // Wait near home but out of the giver's reach, on the side the seat comes from: a click past the spot would walk it
        // in and end the carry early.
        let me = cx.p.me.at;
        let spot = *self.wait_at.get_or_insert_with(|| {
            let far_side = Vec2::new(2. * giver.x - me.x, 2. * giver.y - me.y);
            away_point(cx.paths, giver, far_side, CROWN_WAIT_U, 0.).unwrap_or(giver)
        });
        desk::go(cx, spot, "nearing home with the crown", true)
    }
}

impl Executor for Pvp {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::QuestPvp]
    }
    fn reset(&mut self) {
        *self = Self::default();
    }
    fn observe(&mut self, cx: &mut Cx<'_>) {
        self.desk.watch(cx, &PVP);
        if Self::carries(cx) {
            self.carrying.get_or_insert(cx.p.now);
        } else {
            self.carrying = None;
            self.wait_at = None;
        }
        let hits = desk::row(cx, GATE)
            .filter(|r| r.owner_accepted)
            .map_or(0, |r| r.owner_progress);
        if hits > self.hits {
            self.hit.extend(self.struck.take());
        } else if hits < self.hits {
            self.hit.clear();
        }
        self.hits = hits;
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        if !cx.p.active || cx.p.quests.is_none() {
            return;
        }
        let locked = desk::closed(cx);
        for def in PVP {
            if desk::gain(cx, def) <= 0. || self.desk.banned(def, cx.p.now) {
                continue;
            }
            let Some(row) = desk::row(cx, def) else {
                continue;
            };
            if locked {
                if def == GATE && row.owner_accepted {
                    out.extend(self.lock_candidate(cx, &row));
                }
                continue;
            }
            out.extend(if row.owner_ready {
                let giver = point(row.giver);
                let minutes = straight_minutes(cx.p.me.at, giver);
                Some(Self::priced(cx, def, STAGE_RETURN, 1., minutes, &[giver]))
            } else if row.owner_accepted {
                self.work_candidate(cx, &row)
            } else {
                Self::accept_candidate(cx, &row)
            });
        }
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Quest { def, stage } = &goal.target else {
            return Step::failed("a player quest without a quest");
        };
        let Some(row) = desk::row(cx, def) else {
            return Step::done("the quest is over");
        };
        if desk::closed(cx) {
            return if def == GATE && row.owner_accepted {
                self.crash_gate(cx, &row)
            } else {
                Step::failed("the board is locked")
            };
        }
        if row.owner_ready {
            return self.desk.turn_in(cx, &row);
        }
        if !row.owner_accepted {
            return self.desk.accept(cx, &row);
        }
        if *stage == STAGE_ACCEPT {
            return Step::done("accepted");
        }
        let step = match def.as_str() {
            BOUNTY => self.hunt_bounty(cx, &row),
            CROWN => self.crown(cx, &row),
            _ => Step::done("waiting for the lock"),
        };
        if step.status == Status::Failed {
            self.chase = None;
        }
        self.desk.settle(def, cx.p.now, step)
    }
}
