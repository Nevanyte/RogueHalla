//! Search and gather quests: Whispers in the Brush and Feed or Hunt (`GoalKind::QuestSearch`).
//!
//! * **Whispers in the Brush** (`whispers_in_the_brush`): three tokens lie in bushes and show only when the seat is close
//!   (112 u). The bushes are on the public map, so the seat walks from bush to bush, the Rime's first and the other
//!   regions' after them (the quest text says both), nearest first, and picks up what shows. What it has seen of a bush
//!   (nothing, or a token and where) it remembers for the match, so a second attempt goes straight to the tokens it knows.
//!   Where the server hides them is never read: only the text and the map are.
//! * **Feed or Hunt** (`feed_or_hunt`): gather three portions near the middle of the Warren, then hand them to the Warren
//!   Forager, a peaceful member of a camp there, one contact each. The view lists the forager among the points to gather
//!   at; the three that were listed at acceptance are the portions, and whatever else shows is the forager.
//!
//! An accepted attempt holds the seat as a walker quest does (`walker.rs`): committed until it is turned in or cannot be
//! finished in time. Neither is ever abandoned by command; an expired attempt resets for free.
use crate::bots::raid::exec::travel::straight_minutes;
use crate::bots::raid::goal::{Candidate, Cx, Executor, GoalKind, RaidGoal, Status, Step, Target};
use crate::bots::raid::quest::decide::reach_chance;
use crate::bots::raid::quest::desk::{self, dist, objectives, point, Desk};
use crate::bots::raid::quest::walk_death;
use rh_protocol::state::WireQuestRow;
use rh_sim::constants::TILE;
use rh_sim::mapdata::{FeatureKind, Zone};
use rh_sim::Vec2;

const WHISPERS: &str = "whispers_in_the_brush";
const FEED: &str = "feed_or_hunt";
pub const SEARCH: [&str; 2] = [WHISPERS, FEED];

/// Tokens and portions a quest asks for.
const PARTS: usize = 3;
/// This near a bush's middle with no token showing, there is none: a token shows from 112 u and lies within a tile or two
/// of the middle.
const SEEN_U: f64 = 64.;
/// A token shown this near a bush's middle is that bush's.
const BUSH_TOKEN_U: f64 = 160.;
/// Two readings of a still point are the same point within this.
const SAME_U: f64 = 4.;
/// The forager's camp respawns in 25 s: waiting longer than this for it gives the attempt up.
const FORAGER_WAIT_MS: f64 = 30_000.;

#[derive(Clone, Copy, Debug, PartialEq)]
enum Bush {
    Unknown,
    Empty,
    /// A token was seen here.
    Token(Vec2),
}

#[derive(Default)]
pub struct Search {
    desk: Desk,
    /// The map's bushes: the middle, whether it is the Rime's, and what was seen there. Filled once a match.
    bushes: Vec<(Vec2, bool, Bush)>,
    /// Tokens picked up in the running attempt.
    taken: Vec<Vec2>,
    /// The three portions of the running Feed or Hunt attempt.
    portions: Vec<Vec2>,
    /// The progress last seen: a rise means the last contact landed.
    progress: u32,
    /// Where the forager was last seen, and since when the seat has had feed and nobody to give it to (ms).
    forager_at: Option<Vec2>,
    no_forager: Option<f64>,
}

/// Minutes to walk from `at` through `stops`, nearest first, then to `end`.
fn tour_minutes(mut at: Vec2, stops: &[Vec2], end: Vec2) -> f64 {
    let mut left = stops.to_vec();
    let mut minutes = 0.;
    while let Some(next) = nearest(at, &left) {
        left.retain(|p| *p != next);
        minutes += straight_minutes(at, next);
        at = next;
    }
    minutes + straight_minutes(at, end)
}

fn nearest(at: Vec2, points: &[Vec2]) -> Option<Vec2> {
    points
        .iter()
        .copied()
        .min_by(|a, b| dist(at, *a).total_cmp(&dist(at, *b)))
}

impl Search {
    fn map_bushes(&mut self, cx: &Cx<'_>) {
        if !self.bushes.is_empty() {
            return;
        }
        let Some(layers) = cx.paths.collision_map().layers() else {
            return;
        };
        self.bushes = layers
            .data()
            .features
            .iter()
            .filter(|f| f.kind == FeatureKind::Bush)
            .map(|f| {
                let middle = |start: i32, len: u32| (f64::from(start) + f64::from(len) / 2.) * TILE;
                let at = Vec2::new(middle(f.bbox.x, f.bbox.w), middle(f.bbox.y, f.bbox.h));
                (at, f.zone == Zone::Frost, Bush::Unknown)
            })
            .collect();
    }

    /// Read what the view says of the bushes: tokens showing, tokens taken, and bushes with nothing in them.
    fn look(&mut self, cx: &Cx<'_>) {
        let Some(row) = desk::row(cx, WHISPERS).filter(|r| r.owner_accepted && !r.owner_ready)
        else {
            self.taken.clear();
            return;
        };
        let shown = objectives(cx, &row);
        for &token in &shown {
            if let Some(bush) = self
                .bushes
                .iter_mut()
                .filter(|b| dist(b.0, token) <= BUSH_TOKEN_U)
                .min_by(|a, b| dist(a.0, token).total_cmp(&dist(b.0, token)))
            {
                bush.2 = Bush::Token(token);
            }
        }
        for bush in &mut self.bushes {
            let near = cx.p.dist(bush.0) <= SEEN_U;
            match bush.2 {
                Bush::Unknown if near => bush.2 = Bush::Empty,
                // Known, in reach of the reveal and not showing: picked up in this attempt.
                Bush::Token(at)
                    if cx.p.dist(at) <= SEEN_U
                        && !shown.contains(&at)
                        && !self.taken.contains(&at) =>
                {
                    self.taken.push(at);
                }
                _ => {}
            }
        }
    }

    /// The bushes still worth a visit: tokens known and not yet taken, then the unsearched ones, only the Rime's while it
    /// has any left.
    fn bush_stops(&self) -> Vec<Vec2> {
        let known = self.bushes.iter().filter_map(|b| match b.2 {
            Bush::Token(at) if !self.taken.contains(&at) => Some(at),
            _ => None,
        });
        let unsearched = |rime: bool| {
            self.bushes
                .iter()
                .filter(move |b| b.1 == rime && b.2 == Bush::Unknown)
                .map(|b| b.0)
        };
        let mut stops: Vec<Vec2> = known.collect();
        let need = PARTS.saturating_sub(self.taken.len());
        if stops.len() < need {
            stops.extend(unsearched(true));
        }
        if stops.is_empty() {
            stops.extend(unsearched(false));
        }
        stops
    }

    /// Where the forager stands and the portions still lying about, of the points the view lists.
    fn split_feed(&self, cx: &Cx<'_>, row: &WireQuestRow) -> (Option<Vec2>, Vec<Vec2>) {
        let (portions, other): (Vec<Vec2>, Vec<Vec2>) = objectives(cx, row)
            .into_iter()
            .partition(|p| self.portions.iter().any(|q| dist(*p, *q) <= SAME_U));
        (other.first().copied(), portions)
    }

    /// The points the attempt still has to visit before the giver.
    fn stops(&self, cx: &Cx<'_>, row: &WireQuestRow) -> Vec<Vec2> {
        if row.def == WHISPERS {
            return self.bush_stops();
        }
        // A dead forager comes back where it stood.
        let (forager, mut stops) = self.split_feed(cx, row);
        stops.extend(forager.or(self.forager_at));
        stops
    }

    fn candidate(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Option<Candidate> {
        let def = row.def.as_str();
        let value = desk::gain(cx, def);
        if value <= 0. {
            return None;
        }
        let me = cx.p.me.at;
        let giver = point(row.giver);
        let (minutes, left_s, stops) = if row.owner_ready {
            (
                straight_minutes(me, giver),
                desk::time_left_s(cx, row),
                Vec::new(),
            )
        } else if row.owner_accepted {
            let stops = self.stops(cx, row);
            if stops.is_empty() {
                return None;
            }
            // Three tokens end the search: the stops past the nearest three are only visited on bad luck.
            let need = PARTS
                .saturating_sub(row.owner_progress as usize)
                .clamp(1, stops.len());
            let mut near = stops.clone();
            near.sort_by(|a, b| dist(me, *a).total_cmp(&dist(me, *b)));
            near.truncate(need);
            (
                tour_minutes(me, &near, giver),
                desk::time_left_s(cx, row),
                stops,
            )
        } else if desk::against_the_clock(cx, def) {
            return None;
        } else {
            // The points are not in the view before accepting. Whispers' bushes are on the map; Feed or Hunt's route is read
            // from its timer, as the walker reads its own.
            let floor_s = desk::definition(def)?.route_timer_ms? as f64 / 1_000.;
            let trip = if def == WHISPERS {
                let mut stops = self.bush_stops();
                stops.sort_by(|a, b| dist(giver, *a).total_cmp(&dist(giver, *b)));
                stops.truncate(PARTS);
                if stops.is_empty() {
                    return None;
                }
                tour_minutes(giver, &stops, giver)
            } else {
                super::walker::timer_spend_minutes((floor_s * 1_000.) as u64)
            };
            let rules = rh_sim::quests::public_rules();
            let timer_s =
                floor_s.max((trip * 60. * rules.route_pace + rules.route_slack_ms) / 1_000.);
            let to_giver = straight_minutes(me, giver);
            let left_s = timer_s.min(desk::lock_in_s(cx) - to_giver * 60.);
            if reach_chance(left_s, trip) <= 0. {
                return None;
            }
            return Some(Candidate {
                goal: desk::goal(GoalKind::QuestSearch, def, 0),
                value,
                success: reach_chance(left_s, trip),
                death: walk_death(cx, def, &[giver]),
                loss: cx.prices.death_loss,
                minutes: to_giver + trip,
            });
        };
        let success = reach_chance(left_s, minutes);
        (success > 0.).then(|| Candidate {
            goal: desk::goal(GoalKind::QuestSearch, def, 0),
            value,
            success,
            death: walk_death(cx, def, &stops),
            loss: cx.prices.death_loss,
            minutes,
        })
    }

    fn search_bushes(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let shown = objectives(cx, row);
        let me = cx.p.me.at;
        if let Some(token) = nearest(me, &shown) {
            let mut step = desk::go(cx, token, "to the token", true);
            for target in desk::contacts(cx, row) {
                step.acts.extend(self.desk.contact(&row.def, target, now));
            }
            return step;
        }
        let Some(bush) = nearest(me, &self.bush_stops()) else {
            return Step::failed("every bush is searched");
        };
        let mut step = desk::go(cx, bush, "to a bush", true);
        if step.status == Status::Failed {
            // No way into this one: the server hides nothing where nobody can walk.
            if let Some(b) = self.bushes.iter_mut().find(|b| b.0 == bush) {
                b.2 = Bush::Empty;
                step = Step::committed(Vec::new(), "no way to this bush");
            }
        }
        step
    }

    fn feed(&mut self, cx: &mut Cx<'_>, row: &WireQuestRow) -> Step {
        let now = cx.p.now;
        let (forager, portions) = self.split_feed(cx, row);
        let offered = desk::contacts(cx, row);
        // All the feed first (the portions lie together), then the forager.
        let to = if portions.is_empty() {
            let Some(at) = forager else {
                let since = *self.no_forager.get_or_insert(now);
                if now - since >= FORAGER_WAIT_MS {
                    self.no_forager = None;
                    return Step::failed("the forager is gone");
                }
                return match self.forager_at {
                    Some(at) => desk::go(cx, at, "waiting for the forager", true),
                    None => Step::committed(Vec::new(), "waiting for the forager"),
                };
            };
            at
        } else {
            nearest(cx.p.me.at, &portions).unwrap_or(portions[0])
        };
        self.no_forager = None;
        let mut step = desk::go(cx, to, "feeding the forager", true);
        for target in offered {
            if (target == 0) == portions.is_empty() {
                step.acts.extend(self.desk.contact(&row.def, target, now));
            }
        }
        step
    }
}

impl Executor for Search {
    fn kinds(&self) -> &'static [GoalKind] {
        &[GoalKind::QuestSearch]
    }
    fn reset(&mut self) {
        *self = Self::default();
    }
    fn observe(&mut self, cx: &mut Cx<'_>) {
        self.desk.watch(cx, &SEARCH);
        if desk::closed(cx) {
            return;
        }
        if cx.prices.reward_value(WHISPERS) > 0. {
            self.map_bushes(cx);
            self.look(cx);
        }
        match desk::row(cx, FEED).filter(|r| r.owner_accepted && !r.owner_ready) {
            None => {
                self.portions.clear();
                self.forager_at = None;
                self.no_forager = None;
                self.progress = 0;
            }
            Some(row) => {
                if self.portions.is_empty() {
                    // At acceptance the view lists the three portions first, then the forager if it lives
                    // (`attempts/directions.rs`; the order holds until the first portion is gathered).
                    self.portions = objectives(cx, &row);
                    self.portions.truncate(PARTS);
                }
                if row.owner_progress > self.progress {
                    self.desk.answered(FEED);
                }
                self.progress = row.owner_progress;
                self.forager_at = self.split_feed(cx, &row).0.or(self.forager_at);
            }
        }
    }
    fn propose(&mut self, cx: &mut Cx<'_>, out: &mut Vec<Candidate>) {
        if !cx.p.active || desk::closed(cx) {
            return;
        }
        for def in SEARCH {
            if self.desk.banned(def, cx.p.now) {
                continue;
            }
            if let Some(row) = desk::row(cx, def) {
                out.extend(self.candidate(cx, &row));
            }
        }
    }
    fn act(&mut self, goal: &RaidGoal, cx: &mut Cx<'_>) -> Step {
        let Target::Quest { def, .. } = &goal.target else {
            return Step::failed("a search without a quest");
        };
        if desk::closed(cx) {
            return Step::failed("the board is locked");
        }
        let Some(row) = desk::row(cx, def) else {
            return Step::done("the search is over");
        };
        if row.owner_ready {
            return self.desk.turn_in(cx, &row);
        }
        if !row.owner_accepted {
            return self.desk.accept(cx, &row);
        }
        let step = if def == WHISPERS {
            self.search_bushes(cx, &row)
        } else {
            self.feed(cx, &row)
        };
        self.desk.settle(def, cx.p.now, step)
    }
}
