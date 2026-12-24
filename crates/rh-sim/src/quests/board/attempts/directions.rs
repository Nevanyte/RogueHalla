//! Short guidance for the current owner's step. The offer still carries the full brief.
//! Navigation points have already passed objective_for_owner. Do not search the map,
//! other players' journals or the undisclosed parts of the board for another point.
use super::*;
use crate::quest_view::{Objective, QuestAction};
use QuestId::*;

/// Keep all delivered points. For a quest with different kinds of contact, put
/// the current contact first. Action targets retain their own stable indices.
pub(crate) fn direction(
    w: &World,
    owner: PlayerId,
    o: &Offer,
    id: QuestId,
    sites: &mut [Objective],
    actions: &[QuestAction],
) -> String {
    let Some(a) = attempt(w, owner, o.id) else {
        return id.definition().objective.to_owned();
    };
    let offered = |action| actions.iter().any(|choice| choice.action == action);
    if w.rt.gates_locked && id != Gatecrasher {
        return "Wait for gates to reopen".into();
    }
    if a.ready {
        if offered(8) {
            return "Choose your reward".into();
        }
        if ends_at_giver(w, o, id, a) && !visible_giver(w, owner, o.id) {
            return "Wait for giver to return".into();
        }
        return match id {
            Letters => "Return to letter recipient",
            TuberEats => "Return to potato recipient",
            EvenSkeletonsGetCold => "Return to the scout",
            TwoBanners if a.branch == Some(0) => "Return to rival outpost",
            TradeUp => "Return to the trader",
            TheBargain => "Return to the hag",
            StayAWhile => "Return to the monk",
            _ => match id.home() {
                crate::FactionId::Sentenced => "Return to Gallows Archivist",
                crate::FactionId::Fire => "Return to Scorch Archivist",
                crate::FactionId::Plague => "Return to Warren Archivist",
                crate::FactionId::Frost => "Return to Rime Archivist",
                crate::FactionId::Holy => "Return to Sanctum Archivist",
            },
        }
        .into();
    }

    // Ember Walk publishes its three tokens in pickup slot order. Consumers
    // pair those initial points with the matching action targets. Keep the
    // order stable even when a later token is closer or in reach.
    let pos = w.player(owner).map(|p| p.pos());
    if matches!(
        id,
        LetHimCook
            | BarrowRun
            | ACruelJoke
            | Watchtowers
            | WhispersInTheBrush
            | PilgrimsPath
            | RimeHunt
    ) {
        prefer_contact(sites, actions, pos);
    }
    let token = || {
        sites
            .first()
            .and_then(|site| o.tokens.iter().position(|p| *p == site.at))
    };
    match id {
        TheWarden if sites.len() < 2 => "Wait near the fence",
        TheWarden => "Shoot Warden across fence",
        // Explain a stopped clock without disclosing the presence of unseen opponents.
        HoldTheFort if a.dwell_ms > 0. => "Stay in · rivals pause timer",
        HoldTheFort => "Hold guard house alone",
        BountyHunter if sites.is_empty() => "Hunt a wanted player",
        BountyHunter => "Kill the marked player",
        SmugglersRun if a.carrying => "Bring parcel to Gallows",
        SmugglersRun => "Pick up the parcel",
        TwoBanners if a.branch.is_none() => "Choose a banner at giver",
        TwoBanners if a.branch == Some(0) => "Take flag to rival outpost",
        TwoBanners if !a.carrying => "Take the rival banner",
        TwoBanners => "Bring flag to Gallows",
        EmberWalk => "Collect ember tokens",
        TheBurningCrown if a.carrying => "Bring crown to Scorch",
        TheBurningCrown if sites.is_empty() => "Find the crown carrier",
        TheBurningCrown => "Take the Burning Crown",
        LetHimCook => match token() {
            Some(0) => "Gather the apple",
            Some(1) => "Gather wildberries",
            Some(2) => "Gather turtle stew",
            _ => "Gather ingredients",
        },
        EliteSlayer if sites.is_empty() => "Hunt any Scorch elite",
        EliteSlayer => "Kill a Scorch elite",
        TuberEats => "Deliver rancid potato",
        BarrowRun if token() == Some(2) => "Visit the Warren tunnel",
        BarrowRun => "Visit the marked barrow",
        TheBargain if offered(5) || offered(7) => "Choose a trade at hag",
        TheBargain => return format!("Bring {} stacks or spare weapon", TOP25.bargain_cost),
        ACruelJoke => "Scare marked givers",
        ABoneToPick if sites.is_empty() => "Wait for Barrow Archer",
        ABoneToPick => "Kill the Barrow Archer",
        FeedOrHunt => {
            let has_feed = (1..=3).any(|i| a.bits & (1 << i) != 0 && a.bits & (1 << (i + 3)) == 0);
            let forager = objective_for_owner(w, owner, o.id, 0).is_some();
            if forager && has_feed {
                return "Feed the Warren Forager".into();
            }
            if sites.len() <= usize::from(forager) {
                return "Wait for the forager".into();
            }
            if forager {
                sites.rotate_left(1);
            }
            let count = sites.len() - usize::from(forager);
            prefer_contact(&mut sites[..count], actions, pos);
            "Gather feed for forager"
        }
        RimeHunt if sites.is_empty() => "Check the Frost camp",
        RimeHunt if sites.len() == 1 => "Defeat last Frost archer",
        RimeHunt => return format!("Clear {} Frost archers", sites.len()),
        Watchtowers => "Visit Rime watchtowers",
        // Placement prefers Rime but can use neighbouring regions on a sparse map.
        WhispersInTheBrush if sites.is_empty() => "Search bushes up close",
        WhispersInTheBrush => "Pick up hidden token",
        EvenSkeletonsGetCold => "Give the scout the coat",
        LostBrother => "Retrieve the lost relic",
        PilgrimsPath if matches!(token(), Some(0 | 1)) => "Visit the marked shrine",
        PilgrimsPath => "Visit the light bay",
        Gatecrasher => coliseum_step(w.rt.gates_locked, a.progress),
        Letters => "Deliver letter before lock",
        StayAWhile if a.meditation.is_some() => "Stay still, do not attack",
        StayAWhile => "Meditate at the monk",
        TradeUp if offered(4) => "Cash out here or go to pin",
        TradeUp => "Barter at marked trader",
    }
    .into()
}

fn coliseum_step(locked: bool, hits: u8) -> &'static str {
    // The second hit can coincide with the gate opening, one update before
    // the lock result is settled. Don't send that player into another lock.
    match (locked, hits) {
        (_, 2..) => "Survive until gates open",
        (false, _) => "Wait for Coliseum lock",
        (true, 1) => "Hit a different opponent",
        (true, 0) => "Hit two different foes",
    }
}

fn prefer_contact(sites: &mut [Objective], actions: &[QuestAction], pos: Option<Vec2>) {
    if sites.len() < 2 {
        return;
    }
    let offered = actions
        .iter()
        .find(|a| a.action == 3)
        .and_then(|a| a.at.first())
        .and_then(|at| sites.iter().position(|site| site.at == *at));
    let nearest = || {
        let pos = pos?;
        let d = |site: &Objective| distance(pos, site.at);
        sites
            .iter()
            .enumerate()
            .min_by(|(_, a), (_, b)| d(a).total_cmp(&d(b)))
            .map(|(i, _)| i)
    };
    if let Some(i) = offered.or_else(nearest) {
        sites.swap(0, i);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::quest_view::QuestHandle;

    #[test]
    fn follow_a_reachable_stop_before_a_closer_one_and_preserve_action_indices() {
        let quest = QuestHandle::new(1).unwrap();
        let stop = |x| Objective {
            quest,
            at: Vec2::new(x, 1.),
        };
        let mut sites = [stop(50.), stop(4.), stop(32.)];
        let from = Some(Vec2::new(1., 1.));
        prefer_contact(&mut sites, &[], from);
        assert_eq!(sites[0], stop(4.));
        let actions = [QuestAction {
            quest,
            action: 3,
            target: 2,
            at: vec![stop(32.).at],
            label: "Take the turtle stew".into(),
        }];
        prefer_contact(&mut sites, &actions, from);
        assert_eq!(sites, [stop(32.), stop(50.), stop(4.)]);
        assert_eq!(actions[0].target, 2);
        let mut hidden = [];
        prefer_contact(&mut hidden, &actions, from);
        assert!(hidden.is_empty());
    }

    #[test]
    fn both_hits_count_through_the_gate_transition() {
        assert_ne!(coliseum_step(false, 0), coliseum_step(true, 0));
        assert_ne!(coliseum_step(true, 0), coliseum_step(true, 1));
        assert!(coliseum_step(true, 2).contains("Survive"));
        assert_eq!(coliseum_step(false, 2), coliseum_step(true, 2));
        assert_eq!(coliseum_step(false, 1), coliseum_step(false, 0));
    }
}
