//! Corner-only joins of ordinary walls.
use super::{
    banks::keeps_ways,
    field::{around, unclaimed},
};
use crate::map::TILE_WALL;
use crate::mapgen::{
    coliseum::{H, W},
    repair,
};

/// Fill one of the two open tiles of every pair of wall tiles that meet only at a corner. No body passes the join itself,
/// but the tile that fills may be the bend of a lane or a crater's mouth: a tile whose loss cuts the floor round it is not
/// taken, nor is reserved ground. The other tile fills then, or the join stays open.
pub(in crate::mapgen) fn join_corners(
    state: &mut repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
) {
    for y in 2..H - 3 {
        for x in 2..W - 3 {
            let square = [0, 1, W, W + 1].map(|k| y * W + x + k);
            let gap = match square.map(|t| state.tiles[t] == TILE_WALL) {
                [true, false, false, true] => [square[1], square[2]],
                [false, true, true, false] => [square[0], square[3]],
                _ => continue,
            };
            // The side with more rock round it fills in; the first tile on a tie.
            let fill = gap
                .into_iter()
                .filter(|&t| {
                    unclaimed(state, input, nets, pool5, 1, t)
                        && input.protect[t] == 0
                        && input.landmark_box[t] == 0
                        && keeps_ways(state, t)
                })
                .max_by_key(|&t| {
                    let rock = around(t, 2)
                        .filter(|&q| state.tiles[q] == TILE_WALL)
                        .count();
                    (rock, std::cmp::Reverse(t))
                });
            if let Some(t) = fill {
                state.tiles[t] = TILE_WALL;
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::map::TILE_FLOOR;

    /// Rock all over, with the listed tiles of a lane open; `join_corners` then runs over it.
    fn joined(lane: &[usize]) -> Vec<u8> {
        let mut tiles = vec![TILE_WALL; W * H];
        for &t in lane {
            tiles[t] = TILE_FLOOR;
        }
        let none = vec![0; W * H];
        let mut state = repair::State {
            tiles: tiles.clone(),
            terrain: none.clone(),
            zone: vec![1; W * H],
            territory_grid: vec![1; W * H],
            region_grid: vec![1; W * H],
            feature_owner: vec![0; W * H],
            features: Vec::new(),
        };
        let nets = repair::Nets {
            before_nets: vec![TILE_FLOOR; W * H],
        };
        let input = repair::Input {
            styled: true,
            order: &[],
            camps: &[],
            clearing: &[],
            pool: &[],
            protect: &none,
            landmark_box: &none,
            crates_by_zone: &[],
            buildings: &[],
        };
        join_corners(&mut state, &input, &nets, &none);
        state.tiles
    }

    /// A lane one tile wide goes round two walls that meet at a corner. Either open tile of the join is a bend of the
    /// lane, and filling it would close the lane for good.
    #[test]
    fn the_bend_of_a_lane_stays_open() {
        let at = |x: usize, y: usize| y * W + x;
        // Walls at (40, 40) and (41, 41); the lane comes in at (41, 40), leaves at (40, 41), and both ends meet far
        // outside the window, if at all.
        let mut lane: Vec<usize> = (20..=40).map(|y| at(41, y)).collect();
        lane.extend((41..=60).map(|x| at(x, 40)));
        lane.extend((41..=60).map(|y| at(40, y)));
        lane.extend((20..=40).map(|x| at(x, 41)));
        let open = joined(&lane);
        for &t in &lane {
            assert_eq!(open[t], TILE_FLOOR, "tile {},{} closed", t % W, t / W);
        }
    }

    /// The same join in the open: one of its two tiles fills, since the floor goes round it.
    #[test]
    fn a_join_in_the_open_fills() {
        let at = |x: usize, y: usize| y * W + x;
        let walls = [at(40, 40), at(41, 41)];
        let field: Vec<usize> = (30..=50)
            .flat_map(|y| (30..=50).map(move |x| y * W + x))
            .filter(|t| !walls.contains(t))
            .collect();
        let tiles = joined(&field);
        let filled = [at(41, 40), at(40, 41)]
            .iter()
            .filter(|&&t| tiles[t] == TILE_WALL)
            .count();
        assert_eq!(filled, 1);
    }
}
