//! Real practice attacks exercise the ledger and the card hook together. Only count the
//! warmed step on this thread. Output inspection, checkpointing and comparisons stay outside.
use rh_sim::{
    arenas::practice_arena,
    cards::CardId,
    constants::{AXE_SHRED_ARMOR, AXE_SHRED_CAP, AXE_SHRED_MS},
    input::TrainRaw,
    mob_catalog::MobTypeId,
    status_runtime::{StatusKind, StatusTag},
    validate, Event, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets, Sim,
    SimConfig, Vec2, WeaponId,
};

#[global_allocator]
static ALLOC: rh_alloc_count::CountingAlloc = rh_alloc_count::CountingAlloc;

const SEAT: PlayerId = PlayerId(1);

fn submit(sim: &mut Sim, command: RawCommand) {
    sim.submit(SEAT, validate(command).unwrap()).unwrap();
}

// Same public training inputs as the Sentenced NPC allocation probe. Both catalog
// choices are elites, so the command spawns one identified attacker.
fn practice(kind: MobTypeId, specials: bool) -> (Sim, PlayerId) {
    let mut sim = Sim::reset_active(
        SimConfig {
            training: true,
            dummies: false,
            quests: false,
            consumables: false,
            regen: false,
            weapon_specials: specials,
            faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentenced,
            ..Default::default()
        },
        practice_arena(),
        Secrets::from_seed(12),
        &[Placement {
            profile: "native-source-target".into(),
            faction: FactionId::Holy,
            bot: false,
            at: Vec2::new(400., 320.),
            hp: Some(4000.),
            weapon0: Some(WeaponId::Bow),
            weapon1: None,
        }],
    );
    let id = MobTypeId::ALL.iter().position(|&t| t == kind).unwrap() as u32;
    submit(
        &mut sim,
        RawCommand::Train(TrainRaw {
            command: 3,
            id,
            count: 0,
            options: [0; 3],
            option_count: 0,
        }),
    );
    sim.step();
    let mob = sim
        .mobs()
        .iter()
        .find(|m| m.mob_type == Some(kind))
        .unwrap();
    let id = mob.core.id;
    (sim, id)
}

fn shoot(sim: &mut Sim, id: PlayerId) {
    let mob = sim.mobs().iter().find(|m| m.core.id == id).unwrap();
    let a = rh_sim::math::atan2(
        mob.core.body.y - sim.players()[0].body.y,
        mob.core.body.x - sim.players()[0].body.x,
    );
    submit(sim, RawCommand::Target { id });
    submit(sim, RawCommand::Attack { a, t: None });
    sim.step();
    submit(sim, RawCommand::Release { a, t: None });
    sim.step();
}

fn landed(events: &[Event], attacker: PlayerId, expected: WeaponId) -> bool {
    events.iter().any(|e| {
        matches!(e, Event::Hit {
            victim: SEAT, by: Some(by), weapon: Some(weapon), passive: false, amount, ..
        } if *by == attacker && *weapon == expected && *amount > 0.)
    })
}

#[test]
fn a_warm_npc_sword_hit_needs_no_owned_label() {
    let (mut sim, attacker) = practice(MobTypeId::Executioner, true);
    shoot(&mut sim, attacker);
    let mut events = Vec::with_capacity(512);
    for _ in 0..40 {
        events.clear();
        sim.step_into(&mut events);
    }
    let mut restored = Sim::restore(serde_json::to_value(&sim).unwrap()).unwrap();
    let mut hits = 0;
    let mut blocks = 0;
    for _ in 0..20 {
        events.clear();
        #[cfg(feature = "schedule-trace")]
        sim.clear_schedule_trace();
        let (_, used) = rh_alloc_count::blocks_on_this_thread(|| sim.step_into(&mut events));
        blocks += used;
        assert_eq!(events, restored.step());
        assert!(sim.state_hash() == restored.state_hash());
        if landed(&events, attacker, WeaponId::Sword) {
            hits += 1;
        }
    }
    assert!(
        hits > 0,
        "the measured steps must include an actual NPC hit"
    );
    eprintln!("20 warm steps, {hits} NPC sword hits, {blocks} allocated blocks");
    assert_eq!(blocks, 0, "warm window with {hits} NPC sword hits");
}

#[test]
fn npc_axe_hits_preserve_the_attacker_and_refresh_only_with_specials() {
    for specials in [false, true] {
        let (mut sim, attacker) = practice(MobTypeId::Wyrmling, specials);
        shoot(&mut sim, attacker);
        let mut hits = 0;
        let mut first = None;
        for _ in 0..180 {
            let events = sim.step();
            if !landed(&events, attacker, WeaponId::Axe) {
                continue;
            }
            hits += 1;
            let mut shreds = sim.players()[0]
                .statuses
                .instances
                .iter()
                .filter(|s| s.kind == StatusKind::Shred);
            if specials {
                let st = shreds.next().expect("an axe hit applies Shred");
                assert_eq!(st.source.id, Some(attacker));
                assert_eq!(st.source.name.as_ref(), "Wyrmling");
                assert_eq!(st.source.owner_id, None);
                assert_eq!(st.tag, Some(StatusTag::Axe));
                assert_eq!(st.until, sim.server_time() + AXE_SHRED_MS);
                if let Some((start, expiry)) = first {
                    assert_eq!(st.started_at, start);
                    assert!(st.until > expiry);
                    assert_eq!(st.value, (2. * AXE_SHRED_ARMOR).min(AXE_SHRED_CAP));
                } else {
                    assert_eq!(st.value, AXE_SHRED_ARMOR);
                    first = Some((st.started_at, st.until));
                }
            }
            assert!(shreds.next().is_none(), "unexpected extra Shred source");
            if hits == 2 {
                break;
            }
            let restored = Sim::restore(serde_json::to_value(&sim).unwrap()).unwrap();
            assert!(sim.state_hash() == restored.state_hash());
            sim = restored;
        }
        assert_eq!(hits, 2, "need two real axe hits, specials={specials}");
    }
}

#[test]
fn player_bow_bleed_keeps_the_roster_name_with_weapon_specials_off() {
    let (mut sim, victim) = practice(MobTypeId::Executioner, false);
    submit(
        &mut sim,
        RawCommand::Train(TrainRaw {
            command: 1,
            id: CardId::Hemorrhage.index() as u32,
            count: 1,
            options: [0; 3],
            option_count: 0,
        }),
    );
    sim.step();
    assert!(sim.players()[0].build.owns(CardId::Hemorrhage));
    shoot(&mut sim, victim);
    for _ in 0..40 {
        let target = sim.mobs().iter().find(|m| m.core.id == victim).unwrap();
        if let Some(bleed) = target
            .core
            .statuses
            .instances
            .iter()
            .find(|s| s.kind == StatusKind::Dot)
        {
            assert_eq!(bleed.source.id, Some(SEAT));
            assert_eq!(bleed.source.name.as_ref(), sim.player_name(SEAT).unwrap());
            assert_eq!(bleed.source.owner_id, None);
            assert!(bleed.key().starts_with("bleed:"));
            return;
        }
        sim.step();
    }
    panic!("the player's shot must apply Hemorrhage");
}
