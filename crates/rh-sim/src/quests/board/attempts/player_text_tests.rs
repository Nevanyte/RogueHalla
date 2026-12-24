//! P-QUEST-TEXT-1 oracle: the player texts of the Top 25 board (new player texts, owner approval 2026-12-23).
use super::*;
use crate::quest_view::{QuestAction, QuestHandle};
use crate::quests::live::{Quests, Status};
use QuestId::*;

/// (quest, giver, first line, second line, reward line)
#[rustfmt::skip]
fn texts() -> [(QuestId, &'static str, &'static str, &'static str, &'static str); 25] {
    [
    (
        RimeHunt,
        "Rime Archivist",
        "Three sentries hold places for people who said they'd be back. Without them the line moves up by three.",
        "Clear the camp of three Frostbow Sentries on the ice. At least one kill must be yours. Then return. Timed.",
        "Tornado: pulls, with strength that scales with max HP.",
    ),
    (
        Watchtowers,
        "Rime Archivist",
        "Go up and see how far it is to the front. Last time it was \"not far now\".",
        "Visit both Rime watchtowers, then return. Timed.",
        "Scout Falcon: a long reveal shot.",
    ),
    (
        WhispersInTheBrush,
        "Rime Archivist",
        "Nobody can be called until every number is accounted for. Three are missing. It is always three.",
        "Find three tokens hidden in bushes, then return. They appear only when you are close. Start in the Rime; some may lie elsewhere. Timed.",
        "Lantern Ward: reusable charges reveal a radius.",
    ),
    (
        EvenSkeletonsGetCold,
        "Rime Archivist",
        "The scout says: \"I may hang about anywhere here, only not at the top of the tree. There is a strand up there nobody may touch. It would make a good bowstring.\"",
        "Deliver a coat to the scout in the Warren. The scout pays you. Timed.",
        "Warm Coat: immune to chill and bog slow.",
    ),
    (
        LostBrother,
        "Rime Archivist",
        "My brother went to win enough for both of us. I'd like something of his to hold while I wait.",
        "Fetch the brother's relic from another region and bring it back here. Timed.",
        "BlindRage and StillMind draughts: one of each, claimable separately.",
    ),
    (
        PilgrimsPath,
        "Sanctum Archivist",
        "Both shrines, two bays of light, and you will feel better. Everybody does, for a while.",
        "Visit both Sanctum shrines and two light bays, then return. Timed.",
        "Cleanse: removes roots, stuns, and pulls.",
    ),
    (
        Gatecrasher,
        "Sanctum Archivist",
        "Go to the Coliseum and come back. Then tell everyone it wasn't so bad.",
        "During one Coliseum lock, damage two different opponents and survive until the gates reopen. Then return.",
        "Rebirth Egg: plant it; after a real death, hatch there with 40% HP.",
    ),
    (
        Letters,
        "Sanctum Archivist",
        "All is well here. Tell them before the Coliseum calls. Afterwards it may not be true.",
        "Carry the letter to its recipient in a far region before the next Coliseum lock. It expires at the lock; you can try again.",
        "Forget-Me-Not Seed: mark a spot and teleport back later.",
    ),
    (
        StayAWhile,
        "Sanctum monk",
        "The monk says: \"Hear that? No. There used to be a bell. I keep seeing people wearing the rope.\"",
        "Complete a 30-second uninterrupted meditation at the monk. Any player can interrupt it. Moving, attacking or a hit starts it over. Every map shows you.",
        "Stasis: 2.5 seconds invulnerable, but unable to act.",
    ),
    (
        TradeUp,
        "Sanctum Archivist",
        "Everything is a gift. Let's find out what you can get for yours.",
        "Barter your parcel with three wandering traders in turn. You can cash out with any of them. Timed.",
        "Permanent max health: +10% after one trade, +22% after two, +29% after three. Cash out at any step.",
    ),
    (
        BarrowRun,
        "Warren Archivist",
        "People go to look for their old house and come back having had a nice walk. It will do you good.",
        "Visit two Warren barrows and the barrow tunnel, then return. Timed.",
        "WallBuster: destroys walls within 300 units.",
    ),
    (
        TheBargain,
        "Warren Archivist",
        "The hag says: \"Nobody would have to trade anything if she opened that mountain. One good axe would do it.\"",
        "Strike a bargain at the hag: pay 8 stacks of one stat, or your spare weapon, for 11 stacks of a stat you choose.",
        "Convert 8 stacks into 11 of a stat you choose, or trade your spare weapon for the same 11 stacks.",
    ),
    (
        ACruelJoke,
        "Warren Archivist",
        "The Archivists run, they come back, and they don't know why. We have this instead of news.",
        "Scare three quest givers, then return. They flee for 60 seconds, for you alone, and come back. Timed.",
        "Swap-Stick: swaps weapons with a target for 10 seconds.",
    ),
    (
        ABoneToPick,
        "Warren Archivist",
        "The Barrow Archer still knows his own name and won't lie down. It keeps the others awake. Do help him.",
        "Kill the Barrow Archer, who kites you across the Warren. Then return. Timed.",
        "Bolas: roots for 1.5 seconds; reusable with a cooldown.",
    ),
    (
        FeedOrHunt,
        "Warren Archivist",
        "Everyone should have something to look after.",
        "Gather three portions of feed in the Warren and give them to the Warren Forager instead of hunting it. Then return. Timed.",
        "+12% damage for the rest of the run.",
    ),
    (
        EmberWalk,
        "Scorch Archivist",
        "Three tallies fell on the hot ground. If the count isn't right, the shift starts again.",
        "Collect three tokens on burning ember ground in the Scorch, then return. Timed.",
        "Spell Shield: blocks the next spell.",
    ),
    (
        TheBurningCrown,
        "Scorch Archivist",
        "For the best digger of the shift. It burns, so you'll work harder.",
        "Carry the crown back here. Each second it adds 1% damage, up to 48%, and burns you for 1% of max HP. Every map shows it. It drops if you die.",
        "Crown Power: keep the damage the crown added, up to +48%.",
    ),
    (
        LetHimCook,
        "Scorch Archivist",
        "Nobody here needs to eat. But people who are being fed don't ask when they can go.",
        "Bring an apple from the Sanctum, wildberries from the Rime and turtle stew from the Warren. Then return. Timed.",
        "Chef's Kiss: +30% to your least-grown stat, capped at 35% of its starting value. If it is move speed, gain +20% capped at 24% of starting speed.",
    ),
    (
        EliteSlayer,
        "Scorch Archivist",
        "The drakes eat out of the carts, so one of them has to go. There will be another.",
        "Kill any elite in the Scorch, then return. Each player needs their own kill.",
        "Smite: bursts a mob and can steal kills.",
    ),
    (
        TuberEats,
        "Scorch Archivist",
        "The label says: \"For the gentleman under the temple floor.\" Whoever took in the last one said: \"He says the lid isn't stone.\"",
        "Deliver a rancid potato across the map. The recipient pays you. Timed.",
        "Breaker's Helm: 20% of axe and bow damage ignores armor.",
    ),
    (
        TheWarden,
        "Gallows Archivist",
        "It is only a Gaoler with a borrowed title. There are others. One of them keeps a door.",
        "Kill the Warden, an elite with three times the usual health. Fight it across a fence: shots cross, bodies cannot. Then return.",
        "Warden's Cage: a six-second fence ring that stops bodies and melee, but not shots.",
    ),
    (
        HoldTheFort,
        "Gallows Archivist",
        "Half a minute of guard duty comes off what you owe. Don't ask where it is entered.",
        "Hold a Gallows guard house for 35 seconds, then return. A rival inside stops the clock; leaving resets it. Every map shows you.",
        "Turret: hits players and mobs.",
    ),
    (
        BountyHunter,
        "Gallows Archivist",
        "Settle somebody else's account. You'll feel better about your own.",
        "Kill a player who has a bounty, then return. If nobody has one, the living fighter with the most kills is marked, bots included.",
        "Hook: pulls the first enemy hit.",
    ),
    (
        SmugglersRun,
        "Gallows Archivist",
        "It is forbidden because it isn't in the book. You will be reported as soon as you pick it up.",
        "Fetch the parcel from a far region and carry it back here. While you carry it, every map shows you. Timed.",
        "Shoulder Charge: a ground dash that knocks back the first enemy hit.",
    ),
    (
        TwoBanners,
        "Gallows Archivist",
        "One says the sentence is just. The other says it is too mild. You may choose.",
        "Carry the Gallows banner to a rival outpost, or fetch the rival banner and bring it back here. Your choice closes neither for others.",
        "Warhorn: taunts and gains a buff per enemy taunted.",
    ),
    ]
}

#[test]
fn every_description_is_the_approved_text() {
    let mut wrong = Vec::new();
    for (quest, _, first, second, _) in texts() {
        if quest.definition().objective != format!("{first}\n{second}") {
            wrong.push(quest);
        }
    }
    assert!(wrong.is_empty(), "descriptions differ: {wrong:?}");
}

#[test]
fn every_reward_line_is_the_approved_text() {
    let mut wrong = Vec::new();
    for (quest, .., reward) in texts() {
        if quest.definition().reward_text != reward {
            wrong.push(quest);
        }
    }
    assert!(wrong.is_empty(), "reward lines differ: {wrong:?}");
}

#[test]
fn every_giver_has_the_approved_name() {
    let mut wrong = Vec::new();
    for (quest, giver, ..) in texts() {
        if quest.definition().giver != giver {
            wrong.push((quest, quest.definition().giver));
        }
    }
    assert!(wrong.is_empty(), "giver names differ: {wrong:?}");
}

/// The wire and the client refuse a string over 255 bytes, and only when the quest list is sent.
#[test]
fn every_text_is_plain_ascii_fits_the_wire_and_has_its_line_break() {
    for quest in QuestId::ALL {
        let def = quest.definition();
        for text in [def.objective, def.reward_text, def.giver] {
            assert!(text.len() <= 255, "{quest:?}: {} bytes", text.len());
            assert!(
                text.bytes()
                    .all(|b| b == b'\n' || (b' '..=b'~').contains(&b)),
                "{quest:?}: not plain ASCII: {text:?}"
            );
        }
        assert!(!def.reward_text.contains('\n'), "{quest:?}");
        assert_eq!(
            def.objective.matches('\n').count(),
            1,
            "{quest:?}: one line break in {:?}",
            def.objective
        );
    }
}

/// The numbers these texts add to what `tuning_tests::reward_text_numbers_match_tuning` already ties.
#[test]
fn the_added_numbers_match_tuning() {
    let t = &TOP25;
    let percent = |share: f64| (share * 100.).round();
    let [one, two, three] = t.trade_up_stacks;
    let words = ["zero", "one", "two", "three", "four", "five", "six"];
    assert_eq!(t.warden_hp_multiplier.fract(), 0.);
    // One Trade Up or crown stack is 1%.
    let stack = |mob| percent(crate::modifiers::farm::Farm::reward_of(mob).unwrap().value);
    assert_eq!(stack(crate::mob_catalog::MobTypeId::Penitent), 1.);
    let crown = stack(crate::mob_catalog::MobTypeId::EmberImp);
    let cap = u64::from(t.crown_power_cap);
    let phrases = [
        (
            TheBargain,
            false,
            format!(
                "pay {} stacks of one stat, or your spare weapon, for {} stacks",
                t.bargain_cost, t.bargain_stacks
            ),
        ),
        (
            TheWarden,
            false,
            format!(
                "{} times the usual health",
                words[t.warden_hp_multiplier as usize]
            ),
        ),
        (
            TheBurningCrown,
            false,
            format!(
                "it adds {crown}% damage, up to {cap}%, and burns you for {}% of max HP",
                percent(t.crown_burn_rate)
            ),
        ),
        (TheBurningCrown, true, format!("up to +{cap}%")),
        (
            TradeUp,
            true,
            format!("+{one}% after one trade, +{two}% after two, +{three}% after three"),
        ),
    ];
    for (quest, reward, phrase) in phrases {
        let def = quest.definition();
        let text = if reward {
            def.reward_text
        } else {
            def.objective
        };
        assert!(
            text.contains(&phrase),
            "{quest:?}: {text:?} does not say {phrase:?}"
        );
    }
}

fn here() -> Vec2 {
    Vec2::new(292., 284.)
}

/// Two seats in the practice arena and one accepted board offer, id 900, standing where they stand.
fn accepted(quest: QuestId) -> (crate::Sim, PlayerId) {
    let seats: [_; 2] = std::array::from_fn(|i| crate::Placement {
        profile: format!("player-{i}"),
        faction: crate::FactionId::Holy,
        bot: false,
        at: here(),
        hp: None,
        weapon0: Some(crate::WeaponId::Sword),
        weapon1: Some(crate::WeaponId::Bow),
    });
    let mut sim = crate::Sim::reset_active(
        crate::SimConfig::default(),
        crate::arenas::practice_arena(),
        crate::Secrets::from_seed(11),
        &seats,
    );
    let owner = sim.w.players[0].id;
    let mut board = BoardState::default();
    assert!(board.start(owner, 900, 0., 0));
    sim.w.quests = Some(Quests {
        stream: crate::private_rng::Sfc32::from_words([1, 2, 3, 4]),
        offers: vec![Offer {
            id: 900,
            def: 256 + quest as u16,
            known: true,
            at: here(),
            tokens: vec![here()],
            parcel: None,
            status: Status::Open,
            expires_at: 0.,
            accepted: Vec::new(),
            progress: Vec::new(),
            visits: Vec::new(),
            carrier: None,
            last_carrier: None,
            giver: None,
            published: true,
            publish_at: 0.,
            finder: None,
            closed_at: 0.,
            done_by: None,
            containers: Vec::new(),
        }],
        carried: Vec::new(),
        recheck: false,
        board: Some(board),
        rewards: Some(super::super::rewards::RewardState::default()),
    });
    (sim, owner)
}

fn line(quest: QuestId, set: impl FnOnce(&mut Attempt)) -> String {
    let (mut sim, owner) = accepted(quest);
    set(board_mut(&mut sim.w).unwrap().get_mut(owner, 900).unwrap());
    let offer = &sim.w.quests.as_ref().unwrap().offers[0];
    direction(&sim.w, owner, offer, quest, &mut [], &[])
}

#[test]
fn a_finished_quest_sends_you_back_to_the_named_giver() {
    let cases = [
        (TheWarden, "Return to Gallows Archivist"),
        (EmberWalk, "Return to Scorch Archivist"),
        (BarrowRun, "Return to Warren Archivist"),
        (RimeHunt, "Return to Rime Archivist"),
        (PilgrimsPath, "Return to Sanctum Archivist"),
        // These name somebody else and stay.
        (Letters, "Return to letter recipient"),
        (TuberEats, "Return to potato recipient"),
        (EvenSkeletonsGetCold, "Return to the scout"),
        (TradeUp, "Return to the trader"),
        (TheBargain, "Return to the hag"),
        (StayAWhile, "Return to the monk"),
    ];
    for (quest, want) in cases {
        let got = line(quest, |a| a.ready = true);
        assert!(got.len() <= 34, "{got:?}");
        assert_eq!(got, want, "{quest:?}");
    }
}

/// The client picks a picture, a name or a sound by these exact words. A change breaks it without an error.
#[test]
fn the_directions_the_client_compares_are_unchanged() {
    let source = include_str!("directions.rs");
    for words in [
        "Wait for gates to reopen",
        "Search bushes up close",
        "Shoot Warden across fence",
        "Stay still, do not attack",
        "Stay in · rivals pause timer",
        "Take flag to rival outpost",
        "Take the rival banner",
        "Bring flag to Gallows",
        "Gather the apple",
        "Gather wildberries",
        "Gather turtle stew",
        "Visit the Warren tunnel",
        "Feed the Warren Forager",
        "Visit the light bay",
        "Bring parcel to Gallows",
        "Bring crown to Scorch",
        "Hit two different foes",
    ] {
        assert!(
            source.contains(&format!("\"{words}\"")),
            "direction {words:?} is gone or reworded"
        );
    }
}

/// The hag's buttons name the stats as the rest of the game does.
#[test]
fn the_hag_offers_stats_by_the_games_names() {
    let stats = [
        "damage",
        "move speed",
        "max HP",
        "Soul Offence",
        "Defense",
        "Soul Defense",
        "Offense",
        "attack speed",
        "lifesteal",
    ];
    let (mut sim, owner) = accepted(TheBargain);
    let farm = &mut sim.w.players.get_mut(owner).unwrap().farm;
    for i in 0..BARGAIN_STAT_COUNT {
        farm.set(bargain_stat(i).unwrap(), TOP25.bargain_cost);
    }
    let offer = &sim.w.quests.as_ref().unwrap().offers[0];
    let mut actions: Vec<QuestAction> = Vec::new();
    let handle = QuestHandle::new(1).unwrap();
    choices(&sim.k, &sim.w, owner, offer, handle, &mut actions);
    let labels = |action| {
        actions
            .iter()
            .filter(|a| a.action == action)
            .map(|a| a.label.clone())
            .collect::<Vec<_>>()
    };
    let mut trades = Vec::new();
    for (i, give) in stats.iter().enumerate() {
        for (j, receive) in stats.iter().enumerate() {
            if i != j {
                trades.push(format!("Trade {give} for {receive}"));
            }
        }
    }
    assert_eq!(labels(5), trades);
    assert_eq!(
        labels(7),
        stats.map(|s| format!("Trade spare weapon for {s}"))
    );
}
