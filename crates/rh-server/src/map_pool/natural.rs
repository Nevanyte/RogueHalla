//! Opt-in local Grand geography. Only the public layout seed can be fixed.
//! The pool never sees private draws. Admission still prepares the selected board.
use super::{
    admit_made, dress_export, fresh_seed, into_arena, Arena, MadeMap, MapMaker, MapPool,
    MapPoolOptions, StyledMaker, MAP_FALLBACK_SEEDS,
};
use std::sync::Arc;

pub struct NaturalMaker;

impl MapMaker for NaturalMaker {
    fn make(&self, seed: u32) -> Result<Option<Arena>, String> {
        self.quest_map_style()
            .generate(seed, true)?
            .map(into_arena)
            .transpose()
    }

    fn make_dressed(&self, seed: u32) -> Result<Option<MadeMap>, String> {
        self.quest_map_style()
            .generate(seed, true)?
            .map(|export| dress_export(export, true))
            .transpose()
    }

    fn quest_map_style(&self) -> StyledMaker {
        StyledMaker {
            signature: true,
            grand_coliseum: true,
        }
    }

    fn natural_geography(&self) -> bool {
        true
    }
}

impl MapPool {
    #[cfg(test)]
    pub(super) fn take_selected(
        &self,
    ) -> (
        super::MapAssets,
        super::Served,
        Vec<rh_sim::mapdata::ZoneAnchor>,
    ) {
        let (map, served) = self.take_served();
        (map, served, Vec::new())
    }

    #[cfg(test)]
    pub(super) fn take_for_board(
        &self,
        secrets: rh_sim::Secrets,
    ) -> Result<(super::MapAssets, super::Served), String> {
        let (map, served) = self.take_served();
        Ok((self.prepare_board(map, secrets)?, served))
    }
    /// Certify the cold-start map up front. A fixed public seed uses only this
    /// allocation, without a worker. Random games also warm the usual worker pool.
    pub fn start_natural(review: Option<u32>) -> Result<Self, String> {
        let mut opts = MapPoolOptions::default();
        if review.is_some() {
            opts.target = 0;
        }
        for _ in 0..MAP_FALLBACK_SEEDS {
            let seed = review.unwrap_or_else(fresh_seed);
            if let Some(made) = NaturalMaker.make_dressed(seed)? {
                let assets = admit_made(made)?;
                let mut pool =
                    Self::with(assets, Arc::new(NaturalMaker), Box::new(fresh_seed), opts);
                pool.review_seed = review;
                return Ok(pool);
            }
            if review.is_some() {
                break;
            }
        }
        Err("no certified natural Grand map for the requested layout".into())
    }
}
