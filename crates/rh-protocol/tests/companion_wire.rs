//! P-ZOMBIE-RISE-2 oracle (wire): a Plague companion's row (kind 2) carries two bytes more, in Full frames (actor mask bit 16)
//! and deltas (actor-delta bit 19): `stage | bodies << 2 | rising << 4` and the low byte of the tick he was called in (0 when
//! he does not rise). Every other row keeps its bytes. Protocol 25; the golden vectors carry it to the C# and JS decoders.
use rh_protocol::{
    snapshot_server_ms, ConnEncoder, EncodeError, FrameKind, ServerMsg, SnapshotData,
    SnapshotTracker, WireActor, WireCompanion, PROTOCOL_VERSION,
};

fn him(id: u32, companion: Option<WireCompanion>) -> WireActor {
    WireActor {
        id,
        kind: 2,
        faction: 2,
        weapon: 5,
        x: 123.125,
        y: 456.75,
        hp_pct: 100,
        status: 1,
        archetype: 12,
        ..Default::default()
    }
    .with_companion(companion)
}

fn grown(stage: u8, bodies: u8, rise_tick: Option<u8>) -> Option<WireCompanion> {
    Some(WireCompanion {
        stage,
        bodies,
        rise_tick,
    })
}

fn full(actors: Vec<WireActor>) -> ServerMsg {
    ServerMsg::Snapshot {
        tick: 10,
        server_time: snapshot_server_ms(10),
        phase: 1,
        ack_input: 0,
        me: None,
        actors,
        training: false,
        owner_combat: None,
    }
}

fn read(bytes: &[u8]) -> Vec<WireActor> {
    match ServerMsg::decode(bytes).expect("decodes") {
        ServerMsg::Snapshot { actors, .. } => actors,
        other => panic!("a snapshot, not {other:?}"),
    }
}

#[test]
fn the_wire_speaks_protocol_25() {
    assert_eq!(
        PROTOCOL_VERSION, 25,
        "a new actor mask bit is an incompatible change (masks gain bits only in a version bump)"
    );
}

#[test]
fn a_full_frame_carries_every_companion_and_costs_nobody_else_a_byte() {
    let plain = full(vec![him(5, None)]).try_encode().unwrap();
    for stage in 1..=3 {
        for bodies in 0..=3 {
            for rise in [None, Some(0), Some(200), Some(255)] {
                let c = grown(stage, bodies, rise);
                let bytes = full(vec![him(5, c)]).try_encode().unwrap();
                assert_eq!(read(&bytes)[0].companion(), c);
                // Two bytes of payload; bit 16 makes the mask at most two bytes longer.
                assert!(bytes.len() > plain.len() && bytes.len() <= plain.len() + 4);
            }
        }
    }
    assert_eq!(read(&plain)[0].companion(), None);
}

#[test]
fn deltas_send_a_change_and_nothing_while_he_stays_as_he_is() {
    let (mut enc, mut tracker) = (ConnEncoder::new(), SnapshotTracker::new());
    let mut frame = Vec::new();
    let mut send = |tick: u32, c: Option<WireCompanion>| {
        // A second actor keeps the Full frame larger than the delta.
        let other = WireActor {
            id: 9,
            status: 1,
            hp_pct: 50,
            ..Default::default()
        };
        let data = SnapshotData::build(tick, 1, 0, None, [him(5, c), other].into_iter()).unwrap();
        frame.clear();
        let kind = enc.encode(data, &mut frame);
        tracker.decode(&frame).expect("the client applies it");
        let got = tracker.actors().iter().find(|a| a.id == 5).unwrap();
        (kind, frame.len(), got.companion())
    };
    let rising = grown(1, 1, Some(10));
    assert_eq!(send(10, rising).2, rising);
    let (kind, quiet, got) = send(11, rising);
    assert_eq!(
        (kind, got),
        (FrameKind::Delta, rising),
        "kept by the client"
    );
    for (tick, c) in [
        (12, grown(1, 1, None)),
        (13, grown(1, 2, None)),
        (14, grown(2, 3, None)),
        (15, grown(3, 0, Some(15))),
        (16, None),
        (17, rising),
    ] {
        let (kind, len, got) = send(tick, c);
        assert_eq!((kind, got), (FrameKind::Delta, c), "tick {tick}");
        assert!(len <= quiet + 7, "tick {tick}: {len} bytes against {quiet}");
    }
}

#[test]
fn impossible_companions_are_refused() {
    let refused = |a: WireActor| {
        assert!(
            matches!(
                full(vec![a]).try_encode(),
                Err(EncodeError::BadValue("companion"))
            ),
            "encoded {a:?}"
        );
        assert!(matches!(
            SnapshotData::build(10, 1, 0, None, [a].into_iter()),
            Err(EncodeError::BadValue("companion"))
        ));
    };
    for c in [grown(0, 1, None), grown(4, 1, None), grown(1, 4, None)] {
        refused(him(5, c));
    }
    for kind in [0, 1, 3] {
        let a = WireActor {
            kind,
            ..him(5, None)
        };
        refused(a.with_companion(grown(1, 1, None)));
    }
}

/// The vectors the C# and JS decoders read: a Full frame, a delta chain, and three frames every decoder refuses.
#[test]
fn the_golden_vectors_carry_the_companion() {
    let path =
        std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("../../protocol/fixtures/v25.json");
    let text = std::fs::read_to_string(&path).unwrap_or_default();
    assert!(
        text.contains("\n  \"protocol\": 25,\n"),
        "protocol/fixtures/v25.json (cargo run -p rh-protocol --bin protocol-fixtures)"
    );
    let hex = |name: &str| {
        let key = format!("{{\"name\": \"{name}\", \"hex\": \"");
        let line = text
            .lines()
            .map(str::trim_start)
            .find(|l| l.starts_with(&key))
            .unwrap_or_else(|| panic!("v25.json has {name}"));
        let h = &line[key.len()..];
        let h = &h[..h.find('"').unwrap()];
        (0..h.len())
            .step_by(2)
            .map(|i| u8::from_str_radix(&h[i..i + 2], 16).unwrap())
            .collect::<Vec<u8>>()
    };
    let actors = read(&hex("snapshot_companion"));
    assert!(actors
        .iter()
        .any(|a| a.companion().is_some_and(|c| c.rise_tick.is_some())));
    assert!(actors
        .iter()
        .any(|a| a.companion().is_some_and(|c| c.stage == 3)));
    for name in [
        "snapshot_companion_stage_0",
        "snapshot_companion_spare_bits",
        "snapshot_companion_tick_without_rising",
        "snapshot_companion_on_a_player",
    ] {
        assert!(ServerMsg::decode(&hex(name)).is_err(), "{name} is refused");
    }
    assert!(text.contains("companion_delta"), "a delta chain");
}
