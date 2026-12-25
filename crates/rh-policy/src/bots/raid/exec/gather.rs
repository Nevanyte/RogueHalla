//! Things worth picking up off the ground (the Loot goal): the weapon this seat's build wants, and, for Plague, bodies, which
//! are eaten by walking over them.
use crate::bots::perception::Contents;
use crate::bots::raid::exec::travel::{eta_minutes, move_intent, step_toward};
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Step, Target};
use crate::bots::types::{Intent, IntentBody, IntentTiming, PRIORITY_GOAL};
use rh_sim::{FactionId, Vec2};

/// A weapon farther than this is not worth the detour (units).
const WEAPON_U: f64 = 700.;
/// Asking for a pickup again before this is a wasted click (ms).
const RETRY_MS: f64 = 700.;
/// A thing walked to this long without getting it (ms) is left for good.
const GIVE_UP_MS: f64 = 12_000.;

#[derive(Default)]
pub struct Gather {
    asked_at: f64,
    since: Option<(String, f64)>,
    dropped: Vec<String>,
}

impl Gather {
    fn wanted(&self, cx: &Cx<'_>) -> Vec<(String, Vec2, f64)> {
        let me = &cx.p.me;
        let holds = me.weapons.contains(&Some(cx.style.weapon));
        let plague = me.faction == Some(FactionId::Plague);
        cx.p.facts
            .props
            .iter()
            .filter(|p| !self.dropped.contains(&p.key))
            .filter_map(|p| match p.kind {
                "corpse" if plague => Some((p.key.clone(), p.at, cx.prices.fight.body)),
                "ground" if !holds => match p.contents {
                    Contents::Weapon(w)
                        if w.as_str() == cx.style.weapon.as_str()
                            && cx.p.dist(p.at) <= WEAPON_U =>
                    {
                        Some((p.key.clone(), p.at, cx.prices.fight.weapon))
                    }
                    _ => None,
                },
                _ => None,
            })
            .collect()
    }
}

impl Executor for Gather {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::Loot]
    }
    fn reset(&mut self) {
        *self = Self::default();
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        if !cx.prices.fight.on || cx.p.arena.is_some_and(|a| a.gates_locked) {
            return;
        }
        for (key, at, value) in self.wanted(cx) {
            let Some(minutes) = eta_minutes(cx.paths, cx.p.me.at, at) else {
                continue;
            };
            out.push(Candidate {
                goal: RaidGoal::new(GoalKind::Loot, Target::Key(key)),
                value,
                success: 0.9,
                death: 0.,
                loss: cx.prices.death_loss,
                minutes: minutes + 0.03,
            });
        }
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Key(key) = &goal.target else {
            return Step::failed("nothing to gather");
        };
        let now = cx.p.now;
        let Some((_, at, _)) = self.wanted(cx).into_iter().find(|(k, _, _)| k == key) else {
            return Step::done("gathered or gone");
        };
        let since = match &self.since {
            Some((k, t)) if k == key => *t,
            _ => {
                self.since = Some((key.clone(), now));
                now
            }
        };
        let walk = eta_minutes(cx.paths, cx.p.me.at, at).unwrap_or(0.) * 60_000.;
        if now - since > GIVE_UP_MS + walk {
            self.dropped.push(key.clone());
            return Step::failed("could not get it");
        }
        let body = key.ends_with("_x");
        if !body && cx.p.dist(at) <= rh_sim::constants::INTERACT_RANGE * 0.8 {
            if now - self.asked_at < RETRY_MS {
                return Step::running(Vec::new(), "picking up");
            }
            self.asked_at = now;
            return Step::running(
                vec![Intent {
                    body: IntentBody::Pickup {
                        container: key.clone(),
                    },
                    priority: PRIORITY_GOAL,
                    timing: IntentTiming::Step {},
                    why: "the build's weapon".into(),
                }],
                "picking up",
            );
        }
        match step_toward(cx.paths, cx.p.me.at, at) {
            Some(to) => Step::running(vec![move_intent(to, "to gather")], "walking to gather"),
            None => {
                self.dropped.push(key.clone());
                Step::failed("no way there")
            }
        }
    }
}
