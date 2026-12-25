//! What the hunt, search and PvP executors share: reading a quest row, accepting it at its giver, and the short memories
//! that keep an executor from repeating a send or walking back to something that just refused it. Prices stay in
//! `values.rs`; nothing here draws from `cx.rng`.
use crate::bots::raid::acts::Act;
use crate::bots::raid::exec::travel::{move_intent, step_toward};
use crate::bots::raid::goal::{Cx, GoalKind, RaidGoal, Status, Step, Target};
use crate::bots::raid::quest::decide::spell_worth;
use crate::bots::raid::quest::{stand_u, SPELL_SLOTS};
use rh_protocol::state::{WireQuestPoint, WireQuestRow};
use rh_sim::quests::board::catalog::{BoardDef, RewardKind, DEFINITIONS};
use rh_sim::Vec2;

/// The contact action (take, gather, feed, collect): `quests/board/attempts/choices.rs`.
pub(super) const ACTION_CONTACT: u8 = 3;
/// A pseudo action number for the accept send in the resend throttle.
const ACCEPT_KEY: u8 = 255;
/// A send is not repeated before this long (the act queue's pauses and the frame's lag).
const RESEND_MS: f64 = 2_500.;
/// Standing at a giver this long with the quest still refused bans the quest...
const REFUSED_MS: f64 = 1_500.;
/// ...for this long. The same ban follows any dead end: the arbiter keeps no failure memory of its own.
pub(super) const BAN_MS: f64 = 20_000.;
/// A ready quest that does not turn in this long after the seat reached its giver is left alone for `BAN_MS`.
const TURN_IN_MS: f64 = 10_000.;

pub(super) fn dist(a: Vec2, b: Vec2) -> f64 {
    rh_sim::math::hypot(a.x - b.x, a.y - b.y)
}

pub(super) fn point(p: WireQuestPoint) -> Vec2 {
    Vec2::new(p.x, p.y)
}

pub(super) fn definition(def: &str) -> Option<&'static BoardDef> {
    DEFINITIONS.iter().find(|d| d.id == def)
}

/// The board is closed: no quest view, or the coliseum lock is on (every quest action but abandon is refused then).
pub(super) fn closed(cx: &Cx<'_>) -> bool {
    cx.p.quests.is_none() || cx.p.arena.is_some_and(|a| a.gates_locked)
}

/// The row of `def` while it can still be played: open, not completed, no reward choice waiting (`decide.rs` answers it).
pub(super) fn row(cx: &Cx<'_>, def: &str) -> Option<WireQuestRow> {
    let q = cx.p.quests.as_ref()?;
    q.rows
        .iter()
        .find(|r| {
            r.def == def && r.state == 1 && !r.owner_completed && !q.pending.contains(&r.handle)
        })
        .cloned()
}

/// This frame's objective points of the row, in the view's order.
pub(super) fn objectives(cx: &Cx<'_>, row: &WireQuestRow) -> Vec<Vec2> {
    cx.p.quests.as_ref().map_or_else(Vec::new, |q| {
        q.objectives
            .iter()
            .filter(|o| o.quest == row.handle)
            .map(|o| point(o.at))
            .collect()
    })
}

/// The contact targets the frame offers for the row.
pub(super) fn contacts(cx: &Cx<'_>, row: &WireQuestRow) -> Vec<u8> {
    cx.p.quests.as_ref().map_or_else(Vec::new, |q| {
        q.actions
            .iter()
            .filter(|a| a.quest == row.handle && a.action == ACTION_CONTACT)
            .map(|a| a.target)
            .collect()
    })
}

/// Seconds the seat still has for the row: its own deadline once accepted, else the time to the coliseum lock.
pub(super) fn time_left_s(cx: &Cx<'_>, row: &WireQuestRow) -> f64 {
    if row.owner_accepted && row.expires_at > 0. {
        return (row.expires_at - cx.p.now) / 1_000.;
    }
    lock_in_s(cx)
}

/// Seconds to the next coliseum lock (infinite when none is announced).
pub(super) fn lock_in_s(cx: &Cx<'_>) -> f64 {
    cx.p.arena
        .and_then(|a| a.patience_ends_at)
        .map_or(f64::INFINITY, |t| (t - cx.p.now) / 1_000.)
}

/// What finishing `def` would add to the build (ce): its reward row. A spell that finds both slots spoken for (held, or the
/// reward of another accepted quest) replaces the least of them, as `decide::slot_answer` will, so it adds the difference;
/// 0 when it would be left on the ground.
pub(super) fn gain(cx: &Cx<'_>, def: &str) -> f64 {
    let value = cx.prices.reward_value(def);
    let is_spell =
        |def: &str| definition(def).is_some_and(|d| d.reward.kind() != RewardKind::Permanent);
    let Some(q) = cx.p.quests.as_ref().filter(|_| is_spell(def)) else {
        return value;
    };
    let mut slots: Vec<f64> = q
        .spells
        .iter()
        .map(|s| spell_worth(cx.prices, s.reward, s.charges))
        .chain(
            q.rows
                .iter()
                .filter(|r| r.owner_accepted && r.state == 1 && r.def != def && is_spell(&r.def))
                .map(|r| cx.prices.reward_value(&r.def)),
        )
        .collect();
    slots.sort_by(|a, b| b.total_cmp(a));
    slots
        .get(SPELL_SLOTS - 1)
        .map_or(value, |least| (value - least).max(0.))
}

/// Another accepted quest's timer is running: a second errand now would cost that one its time.
pub(super) fn against_the_clock(cx: &Cx<'_>, def: &str) -> bool {
    cx.p.quests.as_ref().is_some_and(|q| {
        q.rows
            .iter()
            .any(|r| r.owner_accepted && r.state == 1 && r.expires_at > 0. && r.def != def)
    })
}

pub(super) fn goal(kind: GoalKind, def: &str, stage: u8) -> RaidGoal {
    RaidGoal::new(
        kind,
        Target::Quest {
            def: def.to_string(),
            stage,
        },
    )
}

/// Walk toward `to` unless already standing at it; `committed` holds the seat to an accepted quest's walk.
pub(super) fn go(cx: &mut Cx<'_>, to: Vec2, why: &'static str, committed: bool) -> Step {
    let mut step = if cx.p.dist(to) <= stand_u() {
        Step::running(Vec::new(), "standing")
    } else {
        match step_toward(cx.paths, cx.p.me.at, to) {
            Some(next) => Step::running(vec![move_intent(next, why)], why),
            None => return Step::failed("no way there"),
        }
    };
    step.committed = committed;
    step
}

/// An attempt lost (its timer ran out, or the seat died) is not begun again for this long, times the attempts lost so far:
/// what stopped it is still there, and the next try costs the same walk.
const LAPSE_BAN_MS: f64 = 120_000.;

/// One executor's short memory of its quests.
#[derive(Default)]
pub(super) struct Desk {
    /// Quests not to propose or work on until the time: (def, until ms).
    banned: Vec<(String, f64)>,
    /// When a send of (def, action, target) was last queued.
    sent: Vec<(String, u8, u8, f64)>,
    /// Since when the seat has stood at a giver that does not answer: (def, ms).
    waiting: Option<(String, f64)>,
    /// Quests accepted at the last look, and the attempts lost per quest.
    held: Vec<&'static str>,
    lapses: Vec<(&'static str, u32)>,
}

impl Desk {
    /// Look at the rows of `defs` once a frame: one that was accepted and is open again is a lost attempt.
    pub(super) fn watch(&mut self, cx: &Cx<'_>, defs: &[&'static str]) {
        let Some(q) = cx.p.quests.as_ref() else {
            return;
        };
        for &def in defs {
            let accepted = q
                .rows
                .iter()
                .find(|r| r.def == def)
                .map(|r| r.owner_accepted);
            let was = self.held.contains(&def);
            self.held.retain(|d| *d != def);
            match accepted {
                Some(true) => self.held.push(def),
                Some(false) if was => {
                    let lost = match self.lapses.iter_mut().find(|l| l.0 == def) {
                        Some(l) => {
                            l.1 += 1;
                            l.1
                        }
                        None => {
                            self.lapses.push((def, 1));
                            1
                        }
                    };
                    self.ban(def, cx.p.now, LAPSE_BAN_MS * f64::from(lost));
                }
                _ => {}
            }
        }
    }

    pub(super) fn banned(&self, def: &str, now: f64) -> bool {
        self.banned
            .iter()
            .any(|(d, until)| d == def && *until > now)
    }

    pub(super) fn ban(&mut self, def: &str, now: f64, ms: f64) {
        self.banned.retain(|(_, until)| *until > now);
        self.banned.push((def.to_string(), now + ms));
        self.waiting = None;
    }

    /// Bans `def` when `step` failed, so a dead end is not picked again on the next strategy tick.
    pub(super) fn settle(&mut self, def: &str, now: f64, step: Step) -> Step {
        if step.status == Status::Failed && !self.banned(def, now) {
            self.ban(def, now, BAN_MS);
        }
        step
    }

    /// True when the send was queued within `RESEND_MS`; otherwise records it as queued now.
    pub(super) fn throttled(&mut self, def: &str, action: u8, target: u8, now: f64) -> bool {
        self.sent.retain(|s| now - s.3 < RESEND_MS);
        if self
            .sent
            .iter()
            .any(|s| s.0 == def && s.1 == action && s.2 == target)
        {
            return true;
        }
        self.sent.push((def.to_string(), action, target, now));
        false
    }

    /// The sends of `def` landed: the next one, though it names the same target, is a new one.
    pub(super) fn answered(&mut self, def: &str) {
        self.sent.retain(|s| s.0 != def);
    }

    /// The offered contact `target` of `def`, unless it was just sent.
    pub(super) fn contact(&mut self, def: &str, target: u8, now: f64) -> Option<Act> {
        (!self.throttled(def, ACTION_CONTACT, target, now)).then(|| Act::QuestInteract {
            def: def.to_string(),
            action: ACTION_CONTACT,
            target,
        })
    }

    /// True once the seat has waited `limit` ms at the giver of `def`.
    fn waited(&mut self, def: &str, now: f64, limit: f64) -> bool {
        let since = match &self.waiting {
            Some((d, t)) if d == def => *t,
            _ => {
                self.waiting = Some((def.to_string(), now));
                now
            }
        };
        now - since >= limit
    }

    /// One think of an unaccepted quest: walk to its giver and accept; a giver that refuses is left alone for a while.
    pub(super) fn accept(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let def = row.def.as_str();
        if row.can_accept {
            self.waiting = None;
            let mut step = Step::running(Vec::new(), "accepting");
            if !self.throttled(def, ACCEPT_KEY, 0, now) {
                step.acts.push(Act::QuestAccept {
                    def: def.to_string(),
                });
            }
            return step;
        }
        let giver = point(row.giver);
        if cx.p.dist(giver) > stand_u() {
            self.waiting = None;
            let step = go(cx, giver, "to the giver", false);
            return self.settle(def, now, step);
        }
        if self.waited(def, now, REFUSED_MS) {
            self.ban(def, now, BAN_MS);
            return Step::failed("the giver refuses");
        }
        Step::running(Vec::new(), "waiting at the giver")
    }

    /// One think of a ready quest: back to its giver, where standing turns it in.
    pub(super) fn turn_in(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let giver = point(row.giver);
        if cx.p.dist(giver) > stand_u() {
            self.waiting = None;
        } else if self.waited(&row.def, now, TURN_IN_MS) {
            self.ban(&row.def, now, BAN_MS);
            return Step::failed("the turn-in does not land");
        }
        let step = go(cx, giver, "back to the giver", true);
        self.settle(&row.def, now, step)
    }
}
