//! Fire: the volcano's lava field (P-MAP-LAVA-1; before it P-MAPGEN-SIG-FIRE-1 and P-MAPGEN-SIG-SCALE-4; no legacy
//! counterpart, DEV-020). The cone is the owner's drawing (`volcano.txt`), landed by the generic stamp from its table
//! entry (`spec::specs`) in the Fire site's inner rect. The lava below it is not drawn: `streams` lays one flow from each
//! outlet run of the landed drawing (the entrance tiles of its front row, in grid order), as `flow::lay` shapes it.
//! Per run in grid order it writes the flow (`LavaStream`), then that flow's ponds (`LavaPool`: none, one or several),
//! each with the ember floor nearest to it. Streams and pools own LOW lava and ember floor, nothing else.
//!
//! The field keeps to free ground (`free`: the zone's floor outside the camp halos and every apron marked so far, off
//! the cone). `streams` takes the first of `LavaField::tries` tries that comes out: the zone's lava in `lava_budget`, the
//! zone's floor not split, and a short enough way round every flow. With none of them the attempt is refused.
use super::blueprint::{Blueprint, Cell, Landing};
use super::spec::Spec;
use super::{at, flow, pick, Built, Owned, Piece, Site, TerrainCodes};
use crate::map::{TILE_FLOOR, TILE_LOW};
use crate::mapdata::{FeatureJob, FeatureKind};
use crate::mapgen::coliseum::{H, W};
use crate::rng::{hash_seed, Mulberry32};

/// The volcano's lava field, laid from the outlet runs of the drawing `bp` stamped at `landing` (entry `spec`), appended
/// to `built` after the cone in grid order (per run its stream, then its ponds); `None` refuses the attempt. Draws: one
/// length per run, in grid order (as drawn, whatever the mirror makes of them on the map), from its `outlet_len` range,
/// before anything can refuse; nothing else draws. The rest varies with `key`, the attempt's own (`flow::lay`). `s` must
/// be unconfined (`Site::inner` `None`): the flows leave the site.
pub(super) fn streams(
    s: &Site<'_>,
    rng: &mut Mulberry32,
    bp: &Blueprint,
    spec: &Spec,
    landing: &Landing,
    built: &mut Built,
    key: u32,
) -> Option<()> {
    let d = &s.ctx.rules;
    let codes = &s.ctx.codes;
    let want: Vec<i32> = d
        .outlet_len
        .iter()
        .map(|&(lo, hi)| lo + pick(rng, (hi - lo + 1).max(1) as usize) as i32)
        .collect();
    // The outlet runs: the entrance tiles on the front row, ascending gx, split where gx skips.
    let front_row = bp.size().1 - 1;
    let mut runs: Vec<Vec<Cell>> = Vec::new();
    for g in bp
        .entrance(spec.entrance)
        .into_iter()
        .filter(|g| g.1 == front_row)
    {
        match runs.last_mut() {
            Some(r) if r.last().is_some_and(|p| p.0 + 1 == g.0) => r.push(g),
            _ => runs.push(vec![g]),
        }
    }
    if runs.len() != d.outlet_len.len() {
        return None;
    }
    let mut cone = vec![0u8; W * H];
    let mut solid = Vec::new();
    let mut cone_lava = 0usize;
    for &(i, tile, _) in built.pieces.iter().flat_map(|p| &p.cells) {
        cone[i] = 1;
        solid.push(i);
        cone_lava += usize::from(tile == TILE_LOW);
    }
    let before = s.floor_pieces(&[]);
    let (o, q) = (landing.orientation, landing.footprint);
    let outlets: Vec<flow::Outlet> = runs
        .iter()
        .map(|run| flow::Outlet {
            tiles: run.iter().map(|&g| landing.tile(g)).collect(),
            out: o.front,
        })
        .collect();
    let foot = flow::Foot {
        boxed: (q.x, q.y, q.x + q.w as i32 - 1, q.y + q.h as i32 - 1),
        outlets: &outlets,
        u: o.front,
        r: o.turn((1, 0)),
        cone: &cone,
    };
    let most = d.lava_budget.1.saturating_sub(cone_lava);
    let field = (0..d.field.tries).find_map(|t| {
        let f = flow::lay(s, &foot, &want, most, hash_seed(key, t, 0, 0))?;
        let lava: Vec<usize> = f.lava().collect();
        if !(d.lava_budget.0..=d.lava_budget.1).contains(&(cone_lava + lava.len())) {
            return None;
        }
        let shut = [&solid[..], &lava, &f.rock].concat();
        (s.floor_pieces(&shut) <= before
            && flow::detour(s.tiles, &lava, &shut, d.field.detour) <= d.field.detour)
            .then_some(f)
    })?;
    // The bodies in the order they are written, each with its anchor: the stream's tile nearest its outlets, the pond's
    // nearest its middle.
    let xy = |i: usize| ((i % W) as i32, (i / W) as i32);
    let far = |i: usize, p: Cell| (xy(i).0 - p.0).pow(2) + (xy(i).1 - p.1).pow(2);
    let nearest =
        |cells: &[usize], p: Cell| cells.iter().map(|&i| far(i, p)).min().unwrap_or(i32::MAX);
    let mut bodies: Vec<(FeatureKind, Cell, Vec<usize>)> = Vec::new();
    for (k, stream) in field.streams.into_iter().enumerate() {
        let first = *stream
            .iter()
            .min_by_key(|&&i| far(i, outlets[k].tiles[0]))?;
        bodies.push((FeatureKind::LavaStream, xy(first), stream));
        for (_, pond) in field.ponds.iter().filter(|p| p.0 == k) {
            let n = pond.len() as i32;
            let sum = pond
                .iter()
                .fold((0, 0), |a, &i| (a.0 + xy(i).0, a.1 + xy(i).1));
            let middle = *pond
                .iter()
                .min_by_key(|&&i| far(i, (sum.0 / n, sum.1 / n)))?;
            bodies.push((FeatureKind::LavaPool, xy(middle), pond.clone()));
        }
    }
    let mut cells: Vec<Vec<(usize, u8, u8)>> = bodies
        .iter()
        .map(|b| b.2.iter().map(|&i| (i, TILE_LOW, codes.lava)).collect())
        .collect();
    for &i in &field.ember {
        let k = (0..bodies.len()).min_by_key(|&k| nearest(&bodies[k].2, xy(i)))?;
        cells[k].push((i, TILE_FLOOR, codes.ember));
    }
    built.pieces.extend(
        bodies
            .into_iter()
            .zip(cells)
            .map(|((kind, anchor, _), cells)| Piece {
                kind,
                job: FeatureJob::Crossing,
                anchor,
                cells,
                clear: Vec::new(),
            }),
    );
    Some(())
}

/// What `SignatureContext::intact` accepts on the tiles the volcano's streams and pools own (no drawing writes them;
/// the cone's own pairs come from its legend): a stream's or a pool's LOW lava or its ember floor.
pub(super) fn owned(codes: &TerrainCodes) -> Vec<(FeatureKind, Owned)> {
    let body = vec![
        (TILE_LOW, Some(codes.lava)),
        (TILE_FLOOR, Some(codes.ember)),
    ];
    vec![
        (FeatureKind::LavaStream, body.clone()),
        (FeatureKind::LavaPool, body),
    ]
}

/// Ground a lava or ember tile may take: this zone's free floor (`Site::floor`, unconfined) outside the camp halos and
/// every apron marked so far. Not the legacy landmark protection (`Site::ground` also asks for it: the camp clearings
/// grown by `landmark_clearing_margin`): the camps keep only their halos out of the reserved site, so that protection
/// reaches into the site's apron ring and covers the ground in front of the outlets, where the streams must start
/// (P-MAPGEN-SIG-SCALE-4, measured on seeds 1-64: with it, the middle stream is refused on nearly every attempt). The
/// halo, which the certifier asks for, still holds everywhere.
pub(super) fn free(s: &Site<'_>, x: i32, y: i32) -> bool {
    s.floor(x, y) && {
        let i = at(x, y).unwrap();
        s.halo[i] == 0 && s.apron[i] == 0
    }
}

// The five helpers below measure a straight two-tile stream; only the unit test reads them.

/// The oracle's length of a stream (path tiles): 1 + the fewest 8-connected steps through its lava `cells` from a tile
/// touching (Chebyshev distance at most 1) a tile of its run to a tile touching its pool's lava; `None` when no tile
/// touches either, or they are not joined. A straight stream n tiles long, two wide, measures n.
#[cfg(test)]
fn length(cells: &[usize], run: &[Cell], pool: &[usize]) -> Option<i32> {
    let xy = |i: usize| ((i % W) as i32, (i / W) as i32);
    let close = |a: Cell, b: Cell| (a.0 - b.0).abs().max((a.1 - b.1).abs()) <= 1;
    let pts: Vec<Cell> = cells.iter().map(|&i| xy(i)).collect();
    let ends: Vec<Cell> = pool.iter().map(|&i| xy(i)).collect();
    let mut dist: Vec<i32> = vec![0; pts.len()];
    let mut queue: Vec<usize> = Vec::with_capacity(pts.len());
    for (k, &p) in pts.iter().enumerate() {
        if run.iter().any(|&q| close(p, q)) {
            dist[k] = 1;
            queue.push(k);
        }
    }
    let mut head = 0;
    while head < queue.len() {
        let k = queue[head];
        head += 1;
        if ends.iter().any(|&q| close(pts[k], q)) {
            return Some(dist[k]);
        }
        for (j, &q) in pts.iter().enumerate() {
            if dist[j] == 0 && close(pts[k], q) {
                dist[j] = dist[k] + 1;
                queue.push(j);
            }
        }
    }
    None
}

/// The 4-connected pieces of `cells` (a stream that is more than one is a ford).
#[cfg(test)]
fn pieces4(cells: &[usize]) -> usize {
    let mut seen = vec![false; cells.len()];
    let mut pieces = 0;
    for s in 0..cells.len() {
        if seen[s] {
            continue;
        }
        pieces += 1;
        seen[s] = true;
        let mut stack = vec![s];
        while let Some(k) = stack.pop() {
            let (x, y) = ((cells[k] % W) as i32, (cells[k] / W) as i32);
            for (j, &c) in cells.iter().enumerate() {
                let (cx, cy) = ((c % W) as i32, (c / W) as i32);
                if !seen[j] && (cx - x).abs() + (cy - y).abs() == 1 {
                    seen[j] = true;
                    stack.push(j);
                }
            }
        }
    }
    pieces
}

/// The first tile of `cells` that keeps the stream from being two tiles wide, with the reason: `Some(axis)` for a neck
/// (its run of stream tiles along `axis`, 0 = x, 1 = y, is 1 while the run along the other axis is 3 or more), `None`
/// for a tile in no 2x2 window holding 3 stream tiles.
#[cfg(test)]
fn first_thin(cells: &[usize]) -> Option<((i32, i32), Option<usize>)> {
    let has = |q: (i32, i32)| at(q.0, q.1).is_some_and(|i| cells.contains(&i));
    let run = |c: (i32, i32), d: (i32, i32)| {
        let mut n = 1;
        for s in [1, -1] {
            let mut p = (c.0 + s * d.0, c.1 + s * d.1);
            while has(p) {
                n += 1;
                p = (p.0 + s * d.0, p.1 + s * d.1);
            }
        }
        n
    };
    cells.iter().find_map(|&i| {
        let c = ((i % W) as i32, (i / W) as i32);
        let (rx, ry) = (run(c, (1, 0)), run(c, (0, 1)));
        if rx.min(ry) == 1 && rx.max(ry) >= 3 {
            return Some((c, Some(usize::from(rx != 1))));
        }
        let window = window_offsets().iter().any(|&(ox, oy)| {
            window_tiles()
                .iter()
                .filter(|&&(dx, dy)| has((c.0 + ox + dx, c.1 + oy + dy)))
                .count()
                >= 3
        });
        (!window).then_some((c, None))
    })
}

/// The offsets of the four 2x2 windows holding a tile (geometry, not a tunable: no content entry).
#[cfg(test)]
fn window_offsets() -> [(i32, i32); 4] {
    [(0, 0), (-1, 0), (0, -1), (-1, -1)]
}

/// The tiles of a 2x2 window from its offset.
#[cfg(test)]
fn window_tiles() -> [(i32, i32); 4] {
    [(0, 0), (1, 0), (0, 1), (1, 1)]
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::mapdata::Zone;

    /// The streams as the Landmarks phase lays them, whether or not the attempt later certifies: on every attempt of
    /// seeds 1-12, attempts 0-5, whose Landmarks phase places the volcano, the Fire frame writes the volcano, then
    /// stream and pool per outlet run in grid order; each stream's lava touches its own run only, is one 4-connected
    /// band two tiles wide, measures (`length`) inside its run's `outlet_len` range against its own pool, the middle
    /// strictly the longest; no stream or pool touches another's lava. At least one attempt places it.
    #[test]
    fn landmarks_phase_streams_keep_the_volcano_guarantees() {
        use crate::mapgen::attempt::{begin_attempt_signature, AttemptContext};
        use crate::mapgen::landmarks::{recipes::Recipes, stage::StageContext};
        use FeatureKind::{LavaPool, LavaStream, Volcano};
        let fixed = crate::mapgen::coliseum::fixed_layout();
        let context = AttemptContext::new(&fixed);
        let signature = super::super::SignatureContext::new(&fixed);
        let d = *signature.definition();
        let close = |a: Cell, b: Cell| (a.0 - b.0).abs().max((a.1 - b.1).abs()) <= 1;
        let xy = |i: usize| ((i % W) as i32, (i / W) as i32);
        let mut placed = 0;
        for seed in 1..=12 {
            for n in 0..6 {
                let Some(frame) = begin_attempt_signature(&context, seed, n, true).expect("prefix")
                else {
                    continue;
                };
                let Some(mut stage) = StageContext::new(&fixed)
                    .apply(&frame, &Recipes::default())
                    .expect("stage")
                else {
                    continue;
                };
                let Some(p) = signature
                    .apply_only(&frame, &mut stage, Zone::Fire)
                    .expect("input")
                else {
                    continue;
                };
                placed += 1;
                let f = &p.frames[0];
                let kinds: Vec<FeatureKind> = f.features.iter().map(|&(k, _)| k).collect();
                assert_eq!(
                    kinds,
                    [Volcano, LavaStream, LavaPool, LavaStream, LavaPool, LavaStream, LavaPool],
                    "seed {seed} attempt {n}"
                );
                let runs: Vec<Vec<Cell>> = f
                    .marks
                    .chunks(2)
                    .map(|c| c.iter().map(|m| (m.tile.x, m.tile.y)).collect())
                    .collect();
                let fire: Vec<usize> = (0..stage.state.features.len())
                    .filter(|&k| {
                        stage.state.features[k].zone == Zone::Fire
                            && matches!(stage.state.features[k].kind, LavaStream | LavaPool)
                    })
                    .collect();
                let lava = |k: usize| -> Vec<usize> {
                    (0..W * H)
                        .filter(|&i| {
                            usize::from(stage.state.feature_owner[i]) == k + 1
                                && stage.state.tiles[i] == TILE_LOW
                        })
                        .collect()
                };
                let bodies: Vec<(Vec<usize>, Vec<usize>)> =
                    fire.chunks(2).map(|c| (lava(c[0]), lava(c[1]))).collect();
                let mut lens = Vec::new();
                for (r, (s, pool)) in bodies.iter().enumerate() {
                    let touched: Vec<usize> = (0..runs.len())
                        .filter(|&q| s.iter().any(|&i| runs[q].iter().any(|&t| close(xy(i), t))))
                        .collect();
                    assert_eq!(touched, [r], "seed {seed} attempt {n}: stream {r} runs");
                    assert_eq!(pieces4(s), 1, "seed {seed} attempt {n}: stream {r} ford");
                    assert!(
                        first_thin(s).is_none(),
                        "seed {seed} attempt {n}: stream {r} thin"
                    );
                    let len = length(s, &runs[r], pool).expect("joined");
                    let (lo, hi) = d.outlet_len[r];
                    assert!(
                        (lo..=hi).contains(&len),
                        "seed {seed} attempt {n}: stream {r} length {len}"
                    );
                    lens.push(len);
                }
                assert!(
                    lens[1] > lens[0] && lens[1] > lens[2],
                    "seed {seed} attempt {n}: {lens:?}"
                );
                for a in 0..bodies.len() {
                    for b in a + 1..bodies.len() {
                        let (x, y) = (&bodies[a], &bodies[b]);
                        let touch =
                            x.0.iter()
                                .chain(&x.1)
                                .any(|&i| y.0.iter().chain(&y.1).any(|&j| close(xy(i), xy(j))));
                        assert!(!touch, "seed {seed} attempt {n}: bodies {a} and {b} touch");
                    }
                }
            }
        }
        assert!(placed > 0, "no attempt placed the volcano");
        eprintln!("volcano placed on {placed} of 72 attempts");
    }
}
