//! Desk tests (P-RAID-QUESTS-REST-1): what a quest adds once both spell slots are spoken for, and the wait after a lost
//! attempt.
use super::desk::{against_the_clock, gain, Desk};
use crate::bots::paths::{PathBudget, RoomPathService};
use crate::bots::perception::LootFacts;
use crate::bots::planning::PlanMap;
use crate::bots::raid::goal::{Cx, GoalKind, RaidGoal, Status, Target};
use crate::bots::raid::percept::{Me, RaidPercept};
use crate::bots::raid::values::Prices;
use crate::bots::random::Rng;
use crate::bots::types::{HudView, OwnerLock, Percept, PersonaId, SelfView, TierId};
use rh_protocol::state::{WireQuestPoint, WireQuestRow, WireQuestSpell, WireQuestView};
use rh_protocol::QuestHandle;
use rh_sim::{FactionId, Vec2};

const NOW: f64 = 5_000.;

struct Scene {
    plan: PlanMap,
    paths: RoomPathService,
    p: RaidPercept,
}

fn row(handle: u32, def: &str, giver: Vec2, accepted: bool, expires_at: f64) -> WireQuestRow {
    WireQuestRow {
        handle: QuestHandle::new(handle).expect("a handle"),
        def: def.into(),
        giver: WireQuestPoint {
            x: giver.x,
            y: giver.y,
        },
        state: 1,
        expires_at,
        participants: Vec::new(),
        carrier: None,
        carrier_actor: None,
        done_by: None,
        can_accept: !accepted,
        owner_accepted: accepted,
        owner_progress: 0,
        owner_visited: 0,
        name: String::new(),
        giver_label: String::new(),
        brief: String::new(),
        objective: String::new(),
        reward: String::new(),
        owner_completed: false,
        owner_ready: false,
    }
}

/// The owner at camp 0 of the seed1 map in an active raid, holding the view `view` builds.
fn scene(view: impl FnOnce(Vec2, &PlanMap) -> WireQuestView) -> Scene {
    let path = concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../rh-sim/src/mapdata/fixtures/seed1.map.json"
    );
    let text = std::fs::read_to_string(path).expect("the seed1 fixture map");
    let file: rh_sim::mapdata::MapExport = serde_json::from_str(&text).expect("rh-map/2 json");
    let arena = file
        .validate()
        .expect("an admitted map")
        .into_arena()
        .expect("an arena");
    let plan = PlanMap::from_arena(&arena);
    let paths = RoomPathService::new(&arena.map, PathBudget::default());
    let at = Vec2::new(plan.camps[0].x, plan.camps[0].y);
    let quests = view(at, &plan);
    let base = Percept {
        now: NOW,
        hud: HudView {
            phase: "active".into(),
            gates_locked: false,
        },
        self_view: SelfView {
            x: at.x,
            y: at.y,
            status: "alive".into(),
            hp: 100.,
            max_hp: 100.,
            owner_lock: Some(OwnerLock::Clear),
            ..SelfView::default()
        },
        ..Percept::default()
    };
    let p = RaidPercept {
        now: NOW,
        tick: 100,
        base,
        facts: LootFacts::default(),
        toasts: Vec::new(),
        self_key: "p1".into(),
        me: Me {
            at,
            hp: 100.,
            max_hp: 100.,
            alive: true,
            faction: Some(FactionId::Holy),
            weapons: [None, None],
            slot: 0,
            effects: 0,
            ready_at: 0.,
            potion_small: 0,
            potion_large: 0,
            potions_healing: 0,
            healing_until: None,
        },
        active: true,
        camps: Vec::new(),
        mobs: Vec::new(),
        givers: Vec::new(),
        players: Vec::new(),
        quests: Some(quests),
        trade: None,
        fields: Vec::new(),
        build: None,
        summary: None,
        arena: None,
        hit_at: None,
        fighter_hits: Vec::new(),
        hunted: None,
        hunted_key: None,
        rivals: Vec::new(),
        rival_ids: Vec::new(),
    };
    Scene { plan, paths, p }
}

fn with_cx<R>(s: &mut Scene, goal: &RaidGoal, f: impl FnOnce(&mut Cx<'_>) -> R) -> R {
    let mut rng = Rng::new(16);
    let mut cx = Cx {
        p: &s.p,
        paths: &mut s.paths,
        plan: &s.plan,
        knowledge: None,
        tier: TierId::Normal,
        persona: PersonaId::Farmer,
        prices: &Prices::LOCAL,
        style: &crate::bots::raid::style::STYLES[0][0],
        frost_wish: rh_sim::FrostWish::Freeze,
        still_since: 0.,
        goal,
        status: Status::Running,
        rng: &mut rng,
    };
    f(&mut cx)
}

fn roam() -> RaidGoal {
    RaidGoal::new(GoalKind::Roam, Target::None)
}

fn spell(slot: u8, reward: u8) -> WireQuestSpell {
    WireQuestSpell {
        slot,
        reward,
        charges: 1,
        ready_at: 0.,
    }
}

/// Table rows used (`Prices::LOCAL`): rime_hunt 3.5, ember_walk 2.0 (Spell Shield, 9), smugglers_run 2.5 (Shoulder Charge,
/// 3), whispers_in_the_brush 0.8, elite_slayer 2.1, the_burning_crown 5.2 (permanent).
#[test]
fn a_full_seat_counts_a_spell_quest_by_what_it_replaces() {
    let at = |spells: Vec<WireQuestSpell>, rows: Vec<WireQuestRow>, def: &str| {
        let mut s = scene(|_, _| WireQuestView {
            spells,
            rows,
            ..WireQuestView::default()
        });
        with_cx(&mut s, &roam(), |cx| gain(cx, def))
    };
    let home = Vec2::new(0., 0.);
    let near = |a: f64, b: f64| (a - b).abs() < 1e-9;
    assert!(near(at(vec![spell(0, 9)], vec![], "rime_hunt"), 3.5));
    let full = vec![spell(0, 9), spell(1, 3)];
    assert!(near(at(full.clone(), vec![], "rime_hunt"), 1.5));
    assert!(near(at(full.clone(), vec![], "whispers_in_the_brush"), 0.));
    assert!(near(at(full, vec![], "the_burning_crown"), 5.2));
    // An accepted quest's spell speaks for a slot, but never against the quest itself.
    let coming = vec![row(1, "elite_slayer", home, true, 0.)];
    assert!(near(
        at(vec![spell(0, 3)], coming.clone(), "rime_hunt"),
        1.4
    ));
    assert!(near(at(vec![spell(0, 3)], coming, "elite_slayer"), 2.1));
}

#[test]
fn a_lost_attempt_is_left_alone_longer_each_time_and_a_finished_one_is_not() {
    const DEFS: [&str; 1] = ["rime_hunt"];
    let mut desk = Desk::default();
    let mut look = |rows: Vec<WireQuestRow>, now: f64| {
        let mut s = scene(|_, _| WireQuestView {
            rows,
            ..WireQuestView::default()
        });
        s.p.now = now;
        with_cx(&mut s, &roam(), |cx| desk.watch(cx, &DEFS));
        [60_000., 180_000., 300_000.].map(|later| desk.banned(DEFS[0], now + later))
    };
    let at = |accepted| vec![row(1, DEFS[0], Vec2::new(0., 0.), accepted, 0.)];
    assert_eq!(look(at(false), 0.), [false; 3], "never accepted");
    assert_eq!(look(at(true), 1_000.), [false; 3]);
    assert_eq!(look(at(false), 2_000.), [true, false, false], "lost once");
    assert_eq!(look(at(true), 500_000.), [false; 3]);
    assert_eq!(look(at(false), 501_000.), [true, true, false], "lost twice");
    assert_eq!(look(at(true), 900_000.), [false; 3]);
    assert_eq!(look(vec![], 901_000.), [false; 3], "paid: the row leaves");
}

#[test]
fn only_another_running_timer_keeps_a_new_errand_waiting() {
    let home = Vec2::new(0., 0.);
    let busy = |rows: Vec<WireQuestRow>| {
        let mut s = scene(|_, _| WireQuestView {
            rows,
            ..WireQuestView::default()
        });
        with_cx(&mut s, &roam(), |cx| against_the_clock(cx, "rime_hunt"))
    };
    assert!(busy(vec![row(1, "let_him_cook", home, true, 90_000.)]));
    assert!(!busy(vec![row(1, "gatecrasher", home, true, 0.)]));
    assert!(!busy(vec![row(1, "rime_hunt", home, true, 90_000.)]));
    assert!(!busy(vec![row(1, "let_him_cook", home, false, 0.)]));
}
