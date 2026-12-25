//! The mask bit numbers are pinned: they are append only.

use super::*;

/// The Full actor mask bit numbers are append only (docs/adr/0011-protocol-v4.md).
#[test]
fn full_actor_mask_bit_numbers_are_pinned() {
    assert_eq!(
        [AM_KIT, AM_HP, AM_STATUS, AM_BOUNTY, AM_KIND],
        [1 << 0, 1 << 1, 1 << 2, 1 << 3, 1 << 4]
    );
    // Protocol 19: the walk hint.
    assert_eq!(AM_WALK, 1 << 15);
    // Protocol 25: a Plague companion's facts.
    assert_eq!(AM_COMPANION, 1 << 16);
}

/// Facts that do not fit their bits would be read back as others (stage 1 with 4 bodies as "rises since tick 0"), so a delta
/// that carries them is not encoded, like a Full frame.
#[test]
fn a_delta_with_companion_facts_that_do_not_fit_is_not_encoded() {
    use crate::delta::{ActorDelta, QActor, SnapshotDelta};
    let delta = |stage, bodies| {
        ServerMsg::SnapshotDelta(SnapshotDelta {
            tick: 11,
            server_time: snapshot_server_ms(11),
            training: false,
            base_tick: 10,
            phase: None,
            ack_input: 0,
            me: None,
            changed: vec![ActorDelta {
                mask: crate::delta::AD_COMPANION,
                q: QActor {
                    id: 7,
                    companion: Some(WireCompanion {
                        stage,
                        bodies,
                        rise_tick: None,
                    }),
                    ..QActor::default()
                },
            }],
            departed: Vec::new(),
            owner_combat: None,
        })
        .try_encode()
    };
    assert!(delta(1, 3).is_ok());
    for (stage, bodies) in [(0, 1), (4, 0), (1, 4)] {
        assert_eq!(
            delta(stage, bodies),
            Err(EncodeError::BadValue("companion"))
        );
    }
}
