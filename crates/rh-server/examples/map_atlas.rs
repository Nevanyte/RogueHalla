//! Makes and reviews the saved natural maps (P-MAP-ATLAS-1).
//!
//! `cargo run --release -p rh-server --example map_atlas -- <command>`
//! * `candidates <first-seed> <count> <out-dir> [--threads N] [--pick N]`: judge and measure every seed
//!   (`review::judge`), draw the ones that are good enough or fail only in small things, make ranked contact sheets and suggest a spread of `--pick` (50). Run again with the same folder to
//!   go on: seeds already in `scores.csv` are skipped.
//! * `sheet <dir> <seed>... [--threads N]`: a large picture of each seed (`close/`) and contact sheets of the list.
//! * `save <candidates-dir> <dir> <seed>...`: write the saved-map folder from these seeds, numbered in the order given. A
//!   seed whose map differs from the one `candidates` pictured (its content hash) is refused. Each `<seed>.touch` in the
//!   folder is replayed; `--drop-touch <seed>` allows losing that seed's earlier touch-up. A map with anything
//!   wrong is refused; `--provisional` saves it all the same if it can be played.
//! * `touch <candidates-dir> <seed> <file>`: try a touch-up file (P-MAP-ATLAS-2) on a passing candidate: print the
//!   measures and checks before and after and the one-tile passages it makes, and draw `touched/<seed>.png`.
//! * `check [dir]`: open the folder against its manifest, replay its `.touch` files and list what is wrong with each map;
//!   generates nothing.
//! * `export <dir> <seed> <file.json>`: write a saved map as the `rh-map/2` file `balance_lab --map` reads.
use rh_server::map_pool::{
    atlas::{content_hash, Atlas},
    review::{self, Measures, Print},
    touch::{self, Change, TouchUp},
    NaturalMaker,
};
use rh_sim::{
    mapdata::{FeatureKind, MapExport, Zone},
    mapgen::acceptance::Report,
};
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use std::collections::{BTreeMap, BTreeSet};
use std::io::Write as _;
use std::path::{Path, PathBuf};
use std::sync::atomic::{AtomicUsize, Ordering};
use std::sync::Mutex;
use std::time::Instant;

/// The suggested pick's size.
const PICK: usize = 50;
/// Cells of a contact sheet, across and down.
const ACROSS: usize = 4;
const DOWN: usize = 4;
const MAPS_FOLDER: &str = "maps/natural";

const HEADER: &str = "seed,status,reason,ms,score,floor,fire,sentenced,plague,frost,holy,camp_spread,chest_spread,\
centre_spread,longest_border,rocks_fire,rocks_sentenced,rocks_plague,rocks_frost,rocks_holy,lake_tiles,lake_dry_gap,\
other_lakes,other_sizes,lake_size_ok,lake_line_ok,lake_gap_ok,lake_mouth_ok,lake_way_ok,lake_second_ok,lake_rule_met,\
lava_way,rock_way,border_share,dial_marks,\
content_hash";

// ---------------------------------------------------------------------------------------------------------------------
// Pictures: a palette canvas, a 3x5 font and a PNG writer (fixed-Huffman deflate with run and row matches).
// ---------------------------------------------------------------------------------------------------------------------

const PALETTE: [[u8; 3]; 24] = [
    [196, 180, 150], // 0 ground of no region
    [222, 140, 118], // 1 fire
    [164, 130, 196], // 2 sentenced
    [132, 186, 84],  // 3 plague
    [160, 196, 236], // 4 frost
    [238, 214, 122], // 5 holy
    [44, 40, 48],    // 6 rock
    [112, 100, 96],  // 7 low wall
    [255, 48, 0],    // 8 lava
    [122, 78, 36],   // 9 fence
    [24, 30, 90],    // 10 crevasse
    [255, 150, 30],  // 11 ember
    [70, 88, 30],    // 12 bog
    [60, 236, 255],  // 13 ice
    [255, 252, 214], // 14 light
    [0, 0, 0],       // 15
    [255, 255, 255], // 16
    [255, 220, 0],   // 17 chest
    [255, 0, 200],   // 18 spawn
    [200, 0, 0],     // 19 camp
    [30, 30, 34],    // 20 page
    [220, 220, 225], // 21 page text
    [0, 255, 0],     // 22 touched
    [0, 128, 112],   // 23 bush
];
const ROCK: u8 = 6;
const LOW: u8 = 7;
const BLACK: u8 = 15;
const WHITE: u8 = 16;
const CHEST: u8 = 17;
const SPAWN: u8 = 18;
const CAMP: u8 = 19;
const PAGE: u8 = 20;
const TEXT: u8 = 21;
/// Outlines a touch-up's changed tiles; no map, mark or page uses it.
const TOUCHED: u8 = 22;
const BUSH: u8 = 23;

/// 3x5 glyphs, one row per three bits, top row first.
fn glyph(c: char) -> u16 {
    match c {
        '0' => 0b111_101_101_101_111,
        '1' => 0b010_110_010_010_111,
        '2' => 0b111_001_111_100_111,
        '3' => 0b111_001_111_001_111,
        '4' => 0b101_101_111_001_001,
        '5' => 0b111_100_111_001_111,
        '6' => 0b111_100_111_101_111,
        '7' => 0b111_001_001_001_001,
        '8' => 0b111_101_111_101_111,
        '9' => 0b111_101_111_001_111,
        'A' => 0b010_101_111_101_101,
        'B' => 0b110_101_110_101_110,
        'C' => 0b011_100_100_100_011,
        'D' => 0b110_101_101_101_110,
        'E' => 0b111_100_110_100_111,
        'F' => 0b111_100_110_100_100,
        'G' => 0b011_100_101_101_011,
        'H' => 0b101_101_111_101_101,
        'I' => 0b111_010_010_010_111,
        'J' => 0b001_001_001_101_010,
        'K' => 0b101_101_110_101_101,
        'L' => 0b100_100_100_100_111,
        'M' => 0b101_111_111_101_101,
        'N' => 0b110_101_101_101_101,
        'O' => 0b010_101_101_101_010,
        'P' => 0b110_101_110_100_100,
        'Q' => 0b010_101_101_111_011,
        'R' => 0b110_101_110_101_101,
        'S' => 0b011_100_010_001_110,
        'T' => 0b111_010_010_010_010,
        'U' => 0b101_101_101_101_111,
        'V' => 0b101_101_101_101_010,
        'W' => 0b101_101_111_111_101,
        'X' => 0b101_101_010_101_101,
        'Y' => 0b101_101_010_010_010,
        'Z' => 0b111_001_010_100_111,
        '.' => 0b000_000_000_000_010,
        ':' => 0b000_010_000_010_000,
        '-' => 0b000_000_111_000_000,
        '#' => 0b101_111_101_111_101,
        '/' => 0b001_001_010_100_100,
        '%' => 0b101_001_010_100_101,
        ',' => 0b000_000_000_010_100,
        ';' => 0b000_010_000_010_100,
        '(' => 0b001_010_010_010_001,
        ')' => 0b100_010_010_010_100,
        '\'' | '`' => 0b010_010_000_000_000,
        '"' => 0b101_101_000_000_000,
        '!' => 0b010_010_010_000_010,
        '?' => 0b111_001_010_000_010,
        '+' => 0b000_010_111_010_000,
        '=' => 0b000_111_000_111_000,
        '_' => 0b000_000_000_000_111,
        '<' => 0b001_010_100_010_001,
        '>' => 0b100_010_001_010_100,
        _ => 0,
    }
}

struct Canvas {
    w: usize,
    h: usize,
    px: Vec<u8>,
}

impl Canvas {
    fn new(w: usize, h: usize) -> Self {
        Self {
            w,
            h,
            px: vec![PAGE; w * h],
        }
    }

    fn rect(&mut self, x: isize, y: isize, w: usize, h: usize, c: u8) {
        for yy in y.max(0)..(y + h as isize).min(self.h as isize) {
            for xx in x.max(0)..(x + w as isize).min(self.w as isize) {
                self.px[yy as usize * self.w + xx as usize] = c;
            }
        }
    }

    fn text(&mut self, x: usize, y: usize, s: &str, scale: usize, c: u8) {
        for (i, ch) in s.chars().enumerate() {
            let bits = glyph(ch.to_ascii_uppercase());
            for k in 0..15 {
                if bits & (1 << (14 - k)) != 0 {
                    let (gx, gy) = (x + (i * 4 + k % 3) * scale, y + k / 3 * scale);
                    self.rect(gx as isize, gy as isize, scale, scale, c);
                }
            }
        }
    }

    fn png(&self) -> Vec<u8> {
        let mut raw = Vec::with_capacity((self.w + 1) * self.h);
        for row in self.px.chunks(self.w) {
            raw.push(0); // no row filter
            raw.extend_from_slice(row);
        }
        let mut out = b"\x89PNG\r\n\x1a\n".to_vec();
        let mut head = Vec::new();
        head.extend_from_slice(&(self.w as u32).to_be_bytes());
        head.extend_from_slice(&(self.h as u32).to_be_bytes());
        head.extend_from_slice(&[8, 3, 0, 0, 0]); // 8-bit palette
        chunk(&mut out, b"IHDR", &head);
        chunk(&mut out, b"PLTE", PALETTE.as_flattened());
        chunk(&mut out, b"IDAT", &zlib(&raw, self.w + 1));
        chunk(&mut out, b"IEND", &[]);
        out
    }
}

fn chunk(out: &mut Vec<u8>, name: &[u8; 4], data: &[u8]) {
    out.extend_from_slice(&(data.len() as u32).to_be_bytes());
    let start = out.len();
    out.extend_from_slice(name);
    out.extend_from_slice(data);
    let mut crc = !0u32;
    for &b in &out[start..] {
        crc ^= u32::from(b);
        for _ in 0..8 {
            crc = (crc >> 1) ^ (0xedb8_8320 & (crc & 1).wrapping_neg());
        }
    }
    out.extend_from_slice(&(!crc).to_be_bytes());
}

#[derive(Default)]
struct Bits {
    out: Vec<u8>,
    held: u32,
    n: u32,
}

impl Bits {
    /// Lowest bit first.
    fn put(&mut self, value: u32, n: u32) {
        self.held |= value << self.n;
        self.n += n;
        while self.n >= 8 {
            self.out.push(self.held as u8);
            self.held >>= 8;
            self.n -= 8;
        }
    }

    /// A Huffman code goes in highest bit first.
    fn code(&mut self, code: u32, n: u32) {
        self.put(code.reverse_bits() >> (32 - n), n);
    }

    /// The fixed literal/length code.
    fn symbol(&mut self, s: u32) {
        match s {
            0..=143 => self.code(0x30 + s, 8),
            144..=255 => self.code(0x190 + s - 144, 9),
            256..=279 => self.code(s - 256, 7),
            _ => self.code(0xc0 + s - 280, 8),
        }
    }
}

fn zlib(raw: &[u8], row: usize) -> Vec<u8> {
    const LENGTHS: [(usize, u32); 29] = [
        (3, 0),
        (4, 0),
        (5, 0),
        (6, 0),
        (7, 0),
        (8, 0),
        (9, 0),
        (10, 0),
        (11, 1),
        (13, 1),
        (15, 1),
        (17, 1),
        (19, 2),
        (23, 2),
        (27, 2),
        (31, 2),
        (35, 3),
        (43, 3),
        (51, 3),
        (59, 3),
        (67, 4),
        (83, 4),
        (99, 4),
        (115, 4),
        (131, 5),
        (163, 5),
        (195, 5),
        (227, 5),
        (258, 0),
    ];
    let mut bits = Bits {
        out: vec![0x78, 0x01],
        ..Bits::default()
    };
    bits.put(0b011, 3); // the last block, fixed codes
    let mut i = 0;
    while i < raw.len() {
        let run = |d: usize| {
            if i < d {
                return 0;
            }
            (0..258.min(raw.len() - i))
                .take_while(|&k| raw[i + k] == raw[i + k - d])
                .count()
        };
        let (mut n, mut distance) = (run(1), 1);
        if run(row) > n && row <= 32_768 {
            (n, distance) = (run(row), row);
        }
        if n < 3 {
            bits.symbol(u32::from(raw[i]));
            i += 1;
            continue;
        }
        let code = LENGTHS
            .iter()
            .rposition(|&(base, _)| base <= n)
            .unwrap_or(0);
        let (base, extra) = LENGTHS[code];
        bits.symbol(257 + code as u32);
        bits.put((n - base) as u32, extra);
        // Distance codes: 0..=3 stand for 1..=4, then two codes per power of two.
        let d = distance - 1;
        let (code, extra, rest) = if d < 4 {
            (d, 0, 0)
        } else {
            let top = d.ilog2() as usize;
            let code = 2 * top + ((d >> (top - 1)) & 1);
            (code, top - 1, d & ((1 << (top - 1)) - 1))
        };
        bits.code(code as u32, 5);
        bits.put(rest as u32, extra as u32);
        i += n;
    }
    bits.symbol(256);
    bits.put(0, 7); // flush the last byte
    let (mut a, mut b) = (1u32, 0u32);
    for &v in raw {
        a = (a + u32::from(v)) % 65_521;
        b = (b + a) % 65_521;
    }
    let mut out = bits.out;
    out.extend_from_slice(&((b << 16) | a).to_be_bytes());
    out
}

// ---------------------------------------------------------------------------------------------------------------------
// A map's card: what its pictures and the pick need, kept per passing candidate.
// ---------------------------------------------------------------------------------------------------------------------

#[derive(Clone, Copy, Serialize, Deserialize)]
enum Mark {
    Camp,
    Chest,
    Spawn,
    Landmark(u8),
}

#[derive(Serialize, Deserialize)]
struct Card {
    seed: u32,
    score: f64,
    accepted: bool,
    lines: Vec<String>,
    width: usize,
    /// Run-length coded palette index per tile.
    cells: Vec<(u8, u16)>,
    marks: Vec<(Mark, i32, i32)>,
    coliseum: (i32, i32, u32, u32),
    print: Print,
}

fn card(
    seed: u32,
    map: &MapExport,
    m: &Measures,
    (score, accepted): (f64, bool),
    hash: &str,
) -> Card {
    let d = &map.map;
    let mut cells: Vec<(u8, u16)> = Vec::new();
    for i in 0..d.tiles.len() {
        let region = d.region_grid[i].min(5);
        // Terrain codes: none, lava, fence, crevasse, ember, bog, ice, light.
        let terrain = d.terrain[i];
        // The coliseum is its own ground, not the region the grid gives it.
        let (x, y) = ((i % d.w as usize) as i32, (i / d.w as usize) as i32);
        let r = d.coliseum.rect;
        let inside = (r.x..r.x + r.w as i32).contains(&x) && (r.y..r.y + r.h as i32).contains(&y);
        let region = if inside { 0 } else { region };
        let bush = usize::from(d.feature_grid[i])
            .checked_sub(1)
            .is_some_and(|k| d.features[k].kind == FeatureKind::Bush);
        let class = match (d.tiles[i], terrain) {
            _ if bush => BUSH,
            (_, 1..=7) => 7 + terrain,
            (0, _) => region,
            (1, _) => ROCK,
            _ => LOW,
        };
        match cells.last_mut() {
            Some((c, n)) if *c == class && *n < u16::MAX => *n += 1,
            _ => cells.push((class, 1)),
        }
    }
    let tile = |x: f64, y: f64| ((x / 32.0) as i32, (y / 32.0) as i32);
    let mut marks = Vec::new();
    for p in &d.crate_spots {
        let (x, y) = tile(p.x, p.y);
        marks.push((Mark::Chest, x, y));
    }
    for c in &d.camps {
        let (x, y) = tile(c.x, c.y);
        marks.push((Mark::Camp, x, y));
    }
    for s in &d.spawn_pool {
        let (x, y) = tile(s.x, s.y);
        marks.push((Mark::Spawn, x, y));
    }
    for a in &d.anchors {
        marks.push((Mark::Landmark(a.zone.code()), a.centre.x, a.centre.y));
    }
    let rocks: Vec<String> = m.rock_formations.iter().map(u32::to_string).collect();
    let lake = &m.lake;
    let lines = vec![
        format!("SEED {seed} {} SCORE {score:.3}", &hash[..8]),
        format!(
            "SPREAD CAMP {:.0} CHEST {:.0} MID {:.0}",
            m.camp_walk_spread, m.chest_walk_spread, m.centre_walk_spread
        ),
        format!(
            "BORDER {} ROCK {} FLR {:.0}%",
            m.longest_border,
            rocks.join("/"),
            m.floor_share * 100.0
        ),
        format!(
            "LAKE {} {} GAP {} OTHER {} L{} W{}",
            if lake.rule_met { "OK" } else { "NO" },
            lake.tiles,
            lake.dry_gap.map_or("-".into(), |g| g.to_string()),
            sizes(&lake.other_sizes),
            yes(lake.line_ok),
            yes(lake.way_ok)
        ),
    ];
    let r = d.coliseum.rect;
    Card {
        seed,
        score,
        accepted,
        lines,
        width: d.w as usize,
        cells,
        marks,
        coliseum: (r.x, r.y, r.w, r.h),
        print: Print::of(map),
    }
}

fn yes(ok: bool) -> char {
    if ok {
        'Y'
    } else {
        'N'
    }
}

fn sizes(sizes: &[usize]) -> String {
    if sizes.is_empty() {
        return "-".into();
    }
    let shown: Vec<String> = sizes.iter().take(5).map(usize::to_string).collect();
    shown.join("/")
}

fn draw_map(c: &mut Canvas, card: &Card, left: usize, top: usize, s: usize) {
    let mut i = 0;
    for &(class, n) in &card.cells {
        for _ in 0..n {
            let (x, y) = (left + i % card.width * s, top + i / card.width * s);
            c.rect(x as isize, y as isize, s, s, class);
            i += 1;
        }
    }
    let s = s as isize;
    let at = |x: i32, y: i32| {
        (
            left as isize + x as isize * s + s / 2,
            top as isize + y as isize * s + s / 2,
        )
    };
    let (cx, cy, cw, ch) = card.coliseum;
    let (x, y) = (
        left as isize + cx as isize * s,
        top as isize + cy as isize * s,
    );
    let (w, h) = (cw as usize * s as usize, ch as usize * s as usize);
    for (x, y, w, h) in [
        (x, y, w, 2),
        (x, y + h as isize - 2, w, 2),
        (x, y, 2, h),
        (x + w as isize - 2, y, 2, h),
    ] {
        c.rect(x, y, w, h, BLACK);
    }
    // A square of side `side` round a point, edged.
    let square = |c: &mut Canvas, (x, y): (isize, isize), side: isize, fill: u8, edge: u8| {
        let h = side / 2;
        c.rect(
            x - h - 1,
            y - h - 1,
            (side + 2) as usize,
            (side + 2) as usize,
            edge,
        );
        c.rect(x - h, y - h, side as usize, side as usize, fill);
    };
    for &(mark, x, y) in &card.marks {
        let p = at(x, y);
        match mark {
            // Chests: small yellow squares. Camps: red discs ringed white. Spawns: magenta diamonds.
            Mark::Chest => square(c, p, 2 * s, CHEST, BLACK),
            Mark::Camp => {
                for (r, colour) in [(2 * s + 1, BLACK), (2 * s, WHITE), (s + s / 2, CAMP)] {
                    for dy in -r..=r {
                        for dx in -r..=r {
                            if dx * dx + dy * dy <= r * r {
                                c.rect(p.0 + dx, p.1 + dy, 1, 1, colour);
                            }
                        }
                    }
                }
            }
            Mark::Spawn => {
                for (r, colour) in [(2 * s + 2, WHITE), (2 * s, SPAWN)] {
                    for dy in -r..=r {
                        let w = r - dy.abs();
                        c.rect(p.0 - w, p.1 + dy, (2 * w + 1) as usize, 1, colour);
                    }
                }
            }
            Mark::Landmark(_) => {}
        }
    }
    // Landmarks last, over everything: a black plate with the zone's letter.
    for &(mark, x, y) in &card.marks {
        if let Mark::Landmark(zone) = mark {
            let p = at(x, y);
            let glyph = (s as usize).max(2);
            square(c, p, 7 * glyph as isize, BLACK, WHITE);
            let letter = ["F", "S", "P", "I", "H"][usize::from(zone.clamp(1, 5)) - 1];
            let (tx, ty) = (p.0 - 3 * glyph as isize / 2, p.1 - 5 * glyph as isize / 2);
            c.text(tx.max(0) as usize, ty.max(0) as usize, letter, glyph, WHITE);
        }
    }
}

/// Two rows naming every colour and mark, 48 pixels tall.
fn legend(c: &mut Canvas, left: usize, top: usize) {
    let rows: [&[(u8, &str)]; 2] = [
        &[
            (1, "FIRE"),
            (2, "SENTENCED"),
            (3, "PLAGUE"),
            (4, "FROST"),
            (5, "HOLY"),
            (ROCK, "ROCK"),
            (LOW, "LOW"),
            (8, "LAVA"),
            (12, "BOG"),
            (13, "ICE"),
            (BUSH, "BUSH"),
        ],
        &[
            (9, "FENCE"),
            (10, "CREVASSE"),
            (11, "EMBER"),
            (14, "LIGHT"),
            (CAMP, "CAMP"),
            (CHEST, "CHEST"),
            (SPAWN, "SPAWN"),
            (BLACK, "F S P I H LANDMARK"),
        ],
    ];
    for (r, row) in rows.iter().enumerate() {
        let mut x = left;
        for &(colour, name) in *row {
            let y = top + r * 24;
            c.rect(x as isize, y as isize, 16, 16, WHITE);
            c.rect(x as isize + 1, y as isize + 1, 14, 14, colour);
            c.text(x + 22, y + 3, name, 2, TEXT);
            x += 40 + name.len() * 8;
        }
    }
}

const LEGEND: usize = 52;
const GAP: usize = 12;

fn caption(c: &mut Canvas, lines: &[String], left: usize, top: usize, scale: usize) {
    for (i, line) in lines.iter().enumerate() {
        c.text(left, top + i * 7 * scale, line, scale, TEXT);
    }
}

fn sheet_png(cards: &[&Card], first: usize) -> Vec<u8> {
    let (side, text) = (320, 4 * 14 + 4);
    let rows = cards.len().div_ceil(ACROSS).max(1);
    let mut c = Canvas::new(
        GAP + ACROSS * (side + GAP),
        LEGEND + GAP + rows * (side + text + GAP),
    );
    legend(&mut c, GAP, GAP);
    for (i, card) in cards.iter().enumerate() {
        let left = GAP + i % ACROSS * (side + GAP);
        let top = LEGEND + GAP + i / ACROSS * (side + text + GAP);
        draw_map(&mut c, card, left, top, side / card.width.max(1));
        let mut lines = card.lines.clone();
        lines[0] = format!("#{}  {}", first + i, lines[0]);
        caption(&mut c, &lines, left, top + side + 4, 2);
    }
    c.png()
}

fn close_png(card: &Card) -> Vec<u8> {
    let side = 960;
    let text = 4 * 21 + 8;
    let mut c = Canvas::new(side + 2 * GAP, LEGEND + side + text + 2 * GAP);
    legend(&mut c, GAP, GAP);
    draw_map(&mut c, card, GAP, LEGEND + GAP, side / card.width.max(1));
    caption(&mut c, &card.lines, GAP, LEGEND + GAP + side + 8, 3);
    c.png()
}

fn write(path: &Path, bytes: &[u8]) -> Result<(), String> {
    std::fs::write(path, bytes).map_err(|e| format!("{}: {e}", path.display()))
}

fn folder(path: &Path) -> Result<(), String> {
    std::fs::create_dir_all(path).map_err(|e| format!("{}: {e}", path.display()))
}

/// `<name>-NN.png`, replacing the set an earlier run left.
fn sheets(dir: &Path, name: &str, cards: &[&Card]) -> Result<usize, String> {
    let old = std::fs::read_dir(dir).map_err(|e| e.to_string())?;
    for path in old.filter_map(|e| Some(e.ok()?.path())) {
        let file = path.file_name().and_then(|n| n.to_str()).unwrap_or("");
        if file.starts_with(&format!("{name}-")) && file.ends_with(".png") {
            std::fs::remove_file(&path).map_err(|e| e.to_string())?;
        }
    }
    let per = ACROSS * DOWN;
    for (i, page) in cards.chunks(per).enumerate() {
        let path = dir.join(format!("{name}-{:02}.png", i + 1));
        write(&path, &sheet_png(page, i * per + 1))?;
    }
    Ok(cards.len().div_ceil(per))
}

// ---------------------------------------------------------------------------------------------------------------------
// A touch-up's picture: before and after, each changed spot outlined and numbered by its line, then each line close up.
// ---------------------------------------------------------------------------------------------------------------------

/// Pixels a tile in the two whole maps and in the close-ups; tiles across a close-up.
const WHOLE: usize = 6;
const CLOSE: usize = 14;
const WINDOW: usize = 22;

/// One change line's outlined tiles.
struct Spot {
    line: usize,
    tiles: BTreeSet<usize>,
}

/// The tiles in groups that lie within 3 of one another, each with its own number on the picture.
fn clusters(tiles: &BTreeSet<usize>, w: usize) -> Vec<Vec<usize>> {
    let near = |a: usize, b: usize| (a % w).abs_diff(b % w) <= 3 && (a / w).abs_diff(b / w) <= 3;
    let mut groups: Vec<Vec<usize>> = Vec::new();
    for &i in tiles {
        let mut joined = vec![i];
        groups.retain_mut(|g| {
            let touches = g.iter().any(|&j| near(i, j));
            if touches {
                joined.append(g);
            }
            !touches
        });
        groups.push(joined);
    }
    groups
}

/// Outlines outside each spot's tiles, so the change itself stays visible, with the line's number beside it.
fn outline(c: &mut Canvas, spots: &[Spot], w: usize, s: usize) {
    let thick = (s / 3).max(2);
    let step = s as isize;
    for spot in spots {
        for &i in &spot.tiles {
            let (x, y) = ((i % w) as isize * step, (i / w) as isize * step);
            let t = thick as isize;
            let has = |dx: isize, dy: isize| {
                let (nx, ny) = ((i % w) as isize + dx, (i / w) as isize + dy);
                nx >= 0
                    && (nx as usize) < w
                    && spot.tiles.contains(&(ny as usize * w + nx as usize))
            };
            for (dx, dy, rx, ry, rw, rh) in [
                (0, -1, x, y - t, s, thick),
                (0, 1, x, y + step, s, thick),
                (-1, 0, x - t, y, thick, s),
                (1, 0, x + step, y, thick, s),
            ] {
                if !has(dx, dy) {
                    c.rect(rx, ry, rw, rh, TOUCHED);
                }
            }
        }
        let label = spot.line.to_string();
        let scale = if s > WHOLE { 3 } else { 2 };
        for group in clusters(&spot.tiles, w) {
            let right = group.iter().map(|i| i % w).max().unwrap_or(0);
            let top = group.iter().map(|i| i / w).min().unwrap_or(0);
            let (tw, th) = (label.len() * 4 * scale + scale, 7 * scale);
            let x = ((right + 1) * s + thick + 1).min((w * s).saturating_sub(tw));
            let y = (top * s).saturating_sub(th + thick);
            c.rect(x as isize, y as isize, tw, th, BLACK);
            c.text(x + scale, y + scale, &label, scale, TOUCHED);
        }
    }
}

/// The map alone at `s` pixels a tile, spots outlined.
fn outlined(card: &Card, spots: &[Spot], s: usize) -> Canvas {
    let side = card.width * s;
    let mut c = Canvas::new(side, side);
    draw_map(&mut c, card, 0, 0, s);
    outline(&mut c, spots, card.width, s);
    c
}

/// Copy the `w` by `h` part of `from` at (`x`, `y`) to (`left`, `top`).
fn blit(
    c: &mut Canvas,
    from: &Canvas,
    (x, y): (usize, usize),
    (w, h): (usize, usize),
    at: (usize, usize),
) {
    for row in 0..h.min(from.h.saturating_sub(y)) {
        for column in 0..w.min(from.w.saturating_sub(x)) {
            let colour = from.px[(y + row) * from.w + x + column];
            c.rect(
                (at.0 + column) as isize,
                (at.1 + row) as isize,
                1,
                1,
                colour,
            );
        }
    }
}

/// `text` cut at spaces into lines of at most `most` characters.
fn wrap(text: &str, most: usize) -> Vec<String> {
    let mut out: Vec<String> = Vec::new();
    for word in text.split_whitespace() {
        match out.last_mut() {
            Some(line) if line.len() + 1 + word.len() <= most => {
                line.push(' ');
                line.push_str(word);
            }
            _ => out.push(word.chars().take(most).collect()),
        }
    }
    out
}

/// The window of `WINDOW` tiles round a spot's middle, as its top-left tile.
fn window(tiles: &BTreeSet<usize>, w: usize) -> (usize, usize) {
    // A list may name places far apart: the close-up shows the first group of them.
    let first = clusters(tiles, w)
        .into_iter()
        .min_by_key(|g| g.iter().min().copied());
    let group = first.unwrap_or_default();
    let mid = |f: fn(usize, usize) -> usize| {
        let values = group.iter().map(|&i| f(i, w));
        (values.clone().min().unwrap_or(0) + values.max().unwrap_or(0)) / 2
    };
    let corner = |v: usize| v.saturating_sub(WINDOW / 2).min(w.saturating_sub(WINDOW));
    (corner(mid(|i, w| i % w)), corner(mid(|i, w| i / w)))
}

/// Everything the touch-up's picture says.
struct Sheet<'a> {
    before: &'a Card,
    after: &'a Card,
    spots: Vec<Spot>,
    head: Vec<String>,
    changes: &'a [Change],
}

fn touch_png(sheet: &Sheet) -> Vec<u8> {
    let side = sheet.before.width * WHOLE;
    let wide = 2 * side + 3 * GAP;
    let chars = (wide - 2 * GAP) / 8;
    let head: Vec<String> = sheet.head.iter().flat_map(|l| wrap(l, chars)).collect();
    let line = 14;
    let part = WINDOW * CLOSE;
    let cell = (2 * part + GAP, part + 4 * line + GAP);
    let across = (wide / (cell.0 + GAP)).max(1);
    let rows = sheet.changes.len().div_ceil(across);
    let panels = LEGEND + GAP + head.len() * line + GAP;
    let under = panels + line + side + 4 * line + 2 * GAP;
    let mut c = Canvas::new(wide, under + rows * cell.1 + GAP);
    legend(&mut c, GAP, GAP);
    caption(&mut c, &head, GAP, LEGEND + GAP, 2);
    for (k, (name, card)) in [("BEFORE", sheet.before), ("AFTER", sheet.after)]
        .into_iter()
        .enumerate()
    {
        let left = GAP + k * (side + GAP);
        c.text(left, panels, name, 2, TEXT);
        let map = outlined(card, &sheet.spots, WHOLE);
        blit(&mut c, &map, (0, 0), (side, side), (left, panels + line));
        caption(&mut c, &card.lines, left, panels + line + side + 6, 2);
    }
    let maps = [sheet.before, sheet.after].map(|card| outlined(card, &sheet.spots, CLOSE));
    for (k, change) in sheet.changes.iter().enumerate() {
        let left = GAP + k % across * (cell.0 + GAP);
        let top = under + k / across * cell.1;
        let spot = sheet.spots.iter().find(|s| s.line == change.line);
        let mut text = wrap(
            &format!("LINE {}: {} : {}", change.line, change.text, change.reason),
            cell.0 / 8,
        );
        text.truncate(3);
        if spot.is_none() {
            text.push("NOT APPLIED".into());
        }
        caption(&mut c, &text, left, top, 2);
        let Some(spot) = spot else { continue };
        let (x, y) = window(&spot.tiles, sheet.before.width);
        for (i, map) in maps.iter().enumerate() {
            let at = (left + i * (part + GAP), top + 4 * line);
            blit(&mut c, map, (x * CLOSE, y * CLOSE), (part, part), at);
        }
    }
    c.png()
}

/// The measures and the check result of one map, as text; the card for its picture.
fn judged_touch(seed: u32, name: &str, map: &MapExport) -> Result<(Card, Vec<String>), String> {
    let measures = review::measure(map)?;
    let hash = content_hash(map)?;
    let report = review::judge(map);
    let card = card(
        seed,
        map,
        &measures,
        (review::score(&measures), report.accepted()),
        &hash,
    );
    let result = if report.accepted() {
        format!("{name}: NOTHING IS WRONG")
    } else {
        format!("{name}: {}", review::reasons(&report))
    };
    println!("{result}");
    for line in &card.lines {
        println!("  {line}");
    }
    println!("  {:?}", measures.lake);
    Ok((card, vec![result]))
}

fn touch_up(candidates: &Path, seed: u32, file: &Path) -> Result<(), String> {
    let seen = reviewed(candidates)?.remove(&seed).ok_or_else(|| {
        format!(
            "seed {seed}: not a passing candidate in {}",
            candidates.display()
        )
    })?;
    let map = NaturalMaker
        .export(seed)?
        .ok_or_else(|| format!("seed {seed}: no attempt certified"))?;
    let now = content_hash(&map)?;
    if now != seen {
        return Err(format!(
            "seed {seed}: the generator now makes {now}, the reviewed map is {seen}; review it again"
        ));
    }
    let text = std::fs::read_to_string(file).map_err(|e| format!("{}: {e}", file.display()))?;
    let up = TouchUp::parse(&text).map_err(|e| format!("{}: {e}", file.display()))?;
    let draft = up
        .draft(&map)
        .map_err(|e| format!("{}: {e}", file.display()))?;
    let result = up.apply(&map);

    let (before, mut head) = judged_touch(seed, "BEFORE", &map)?;
    let (after, then) = judged_touch(seed, "AFTER", &draft.map)?;
    head.extend(then);
    let verdict = match &result {
        Ok(_) => format!(
            "SEED {seed} TOUCH-UP ACCEPTED, {} CHANGE LINES",
            up.changes()
        ),
        Err(e) => format!("SEED {seed} TOUCH-UP REFUSED: {e}"),
    };
    println!("{verdict}");
    head.insert(0, verdict);
    let passages: Vec<String> = touch::new_narrow_passages(&map.map, &draft.map.map)
        .into_iter()
        .map(|(x, y, runs)| format!("{x},{y} {runs}"))
        .collect();
    let passages = if passages.is_empty() {
        "NEW ONE-TILE PASSAGES: NONE".to_owned()
    } else {
        format!("NEW ONE-TILE PASSAGES: {}", passages.join("; "))
    };
    println!("{passages}");
    head.push(passages);

    let w = map.map.w as usize;
    let spots = up
        .lines()
        .iter()
        .enumerate()
        .take(draft.spots.len() + usize::from(draft.error.is_some()))
        .map(|(k, change)| Spot {
            line: change.line,
            // A refused line changed nothing: show the places it names.
            tiles: draft.spots.get(k).cloned().unwrap_or_else(|| {
                change
                    .places()
                    .into_iter()
                    .filter(|&(x, y)| x >= 0 && y >= 0 && (x as usize) < w && y < map.map.h as i32)
                    .map(|(x, y)| y as usize * w + x as usize)
                    .collect()
            }),
        })
        .collect();
    let out = candidates.join("touched");
    folder(&out)?;
    let path = out.join(format!("{seed}.png"));
    let sheet = Sheet {
        before: &before,
        after: &after,
        spots,
        head,
        changes: up.lines(),
    };
    write(&path, &touch_png(&sheet))?;
    println!("picture: {}", path.display());
    result.map(|_| ())
}

// ---------------------------------------------------------------------------------------------------------------------
// Judging one seed.
// ---------------------------------------------------------------------------------------------------------------------

struct Judged {
    /// The `scores.csv` row, without its newline.
    row: String,
    /// The card when the map was generated and measured, with whether it passed.
    card: Option<(Card, bool)>,
}

fn row(
    seed: u32,
    (status, reason): (&str, &str),
    ms: u128,
    measured: Option<(&Measures, f64, &str, &Report)>,
) -> String {
    let mut out = format!("{seed},{status},{reason},{ms}");
    match measured {
        Some((m, score, hash, report)) => {
            out += &format!(",{score:.4},{:.4}", m.floor_share);
            for share in m.region_share {
                out += &format!(",{share:.4}");
            }
            out += &format!(
                ",{:.0},{:.0},{:.0},{}",
                m.camp_walk_spread, m.chest_walk_spread, m.centre_walk_spread, m.longest_border
            );
            for rocks in m.rock_formations {
                out += &format!(",{rocks}");
            }
            let lake = &m.lake;
            out += &format!(
                ",{},{},{},{}",
                lake.tiles,
                lake.dry_gap.map_or(String::new(), |g| g.to_string()),
                lake.other_sizes.len(),
                sizes(&lake.other_sizes),
            );
            for ok in [
                lake.size_ok,
                lake.line_ok,
                lake.gap_ok,
                lake.mouth_ok,
                lake.way_ok,
                lake.second_ok,
                lake.rule_met,
            ] {
                out += if ok { ",yes" } else { ",no" };
            }
            let marks: Vec<String> = report
                .dials
                .iter()
                .map(|d| format!("{}:{}/{}", d.zone.as_str(), d.tile.x, d.tile.y))
                .collect();
            out += &format!(
                ",{},{},{:.1},{},{hash}",
                report.lava_way.map_or("-".into(), |n| n.to_string()),
                report.rock_way.map_or("-".into(), |n| n.to_string()),
                report.borders.share(),
                marks.join(" ")
            );
        }
        None => out += &",".repeat(HEADER.split(',').count() - 4),
    }
    out
}

/// Every measure, and the shared answer whether the map is good enough (`review::judge`).
fn judge(seed: u32) -> Judged {
    let start = Instant::now();
    let work = || -> Result<(MapExport, Measures, Report, String), String> {
        let map = NaturalMaker.export(seed)?.ok_or("no attempt certified")?;
        let measures = review::measure(&map)?;
        let report = review::judge(&map);
        let hash = content_hash(&map)?;
        Ok((map, measures, report, hash))
    };
    let done = std::panic::catch_unwind(std::panic::AssertUnwindSafe(work))
        .unwrap_or_else(|_| Err("the generator panicked".into()));
    let ms = start.elapsed().as_millis();
    match done {
        Ok((map, m, report, hash)) => {
            let score = review::score(&m);
            let verdict = (review::verdict(&report), &*review::reasons(&report));
            Judged {
                row: row(seed, verdict, ms, Some((&m, score, &hash, &report))),
                card: Some((
                    card(seed, &map, &m, (score, report.accepted()), &hash),
                    report.accepted() || report.touchable(),
                )),
            }
        }
        Err(e) => Judged {
            row: row(seed, ("rejected", &e.replace([',', '\n'], ";")), ms, None),
            card: None,
        },
    }
}

/// `work` on every item, `threads` at a time.
fn parallel<T: Sync>(items: &[T], threads: usize, work: impl Fn(&T) + Sync) {
    let next = AtomicUsize::new(0);
    std::thread::scope(|scope| {
        for _ in 0..threads.min(items.len()) {
            scope.spawn(|| {
                while let Some(item) = items.get(next.fetch_add(1, Ordering::Relaxed)) {
                    work(item);
                }
            });
        }
    });
}

// ---------------------------------------------------------------------------------------------------------------------
// Commands.
// ---------------------------------------------------------------------------------------------------------------------

fn git(args: &[&str]) -> Result<String, String> {
    let out = std::process::Command::new("git")
        .arg("-C")
        .arg(env!("CARGO_MANIFEST_DIR"))
        .args(args)
        .output()
        .map_err(|e| format!("git: {e}"))?;
    if !out.status.success() {
        return Err(String::from_utf8_lossy(&out.stderr).into_owned());
    }
    Ok(String::from_utf8_lossy(&out.stdout).trim().to_owned())
}

/// The commit of the generator, `-dirty` if the tree is (the saved maps themselves aside).
fn commit() -> Result<String, String> {
    let head = git(&["rev-parse", "--short", "HEAD"])?;
    let changed = git(&[
        "status",
        "--porcelain",
        "--",
        ":/",
        ":(top,exclude)crates/rh-server/maps",
    ])?;
    Ok(if changed.is_empty() {
        head
    } else {
        format!("{head}-dirty")
    })
}

/// What decides a candidate's map and measures: the committed trees of the sim, the server's code and the dressing,
/// plus any uncommitted change under them, as one hash. Commits elsewhere leave it alone.
fn generator() -> Result<String, String> {
    const SOURCES: [&str; 3] = [
        "crates/rh-sim",
        "crates/rh-server/src",
        "crates/rh-mapdress",
    ];
    let top = git(&["rev-parse", "--show-toplevel"])?;
    let mut hash = Sha256::new();
    let specs = SOURCES.map(|s| format!(":(top){s}"));
    let paths: Vec<&str> = specs.iter().map(String::as_str).collect();
    for source in SOURCES {
        hash.update(git(&["rev-parse", &format!("HEAD:{source}")])?);
    }
    let diff = [
        &["diff", "HEAD", "--binary", "--no-ext-diff", "--"][..],
        &paths,
    ]
    .concat();
    hash.update(git(&diff)?);
    let list = [
        "ls-files",
        "--others",
        "--exclude-standard",
        "--full-name",
        "--",
    ];
    for file in git(&[&list[..], &paths].concat())?.lines() {
        let bytes =
            std::fs::read(Path::new(&top).join(file)).map_err(|e| format!("{file}: {e}"))?;
        hash.update(file);
        hash.update((bytes.len() as u64).to_le_bytes());
        hash.update(bytes);
    }
    Ok(hash.finalize().iter().map(|b| format!("{b:02x}")).collect())
}

fn card_path(out: &Path, seed: u32) -> PathBuf {
    out.join("cards").join(format!("{seed}.json"))
}

fn read_card(path: &Path) -> Option<Card> {
    serde_json::from_slice(&std::fs::read(path).ok()?).ok()
}

/// The whole rows an earlier run left, by seed. A row cut short, or a passing one without its card, is done again.
fn earlier_rows(out: &Path) -> BTreeMap<u32, String> {
    let text = std::fs::read_to_string(out.join("scores.csv")).unwrap_or_default();
    let columns = HEADER.split(',').count();
    text.split_inclusive('\n')
        .filter_map(|line| line.strip_suffix('\n'))
        .filter_map(|line| {
            let fields: Vec<&str> = line.split(',').collect();
            let seed: u32 = fields.first()?.parse().ok()?;
            let whole = fields.len() == columns
                && (fields[1] == "rejected"
                    || matches!(fields[1], "ok" | "touch")
                        && read_card(&card_path(out, seed)).is_some());
            whole.then(|| (seed, line.to_owned()))
        })
        .collect()
}

fn table<'a>(rows: impl Iterator<Item = &'a String>) -> String {
    let mut text = format!("{HEADER}\n");
    for row in rows {
        text += row;
        text.push('\n');
    }
    text
}

fn candidates(
    first: u32,
    count: u32,
    out: &Path,
    threads: usize,
    want: usize,
) -> Result<(), String> {
    folder(&out.join("cards"))?;
    folder(&out.join("pictures"))?;
    let now = generator()?;
    let marker = out.join("generator.txt");
    match std::fs::read_to_string(&marker) {
        Ok(before) if before.trim() != now => {
            return Err(format!(
                "{} was made by generator {}, this is {now}: use a new folder",
                out.display(),
                before.trim()
            ));
        }
        Ok(_) => {}
        Err(_) => write(&marker, format!("{now}\n").as_bytes())?,
    }
    let mut rows = earlier_rows(out);
    let todo: Vec<u32> = (first..first.saturating_add(count))
        .filter(|seed| !rows.contains_key(seed))
        .collect();
    println!(
        "{} seeds to do on {threads} threads ({} already in {})",
        todo.len(),
        count as usize - todo.len(),
        out.display()
    );
    let path = out.join("scores.csv");
    write(&path, table(rows.values()).as_bytes())?;
    let file = std::fs::OpenOptions::new()
        .append(true)
        .open(&path)
        .map_err(|e| e.to_string())?;
    let start = Instant::now();
    // The table, the rows of this run, how many passed, the last progress line and the first write failure.
    let shared = Mutex::new((file, Vec::new(), 0usize, Instant::now(), None::<String>));
    parallel(&todo, threads, |&seed| {
        let judged = judge(seed);
        let passed = judged.card.as_ref().is_some_and(|c| c.1);
        // The card and picture first: a row in the table means they are there.
        let saved = match &judged.card {
            Some((card, true)) => serde_json::to_vec(card)
                .map_err(|e| e.to_string())
                .and_then(|json| write(&card_path(out, seed), &json))
                .and_then(|()| {
                    let mut c = Canvas::new(480, 480);
                    draw_map(&mut c, card, 0, 0, 480 / card.width.max(1));
                    write(&out.join(format!("pictures/{seed}.png")), &c.png())
                }),
            _ => Ok(()),
        };
        let mut s = shared.lock().unwrap_or_else(|p| p.into_inner());
        let saved = saved
            .and_then(|()| writeln!(s.0, "{}", judged.row).map_err(|e| format!("scores.csv: {e}")));
        if let Err(e) = saved {
            eprintln!("seed {seed}: {e}");
            s.4.get_or_insert(e);
        }
        s.1.push((seed, judged.row));
        s.2 += usize::from(passed);
        let done = s.1.len();
        if done == todo.len() || done == threads || s.3.elapsed().as_secs() >= 15 {
            s.3 = Instant::now();
            let spent = start.elapsed().as_secs_f64();
            let left = spent / done as f64 * (todo.len() - done) as f64;
            println!(
                "{done}/{} done, {} passed, {:.2} s a seed overall, about {:.0} min left",
                todo.len(),
                s.2,
                spent / done as f64,
                left / 60.0
            );
        }
    });
    let (_, new, _, _, failed) = shared.into_inner().unwrap_or_else(|p| p.into_inner());
    if let Some(e) = failed {
        return Err(e);
    }
    let ran = new.len();
    let cpu: u64 = new
        .iter()
        .filter_map(|(_, row)| row.split(',').nth(3)?.parse::<u64>().ok())
        .sum();
    rows.extend(new);
    write(&path, table(rows.values()).as_bytes())?;
    if ran > 0 {
        println!(
            "{ran} seeds in {:.1} s ({:.2} s of one thread each)",
            start.elapsed().as_secs_f64(),
            cpu as f64 / 1000.0 / ran as f64
        );
    }
    rank(out, &rows, want)
}

/// Sheets of every passing map, the lake rule's first and then by score, and the suggested pick.
fn rank(out: &Path, rows: &BTreeMap<u32, String>, want: usize) -> Result<(), String> {
    let mut cards: Vec<Card> = rows
        .iter()
        .filter(|(_, row)| matches!(row.split(',').nth(1), Some("ok" | "touch")))
        .filter_map(|(&seed, _)| read_card(&card_path(out, seed)))
        .collect();
    cards.sort_by(|a, b| {
        b.accepted
            .cmp(&a.accepted)
            .then(b.score.total_cmp(&a.score))
            .then(a.seed.cmp(&b.seed))
    });
    let all: Vec<&Card> = cards.iter().collect();
    let pages = sheets(out, "sheet", &all)?;
    let met = cards.iter().filter(|c| c.accepted).count();
    println!(
        "{met} of {} seeds are good enough, {} more fail only in small things; {pages} sheets (sheet-NN.png, the good ones \
         first, then by score)",
        rows.len(),
        cards.len() - met
    );
    let pool = &all[..met];
    let scores: Vec<f64> = pool.iter().map(|c| c.score).collect();
    let picked = review::pick_spread(&scores, |i, j| pool[i].print.likeness(&pool[j].print), want);
    let chosen: Vec<&Card> = picked.iter().map(|&i| pool[i]).collect();
    sheets(out, "suggested", &chosen)?;
    let seeds: Vec<String> = chosen.iter().map(|c| c.seed.to_string()).collect();
    write(
        &out.join("suggested.txt"),
        format!("{}\n", seeds.join(" ")).as_bytes(),
    )?;
    println!(
        "suggested {} of {want} (good enough, spread apart; suggested-NN.png): {}",
        seeds.len(),
        seeds.join(" ")
    );
    Ok(())
}

fn close_look(dir: &Path, seeds: &[u32], threads: usize) -> Result<(), String> {
    folder(&dir.join("close"))?;
    let cards = Mutex::new(BTreeMap::new());
    let failures = Mutex::new(Vec::new());
    let list: Vec<(usize, u32)> = seeds.iter().copied().enumerate().collect();
    parallel(&list, threads, |&(i, seed)| {
        let judged = judge(seed);
        let fail = |e: String| {
            failures
                .lock()
                .unwrap_or_else(|p| p.into_inner())
                .push(format!("seed {seed}: {e}"));
        };
        let Some((mut card, passed)) = judged.card else {
            return fail(judged.row);
        };
        if !passed {
            let reason = judged.row.split(',').nth(2).unwrap_or("").to_owned();
            card.lines[0] += &format!("  REJECTED: {reason}");
        }
        if let Err(e) = write(&dir.join(format!("close/{seed}.png")), &close_png(&card)) {
            return fail(e);
        }
        println!("{}", card.lines.join(" | "));
        cards
            .lock()
            .unwrap_or_else(|p| p.into_inner())
            .insert(i, card);
    });
    let cards = cards.into_inner().unwrap_or_else(|p| p.into_inner());
    let ordered: Vec<&Card> = cards.values().collect();
    let pages = sheets(dir, "shortlist", &ordered)?;
    println!(
        "{} pictures in {}/close, {pages} sheets (shortlist-NN.png)",
        ordered.len(),
        dir.display()
    );
    let failures = failures.into_inner().unwrap_or_else(|p| p.into_inner());
    if failures.is_empty() {
        Ok(())
    } else {
        Err(failures.join("\n"))
    }
}

/// The content hash `candidates` recorded for each seed it kept: good enough, or wrong only in small things.
fn reviewed(candidates: &Path) -> Result<BTreeMap<u32, String>, String> {
    let column = |name: &str| HEADER.split(',').position(|c| c == name);
    let (Some(status), Some(hash)) = (column("status"), column("content_hash")) else {
        return Err("the table's columns are missing".into());
    };
    let path = candidates.join("scores.csv");
    let text = std::fs::read_to_string(&path).map_err(|e| format!("{}: {e}", path.display()))?;
    if text.lines().next() != Some(HEADER) {
        return Err(format!("{}: not this tool's table", path.display()));
    }
    Ok(text
        .lines()
        .filter_map(|line| {
            let fields: Vec<&str> = line.split(',').collect();
            let seed = fields.first()?.parse().ok()?;
            let kept = matches!(fields.get(status), Some(&"ok" | &"touch"));
            kept.then_some((seed, (*fields.get(hash)?).to_owned()))
        })
        .collect())
}

fn save(
    candidates: &Path,
    dir: &Path,
    seeds: &[u32],
    drop: &[i64],
    provisional: bool,
) -> Result<(), String> {
    let commit = commit()?;
    let reviewed = reviewed(candidates)?;
    let mut maps = Vec::with_capacity(seeds.len());
    for (i, &seed) in seeds.iter().enumerate() {
        if seeds[..i].contains(&seed) {
            return Err(format!("seed {seed} is listed twice"));
        }
        let seen = reviewed.get(&seed);
        if seen.is_none() && !provisional {
            return Err(format!(
                "seed {seed}: not a passing candidate in {}",
                candidates.display()
            ));
        }
        let map = NaturalMaker
            .export(seed)?
            .ok_or_else(|| format!("seed {seed}: no attempt certified"))?;
        let now = content_hash(&map)?;
        if seen.is_some_and(|seen| now != *seen) {
            return Err(format!(
                "seed {seed}: the generator now makes {now}, the reviewed map is another; review it again"
            ));
        }
        // What will be served: the map with its touch-up replayed.
        let path = dir.join(format!("{seed}.touch"));
        let served = match std::fs::read_to_string(&path) {
            Ok(text) => TouchUp::parse(&text)
                .and_then(|up| up.apply(&map))
                .map_err(|e| format!("{}: {e}", path.display()))?,
            Err(_) => map.clone(),
        };
        let report = review::judge_touched(&map, &served);
        if !report.accepted() {
            let why = format!("seed {seed}: {}", review::reasons(&report));
            let playable = report.problems.iter().all(|p| !p.rule.must_hold());
            if !provisional || !playable {
                return Err(why);
            }
            println!("PROVISIONAL {why}");
        }
        maps.push(map);
    }
    Atlas::save_dropping(dir, &commit, &maps, drop)?;
    println!(
        "saved {} maps made by {commit} to {}",
        maps.len(),
        dir.display()
    );
    check(dir)
}

/// Writes the saved map of `seed` as an `rh-map/2` file.
fn export(dir: &Path, seed: u32, out: &Path) -> Result<(), String> {
    let atlas = Atlas::open(dir)?;
    let map = atlas
        .maps
        .iter()
        .find(|m| m.export.map.seed == i64::from(seed))
        .ok_or_else(|| format!("{}: no saved map of seed {seed}", dir.display()))?;
    write(out, &map.rh_map()?)?;
    println!(
        "map {} of seed {seed}: {}; play it with `balance_lab --map {}`",
        map.number,
        out.display(),
        out.display()
    );
    Ok(())
}

fn check(dir: &Path) -> Result<(), String> {
    let atlas = Atlas::open(dir)?;
    let lines = atlas.check_touches(dir)?;
    let mut good = 0;
    for (m, (_, changes)) in atlas.maps.iter().zip(&lines) {
        let size = std::fs::metadata(dir.join(&m.file)).map_or(0, |f| f.len());
        let zones: Vec<&str> = m
            .export
            .map
            .anchors
            .iter()
            .map(|a| Zone::as_str(a.zone))
            .collect();
        println!(
            "#{:<3} seed {:<10} hash {:08x} {size} bytes, made by {}, {changes} touch-up lines, landmarks {}",
            m.number,
            m.export.map.seed,
            m.export.legacy_map_hash_u32,
            m.commit,
            zones.join(" ")
        );
        m.assets().map_err(|e| format!("{}: {e}", m.file))?;
        let props = m.dressing().map_err(|e| format!("{}: {e}", m.file))?;
        let report = review::judge_served(&m.export, &props);
        for problem in &report.problems {
            println!("     {problem}");
        }
        good += usize::from(report.accepted());
    }
    println!(
        "{} maps in {} load; {good} of them are good enough to be chosen",
        atlas.maps.len(),
        dir.display()
    );
    Ok(())
}

const USAGE: &str = "usage: map_atlas candidates <first-seed> <count> <out-dir> [--threads N] [--pick N]\n       \
map_atlas sheet <dir> <seed>... [--threads N]\n       map_atlas save <candidates-dir> <dir> <seed>... [--drop-touch <seed>] [--provisional]\n       \
map_atlas touch <candidates-dir> <seed> <file>\n       map_atlas check [dir]\n       \
map_atlas export <dir> <seed> <file.json>";

fn run(mut args: Vec<String>) -> Result<(), String> {
    let mut option = |name: &str| -> Result<Option<usize>, String> {
        let Some(i) = args.iter().position(|a| a == name) else {
            return Ok(None);
        };
        let value = args.get(i + 1).and_then(|v| v.parse().ok());
        let value = value
            .filter(|&v| v > 0)
            .ok_or(format!("{name} needs a number"))?;
        args.drain(i..i + 2);
        Ok(Some(value))
    };
    let threads = match option("--threads")? {
        Some(n) => n,
        None => std::thread::available_parallelism().map_or(1, usize::from),
    };
    let want = option("--pick")?.unwrap_or(PICK);
    // Seeds whose earlier touch-up `save` may lose; repeatable.
    let mut drop = Vec::new();
    while let Some(i) = args.iter().position(|a| a == "--drop-touch") {
        let seed = args.get(i + 1).and_then(|v| v.parse::<i64>().ok());
        drop.push(seed.ok_or("--drop-touch needs a seed")?);
        args.drain(i..i + 2);
    }
    let provisional = args.iter().position(|a| a == "--provisional");
    if let Some(i) = provisional {
        args.remove(i);
    }
    let number = |s: &String| s.parse::<u32>().map_err(|_| format!("not a number: {s}"));
    let numbers = |s: &[&String]| s.iter().map(|s| number(s)).collect::<Result<Vec<_>, _>>();
    let args: Vec<&String> = args.iter().collect();
    match args.as_slice() {
        [c, first, count, out] if *c == "candidates" => candidates(
            number(first)?,
            number(count)?,
            Path::new(out.as_str()),
            threads,
            want,
        ),
        [c, dir, seeds @ ..] if *c == "sheet" && !seeds.is_empty() => {
            close_look(Path::new(dir.as_str()), &numbers(seeds)?, threads)
        }
        [c, candidates, dir, seeds @ ..] if *c == "save" && !seeds.is_empty() => save(
            Path::new(candidates.as_str()),
            Path::new(dir.as_str()),
            &numbers(seeds)?,
            &drop,
            provisional.is_some(),
        ),
        [c, dir, seed, out] if *c == "export" => export(
            Path::new(dir.as_str()),
            number(seed)?,
            Path::new(out.as_str()),
        ),
        [c, candidates, seed, file] if *c == "touch" => touch_up(
            Path::new(candidates.as_str()),
            number(seed)?,
            Path::new(file.as_str()),
        ),
        [c] if *c == "check" => check(&Path::new(env!("CARGO_MANIFEST_DIR")).join(MAPS_FOLDER)),
        [c, dir] if *c == "check" => check(Path::new(dir.as_str())),
        _ => Err(USAGE.into()),
    }
}

fn main() {
    if let Err(e) = run(std::env::args().skip(1).collect()) {
        eprintln!("{e}");
        std::process::exit(1);
    }
}
