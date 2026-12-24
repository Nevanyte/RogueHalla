//! Exercise the geometry directly. A clean corner in a rendered mesh does not remove
//! an unwanted rectangular collision silhouette.
use super::{erosion::weather, formation, W};

#[test]
fn each_contact_retains_an_irregular_connected_core_in_either_orientation() {
    let centre = 80 * W + 80;
    for a in 1..=5 {
        for b in (a + 1)..=5 {
            let kind = formation(a, b).unwrap();
            for k in 0..512u32 {
                let salt = k.wrapping_mul(0x9e3779b9);
                let cells = weather(kind, centre, false, salt);
                let vertical = weather(kind, centre, true, salt);
                assert_eq!(weather(kind, centre, false, salt), cells);
                assert!((6..=9).contains(&cells.len()) && cells.contains(&centre));
                let mut min = (W, W);
                let mut max = (0, 0);
                let mut reached = vec![centre];
                for (index, &cell) in cells.iter().enumerate() {
                    assert!(!cells[..index].contains(&cell));
                    let (x, y) = (cell % W, cell / W);
                    assert!(x.abs_diff(80) <= 2 && y.abs_diff(80) <= 2);
                    assert!(vertical.contains(&(x * W + y)));
                    min = (min.0.min(x), min.1.min(y));
                    max = (max.0.max(x), max.1.max(y));
                }
                assert_eq!(vertical.len(), cells.len());
                let mut i = 0;
                while i < reached.len() {
                    let t = reached[i];
                    for q in [t - 1, t + 1, t - W, t + W] {
                        if cells.contains(&q) && !reached.contains(&q) {
                            reached.push(q);
                        }
                    }
                    i += 1;
                }
                assert_eq!(reached.len(), cells.len());
                let area = (1 + max.0 - min.0) * (1 + max.1 - min.1);
                assert!(
                    area > cells.len(),
                    "{kind:?} salt {salt} is still a solid rectangle {cells:?}"
                );
            }
        }
    }
}
