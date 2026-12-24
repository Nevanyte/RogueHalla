//! Only the public layout seed can be fixed. Prepare any private board after
//! removing the certified public candidate from the shared queue.
use super::{
    admit_made,
    atlas::{fresh_entropy, Atlas},
    dress_export, fresh_seed, into_arena, prepare_selected, Arena, MadeMap, MapAssets, MapMaker,
    MapPool, MapPoolOptions, Served, StyledMaker, MAP_FALLBACK_SEEDS,
};
use rh_sim::mapdata::MapExport;
use std::sync::Arc;

pub struct NaturalMaker;

impl NaturalMaker {
    /// The certified natural map for `seed` as the generator writes it, anchors included: what `map_atlas` saves.
    pub fn export(&self, seed: u32) -> Result<Option<MapExport>, String> {
        self.quest_map_style().generate(seed, true)
    }
}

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
    /// Make any changes only on the joining room's copy. Return the identity
    /// of the selected candidate separately from the board's final public map.
    pub(crate) fn take_for_board(
        &self,
        secrets: rh_sim::Secrets,
    ) -> Result<(MapAssets, Served), String> {
        if let Some(saved) = &self.saved {
            let taken = saved.take_for_board(secrets)?;
            self.shared.lock().stats.served += 1;
            return Ok(taken);
        }
        let (map, served, anchors) = self.take_selected();
        let maker = &self.shared.maker;
        let assets = prepare_selected(
            map,
            secrets,
            maker.quest_map_style(),
            maker.natural_geography(),
            anchors,
        )?;
        Ok((assets, served))
    }

    /// The server's natural maps: a fixed public seed generated live, else the saved maps (P-MAP-ATLAS-1).
    pub fn start_natural(review: Option<u32>) -> Result<Self, String> {
        match review {
            Some(_) => Self::generating(review),
            None => Self::start_atlas(Atlas::embedded()?, Box::new(fresh_entropy)),
        }
    }

    /// Development only (`--natural-live`): random natural maps from the live generator.
    pub fn start_natural_live() -> Result<Self, String> {
        Self::generating(None)
    }

    /// Certify the cold-start map up front. A fixed public seed uses only this
    /// allocation, without a worker. Random games also warm the usual worker pool.
    fn generating(review: Option<u32>) -> Result<Self, String> {
        let mut opts = MapPoolOptions::default();
        if review.is_some() {
            opts.target = 0;
        }
        for _ in 0..MAP_FALLBACK_SEEDS {
            let seed = review.unwrap_or_else(fresh_seed);
            if let Some(made) = NaturalMaker.make_dressed(seed)? {
                let anchors = made.anchors.clone();
                let assets = admit_made(made)?;
                let mut pool =
                    Self::with(assets, Arc::new(NaturalMaker), Box::new(fresh_seed), opts);
                pool.review_seed = review;
                pool.cold_anchors = anchors;
                return Ok(pool);
            }
            if review.is_some() {
                break;
            }
        }
        Err("no certified natural Grand map for the requested layout".into())
    }
}
