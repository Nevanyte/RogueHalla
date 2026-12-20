//! Weather a 5x5 lens. Remove its least cohesive exposed cell repeatedly. A site's
//! seeded variation is independent of the rule RNG and traversal of other contacts.
use super::{hash_seed, Formation, W};

fn profile(kind: Formation) -> (i32, i32, i32, usize) {
    // Resistance along the bedding, susceptibility across it, shear, surviving area.
    use Formation::*;
    match kind {
        CinderRib => (6, 22, 1, 7),
        LavaBank => (8, 13, 0, 8),
        SplitBasalt => (6, 17, 2, 8),
        TuffShelf => (6, 15, 0, 7),
        RootLedge => (7, 11, 2, 7),
        ShaleTeeth => (5, 19, 3, 7),
        StoneStep => (6, 15, 2, 8),
        Moraine => (9, 10, 1, 8),
        MarlBank => (7, 13, 1, 7),
        MarbleFin => (5, 24, 2, 8),
    }
}

fn offset(i: usize) -> (i32, i32) {
    ((i % 5) as i32 - 2, (i / 5) as i32 - 2)
}

fn neighbours(i: usize) -> impl Iterator<Item = usize> {
    let (x, y) = offset(i);
    [(x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)]
        .into_iter()
        .filter(|(x, y)| x.abs() <= 2 && y.abs() <= 2)
        .map(|(x, y)| ((y + 2) * 5 + x + 2) as usize)
}

fn radius(i: usize) -> i32 {
    let (x, y) = offset(i);
    x.abs() + y.abs()
}

// Each remaining cell must have a cardinal step closer to the core. Removing a
// cell can break this invariant only at its own four neighbours.
fn can_remove(rock: &[bool; 25], i: usize) -> bool {
    neighbours(i)
        .filter(|&q| rock[q] && radius(q) > radius(i))
        .all(|q| neighbours(q).any(|p| p != i && rock[p] && radius(p) < radius(q)))
}

pub(super) fn weather(kind: Formation, centre: usize, vertical: bool, salt: u32) -> Vec<usize> {
    let (along, across, shear, area) = profile(kind);
    let shear = if salt & 1 == 0 { shear } else { -shear };
    let mut rock = std::array::from_fn(|i| radius(i) <= 3);
    let hardness: [i32; 25] = std::array::from_fn(|i| {
        let (x, y) = offset(i);
        let grain = (hash_seed(salt, 0, i as u32, 0x62656473) % 35) as i32;
        grain - along * x * x - across * y * y + shear * 4 * x * y
    });
    let keep = area + ((salt >> 1) & 1) as usize;
    // If the lens still fills a rectangle, weather it for one extra step.
    // The only possible rectangles of area 7..9 in this lens are
    // 2x4, 4x2 and 3x3, so losing a removable cell makes the outline irregular.
    for remaining in (keep..=21).rev() {
        if remaining == keep {
            let rows = rock
                .chunks_exact(5)
                .filter(|row| row.contains(&true))
                .count();
            let cols = (0..5).filter(|&x| (0..5).any(|y| rock[y * 5 + x])).count();
            if rows * cols > keep {
                break;
            }
        }
        let weakest = (0..25)
            .filter(|&i| i != 12 && rock[i])
            .filter_map(|i| {
                let exposed = 4 - neighbours(i).filter(|&q| rock[q]).count() as i32;
                (exposed > 0 && can_remove(&rock, i)).then_some((hardness[i] - exposed * 5, i))
            })
            .min()
            .expect("a farthest cell remains removable");
        rock[weakest.1] = false;
    }
    let mut piece = Vec::with_capacity(keep);
    for (i, &solid) in rock.iter().enumerate() {
        if !solid {
            continue;
        }
        let (x, y) = offset(i);
        let (dx, dy) = if vertical { (y, x) } else { (x, y) };
        piece.push((centre as i32 + dy * W as i32 + dx) as usize);
    }
    piece
}
