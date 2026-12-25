//! P-ZOMBIE-RISE-2 oracle (delivery): a real match through the production publisher: a Plague player kills, consumes the body, and
//! a watcher's client learns from the companion's row since when he rises, also when it joins half-way, and when he stands.
use rh_protocol::{ConnEncoder, ServerMsg, SnapshotTracker, WireActor};
use rh_server::wire::Publisher;
use rh_sim::{
    validate, Arena, CombatPace, FactionId, FactionMode, Placement, PlayerId, RawCommand, Secrets,
    Sim, SimConfig, TileMap, Vec2, WeaponId,
};

struct Client {
    publisher: Publisher,
    enc: ConnEncoder,
    tracker: SnapshotTracker,
    viewer: PlayerId,
}

impl Client {
    fn new(viewer: PlayerId) -> Self {
        Self {
            publisher: Publisher::default(),
            enc: ConnEncoder::new(),
            tracker: SnapshotTracker::new(),
            viewer,
        }
    }

    fn see(&mut self, sim: &Sim) -> Option<WireActor> {
        let frames = self
            .publisher
            .frames(sim, self.viewer, 0, &[], &mut Vec::new(), &[]);
        let mut frame = Vec::new();
        self.enc
            .encode(frames.snapshot.expect("encodes"), &mut frame);
        match self.tracker.decode(&frame) {
            Ok(ServerMsg::Snapshot { .. }) | Ok(ServerMsg::SnapshotDelta(_)) => {}
            other => panic!("the client decodes the frame: {other:?}"),
        }
        self.tracker.actors().iter().find(|a| a.kind == 2).copied()
    }
}

fn order(sim: &mut Sim, who: PlayerId, raw: RawCommand) {
    sim.submit(who, validate(raw).unwrap()).unwrap();
}

#[test]
fn a_watcher_learns_since_when_the_companion_rises() {
    let seat = |name: &str, faction, x, hp| Placement {
        profile: name.into(),
        faction,
        bot: false,
        at: Vec2::new(x, 500.),
        hp,
        weapon0: Some(WeaponId::Sword),
        weapon1: None,
    };
    let seats = [
        seat("owner", FactionId::Plague, 600., None),
        seat("victim", FactionId::Holy, 640., Some(1.)),
        seat("watcher", FactionId::Holy, 900., None),
        seat("late", FactionId::Frost, 900., None),
    ];
    let mut sim = Sim::reset_active(
        SimConfig {
            combat_pace: CombatPace::Raid,
            faction_mode: FactionMode::EngagementHolyPlagueFireFrostSentencedFireRoam,
            ..SimConfig::default()
        },
        Arena {
            map: TileMap::new(60, 40, vec![0; 2400]).unwrap(),
            spawns: seats.iter().map(|s| s.at).collect(),
        },
        Secrets::from_seed(5),
        &seats,
    );
    let ids: Vec<_> = sim.players().iter().map(|p| p.id).collect();
    let (mut watcher, mut late) = (Client::new(ids[2]), Client::new(ids[3]));
    sim.step();
    order(&mut sim, ids[0], RawCommand::Attack { a: 0., t: None });
    sim.step();
    order(&mut sim, ids[0], RawCommand::Release { a: 0., t: None });
    order(
        &mut sim,
        ids[0],
        RawCommand::Move {
            x: 640.,
            y: 500.,
            seq: None,
        },
    );
    let mut rows = Vec::new();
    for _ in 0..80 {
        sim.step();
        if let Some(row) = watcher.see(&sim) {
            rows.push((sim.tick(), row));
        }
        if rows.len() == 15 {
            let row = late.see(&sim).expect("he is in sight");
            assert_eq!(
                row.companion(),
                rows[14].1.companion(),
                "whoever comes later learns the same beginning"
            );
        }
    }
    let called = rows
        .first()
        .expect("the victim's body raised a companion")
        .0;
    let mut rising = 0;
    for (tick, row) in &rows {
        let c = row.companion().expect("a companion's row tells it");
        assert_eq!((c.stage, c.bodies), (1, 1), "tick {tick}");
        if row.status == 2 {
            rising += 1;
            assert!(row.hp_pct > 0);
            assert_eq!(c.rise_tick, Some(called as u8), "tick {tick}");
        } else {
            assert_eq!(c.rise_tick, None, "tick {tick}: he stands");
        }
    }
    assert!(
        rising >= 20 && rising < rows.len(),
        "{rising} of {}",
        rows.len()
    );
}
