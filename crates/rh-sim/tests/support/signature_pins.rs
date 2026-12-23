// The signature landmarks' generated-map pins, in one place (P-MAPGEN-SIG-BLUEPRINT-1). A packet meant to preserve
// maps proves them against these; a packet that changes an approved signature landmark re-pins only its option-on
// arrays using `mapgen_signature_blueprint.rs` `print_signature_pins` (`--ignored --nocapture`) and records why in its
// brief. The original pins were measured before the generic stamp on the stub commit of P-MAPGEN-SIG-BLUEPRINT-1 (the
// generator of feature/unity-rework @ 9890f291b, which holds the blueprint church and the Plague pools). The signature
// option-on pins were last changed by P-STORM-CHURCH-MAP-2: the approved rear church door changes church tiles and its
// generated map hashes. The option-off pins remain from the original P-MAPGEN-SIG-BLUEPRINT-1 baseline.
//
// Anchors are not in `map_hash`; the JSON digests below sort each anchor's `entrance` row-major first, so that
// P-MAPGEN-SIG-BLUEPRINT-2, which sorts the entrances in the generator (nothing in the generator, the server or the
// client reads their order), needs no re-pin. The order itself is pinned by `mapgen_signature_table.rs`
// `every_anchors_entrance_is_row_major` (P-MAPGEN-SIG-BLUEPRINT-2).
#![allow(dead_code)]
use rh_sim::mapdata::GameMapData;
use rh_sim::mapgen::landmarks::signature::SignatureContext;
use rh_sim::mapgen::landmarks::{recipes, stage};
use rh_sim::mapgen::{attempt, coliseum};

/// FNV-1a 64.
pub fn fnv(bytes: &[u8]) -> u64 {
    let mut h: u64 = 0xcbf2_9ce4_8422_2325;
    for &b in bytes {
        h ^= u64::from(b);
        h = h.wrapping_mul(0x0100_0000_01b3);
    }
    h
}

/// `m` with every anchor's entrance sorted row-major (y, then x).
pub fn with_sorted_entrances(m: &GameMapData) -> GameMapData {
    let mut m = m.clone();
    for a in &mut m.anchors {
        a.entrance.sort_by_key(|p| (p.y, p.x));
    }
    m
}

/// FNV-1a 64 of the map's JSON with every anchor's entrance sorted row-major.
pub fn map_digest(m: &GameMapData) -> u64 {
    fnv(&serde_json::to_vec(&with_sorted_entrances(m)).expect("map JSON"))
}

/// What the Landmarks phase leaves on (seed, attempt), option on, as one number: 1 when the prefix fails, 2 when the
/// legacy landmark stage refuses, 3 when the signature step refuses the attempt; otherwise FNV-1a 64 of the step's
/// anchors (JSON, entrances sorted row-major), the stage's tiles, terrain, feature owners (u16 LE), features (JSON),
/// protection, the masks `boxes` and `near1`, and the step's terrain layer.
pub fn landmarks_digest(seed: i64, n: u64) -> u64 {
    let fixed = coliseum::fixed_layout();
    let context = attempt::AttemptContext::new(&fixed);
    let Some(frame) =
        attempt::begin_attempt_signature(&context, seed, n, true).expect("prefix input")
    else {
        return 1;
    };
    let Some(mut st) = stage::StageContext::new(&fixed)
        .apply(&frame, &recipes::Recipes::default())
        .expect("stage input")
    else {
        return 2;
    };
    let Some(placed) = SignatureContext::new(&fixed)
        .apply(&frame, &mut st)
        .expect("signature input")
    else {
        return 3;
    };
    let mut bytes = Vec::new();
    for a in placed.anchors() {
        let mut a = a.clone();
        a.entrance.sort_by_key(|p| (p.y, p.x));
        bytes.extend(serde_json::to_vec(&a).expect("anchor JSON"));
    }
    bytes.extend(&st.state.tiles);
    bytes.extend(&st.state.terrain);
    for &o in &st.state.feature_owner {
        bytes.extend(o.to_le_bytes());
    }
    for f in &st.state.features {
        bytes.extend(serde_json::to_vec(f).expect("feature JSON"));
    }
    bytes.extend(&st.protect);
    bytes.extend(&st.masks.boxes);
    bytes.extend(&st.masks.near1);
    bytes.extend(&placed.terrain);
    fnv(&bytes)
}

/// Today's option-off generator, seeds 1-8: (seed, `map_hash`, FNV-1a 64 of the map's JSON) (G8). Moved here
/// unchanged by P-MAPGEN-SIG-BLUEPRINT-2 from the seven `mapgen_signature_*` oracles that each carried a copy (`_fire`,
/// `_frost`, `_frost_lake`, `_reserve`, `_scale`, `_church`, `_bog_tree`); option off has no anchors, so the plain JSON
/// digest (`fnv` of `serde_json::to_vec(&map)`) is meant.
pub fn pinned_off() -> [(i64, &'static str, u64); 8] {
    [
        (1, "d09b4fd9", 0xf638_ce4a_8563_d41d),
        (2, "190cd50f", 0xf13c_e037_fbd7_f651),
        (3, "b82117b8", 0xeb4f_0525_0310_7414),
        (4, "bec16d65", 0x785a_11c3_0a31_46b7),
        (5, "25032ba7", 0x0f6e_a513_6ba7_ca0d),
        (6, "2d58fdf5", 0x600e_c62d_a4c6_d207),
        (7, "6255dbbe", 0x7188_b411_554a_ddb7),
        (8, "dbb3602f", 0xd855_dc2a_be46_a4eb),
    ]
}

/// Seeds 1-32, option on (`pipeline::Options { signature: true, ..Default::default() }`, `certified_styled`): (seed,
/// the accepted attempt, `map_hash`, `map_digest`). Re-pinned by P-MAPGEN-SIG-SCALE-4 (2026-11-14: the 22 x 22 volcano
/// with three streams and the Fire fan; 89 attempts over the 32 seeds, worst 9 on seed 22), then by P-LAND-FIRE-1
/// (2026-11-14: Fire craters keep clear of the lava and shrink to fit; 15 of the 32 maps moved; 94 attempts, worst 9
/// on seeds 22 and 30), then by P-MAPGEN-SIG-HOLY-1 (2026-11-14: the Holy hall's reserved site and its two camps move
/// every option-on Prefix, so all 32 maps; 96 attempts, worst 11 on seed 11), then by P-LAND-FROST-1 (2026-11-14: the
/// Frost lake built first on the cave's softly reserved room; all 32 maps; 97 attempts, worst 10 on seed 16), then
/// P-STORM-CHURCH-MAP-2 (2026-11-19: the approved rear church opening changes signature-on map hashes; option-off pins
/// remain unchanged), then by P-MAP-LAVA-1 (2026-12-22: the volcano's lava field instead of three straight streams; all
/// 32 maps; 81 attempts, worst 5 on seeds 7 and 19).
pub fn pinned_on_maps() -> [(i64, u64, &'static str, u64); 32] {
    [
        (1, 1, "eeab55fc", 0xb00ad33db18eccdb),
        (2, 1, "eb5329a5", 0xaf3332f63196aa2a),
        (3, 1, "52bc3dbe", 0xf199d063f62671f8),
        (4, 3, "95ed4921", 0x69d17917a3e88f83),
        (5, 3, "5f7b927e", 0x3c17618234d6edad),
        (6, 0, "02fb6853", 0x7459095ba444120b),
        (7, 5, "4c7d0d19", 0xc40e9e2a66705586),
        (8, 0, "2687c5a9", 0x6df328010d3e1b24),
        (9, 0, "58261cb7", 0x6d2cfa5b9a35cfeb),
        (10, 2, "22bd627c", 0xdd4dfd376fa0b9f4),
        (11, 0, "fd3cccb1", 0x99d3d8a84d4fccd0),
        (12, 1, "cf613b68", 0x3e95f6864a2dde37),
        (13, 2, "22073a20", 0x7e186be62dc164b8),
        (14, 1, "ac3de76b", 0xc26a6a2a89c7a640),
        (15, 3, "043c991f", 0x9159b6990c76497f),
        (16, 0, "1832ce80", 0x60e74bac68c6bce6),
        (17, 1, "4272906c", 0x0b1b6a6c13a1f104),
        (18, 3, "4a1e0f6b", 0x9d985bc38f4f1fa3),
        (19, 5, "065114d0", 0x290b4f85a288235b),
        (20, 4, "478cd44e", 0x98bff78fbd01e5b3),
        (21, 4, "156889d8", 0x46e87414063a272e),
        (22, 0, "f1992dce", 0xdbd152280fa98949),
        (23, 0, "76d13cb4", 0xf83cd44bdb4cee6c),
        (24, 0, "efe77374", 0xd316f4a7ddd5d6ee),
        (25, 3, "f7a32e33", 0x4fe4ada23d020519),
        (26, 1, "8326dad9", 0x5cc8eb1eee3692c9),
        (27, 0, "d654d67a", 0xd40db1d0c0eda14c),
        (28, 0, "68d29b0f", 0xa30b95028ebcd60a),
        (29, 2, "a2fec2ed", 0x1601df90f2c721dd),
        (30, 0, "7f985abb", 0xe59b579ce395069b),
        (31, 1, "0e50899a", 0x9f709417cf6f12a9),
        (32, 2, "671e7dd6", 0x7e97c4ec49965ca5),
    ]
}
/// Seeds 1-16, attempts 0 and 1, option on: (seed, attempt, `landmarks_digest`). Seeds 2 and 11 fail their prefix on
/// attempt 1 (1); no attempt here is refused by the stage (2). Re-pinned by P-MAPGEN-SIG-SCALE-4 (2026-11-14): the
/// three-stream volcano's signature step refuses five of them (3: seed 7 attempt 0, 9/1, 12/0, 13/0, 16/0).
// Re-pinned by P-MAPGEN-SIG-HOLY-1 (2026-11-14): the Landmarks phase now places the hall in its reserved Holy site, and
// the site moves every option-on Prefix: all 32 rows moved.
// Re-pinned by P-LAND-FROST-1 (2026-11-14): the cave's soft room is reserved in the Prefix (and given up on a failed
// camp placement): 29 of the 32 rows moved. Re-pinned by P-STORM-CHURCH-MAP-2 (2026-11-19) after the approved rear
// church opening; option-off map pins remain unchanged. Re-pinned by P-MAP-LAVA-1 (2026-12-22: the volcano's lava
// field): 23 of the 32 rows moved.
pub fn pinned_landmarks() -> [(i64, u64, u64); 32] {
    [
        (1, 0, 0x0000000000000003),
        (1, 1, 0xbc7d1de006a01922),
        (2, 0, 0x402abab2e0a78705),
        (2, 1, 0x4f416e424ce25590),
        (3, 0, 0x0000000000000001),
        (3, 1, 0x38b00b5ec7f9c1d0),
        (4, 0, 0xf9c22d33aa2b9697),
        (4, 1, 0xcf46560056421741),
        (5, 0, 0xca97e7bf848daace),
        (5, 1, 0xcea0a973769dbf88),
        (6, 0, 0x6081944b3efbdc90),
        (6, 1, 0x0000000000000001),
        (7, 0, 0x4f024e6fca7ca5fe),
        (7, 1, 0x1b74aa6d20478e58),
        (8, 0, 0xbe6fe5c594b53c72),
        (8, 1, 0x0000000000000001),
        (9, 0, 0x4bb3cf38239ce017),
        (9, 1, 0x00db0c8449778d99),
        (10, 0, 0x0000000000000001),
        (10, 1, 0x925054268ff18355),
        (11, 0, 0xf78e5da1a135ccf0),
        (11, 1, 0x77db4e9b9072527f),
        (12, 0, 0x518d608f47f692c0),
        (12, 1, 0xe64867c817fb8d95),
        (13, 0, 0x6ae1988aee0b9aff),
        (13, 1, 0x0000000000000001),
        (14, 0, 0x0000000000000001),
        (14, 1, 0xf2b454294b5e12ba),
        (15, 0, 0x0000000000000001),
        (15, 1, 0x0000000000000001),
        (16, 0, 0x0378c1af05d5ed79),
        (16, 1, 0x4156c37b7fbe2f24),
    ]
}
