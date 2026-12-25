// The signature landmarks' generated-map pins, in one place (P-MAPGEN-SIG-BLUEPRINT-1). A packet meant to preserve
// maps proves them against these; a packet that changes an approved signature landmark re-pins only its option-on
// arrays using `mapgen_signature_blueprint.rs` `print_signature_pins` (`--ignored --nocapture`) and records why in its
// brief. The original pins were measured before the generic stamp on the stub commit of P-MAPGEN-SIG-BLUEPRINT-1 (the
// generator of feature/unity-rework @ 9890f291b, which holds the blueprint church and the Plague pools). The signature
// option-on pins were last changed by P-MAP-ICEHALL-1: the ice hall's new plan and the bare place beside it. The option-off pins remain from the original P-MAPGEN-SIG-BLUEPRINT-1 baseline.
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
        (1, 1, "bc625245", 0x417bf5cb097b338b),
        (2, 1, "aa2dc51e", 0x4b9901993cae1654),
        (3, 1, "d861f8c9", 0x8d11bb0d35c76519),
        (4, 1, "a60bc875", 0xf7b90a7c302ef42b),
        (5, 3, "df8545bc", 0xa43977edfc1ea807),
        (6, 0, "14dadd22", 0x6a044a3b11d0c1e0),
        (7, 0, "e56da395", 0x4e198829dabe7e95),
        (8, 0, "a80c6b91", 0xe09d20ff245bcdea),
        (9, 2, "4c61cac4", 0x3b1ec30a168242d3),
        (10, 2, "641dfbd6", 0xc1b2c617bbd884f0),
        (11, 0, "d566bcac", 0xd7c134156cbe09e1),
        (12, 0, "719005d3", 0xba5ee38495385a9b),
        (13, 2, "7f5ea4de", 0x8caf932b064edfee),
        (14, 3, "9c456e9a", 0x7ef1a53a488022b9),
        (15, 3, "580b6a56", 0x402c9966379fbbe5),
        (16, 4, "56c569a9", 0x36ce964c801f03d8),
        (17, 1, "852efade", 0x4ee4349d3ab3da63),
        (18, 1, "0145a4f0", 0x6e26361671328b38),
        (19, 9, "0c2b6405", 0x191376375dfb3dba),
        (20, 4, "84ca4b1d", 0xb2f4db3a5ee23bd3),
        (21, 1, "8bb31d11", 0x21aaf9be164f7a5c),
        (22, 3, "bc2d3765", 0x09f16a49c4404b74),
        (23, 4, "1e4f11ee", 0x7aaf3913ba6ae793),
        (24, 0, "1d01d746", 0x92e92742e2a91ea2),
        (25, 3, "ae5c24c6", 0x3d7b0733aa6db9fe),
        (26, 1, "dff25b3c", 0xd90af7d030307398),
        (27, 1, "56ad11ff", 0xb19a2269d9e62d20),
        (28, 0, "279a1d06", 0x6ed608fed4e7a43f),
        (29, 2, "ad926aa4", 0x6de05f366791af5f),
        (30, 0, "d763e30c", 0x36788248ca839558),
        (31, 3, "dce470b5", 0x553c254e3f3393c7),
        (32, 4, "f5290d63", 0xa14de3a7c73e87cd),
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
        (1, 1, 0x670f1d4736be4a89),
        (2, 0, 0xae23e776b5f0b967),
        (2, 1, 0xa3dd862a3f8524c0),
        (3, 0, 0x0000000000000001),
        (3, 1, 0xf49c1a33d6c2427f),
        (4, 0, 0x2e456b7300193083),
        (4, 1, 0x0ad4e538cbe8766d),
        (5, 0, 0xa246d3efd161bc2b),
        (5, 1, 0xcbee634a4b64575d),
        (6, 0, 0x469b3cd3ba92164a),
        (6, 1, 0x0000000000000001),
        (7, 0, 0x73c3bedaf73e6a2f),
        (7, 1, 0x9c689edb00397cc3),
        (8, 0, 0xa3c57c989d137fb7),
        (8, 1, 0x0000000000000001),
        (9, 0, 0x42332f7eb9b4355c),
        (9, 1, 0xc1fe57168f3db86f),
        (10, 0, 0x0000000000000001),
        (10, 1, 0x0000000000000003),
        (11, 0, 0xdb8f0fd89ea529b3),
        (11, 1, 0x094b64e6dea92018),
        (12, 0, 0x70e35228dd1c338b),
        (12, 1, 0x073e195efda29d20),
        (13, 0, 0xa1c2b8e618aa4f5f),
        (13, 1, 0x0000000000000001),
        (14, 0, 0x0000000000000003),
        (14, 1, 0xe01a8b7273cbb8b9),
        (15, 0, 0x0000000000000001),
        (15, 1, 0x53e0bff0dcfeb931),
        (16, 0, 0xc50b60c83c9b5730),
        (16, 1, 0x0000000000000001),
    ]
}
