use super::{Arena, MadeMap, MapMaker, MapPool, StyledMaker};
pub struct NaturalMaker;
impl MapMaker for NaturalMaker {
    fn make(&self, seed: u32) -> Result<Option<Arena>, String> {
        self.quest_map_style().make(seed)
    }
    fn make_dressed(&self, seed: u32) -> Result<Option<MadeMap>, String> {
        self.quest_map_style().make_dressed(seed)
    }
    fn quest_map_style(&self) -> StyledMaker {
        StyledMaker {
            signature: true,
            grand_coliseum: true,
        }
    }
}
impl MapPool {
    pub fn start_natural(_review: Option<u32>) -> Result<Self, String> {
        Err("not yet available".into())
    }
}
