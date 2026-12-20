//! WALL-02e oracle: fine detail shapes, named cases worked out by hand (docs/backlog/packets/WALL-02e.md).
//!
//! The admission door's refusals, the templates written as fine rows (bit for bit), and the fine-detail cases: 1-unit
//! slivers against long moves, gaps at exact body width, 1:31 slopes, an L inside one cell, parts meeting across a cell
//! boundary, parts that stay inside their cell, the support sides of a slanted part's box hull, and the part a contact
//! names. Every map is 7 x 7 with the owner cell 24 = (3,3) at world (96,96). No `const` here (the content audit).
use super::detail::{
    box_clear, first_contact, first_ray_hit, point_blocked, BodyContact, DetailSet, FineError,
    FineRow, RayContact,
};
use super::detail_fine_ref_tests::{admitted, fine_set, rect, row, template_cuts, v};
use crate::{
    map::{MASK_MELEE, MASK_MOVE, MASK_SIGHT, TILE_FLOOR, TILE_LOW, TILE_WALL},
    TileMap, Vec2,
};

fn floor_map() -> TileMap {
    admitted(7, &[])
}

fn sqrt962() -> f64 {
    962f64.sqrt()
}

fn ray(map: &TileMap, rows: &[FineRow], a: Vec2, b: Vec2, mask: u8) -> Option<RayContact> {
    first_ray_hit(map, &fine_set(map, rows), a, b, mask).expect("finite")
}

fn sweep(map: &TileMap, rows: &[FineRow], a: Vec2, b: Vec2, h: (f64, f64)) -> BodyContact {
    first_contact(map, &fine_set(map, rows), a, b, h.0, h.1, MASK_MOVE).expect("finite")
}

fn clear(map: &TileMap, rows: &[FineRow], p: Vec2, h: (f64, f64)) -> bool {
    box_clear(map, &fine_set(map, rows), p, h.0, h.1, MASK_MOVE).expect("finite")
}

/// (t, cell, part, face index, unit normal).
type Want = (f64, Option<u32>, u8, u8, (f64, f64));

fn assert_ray(what: &str, got: Option<RayContact>, want: Want) {
    let Some(c) = got else {
        panic!("{what}: no contact (expected t {})", want.0)
    };
    assert!(
        (c.t - want.0).abs() <= 1e-12,
        "{what}: t {} (expected {}); {c:?}",
        c.t,
        want.0
    );
    assert_eq!(c.cell, want.1, "{what}: cell; {c:?}");
    let f = c
        .feature
        .unwrap_or_else(|| panic!("{what}: no feature; {c:?}"));
    assert_eq!(
        (f.part, f.index),
        (want.2, want.3),
        "{what}: (part, face); {c:?}"
    );
    assert_unit(what, f.normal, want.4);
}

fn assert_entering(what: &str, got: BodyContact, want: Want) {
    let BodyContact::Entering { t, cell, feature } = got else {
        panic!("{what}: {got:?} (expected entering at t {})", want.0)
    };
    assert!(
        (t - want.0).abs() <= 1e-12,
        "{what}: t {t} (expected {}); {got:?}",
        want.0
    );
    assert_eq!(cell, want.1, "{what}: cell; {got:?}");
    assert_eq!(
        (feature.part, feature.index),
        (want.2, want.3),
        "{what}: (part, face); {got:?}"
    );
    assert_unit(what, feature.normal, want.4);
}

/// The normal equals `want` within 1e-12 and has length 1 within 1e-15.
fn assert_unit(what: &str, n: Vec2, want: (f64, f64)) {
    assert!(
        (n.x - want.0).abs() <= 1e-12 && (n.y - want.1).abs() <= 1e-12,
        "{what}: normal {n:?} (expected {want:?})"
    );
    let len2 = n.x * n.x + n.y * n.y;
    assert!((len2 - 1.0).abs() <= 2e-15, "{what}: |normal|^2 = {len2}");
}

// ---------------------------------------------------------------------------------------------------------------------
// Admission

#[test]
fn admission_refuses_untrusted_rows_by_name_and_never_panics() {
    let map = floor_map();
    let check = |rows: &[FineRow]| DetailSet::checked_fine(&map, rows);
    let refused = |rows: &[FineRow], want: FineError| {
        assert_eq!(
            check(rows).err(),
            Some(want),
            "{} rows, the last {:?}",
            rows.len(),
            rows.last()
        );
    };
    let good = |cell: u32| row(cell, TILE_WALL, &[&rect(0, 16, 32, 17)]);

    // Admitted: every template as a fine row, the coefficient bounds, 1-unit features, a 1:31 cut, four parts of four
    // cuts, every base class (a fine row supersedes its base square).
    for id in 1..=7 {
        let (class, cuts) = template_cuts(id);
        let set = check(&[row(24, class, &[&cuts])]).expect("a template as a fine row");
        assert_eq!(set.shape_at(24), None, "a fine cell has no template");
    }
    let admitted_rows: Vec<Vec<FineRow>> = vec![
        vec![row(
            24,
            TILE_WALL,
            &[&[(64, -64, 4096), (-64, 64, 4096), (1, -31, -496), (0, 1, 32)]],
        )],
        vec![row(24, TILE_LOW, &[&[(-64, -64, -64)]])],
        vec![row(24, TILE_LOW, &[&rect(0, 16, 32, 17)])],
        vec![row(24, TILE_LOW, &[&rect(16, 16, 17, 17)])],
        vec![row(24, TILE_WALL, &[&[(-1, 31, 0), (1, 0, 31)]])],
        vec![row(24, TILE_WALL, &[&[]])],
        vec![row(
            24,
            TILE_WALL,
            &[
                &rect(0, 0, 1, 1),
                &rect(31, 0, 32, 1),
                &rect(0, 31, 1, 32),
                &rect(31, 31, 32, 32),
            ],
        )],
        vec![good(10), good(11), good(17), good(24), good(40)],
    ];
    for rows in &admitted_rows {
        assert!(
            check(rows).is_ok(),
            "admitted: {rows:?} -> {:?}",
            check(rows)
        );
    }
    let walled = admitted(7, &[(24, TILE_WALL, 0), (25, TILE_LOW, 2)]);
    assert!(
        DetailSet::checked_fine(
            &walled,
            &[good(24), row(25, TILE_WALL, &[&rect(0, 0, 1, 1)])]
        )
        .is_ok(),
        "fine rows on WALL and LOW bases"
    );

    // Refused, each by name.
    let many: Vec<FineRow> = (0..50).map(|_| good(24)).collect();
    refused(&many, FineError::TooManyRows { count: 50 });
    refused(&[good(49)], FineError::OutOfRange { row: 0 });
    refused(
        &[good(10), good(u32::MAX)],
        FineError::OutOfRange { row: 1 },
    );
    for cell in [0, 3, 6, 7, 13, 42, 48] {
        refused(&[good(cell)], FineError::Perimeter { row: 0 });
    }
    for class in [TILE_FLOOR, 3, 4, 255] {
        refused(
            &[row(24, class, &[&rect(0, 16, 32, 17)])],
            FineError::Class { row: 0 },
        );
    }
    refused(&[row(24, TILE_WALL, &[])], FineError::PartCount { row: 0 });
    let five = rect(0, 0, 1, 1);
    refused(
        &[row(24, TILE_WALL, &[&five, &five, &five, &five, &five])],
        FineError::PartCount { row: 0 },
    );
    let five_cuts = [(1, 0, 20), (-1, 0, -2), (0, 1, 20), (0, -1, -2), (1, 1, 30)];
    refused(
        &[row(24, TILE_WALL, &[&five, &five_cuts])],
        FineError::CutCount { row: 0, part: 1 },
    );
    let bad_cuts: [(i32, i32, i32); 9] = [
        (65, 0, 0),
        (0, -65, 0),
        (0, 0, 0),
        (1, 0, 4097),
        (1, 0, -4097),
        (i32::MIN, 0, 0),
        (0, i32::MAX, 0),
        (1, 1, i32::MIN),
        (i32::MIN, i32::MIN, i32::MAX),
    ];
    for bad in bad_cuts {
        refused(
            &[row(24, TILE_WALL, &[&five, &[(1, 0, 20), bad]])],
            FineError::Coefficient {
                row: 0,
                part: 1,
                cut: 1,
            },
        );
    }
    // Empty after clipping to the square: outside it (west, east), a segment, a point, a zero-width diagonal band.
    let empties: [&[(i32, i32, i32)]; 5] = [
        &[(1, 0, -1)],
        &[(-1, 0, -33)],
        &[(1, 0, 16), (-1, 0, -16)],
        &[(1, 0, 0), (0, 1, 0)],
        &[(1, 1, 16), (-1, -1, -16)],
    ];
    for cuts in empties {
        refused(
            &[row(24, TILE_WALL, &[&five, cuts])],
            FineError::EmptyPart { row: 0, part: 1 },
        );
    }
    refused(&[good(24), good(24)], FineError::Duplicate { row: 1 });
    refused(&[good(25), good(24)], FineError::Descending { row: 1 });

    // The order: rows in input order; inside a row, range, perimeter, class, part count, then per part its cut count,
    // every coefficient, its area; duplicates last.
    refused(
        &[good(10), row(24, TILE_FLOOR, &[&[(1, 0, -1)]]), good(49)],
        FineError::Class { row: 1 },
    );
    refused(&[row(3, 0, &[])], FineError::Perimeter { row: 0 });
    refused(
        &[row(
            24,
            TILE_WALL,
            &[&[(65, 0, 0)], &five, &five, &five, &five],
        )],
        FineError::PartCount { row: 0 },
    );
    refused(
        &[row(
            24,
            TILE_WALL,
            &[&[(65, 0, 0), (1, 0, 1), (1, 0, 1), (1, 0, 1), (1, 0, 1)]],
        )],
        FineError::CutCount { row: 0, part: 0 },
    );
    refused(
        &[row(24, TILE_WALL, &[&[(1, 0, -1), (65, 0, 0)]])],
        FineError::Coefficient {
            row: 0,
            part: 0,
            cut: 1,
        },
    );
    refused(
        &[row(24, TILE_WALL, &[&[(1, 0, -1)], &[(65, 0, 0)]])],
        FineError::EmptyPart { row: 0, part: 0 },
    );
    refused(
        &[good(24), row(24, TILE_WALL, &[&[(1, 0, -1)]])],
        FineError::EmptyPart { row: 1, part: 0 },
    );
}

// ---------------------------------------------------------------------------------------------------------------------
// The templates as fine rows

/// Each template written as a one-part fine row answers exactly as the template (equality of whole results: t, cell,
/// face index, normal bits, part 0), and a 45-degree cut with doubled coefficients is the template's bit for bit.
#[test]
fn templates_as_fine_rows_answer_bit_for_bit() {
    let lines = [
        84.0, 92.0, 96.0, 100.0, 104.0, 108.0, 112.0, 116.0, 120.0, 124.0, 128.0, 132.0, 140.0,
    ];
    let targets = [70.0, 99.5, 112.0, 124.5, 154.0];
    let mut compared = 0usize;
    for id in 1..=7u8 {
        let base = match id {
            1 | 2 => (24, TILE_LOW, 2),
            7 => (24, TILE_FLOOR, 0),
            _ => (24, TILE_WALL, 0),
        };
        let map = admitted(7, &[base]);
        let template = DetailSet::checked_experimental(&map, &[(24, id)]).expect("template");
        let (class, cuts) = template_cuts(id);
        let mut variants = vec![cuts.clone()];
        if (3..=6).contains(&id) {
            variants.push(
                cuts.iter()
                    .map(|&(a, b, c)| (2 * a, 2 * b, 2 * c))
                    .collect(),
            );
        }
        for cuts in variants {
            let fine = fine_set(&map, &[row(24, class, &[&cuts])]);
            for &ax in &lines {
                for &ay in &lines {
                    let a = v(ax, ay);
                    for mask in [MASK_MOVE, MASK_MELEE, MASK_SIGHT] {
                        assert_eq!(
                            point_blocked(&map, &fine, a, mask),
                            point_blocked(&map, &template, a, mask),
                            "template {id} {cuts:?}: point {a:?} mask {mask}"
                        );
                    }
                    for &bx in &targets {
                        for &by in &targets {
                            let b = v(bx, by);
                            for h in [(10.0, 6.0), (0.5, 0.5)] {
                                assert_eq!(
                                    first_contact(&map, &fine, a, b, h.0, h.1, MASK_MOVE),
                                    first_contact(&map, &template, a, b, h.0, h.1, MASK_MOVE),
                                    "template {id} {cuts:?}: box {h:?} {a:?} -> {b:?}"
                                );
                            }
                            assert_eq!(
                                first_ray_hit(&map, &fine, a, b, MASK_MOVE),
                                first_ray_hit(&map, &template, a, b, MASK_MOVE),
                                "template {id} {cuts:?}: ray {a:?} -> {b:?}"
                            );
                            compared += 1;
                        }
                    }
                }
            }
        }
    }
    assert_eq!(compared, 11 * 169 * 25);
}

// ---------------------------------------------------------------------------------------------------------------------
// Fine-detail cases

/// A 1-unit sliver stops rays and boxes that cross it in one long move (150 to 200 units), flat and on a 1:31 slope.
#[test]
fn one_unit_slivers_stop_long_moves() {
    let map = floor_map();
    let flat = [row(24, TILE_WALL, &[&rect(0, 16, 32, 17)])];
    let foot = (10.0, 6.0);
    // Local y 16..17 is world 112..113.
    assert_ray(
        "ray south",
        ray(&map, &flat, v(112.0, 40.0), v(112.0, 190.0), MASK_MOVE),
        (72.0 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_ray(
        "ray north",
        ray(&map, &flat, v(112.0, 190.0), v(112.0, 40.0), MASK_MOVE),
        (77.0 / 150.0, Some(24), 0, 7, (0.0, 1.0)),
    );
    assert_entering(
        "box south",
        sweep(&map, &flat, v(112.0, 40.0), v(112.0, 190.0), foot),
        (66.0 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_entering(
        "box north",
        sweep(&map, &flat, v(112.0, 180.0), v(112.0, 20.0), foot),
        (61.0 / 160.0, Some(24), 0, 7, (0.0, 1.0)),
    );
    let tiny = (0.5, 0.5);
    assert_entering(
        "small box south",
        sweep(&map, &flat, v(112.0, 40.0), v(112.0, 190.0), tiny),
        (71.5 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    // A 1-unit wall across the cell (world x 112..113), crossed east in a 200-unit move.
    let upright = [row(24, TILE_WALL, &[&rect(16, 0, 17, 32)])];
    assert_entering(
        "box east",
        sweep(&map, &upright, v(42.0, 112.0), v(242.0, 112.0), foot),
        (60.0 / 200.0, Some(24), 0, 4, (-1.0, 0.0)),
    );
    // A sliver one unit tall on a 1:31 slope: 16 + x/31 <= y <= 17 + x/31.
    let slope = [row(24, TILE_WALL, &[&[(1, -31, -496), (-1, 31, 527)]])];
    let n = (1.0 / sqrt962(), -31.0 / sqrt962());
    assert_ray(
        "ray south onto the sloped sliver at local x 31",
        ray(&map, &slope, v(127.0, 40.0), v(127.0, 190.0), MASK_MOVE),
        (73.0 / 150.0, Some(24), 0, 4, n),
    );
    assert_entering(
        "box south onto the sloped sliver",
        sweep(&map, &slope, v(112.0, 40.0), v(112.0, 190.0), foot),
        (342.0 / 775.0, Some(24), 0, 4, n),
    );
    assert!(
        !clear(&map, &slope, v(112.0, 96.0 + 316.0 / 31.0 + 0.125), foot),
        "a box an eighth past the contact overlaps the sliver"
    );
}

/// Two posts 20 units apart let a 20-wide box through (touching is free); 19 apart they stop it, in one cell and
/// across a cell boundary. A ray passes a 1-unit gap and a closed gap stops it.
#[test]
fn gaps_at_exact_body_width() {
    let map = floor_map();
    let foot = (10.0, 6.0);
    let post = |x: i32| rect(x, 16, x + 1, 17);
    // The box ends at y 180 (its south side at 186, clear of the border row at 192).
    let (a, b) = (v(112.0, 40.0), v(112.0, 180.0));
    // One cell: posts at local x 5..6 and 26..27 (world 101..102, 122..123); the box spans 102..122.
    let wide = [row(24, TILE_WALL, &[&post(5), &post(26)])];
    assert_eq!(
        sweep(&map, &wide, a, b, foot),
        BodyContact::Free,
        "gap 20, box 20 wide"
    );
    assert!(
        clear(&map, &wide, v(112.0, 112.5), foot),
        "the box between the posts touches both"
    );
    let narrow = [row(24, TILE_WALL, &[&post(5), &post(25)])];
    assert_entering(
        "gap 19",
        sweep(&map, &narrow, a, b, foot),
        (66.0 / 140.0, Some(24), 1, 5, (0.0, -1.0)),
    );
    assert!(!clear(&map, &narrow, v(112.0, 112.5), foot), "gap 19");
    // Across the boundary between cells 23 and 24: world 89..90 and 110..111, the box centred at x 100.
    let (a, b) = (v(100.0, 40.0), v(100.0, 180.0));
    let across = [
        row(23, TILE_WALL, &[&post(25)]),
        row(24, TILE_WALL, &[&post(14)]),
    ];
    assert_eq!(
        sweep(&map, &across, a, b, foot),
        BodyContact::Free,
        "gap 20 across cells"
    );
    let east = [
        row(23, TILE_WALL, &[&post(25)]),
        row(24, TILE_WALL, &[&post(13)]),
    ];
    assert_entering(
        "gap 19, the east post",
        sweep(&map, &east, a, b, foot),
        (66.0 / 140.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    let west = [
        row(23, TILE_WALL, &[&post(26)]),
        row(24, TILE_WALL, &[&post(14)]),
    ];
    assert_entering(
        "gap 19, the west post",
        sweep(&map, &west, a, b, foot),
        (66.0 / 140.0, Some(23), 0, 5, (0.0, -1.0)),
    );
    // Full-height posts at local x 15..16 and 17..18: a ray down the 1-unit gap passes, one on a post's face stops.
    let pair = [row(
        24,
        TILE_WALL,
        &[&rect(15, 0, 16, 32), &rect(17, 0, 18, 32)],
    )];
    assert_eq!(
        ray(&map, &pair, v(112.5, 40.0), v(112.5, 190.0), MASK_MOVE),
        None,
        "ray in the gap"
    );
    assert_ray(
        "ray on a post's face",
        ray(&map, &pair, v(112.0, 40.0), v(112.0, 190.0), MASK_MOVE),
        (56.0 / 150.0, Some(24), 0, 1, (0.0, -1.0)),
    );
    let tiny = (0.5, 0.5);
    assert_eq!(
        sweep(&map, &pair, v(112.5, 40.0), v(112.5, 190.0), tiny),
        BodyContact::Free,
        "a 1-wide box in a 1-wide gap"
    );
    let shut = [row(
        24,
        TILE_WALL,
        &[&rect(15, 0, 16, 32), &rect(16, 0, 17, 32)],
    )];
    assert_ray(
        "ray on the seam of two touching posts",
        ray(&map, &shut, v(112.0, 40.0), v(112.0, 190.0), MASK_MOVE),
        (56.0 / 150.0, Some(24), 0, 1, (0.0, -1.0)),
    );
    assert_ray(
        "ray inside the second post",
        ray(&map, &shut, v(112.5, 40.0), v(112.5, 190.0), MASK_MOVE),
        (56.0 / 150.0, Some(24), 1, 1, (0.0, -1.0)),
    );
    assert_entering(
        "a small box on the seam enters both: the first part",
        sweep(&map, &shut, v(112.0, 40.0), v(112.0, 190.0), tiny),
        (55.5 / 150.0, Some(24), 0, 1, (0.0, -1.0)),
    );
}

/// Contact on a 1:31 slope and a 31:1 slope: exact t and a unit normal, for rays and boxes; doubled coefficients give
/// the same contact.
#[test]
fn shallow_and_steep_slopes() {
    let map = floor_map();
    let foot = (10.0, 6.0);
    let shallow = [row(24, TILE_WALL, &[&[(1, -31, -496)]])];
    let steep = [row(24, TILE_WALL, &[&[(-31, 1, -496)]])];
    let doubled = [row(24, TILE_WALL, &[&[(2, -62, -992)]])];
    let ns = (1.0 / sqrt962(), -31.0 / sqrt962());
    let nt = (-31.0 / sqrt962(), 1.0 / sqrt962());
    // y = 16 + 4/31 at local x 4 (world 100).
    for (what, rows) in [("shallow", &shallow), ("doubled", &doubled)] {
        assert_ray(
            what,
            ray(&map, rows, v(100.0, 40.0), v(100.0, 190.0), MASK_MOVE),
            (1118.0 / 2325.0, Some(24), 0, 4, ns),
        );
        // The box's south-west corner (local x 6) meets the line: centre y 316/31.
        assert_entering(
            what,
            sweep(&map, rows, v(112.0, 40.0), v(112.0, 190.0), foot),
            (342.0 / 775.0, Some(24), 0, 4, ns),
        );
    }
    // x = 16 + 4/31 at local y 4 (world 100), moving east; the box's north-east corner (local y 10): centre x 196/31.
    assert_ray(
        "steep",
        ray(&map, &steep, v(40.0, 100.0), v(190.0, 100.0), MASK_MOVE),
        (1118.0 / 2325.0, Some(24), 0, 4, nt),
    );
    assert_entering(
        "steep",
        sweep(&map, &steep, v(50.0, 112.0), v(190.0, 112.0), foot),
        (811.0 / 2170.0, Some(24), 0, 4, nt),
    );
    // Touching the slope is clear; an eighth further is not.
    assert!(
        clear(&map, &shallow, v(112.0, 96.0 + 10.0), foot),
        "above the slope"
    );
    assert!(
        !clear(&map, &shallow, v(112.0, 96.0 + 10.25), foot),
        "into the slope"
    );
}

/// An L inside one cell (part 0 the bottom bar y >= 24, part 1 the left bar x <= 8): its inner corner is concave.
#[test]
fn an_l_inside_one_cell_is_concave() {
    let map = floor_map();
    let l = [row(
        24,
        TILE_WALL,
        &[&rect(0, 24, 32, 32), &rect(0, 0, 8, 32)],
    )];
    let set = fine_set(&map, &l);
    let at = |x: f64, y: f64| v(96.0 + x, 96.0 + y);
    for (p, want) in [
        ((12.0, 20.0), false),
        ((20.0, 10.0), false),
        ((4.0, 28.0), true),
        ((8.0, 24.0), true),
        ((30.0, 25.0), true),
        ((7.0, 2.0), true),
    ] {
        assert_eq!(
            point_blocked(&map, &set, at(p.0, p.1), MASK_MOVE),
            want,
            "point {p:?}"
        );
    }
    // A ray straight into the inner corner meets both parts at once: the lower part (0) and its north face.
    assert_ray(
        "ray into the corner",
        ray(&map, &l, at(16.0, 16.0), at(0.0, 32.0), MASK_MOVE),
        (0.5, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_ray(
        "ray onto the left bar",
        ray(&map, &l, at(20.0, 10.0), at(0.0, 30.0), MASK_MOVE),
        (0.6, Some(24), 1, 6, (1.0, 0.0)),
    );
    // A 8 x 8 box into the corner: both faces at t 0.5, the lower part wins.
    let b4 = (4.0, 4.0);
    assert_entering(
        "box into the corner",
        sweep(&map, &l, at(20.0, 12.0), at(4.0, 28.0), b4),
        (0.5, Some(24), 0, 5, (0.0, -1.0)),
    );
    // Inside the concavity a box is clear where the convex hull of the L would block it.
    assert!(clear(&map, &l, at(14.0, 18.0), b4), "box in the concavity");
    assert!(
        clear(&map, &l, at(12.0, 20.0), b4),
        "box touching both bars"
    );
    assert!(
        !clear(&map, &l, at(11.875, 20.0), b4),
        "box into the left bar"
    );
    // Resting on the bottom bar and moving west: free until the left bar's face.
    assert_entering(
        "box along the floor into the bar",
        sweep(&map, &l, at(28.0, 20.0), at(4.0, 20.0), b4),
        (16.0 / 24.0, Some(24), 1, 6, (1.0, 0.0)),
    );
    assert_eq!(
        sweep(&map, &l, at(28.0, 20.0), at(12.0, 20.0), b4),
        BodyContact::Free,
        "finishing touching"
    );
}

/// Parts touching across the boundary of cells 23 and 24 (a sliver from world x 80 to 112, y 112..113) behave as one
/// surface: no gap at the seam and no snag along it. A tie between the two cells goes to the lower cell.
#[test]
fn parts_across_cells_meet_as_one_surface() {
    let map = floor_map();
    let rows = [
        row(23, TILE_WALL, &[&rect(16, 16, 32, 17)]),
        row(24, TILE_WALL, &[&rect(0, 16, 16, 17)]),
    ];
    let set = fine_set(&map, &rows);
    for (p, want) in [
        ((96.0, 112.5), true),
        ((95.875, 112.5), true),
        ((80.0, 113.0), true),
        ((79.875, 112.5), false),
        ((112.125, 112.5), false),
    ] {
        assert_eq!(
            point_blocked(&map, &set, v(p.0, p.1), MASK_MOVE),
            want,
            "point {p:?}"
        );
    }
    let foot = (10.0, 6.0);
    // No gap: a ray down the seam (a grid line, owned by the east column) and a box over it.
    assert_ray(
        "ray down the seam",
        ray(&map, &rows, v(96.0, 40.0), v(96.0, 190.0), MASK_MOVE),
        (72.0 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_entering(
        "box over the seam: both cells at once, the lower",
        sweep(&map, &rows, v(96.0, 40.0), v(96.0, 190.0), foot),
        (66.0 / 150.0, Some(23), 0, 5, (0.0, -1.0)),
    );
    // A ray grazing the top touches the closed sliver at its west end.
    assert_ray(
        "ray along the top",
        ray(&map, &rows, v(60.0, 112.0), v(140.0, 112.0), MASK_MOVE),
        (0.25, Some(23), 0, 4, (-1.0, 0.0)),
    );
    // No snag: boxes resting on the top or under the bottom slide over the seam freely.
    assert_eq!(
        sweep(&map, &rows, v(50.0, 106.0), v(180.0, 106.0), foot),
        BodyContact::Free,
        "on top"
    );
    assert_eq!(
        sweep(&map, &rows, v(180.0, 119.0), v(50.0, 119.0), foot),
        BodyContact::Free,
        "underneath"
    );
    // A box at the sliver's height meets its ends, one in each cell.
    assert_entering(
        "east into the west end",
        sweep(&map, &rows, v(50.0, 112.5), v(180.0, 112.5), foot),
        (20.0 / 130.0, Some(23), 0, 4, (-1.0, 0.0)),
    );
    assert_entering(
        "west into the east end",
        sweep(&map, &rows, v(180.0, 112.5), v(50.0, 112.5), foot),
        (58.0 / 130.0, Some(24), 0, 6, (1.0, 0.0)),
    );
}

/// A part never reaches outside its cell, whatever its cuts say: boxes in the neighbours are clear.
#[test]
fn a_part_stays_inside_its_cell() {
    let map = floor_map();
    let foot = (10.0, 6.0);
    // x >= 30 (world 126..128): the box in cell 25 spans x 130..150.
    let east = [row(24, TILE_WALL, &[&[(-1, 0, -30)]])];
    assert!(clear(&map, &east, v(140.0, 112.0), foot), "east neighbour");
    assert_eq!(
        sweep(&map, &east, v(140.0, 112.0), v(180.0, 112.0), foot),
        BodyContact::Free,
        "moving away east"
    );
    assert_entering(
        "moving west onto it",
        sweep(&map, &east, v(150.0, 112.0), v(130.0, 112.0), foot),
        (0.6, Some(24), 0, 2, (1.0, 0.0)),
    );
    // y <= 2 (world 96..98): the box in cell 17 spans y 82..94.
    let north = [row(24, TILE_WALL, &[&[(0, 1, 2)]])];
    assert!(clear(&map, &north, v(112.0, 88.0), foot), "north neighbour");
    // x + y <= 8 (a corner triangle): the box in cell 16 spans 70..90 x 74..86.
    let corner = [row(24, TILE_WALL, &[&[(1, 1, 8)]])];
    assert!(
        clear(&map, &corner, v(80.0, 80.0), foot),
        "north-west neighbour"
    );
    assert!(
        clear(&map, &corner, v(96.0 - 10.0, 104.0), foot),
        "west neighbour, touching the triangle's west edge"
    );
    assert_entering(
        "the triangle from the west",
        sweep(&map, &corner, v(80.0, 98.0), v(100.0, 98.0), foot),
        (6.0 / 20.0, Some(24), 0, 0, (-1.0, 0.0)),
    );
}

/// The box hull of a part whose extreme is a vertex needs the support sides (16-19): without them a box is stopped
/// ten units early.
#[test]
fn a_slanted_parts_box_hull_has_support_sides() {
    let map = floor_map();
    let foot = (10.0, 6.0);
    // y <= 36 - x and y <= x + 4: vertices (0,0) (32,0) (32,4) (16,20) (0,4); the lowest point is (16, 20).
    let roof = [row(24, TILE_WALL, &[&[(1, 1, 36), (-1, 1, 4)]])];
    assert_entering(
        "north onto the apex",
        sweep(&map, &roof, v(112.0, 156.0), v(112.0, 100.0), foot),
        (17.0 / 28.0, Some(24), 0, 19, (0.0, 1.0)),
    );
    assert!(
        clear(&map, &roof, v(112.0, 126.0), foot),
        "box ten units under the apex's half-plane corner"
    );
    assert!(
        clear(&map, &roof, v(112.0, 122.0), foot),
        "box touching the apex"
    );
    assert!(
        !clear(&map, &roof, v(112.0, 121.875), foot),
        "box over the apex"
    );
    // x <= 36 - y and x <= y + 4: the east-most point is (20, 16).
    let nose = [row(24, TILE_WALL, &[&[(1, 1, 36), (1, -1, 4)]])];
    assert_entering(
        "west onto the nose",
        sweep(&map, &nose, v(150.0, 112.0), v(100.0, 112.0), foot),
        (0.48, Some(24), 0, 18, (1.0, 0.0)),
    );
    // A support side meets a real face of the same extent: the real face (lower index) is reported.
    let flat = [row(24, TILE_WALL, &[&rect(8, 4, 24, 20)])];
    assert_entering(
        "north onto a flat bottom",
        sweep(&map, &flat, v(112.0, 156.0), v(112.0, 100.0), foot),
        (17.0 / 28.0, Some(24), 0, 7, (0.0, 1.0)),
    );
}

/// A contact names its part; the order of the parts in the row decides ties, a start inside a part included.
#[test]
fn a_contact_names_its_part() {
    let map = floor_map();
    let square = rect(8, 8, 24, 24);
    let rail = rect(0, 12, 32, 20);
    let plus = [row(24, TILE_WALL, &[&square, &rail])];
    let swapped = [row(24, TILE_WALL, &[&rail, &square])];
    let south = |x: f64| (v(96.0 + x, 40.0), v(96.0 + x, 190.0));
    let (a, b) = south(16.0);
    assert_ray(
        "centre, square first",
        ray(&map, &plus, a, b, MASK_MOVE),
        (64.0 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_ray(
        "centre, rail first",
        ray(&map, &swapped, a, b, MASK_MOVE),
        (64.0 / 150.0, Some(24), 1, 5, (0.0, -1.0)),
    );
    let (a, b) = south(4.0);
    assert_ray(
        "arm, square first",
        ray(&map, &plus, a, b, MASK_MOVE),
        (68.0 / 150.0, Some(24), 1, 5, (0.0, -1.0)),
    );
    assert_ray(
        "arm, rail first",
        ray(&map, &swapped, a, b, MASK_MOVE),
        (68.0 / 150.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    let foot = (10.0, 6.0);
    assert_entering(
        "box east into the rail's end",
        sweep(&map, &plus, v(50.0, 112.0), v(190.0, 112.0), foot),
        (36.0 / 140.0, Some(24), 1, 0, (-1.0, 0.0)),
    );
    // A start inside the square (part 0) and on the rail's north face (part 1), moving south: the lower part's
    // answer, which has no face; with the parts swapped the lower part is the rail, entered through its face at 0.
    let (a, b) = (v(112.0, 108.0), v(112.0, 190.0));
    let got = ray(&map, &plus, a, b, MASK_MOVE).expect("a contact");
    assert_eq!(
        (got.t, got.cell, got.feature),
        (0.0, Some(24), None),
        "inside part 0"
    );
    assert_ray(
        "on part 0's face",
        ray(&map, &swapped, a, b, MASK_MOVE),
        (0.0, Some(24), 0, 5, (0.0, -1.0)),
    );
    assert_eq!(
        sweep(&map, &plus, v(112.0, 108.0), v(112.0, 190.0), (0.5, 0.5)),
        BodyContact::Penetrating { cell: Some(24) },
        "a box inside a part"
    );
}

/// The class a fine row blocks with decides the masks; the base tile under it does not.
#[test]
fn a_fine_row_blocks_with_its_own_class() {
    let map = admitted(7, &[(24, TILE_WALL, 0), (25, TILE_LOW, 2)]);
    let rows = [
        row(24, TILE_LOW, &[&rect(0, 16, 32, 17)]),
        row(25, TILE_WALL, &[&rect(0, 16, 32, 17)]),
    ];
    let set = fine_set(&map, &rows);
    let low = v(112.0, 112.5);
    let wall = v(144.0, 112.5);
    let open = v(112.0, 100.0);
    assert_eq!(
        [MASK_MOVE, MASK_MELEE, MASK_SIGHT].map(|m| point_blocked(&map, &set, low, m)),
        [true, true, false],
        "LOW sliver on a WALL base"
    );
    assert_eq!(
        [MASK_MOVE, MASK_MELEE, MASK_SIGHT].map(|m| point_blocked(&map, &set, wall, m)),
        [true, true, true],
        "WALL sliver on a LOW base"
    );
    assert!(
        !point_blocked(&map, &set, open, MASK_MOVE),
        "the rest of the WALL base is open"
    );
    assert_eq!(
        first_ray_hit(&map, &set, v(112.0, 40.0), v(112.0, 190.0), MASK_SIGHT).expect("finite"),
        None,
        "sight passes the LOW sliver"
    );
}
