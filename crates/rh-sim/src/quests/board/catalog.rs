//! Player-facing definitions for the approved Top 25 quest board.

use crate::FactionId;

#[derive(
    Clone, Copy, Debug, PartialEq, Eq, Hash, PartialOrd, Ord, serde::Serialize, serde::Deserialize,
)]
pub enum QuestId {
    TheWarden,
    HoldTheFort,
    BountyHunter,
    SmugglersRun,
    TwoBanners,
    EmberWalk,
    TheBurningCrown,
    LetHimCook,
    EliteSlayer,
    TuberEats,
    BarrowRun,
    TheBargain,
    ACruelJoke,
    ABoneToPick,
    FeedOrHunt,
    RimeHunt,
    Watchtowers,
    WhispersInTheBrush,
    EvenSkeletonsGetCold,
    LostBrother,
    PilgrimsPath,
    Gatecrasher,
    Letters,
    StayAWhile,
    TradeUp,
}

impl QuestId {
    pub const ALL: [Self; 25] = [
        Self::TheWarden,
        Self::HoldTheFort,
        Self::BountyHunter,
        Self::SmugglersRun,
        Self::TwoBanners,
        Self::EmberWalk,
        Self::TheBurningCrown,
        Self::LetHimCook,
        Self::EliteSlayer,
        Self::TuberEats,
        Self::BarrowRun,
        Self::TheBargain,
        Self::ACruelJoke,
        Self::ABoneToPick,
        Self::FeedOrHunt,
        Self::RimeHunt,
        Self::Watchtowers,
        Self::WhispersInTheBrush,
        Self::EvenSkeletonsGetCold,
        Self::LostBrother,
        Self::PilgrimsPath,
        Self::Gatecrasher,
        Self::Letters,
        Self::StayAWhile,
        Self::TradeUp,
    ];

    pub const fn home(self) -> FactionId {
        match self {
            Self::TheWarden
            | Self::HoldTheFort
            | Self::BountyHunter
            | Self::SmugglersRun
            | Self::TwoBanners => FactionId::Sentenced,
            Self::EmberWalk
            | Self::TheBurningCrown
            | Self::LetHimCook
            | Self::EliteSlayer
            | Self::TuberEats => FactionId::Fire,
            Self::BarrowRun
            | Self::TheBargain
            | Self::ACruelJoke
            | Self::ABoneToPick
            | Self::FeedOrHunt => FactionId::Plague,
            Self::RimeHunt
            | Self::Watchtowers
            | Self::WhispersInTheBrush
            | Self::EvenSkeletonsGetCold
            | Self::LostBrother => FactionId::Frost,
            Self::PilgrimsPath
            | Self::Gatecrasher
            | Self::Letters
            | Self::StayAWhile
            | Self::TradeUp => FactionId::Holy,
        }
    }

    pub const fn definition(self) -> &'static BoardDef {
        &DEFINITIONS[self as usize]
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
pub enum RewardId {
    WardensCage,
    CrownPower,
    Hook,
    ShoulderCharge,
    Tornado,
    Turret,
    RebirthEgg,
    Warhorn,
    Smite,
    SpellShield,
    TheBargain,
    TradeUp,
    ForgetMeNotSeed,
    SwapStick,
    ChefsKiss,
    LanternWard,
    Cleanse,
    ScoutFalcon,
    Stasis,
    Bolas,
    WallBuster,
    BlindRageAndStillMind,
    FeedOrHuntDamage,
    WarmCoat,
    BreakersHelm,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum RewardKind {
    SingleUse,
    Reusable,
    Permanent,
}

impl RewardId {
    pub const fn kind(self) -> RewardKind {
        match self {
            Self::CrownPower
            | Self::TheBargain
            | Self::TradeUp
            | Self::ChefsKiss
            | Self::FeedOrHuntDamage
            | Self::WarmCoat
            | Self::BreakersHelm => RewardKind::Permanent,
            Self::Hook
            | Self::ShoulderCharge
            | Self::Tornado
            | Self::Turret
            | Self::Smite
            | Self::SpellShield
            | Self::LanternWard
            | Self::Cleanse
            | Self::ScoutFalcon
            | Self::Bolas => RewardKind::Reusable,
            _ => RewardKind::SingleUse,
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum ClockKind {
    Route,
    Dwell,
    Race,
    Event,
    Decision,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct BoardDef {
    pub id: &'static str,
    pub name: &'static str,
    pub giver: &'static str,
    pub objective: &'static str,
    pub reward_text: &'static str,
    pub reward: RewardId,
    /// Workbook Z timer in milliseconds; absent when the clock is not a route timer.
    pub route_timer_ms: Option<u64>,
    pub objective_count: u8,
    pub clock: ClockKind,
}

macro_rules! def {
    ($id:literal, $name:literal, $giver:literal, $objective:literal, $reward_text:literal, $reward:ident, $timer:expr, $count:expr, $clock:ident) => {
        BoardDef {
            id: $id,
            name: $name,
            giver: $giver,
            objective: $objective,
            reward_text: $reward_text,
            reward: RewardId::$reward,
            route_timer_ms: $timer,
            objective_count: $count,
            clock: ClockKind::$clock,
        }
    };
}

pub const DEFINITIONS: [BoardDef; 25] = [
    def!(
        "the_warden",
        "The Warden",
        "Gallows Archivist",
        "It is only a Gaoler with a borrowed title. There are others. One of them keeps a door.\nKill the Warden, an elite with three times the usual health. Fight it across a fence: shots cross, bodies cannot. Then return.",
        "Warden's Cage: a six-second fence ring that stops bodies and melee, but not shots.",
        WardensCage,
        None,
        1,
        Race
    ),
    def!(
        "hold_the_fort",
        "Hold the Fort",
        "Gallows Archivist",
        "Half a minute of guard duty comes off what you owe. Don't ask where it is entered.\nHold a Gallows guard house for 35 seconds, then return. A rival inside stops the clock; leaving resets it. Every map shows you.",
        "Turret: hits players and mobs.",
        Turret,
        None,
        1,
        Dwell
    ),
    def!(
        "bounty_hunter",
        "Bounty Hunter",
        "Gallows Archivist",
        "Settle somebody else's account. You'll feel better about your own.\nKill a player who has a bounty, then return. If nobody has one, the living fighter with the most kills is marked, bots included.",
        "Hook: pulls the first enemy hit.",
        Hook,
        None,
        1,
        Event
    ),
    def!(
        "smugglers_run",
        "Smuggler's Run",
        "Gallows Archivist",
        "It is forbidden because it isn't in the book. You will be reported as soon as you pick it up.\nFetch the parcel from a far region and carry it back here. While you carry it, every map shows you. Timed.",
        "Shoulder Charge: a ground dash that knocks back the first enemy hit.",
        ShoulderCharge,
        Some(53_000),
        1,
        Route
    ),
    def!(
        "two_banners",
        "Two Banners",
        "Gallows Archivist",
        "One says the sentence is just. The other says it is too mild. You may choose.\nCarry the Gallows banner to a rival outpost, or fetch the rival banner and bring it back here. Your choice closes neither for others.",
        "Warhorn: taunts and gains a buff per enemy taunted.",
        Warhorn,
        None,
        1,
        Race
    ),
    def!(
        "ember_walk",
        "Ember Walk",
        "Scorch Archivist",
        "Three tallies fell on the hot ground. If the count isn't right, the shift starts again.\nCollect three tokens on burning ember ground in the Scorch, then return. Timed.",
        "Spell Shield: blocks the next spell.",
        SpellShield,
        Some(50_000),
        3,
        Route
    ),
    def!(
        "the_burning_crown",
        "The Burning Crown",
        "Scorch Archivist",
        "For the best digger of the shift. It burns, so you'll work harder.\nCarry the crown back here. Each second it adds 1% damage, up to 48%, and burns you for 1% of max HP. Every map shows it. It drops if you die.",
        "Crown Power: keep the damage the crown added, up to +48%.",
        CrownPower,
        None,
        1,
        Race
    ),
    def!(
        "let_him_cook",
        "Let Him Cook",
        "Scorch Archivist",
        "Nobody here needs to eat. But people who are being fed don't ask when they can go.\nBring an apple from the Sanctum, wildberries from the Rime and turtle stew from the Warren. Then return. Timed.",
        "Chef's Kiss: +30% to your least-grown stat, capped at 35% of its starting value. If it is move speed, gain +20% capped at 24% of starting speed.",
        ChefsKiss,
        Some(95_000),
        3,
        Route
    ),
    def!(
        "elite_slayer",
        "Elite Slayer",
        "Scorch Archivist",
        "The drakes eat out of the carts, so one of them has to go. There will be another.\nKill any elite in the Scorch, then return. Each player needs their own kill.",
        "Smite: bursts a mob and can steal kills.",
        Smite,
        None,
        1,
        Race
    ),
    def!(
        "tuber_eats",
        "Tuber Eats",
        "Scorch Archivist",
        "The label says: \"For the gentleman under the temple floor.\" Whoever took in the last one said: \"He says the lid isn't stone.\"\nDeliver a rancid potato across the map. The recipient pays you. Timed.",
        "Breaker's Helm: 20% of axe and bow damage ignores armor.",
        BreakersHelm,
        Some(56_000),
        1,
        Route
    ),
    def!(
        "barrow_run",
        "Barrow Run",
        "Warren Archivist",
        "People go to look for their old house and come back having had a nice walk. It will do you good.\nVisit two Warren barrows and the barrow tunnel, then return. Timed.",
        "WallBuster: destroys walls within 300 units.",
        WallBuster,
        Some(45_200),
        2,
        Route
    ),
    def!(
        "the_bargain",
        "The Bargain",
        "Warren Archivist",
        "The hag says: \"Nobody would have to trade anything if she opened that mountain. One good axe would do it.\"\nStrike a bargain at the hag: pay 8 stacks of one stat, or your spare weapon, for 11 stacks of a stat you choose.",
        "Convert 8 stacks into 11 of a stat you choose, or trade your spare weapon for the same 11 stacks.",
        TheBargain,
        None,
        1,
        Decision
    ),
    def!(
        "a_cruel_joke",
        "A Cruel Joke",
        "Warren Archivist",
        "The Archivists run, they come back, and they don't know why. We have this instead of news.\nScare three quest givers, then return. They flee for 60 seconds, for you alone, and come back. Timed.",
        "Swap-Stick: swaps weapons with a target for 10 seconds.",
        SwapStick,
        Some(50_000),
        3,
        Route
    ),
    def!(
        "a_bone_to_pick",
        "A Bone to Pick",
        "Warren Archivist",
        "The Barrow Archer still knows his own name and won't lie down. It keeps the others awake. Do help him.\nKill the Barrow Archer, who kites you across the Warren. Then return. Timed.",
        "Bolas: roots for 1.5 seconds; reusable with a cooldown.",
        Bolas,
        Some(53_000),
        1,
        Route
    ),
    def!(
        "feed_or_hunt",
        "Feed or Hunt",
        "Warren Archivist",
        "Everyone should have something to look after.\nGather three portions of feed in the Warren and give them to the Warren Forager instead of hunting it. Then return. Timed.",
        "+12% damage for the rest of the run.",
        FeedOrHuntDamage,
        Some(50_000),
        3,
        Route
    ),
    def!(
        "rime_hunt",
        "Rime Hunt",
        "Rime Archivist",
        "Three sentries hold places for people who said they'd be back. Without them the line moves up by three.\nClear the camp of three Frostbow Sentries on the ice. At least one kill must be yours. Then return. Timed.",
        "Tornado: pulls, with strength that scales with max HP.",
        Tornado,
        Some(110_000),
        1,
        Route
    ),
    def!(
        "watchtowers",
        "Watchtowers",
        "Rime Archivist",
        "Go up and see how far it is to the front. Last time it was \"not far now\".\nVisit both Rime watchtowers, then return. Timed.",
        "Scout Falcon: a long reveal shot.",
        ScoutFalcon,
        Some(38_000),
        2,
        Route
    ),
    def!(
        "whispers_in_the_brush",
        "Whispers in the Brush",
        "Rime Archivist",
        "Nobody can be called until every number is accounted for. Three are missing. It is always three.\nFind three tokens hidden in bushes, then return. They appear only when you are close. Start in the Rime; some may lie elsewhere. Timed.",
        "Lantern Ward: reusable charges reveal a radius.",
        LanternWard,
        Some(35_000),
        3,
        Route
    ),
    def!(
        "even_skeletons_get_cold",
        "Even Skeletons Get Cold",
        "Rime Archivist",
        "The scout says: \"I may hang about anywhere here, only not at the top of the tree. There is a strand up there nobody may touch. It would make a good bowstring.\"\nDeliver a coat to the scout in the Warren. The scout pays you. Timed.",
        "Warm Coat: immune to chill and bog slow.",
        WarmCoat,
        Some(45_200),
        1,
        Route
    ),
    def!(
        "lost_brother",
        "Lost Brother",
        "Rime Archivist",
        "My brother went to win enough for both of us. I'd like something of his to hold while I wait.\nFetch the brother's relic from another region and bring it back here. Timed.",
        "BlindRage and StillMind draughts: one of each, claimable separately.",
        BlindRageAndStillMind,
        Some(59_000),
        1,
        Route
    ),
    def!(
        "pilgrims_path",
        "Pilgrim's Path",
        "Sanctum Archivist",
        "Both shrines, two bays of light, and you will feel better. Everybody does, for a while.\nVisit both Sanctum shrines and two light bays, then return. Timed.",
        "Cleanse: removes roots, stuns, and pulls.",
        Cleanse,
        Some(56_000),
        4,
        Route
    ),
    def!(
        "gatecrasher",
        "Gatecrasher",
        "Sanctum Archivist",
        "Go to the Coliseum and come back. Then tell everyone it wasn't so bad.\nDuring one Coliseum lock, damage two different opponents and survive until the gates reopen. Then return.",
        "Rebirth Egg: plant it; after a real death, hatch there with 40% HP.",
        RebirthEgg,
        None,
        2,
        Event
    ),
    def!(
        "letters",
        "Letters",
        "Sanctum Archivist",
        "All is well here. Tell them before the Coliseum calls. Afterwards it may not be true.\nCarry the letter to its recipient in a far region before the next Coliseum lock. It expires at the lock; you can try again.",
        "Forget-Me-Not Seed: mark a spot and teleport back later.",
        ForgetMeNotSeed,
        None,
        1,
        Event
    ),
    def!(
        "stay_a_while",
        "Stay A While",
        "Sanctum monk",
        "The monk says: \"Hear that? No. There used to be a bell. I keep seeing people wearing the rope.\"\nComplete a 30-second uninterrupted meditation at the monk. Any player can interrupt it. Moving, attacking or a hit starts it over. Every map shows you.",
        "Stasis: 2.5 seconds invulnerable, but unable to act.",
        Stasis,
        None,
        1,
        Dwell
    ),
    def!(
        "trade_up",
        "Trade Up",
        "Sanctum Archivist",
        "Everything is a gift. Let's find out what you can get for yours.\nBarter your parcel with three wandering traders in turn. You can cash out with any of them. Timed.",
        "Permanent max health: +10% after one trade, +22% after two, +29% after three. Cash out at any step.",
        TradeUp,
        Some(95_000),
        3,
        Route
    ),
];

/// Every workbook identity, rule and player-facing description participates in content negotiation.
pub(crate) fn visit_content(mut word: impl FnMut(u64)) {
    word(super::FIRST_BOARD_DEF as u64);
    word(QuestId::ALL.len() as u64);
    for quest in QuestId::ALL {
        let def = quest.definition();
        for text in [def.id, def.name, def.giver, def.objective, def.reward_text] {
            word(text.len() as u64);
            for byte in text.bytes() {
                word(u64::from(byte));
            }
        }
        word(u64::from(quest.home().code()));
        word(def.reward as u64);
        word(def.reward.kind() as u64);
        word(def.route_timer_ms.unwrap_or(0));
        word(u64::from(def.objective_count));
        word(def.clock as u64);
    }
    super::attempts::visit_rules(&mut word);
    super::rewards::visit_rules(&mut word);
    super::special::egg::visit_rules(&mut word);
    super::special::wall::visit_rules(&mut word);
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn catalog_has_five_quests_per_zone_and_complete_definitions() {
        assert_eq!(QuestId::ALL.len(), 25);
        for faction in FactionId::ALL {
            assert_eq!(
                QuestId::ALL
                    .iter()
                    .filter(|id| id.home() == faction)
                    .count(),
                5
            );
        }
        for (index, id) in QuestId::ALL.into_iter().enumerate() {
            let d = id.definition();
            assert_eq!(d, &DEFINITIONS[index]);
            assert!(!d.id.is_empty() && !d.name.is_empty() && !d.giver.is_empty());
            assert!(!d.objective.is_empty() && !d.reward_text.is_empty());
            assert!(d.objective_count > 0);
            assert!(d.route_timer_ms.is_none_or(|ms| ms > 0));
        }
    }

    #[test]
    fn reward_kinds_match_the_board_totals() {
        let mut single = 0;
        let mut reusable = 0;
        let mut permanent = 0;
        for d in DEFINITIONS {
            match d.reward.kind() {
                RewardKind::SingleUse => single += 1,
                RewardKind::Reusable => reusable += 1,
                RewardKind::Permanent => permanent += 1,
            }
        }
        assert_eq!((single, reusable, permanent), (8, 10, 7));
    }
}
