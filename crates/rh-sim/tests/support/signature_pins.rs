// The signature landmarks' generated-map pins, in one place (P-MAPGEN-SIG-BLUEPRINT-1). A packet meant to preserve
// maps proves them against these; a packet that changes an approved signature landmark re-pins only its option-on
// arrays using `mapgen_signature_blueprint.rs` `print_signature_pins` (`--ignored --nocapture`) and records why in its
// brief. The original pins were measured before the generic stamp on the stub commit of P-MAPGEN-SIG-BLUEPRINT-1 (the
// generator of feature/unity-rework @ 9890f291b, which holds the blueprint church and the Plague pools). The signature
// option-on pins were last changed by P-MAP-LAVA-3: the volcano's new plan and the bare yard at its foot. The option-off pins remain from the original P-MAPGEN-SIG-BLUEPRINT-1 baseline.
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
        (1, 1, "f30ef8cc", 0x95eef792ce2bb69e),
        (2, 0, "4ea4023c", 0x695c5db0b4641d00),
        (3, 1, "351ec662", 0x8e620a65c12a0936),
        (4, 1, "92903c3c", 0x013efc482e09f2b8),
        (5, 3, "478de0e1", 0xc3e9c089113e5cc1),
        (6, 0, "348fa12f", 0xd84cd8d3dde37efb),
        (7, 1, "09ca2dd9", 0x3d9ba84393ffd31b),
        (8, 0, "574da8a9", 0xf693d91bbd71c09c),
        (9, 2, "46b08854", 0xc49fb43b1bf6862b),
        (10, 1, "6ee0f69c", 0x12a831663de46a27),
        (11, 0, "ea3ace86", 0x42b8fcd623319b5c),
        (12, 5, "e62249e5", 0xd18ee97b68181430),
        (13, 0, "6e25cd95", 0xe788281a29f2c9dc),
        (14, 3, "bc5c9c0c", 0xc7e57aac67e896eb),
        (15, 3, "2f618b75", 0x8ad1b50ccbca6e71),
        (16, 3, "be147293", 0x3a26daa89b60e3a8),
        (17, 1, "9091d5e2", 0xd06c424da98906ab),
        (18, 1, "f8fe2001", 0x4dcd34d18eab80c6),
        (19, 0, "5296b6da", 0xdb490c41c3a3640e),
        (20, 4, "ce60f191", 0xdb5a9ed8523318a2),
        (21, 1, "73bca8fc", 0xdca88b5c03cb36a7),
        (22, 3, "a29d30f1", 0xdf8cedfd2015930e),
        (23, 0, "9dd297a5", 0x1dfc5d4c7f7deddd),
        (24, 0, "82fc7e57", 0xcd969971e941e80e),
        (25, 3, "0876b59e", 0x2df9302345eb99d2),
        (26, 1, "ee8edc79", 0xcf2672dd57b9f9b1),
        (27, 0, "da466046", 0x7de01b030c4f8a58),
        (28, 1, "fb83e6c2", 0x420e280273565ae9),
        (29, 2, "f6f7b1cd", 0x2eaf60d70d936abf),
        (30, 0, "fe590f52", 0x07d1adbc1ad32016),
        (31, 3, "c3f7e4cb", 0x763656cc291200f8),
        (32, 4, "4ffe2137", 0x55e77b292736b185),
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
        (1, 1, 0xd000273dc9d08412),
        (2, 0, 0xf1bdd70668cf7cd9),
        (2, 1, 0x4bb1fee3bfba4eef),
        (3, 0, 0x0000000000000001),
        (3, 1, 0x3a836492bc2c81ac),
        (4, 0, 0x0000000000000003),
        (4, 1, 0x873a97984d50cf1e),
        (5, 0, 0x57c0a8137b685973),
        (5, 1, 0x8089937e5825a22d),
        (6, 0, 0xc44a424b8e25a66e),
        (6, 1, 0x0000000000000001),
        (7, 0, 0x0000000000000003),
        (7, 1, 0xddea4a30c26fab43),
        (8, 0, 0x42fd323abe3760ab),
        (8, 1, 0x0000000000000001),
        (9, 0, 0x9b9b16aed0dffb27),
        (9, 1, 0x107402ad35c2ec43),
        (10, 0, 0x0000000000000001),
        (10, 1, 0x2839785844c81687),
        (11, 0, 0xeef0cea0c1791586),
        (11, 1, 0xdef3fd97bd3f6a45),
        (12, 0, 0x11f9ceed791ab033),
        (12, 1, 0xe1d26d47b13ac43d),
        (13, 0, 0xcc21fb71c1c47ecc),
        (13, 1, 0x0000000000000001),
        (14, 0, 0x0000000000000003),
        (14, 1, 0xf717d435ef728c44),
        (15, 0, 0x0000000000000001),
        (15, 1, 0x9b2eefefba78fbee),
        (16, 0, 0x9be56a45fab0830d),
        (16, 1, 0x0000000000000001),
    ]
}
