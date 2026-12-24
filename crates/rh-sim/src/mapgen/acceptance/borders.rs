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

pub fn border_runs(map: &GameMapData) -> BorderRuns {
    let zone = &map.region_grid;
    let mut out = BorderRuns::default();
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
