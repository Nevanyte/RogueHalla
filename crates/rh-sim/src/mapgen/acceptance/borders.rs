//! How straight the borders between two regions run.
use super::{limits, Problem, Rule};
use crate::mapdata::GameMapData;
use crate::mapgen::coliseum::{H, W};

/// Shortest run that counts as straight, in tile edges.
fn straight() -> usize {
    6
}

/// The borders between the five regions of a finished map, in tile edges.
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct BorderRuns {
    pub edges: usize,
    /// Edges that lie in straight runs of at least six.
    pub straight: usize,
    pub longest: usize,
    /// The tiles on one side of every run longer than the limit.
    pub long: Vec<Vec<usize>>,
}

impl BorderRuns {
    /// Edges in straight runs, of a hundred.
    pub fn share(&self) -> f64 {
        100.0 * self.straight as f64 / self.edges.max(1) as f64
    }
}

/// P-MAP-NATURAL-2 asks for a share of at most 42 and no run over 40 on a map; over seeds 1-200 half the maps without contours
/// have a share above 53, half of those with them one under 26. The two overlap: that no contour held is known for certain
/// only from `AttemptReport::straight_borders`.
pub fn border_runs(map: &GameMapData) -> BorderRuns {
    runs_of(&map.region_grid)
}
fn runs_of(zone: &[u8]) -> BorderRuns {
    let mut out = BorderRuns::default();
    if zone.len() != W * H {
        return out;
    }
    let region = |t: usize| (1..=5).contains(&zone[t]);
    for (across, along, lines, length) in [(W, 1, H - 1, W), (1, W, W - 1, H)] {
        for line in 0..lines {
            let mut run = Vec::new();
            for k in 0..=length {
                let t = line * across + k * along;
                if k < length && region(t) && region(t + across) && zone[t] != zone[t + across] {
                    run.push(t);
                    continue;
                }
                let n = run.len();
                out.edges += n;
                out.straight += if n >= straight() { n } else { 0 };
                out.longest = out.longest.max(n);
                if n > limits().straight_run {
                    out.long.push(std::mem::take(&mut run));
                }
                run.clear();
            }
        }
    }
    out
}

pub(super) fn problems(b: &BorderRuns) -> Vec<Problem> {
    let limit = limits();
    let mut out = Vec::new();
    if b.share() > limit.straight_share {
        let what = format!(
            "{:.0} of 100 tiles of border lie in straight runs, {:.0} at most",
            b.share(),
            limit.straight_share
        );
        out.push(Problem::new(Rule::Borders, "border-share", what, &[]));
    }
    for run in &b.long {
        let what = format!(
            "a border runs straight for {} tiles, {} at most",
            run.len(),
            limit.straight_run
        );
        out.push(Problem::new(Rule::Borders, "border-run", what, run));
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    /// A ruled border counts whole, one that steps every third tile not at all, and the arena's rim is no border.
    #[test]
    fn a_ruled_border_is_told_from_one_that_steps() {
        let grid = |edge: &dyn Fn(usize) -> usize| -> Vec<u8> {
            (0..W * H)
                .map(|t| match (t % W, t / W) {
                    (0, _) | (_, 0) => 0,
                    (_, y) if y >= 100 => 6,
                    (x, y) => 1 + u8::from(x >= edge(y)),
                })
                .collect()
        };
        let ruled = runs_of(&grid(&|_| 80));
        assert_eq!((ruled.edges, ruled.straight, ruled.longest), (99, 99, 99));
        assert_eq!(ruled.long.iter().map(Vec::len).collect::<Vec<_>>(), [99]);
        let steps = runs_of(&grid(&|y| 60 + y / 3));
        assert_eq!((steps.straight, steps.longest), (0, 3));
        assert_eq!(runs_of(&[1; 9]), BorderRuns::default());
    }
}
