//! Sentenced hunt (legacy `sentencedHunt.ts`): selection, the toward-target walk bonus,
//! completed-hunt Mark stacks and the selected actor's visibility exception.
use crate::constants::*;
use crate::content::FactionId;
use crate::events::{Event, MarkNotice};
use crate::fighter::FighterIx;
use crate::hooks::{HookArgs, Hx, OutCause};
use crate::math::hypot;
use crate::state::{Phase, Player, Status, World};
use crate::systems::Cx;
use crate::{input::ActionCmd, statics::MatchStatic};

/// Whether `target` is the living rival `viewer` selected. The source requires an active,
/// non-training Sentenced viewer; the caller is already inside an active tick.
pub(crate) fn sees_target(viewer: &Player, target: &Player) -> bool {
    viewer.standing()
        && viewer.vitals.faction == FactionId::Sentenced
        && viewer.hunt_target() == Some(target.id)
        && target.status == Status::Alive
}

/// The one-selection rule: a living target cannot be replaced, but a dead or absent one can.
pub(crate) fn target(cx: &mut Cx, ix: FighterIx, cmd: &ActionCmd) {
    let ActionCmd::HuntTarget { id } = *cmd else {
        return;
    };
    if !cx.k.config.faction_mode.sentenced() || cx.w.phase != Phase::Active {
        return;
    }
    let hunter_id = cx.w.core(ix).id;
    let Some(hi) = cx.w.idx(hunter_id) else {
        return;
    };
    let hunter = &cx.w.players[hi];
    if !hunter.standing() || hunter.vitals.faction != FactionId::Sentenced {
        return;
    }
    if hunter
        .hunt_target()
        .and_then(|current| cx.w.player(current))
        .is_some_and(|current| current.standing())
    {
        return;
    }
    let Some(ti) = cx.w.idx(id) else {
        return;
    };
    if id == hunter_id || !cx.w.players[ti].standing() {
        return;
    }
    cx.w.players[hi].set_hunt_target(Some(id));
    cx.ev.push(Event::MarkNotice {
        recipient: hunter_id,
        notice: MarkNotice::Hunting { target: id },
    });
}

/// Legacy `huntMoveMultiplier`: +5% while the next route leg points clearly at the living rival.
pub(crate) fn movement(
    k: &MatchStatic,
    w: &World,
    ix: FighterIx,
    _dt_ms: f64,
    _stats: crate::status_runtime::StatView,
) -> f64 {
    if !k.config.faction_mode.sentenced() || !w.is_player(ix) {
        return 1.;
    }
    let p = &w.players[ix.slot()];
    if !p.standing() || p.vitals.faction != FactionId::Sentenced {
        return 1.;
    }
    let Some(target_id) = p.hunt_target() else {
        return 1.;
    };
    let Some(target) = w.player(target_id) else {
        return 1.;
    };
    if !target.standing() {
        return 1.;
    }
    let Some(next) = p.motion.path.first() else {
        return 1.;
    };
    if toward(p.pos(), target.pos(), next) {
        1. + hunt_speed(
            k.kits,
            hypot(target.pos().x - p.pos().x, target.pos().y - p.pos().y),
        )
    } else {
        1.
    }
}

/// The walk bonus toward the hunted rival `distance` away: flat in the ported game, falling with distance in the rework.
pub(crate) fn hunt_speed(kits: &crate::kits::Kits, distance: f64) -> f64 {
    if kits.hunt_speed_range > 0. {
        kits.hunt_speed * (1. - distance / kits.hunt_speed_range).clamp(0., 1.)
    } else {
        kits.hunt_speed
    }
}

/// With no name to hunt, the first rival he hits becomes it.
pub(crate) fn first_hit(w: &mut World, ev: &mut Vec<Event>, hunter: usize, rival: crate::PlayerId) {
    if w.players[hunter].hunt_target().is_some()
        || w.phase != Phase::Active
        || !w.player(rival).is_some_and(|p| p.standing())
    {
        return;
    }
    let recipient = w.players[hunter].id;
    w.players[hunter].set_hunt_target(Some(rival));
    ev.push(Event::MarkNotice {
        recipient,
        notice: MarkNotice::Hunting { target: rival },
    });
}

/// What a hit does to the rival once the second (Held fast) and third (Stay) names are closed: short statuses each hit
/// renews, so they end soon after he loses his target.
pub(crate) fn name_statuses(
    k: &MatchStatic,
    w: &mut World,
    ev: &mut Vec<Event>,
    hunter: usize,
    rival: crate::PlayerId,
) {
    use crate::status_runtime::{self as rt, StatusApply, StatusKind};
    let names = w.players[hunter].credit.sentence;
    if names < 2 {
        return;
    }
    let by = w.players[hunter].id;
    let Some(name) = w.roster.label(by).cloned() else {
        return;
    };
    let speed = w.player(rival).map_or(1., crate::modifiers::speed_mult);
    let bonus = (1. - 1. / speed.max(1.)) * k.kits.stay_speed_cut;
    let mut put = |kind, value: f64| {
        if value <= 0. {
            return;
        }
        crate::systems::status::operations::apply_with(
            k,
            w,
            ev,
            rival,
            StatusApply {
                kind,
                ms: k.kits.name_status_ms,
                source: rt::StatusSource {
                    id: Some(by),
                    name: name.clone(),
                    owner_id: None,
                },
                ability: None,
                tag: None,
                value: Some(value),
                add: None,
                data: None,
            },
            false,
            crate::status_runtime::stats::Inputs::default(),
        );
    };
    put(StatusKind::AntiHeal, k.kits.held_fast_heal_cut);
    if names >= 3 {
        put(StatusKind::SlowMove, bonus);
    }
}

/// How many names a player has closed that count here (0 outside the rework and for anyone but Sentenced).
fn names_of(k: &MatchStatic, w: &World, id: Option<crate::PlayerId>) -> u8 {
    if !k.kits.rework {
        return 0;
    }
    id.and_then(|id| w.player(id))
        .filter(|p| p.vitals.faction == FactionId::Sentenced)
        .map_or(0, |p| p.credit.sentence)
}

/// The share of armor and magic resist the attacker's damage meets (Watched ignores the rest).
pub(crate) fn defense_kept(k: &MatchStatic, w: &World, by: Option<crate::PlayerId>) -> f64 {
    if names_of(k, w, by) >= 1 {
        1. - k.kits.watched_pen
    } else {
        1.
    }
}

/// What damage over time keeps of itself on `victim` (Pay takes the rest).
pub(crate) fn dot_kept(k: &MatchStatic, w: &World, victim: crate::PlayerId) -> f64 {
    if names_of(k, w, Some(victim)) >= crate::kits::NAMES {
        1. - k.kits.pay_dot_cut
    } else {
        1.
    }
}

/// Sentenced closed a name (his kill, or his hunted rival's death by anyone): the next of the four marks, and farm stacks in
/// the stat he has farmed most (the weapon's own stat while he has farmed nothing).
pub(crate) fn close_name(hx: &mut Hx, id: crate::PlayerId) {
    let Some(i) = hx.w.idx(id) else {
        return;
    };
    let kits = hx.k.kits;
    let p = &mut hx.w.players[i];
    if !kits.rework || p.vitals.faction != FactionId::Sentenced {
        return;
    }
    let names = p.credit.sentence;
    p.credit.sentence = names.saturating_add(1).min(crate::kits::NAMES);
    let stat = p
        .farm
        .most_farmed()
        .unwrap_or_else(|| crate::modifiers::farm::weapon_stat(p.core.active_weapon()));
    crate::modifiers::grant_mob_stat(hx.k, hx.w, id, stat, kits.name_stacks);
    let mark = match names {
        0 => "Watched: your hits ignore part of Defense and Soul Defense",
        1 => "Held fast: rivals you hit heal less",
        2 => "Stay: rivals you hit lose their bonus speed",
        3 => "Pay: damage over time hurts you less",
        _ => "A name is closed",
    };
    hx.ev.push(Event::Toast {
        to: Some(id),
        text: mark.into(),
    });
}

/// Source `isMovingTowardHuntTarget`: normalized dot above the threshold, both vectors nonzero.
fn toward(from: crate::math::Vec2, target: crate::math::Vec2, next: crate::math::Vec2) -> bool {
    let (vx, vy) = (next.x - from.x, next.y - from.y);
    let (tx, ty) = (target.x - from.x, target.y - from.y);
    let speed = hypot(vx, vy);
    let distance = hypot(tx, ty);
    if !(speed > 1e-6) || !(distance > 1e-6) {
        return false;
    }
    (vx * tx + vy * ty) / (speed * distance) > SENTENCED_HUNT_TOWARD_DOT
}

/// `fighterOut`: clear the departing player's own selection; a real death rewards every other
/// living Sentenced hunter tracking it, while a removal/MIA only clears.
pub(crate) fn fighter_out(hx: &mut Hx, args: &HookArgs) {
    let HookArgs::FighterOut { id, cause } = *args else {
        return;
    };
    if !hx.k.config.faction_mode.sentenced() {
        return;
    }
    let Some(vi) = hx.w.idx(id) else {
        return;
    };
    let real_death = cause == OutCause::Down
        && hx.w.players[vi].status == Status::Dead
        && hx.w.phase == Phase::Active;
    hx.w.players[vi].set_hunt_target(None);
    for hi in 0..hx.w.players.len() {
        if hx.w.players[hi].hunt_target() != Some(id) {
            continue;
        }
        hx.w.players[hi].set_hunt_target(None);
        let hunter = &hx.w.players[hi];
        if !real_death || hunter.id == id || !hunter.standing() {
            continue;
        }
        if hunter.vitals.faction != FactionId::Sentenced {
            continue;
        }
        let hunter_id = hunter.id;
        let before = hx.w.players[hi].hunt_stacks;
        let stacks = before.saturating_add(1);
        hx.w.players[hi].hunt_stacks = stacks;
        close_name(hx, hunter_id);
        hx.ev.push(Event::MarkNotice {
            recipient: hunter_id,
            notice: MarkNotice::HuntComplete {
                stacks: u32::from(stacks),
            },
        });
        // P-AUG-NATIVE-1b: the native hunt hook, with the stacks this hunt paid.
        crate::cards::native::hooks::fire(
            hx.k,
            hx.w,
            hunter_id,
            crate::cards::native::hooks::NativeEvent::HuntStack {
                stacks: u32::from(stacks) - u32::from(before),
            },
        );
    }
}

/// `runEnded`: selections do not survive the run; completed-hunt stacks are run state and go with it.
pub(crate) fn run_ended(hx: &mut Hx, _args: &HookArgs) {
    if !hx.k.config.faction_mode.sentenced() {
        return;
    }
    for p in &mut hx.w.players {
        p.set_hunt_target(None);
    }
}

#[cfg(test)]
mod tests;
