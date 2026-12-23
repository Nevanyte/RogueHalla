//! Corner-only joins of ordinary walls.
use super::{distance, field::around};
use crate::map::{TILE_FLOOR, TILE_WALL};
use crate::mapgen::{
    coliseum::{H, W},
    repair,
};

/// Fill one of the two open tiles of every pair of wall tiles that meet only at a corner. No body passes such a join, so
/// no route closes; reserved tiles are never filled.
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
                .filter(|&t| free(state, input, nets, pool5, t))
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

fn free(
    state: &repair::State,
    input: &repair::Input<'_>,
    nets: &repair::Nets,
    pool5: &[u8],
    t: usize,
) -> bool {
    (1..=5).contains(&state.region_grid[t])
        && state.tiles[t] == TILE_FLOOR
        && nets.before_nets[t] == TILE_FLOOR
        && state.terrain[t] == 0
        && state.feature_owner[t] == 0
        && input.protect[t] == 0
        && input.landmark_box[t] == 0
        && pool5[t] == 0
        && input
            .crates_by_zone
            .iter()
            .flatten()
            .all(|&q| distance(t, q) > 1)
}
