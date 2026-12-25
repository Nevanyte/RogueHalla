//! The actual thirteen-stage attempt, with plain and five-faction styled entry points.
//! Default faction landmarks and elite bushes remain enabled. No I/O, clock, entropy or global cache.
use super::{
    attempt, bushes,
    coliseum::{FixedLayout, TilePt, H, W},
    landmarks::{recipes, signature, stage},
    records, repair, spawns, spots, style_runtime, style_zones, tail, terrain_gate, zones,
};
use crate::constants::{PLAYER_RADIUS, TILE};
use crate::map::TileMap;
use crate::mapdata::{GameMapData, MapProp, WorldPt, Zone};
use crate::math::Vec2;
use crate::pathfind::Pathfinder;
use crate::rng::Mulberry32;
pub mod plague_pools;
#[cfg(test)]
mod plague_pools_tests;
mod rules;
mod shelter;
mod style_contract;
#[cfg(test)]
mod style_contract_tests;
pub use rules::{default_definition, visit_content, Definition, DEFAULT_DEFINITION};
#[derive(Clone, Copy, Debug, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct Options {
    pub decor: bool,
    pub shape_gates: bool,
    pub bushes: bool,
    /// Signature landmarks (P-MAPGEN-SIGNATURE-CORE-1, owner rules G1-G8): the Landmarks phase also places each zone's
    /// signature landmark and the finished map carries the zone anchors. Styled attempts only. Off by default and
    /// absent from stored options, so every legacy-mode map is byte-identical (G8).
    #[serde(default)]
    pub signature: bool,
}
impl Default for Options {
    fn default() -> Self {
        Self {
            decor: true,
            shape_gates: true,
            bushes: true,
            signature: false,
        }
    }
}
#[derive(Clone, Copy, Debug, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
pub enum Phase {
    Prefix,
    Landmarks,
    Spawns,
    Styler,
    Nets,
    Crates,
    Post,
    Terrain,
    Ground,
    Bushes,
    SpawnGate,
    Records,
    Gates,
}
#[derive(Clone, Debug, PartialEq, serde::Serialize, serde::Deserialize)]
#[serde(rename_all = "camelCase", deny_unknown_fields)]
pub struct Trace {
    pub phase: Phase,
    pub continuation: [u32; 4],
    pub pool: Vec<usize>,
}
#[derive(Clone, Debug, PartialEq, Eq, serde::Serialize, serde::Deserialize)]
pub enum Refusal {
    Prefix,
    Landmarks,
    SpawnPool,
    StyleBreach(String),
    Repair(repair::Refusal),
    Crates,
    Ground,
    SpawnWalk,
    SpawnRatio,
    Features,
    Shape(String),
    Terrain,
    /// The signature step found no legal landmark site for a zone, refused in the Landmarks phase before spawns and
    /// stylers (only with `Options::signature`). A finished map discarded later is `SignatureDiscarded`.
    Signature,
    /// A signature map discarded by the end-of-attempt check, after records: a landmark no longer whole
    /// (`SignatureContext::intact`: owned tiles, entrances), a styler feature in an apron, a landmark in another
    /// landmark's apron, or a strict certifier failure (only with `Options::signature`). Checked before the stylers'
    /// guarantees (`Guarantee`).
    SignatureDiscarded,
    /// A styler could not build round a signature landmark in its zone (`style_runtime::Error::Landmark`), refused in
    /// the Styler phase before the Styler trace and the style contract; the next attempt is tried. Only with
    /// `Options::signature`. Every other styler error still fails the call (`Error::Style`).
    StyleLandmark,
    /// P-MAPGEN-GUARANTEES-1: a signature map discarded at the end of the attempt, after records, `intact` and the
    /// certifier, because the end-of-attempt guarantee `rule` of `zone`'s styler fails on the finished map
    /// (`style_zones::guarantees`; only with `Options::signature`). The landmark frames run in placement order
    /// (`signature::reserved_zones`), each zone's list in order; the first failure is reported. Today: Plague
    /// `"pool-walks"`, `"pool-wet"`; Frost `"lake-at-mouth"`.
    Guarantee {
        zone: Zone,
        rule: &'static str,
    },
}
#[derive(Debug)]
pub enum Error {
    Input(attempt::AttemptInputError),
    Definition,
    Style(style_runtime::Error),
    Leaf(&'static str),
    AttemptRefused(Refusal),
    Exhausted,
}
#[derive(Debug)]
pub struct AttemptReport {
    pub map: Option<GameMapData>,
    pub refusal: Option<Refusal>,
    /// Natural geography was to redraw the region borders and no contour held the partition's limits, so the map keeps
    /// the old straight ones. Not part of the map: whoever chooses maps asks for the attempt again
    /// (`styled_attempt_with_trace(seed, map.attempt, ..)`).
    pub straight_borders: bool,
}
impl AttemptReport {
    fn refused(why: Refusal) -> Self {
        Self {
            map: None,
            refusal: Some(why),
            straight_borders: false,
        }
    }
}
/// Immutable derived contexts and parsed recipes are reused by every attempt. The fixed layout is caller-owned.
pub struct Pipeline<'f> {
    sheltered_camps: bool,
    natural: super::geography::Parts,
    fixed: &'f FixedLayout,
    prefix: attempt::AttemptContext<'f>,
    landmarks: stage::StageContext<'f>,
    signature: signature::SignatureContext<'f>,
    spawns: spawns::SpawnContext<'f>,
    zones: zones::ZoneContext<'f>,
    recipes: recipes::Recipes<'static>,
    shared: stage::Definitions<'static>,
    limits: Definition,
    spots: spots::Definition,
    bushes: bushes::BushDefinition,
    tail: tail::Definition,
    terrain: terrain_gate::TerrainGateDefinition<'static>,
    records: records::Definition<'static>,
    terrain_on: Vec<Option<u8>>,
    styles: style_zones::Registry<'f>,
    /// Test seam (P-MAPGEN-STYLE-REFUSE-1): the styler pass of attempt `.0` returns `.1` instead of its own result.
    #[cfg(test)]
    style_fault: Option<(u64, style_runtime::Error)>,
    /// The stylers' end-of-attempt guarantees by zone: `style_zones::guarantees`, or a test seam's list
    /// (`with_guarantees`).
    guarantees: fn(Zone) -> &'static [style_zones::Guarantee],
}
impl<'f> Pipeline<'f> {
    /// Add weathered contacts and sheltered packs only on decor-free signature maps.
    pub fn with_natural_geography(mut self) -> Self {
        self.natural = super::geography::Parts::all();
        self
    }

    /// Only the named steps of natural geography: maps with and without one step can be compared.
    pub fn with_natural_parts(mut self, parts: super::geography::Parts) -> Self {
        self.natural = parts;
        self
    }

    /// Opt into local cover for ordinary packs on styled signature maps.
    pub fn with_sheltered_camps(mut self) -> Self {
        self.sheltered_camps = true;
        self
    }

    /// Test seam (P-MAPGEN-STYLE-REFUSE-1): every attempt runs as usual, but the styler pass of attempt `attempt`
    /// returns `error` after it has run, as a styler returning that error would.
    #[cfg(test)]
    pub(crate) fn with_style_fault(mut self, attempt: u64, error: style_runtime::Error) -> Self {
        self.style_fault = Some((attempt, error));
        self
    }
    pub fn new(fixed: &'f FixedLayout) -> Self {
        Self::from_definition(fixed, &default_definition()).expect("default orchestration bounds")
    }
    pub fn from_definition(fixed: &'f FixedLayout, d: &Definition) -> Result<Self, Error> {
        if d.certified_attempts == 0
            || d.certified_attempts > d.generate_attempts
            || d.generate_attempts > 64
            || d.features_max > u16::MAX as usize
        {
            return Err(Error::Definition);
        }
        let shared = stage::Definitions::default();
        let terrain = terrain_gate::default_definition();
        // P-MAPGEN-SIG-RESERVE-1: one signature definition for the Prefix's site reservation and the Landmarks phase.
        let sites = signature::DEFAULT_DEFINITION;
        Ok(Self {
            sheltered_camps: false,
            natural: super::geography::Parts::none(),
            fixed,
            prefix: attempt::AttemptContext::from_definitions(
                fixed,
                &attempt::default_definition(),
                &shared.zones,
                &shared.camps,
            )
            .with_signature(&sites),
            landmarks: stage::StageContext::from_definitions(fixed, &shared),
            signature: signature::SignatureContext::from_definition(fixed, &sites),
            spawns: spawns::SpawnContext::from_definitions(
                fixed,
                &shared.spawns,
                &shared.fixed,
                &shared.zones,
                &shared.camps,
            ),
            zones: zones::ZoneContext::from_definition(fixed, &shared.zones),
            recipes: recipes::Recipes::default(),
            shared,
            limits: *d,
            spots: spots::default_definition(),
            bushes: bushes::default_definition(),
            tail: tail::default_definition(),
            terrain,
            records: records::default_definition(),
            terrain_on: terrain.kinds.iter().map(|k| k.tile).collect(),
            styles: style_zones::Registry::new(fixed).map_err(Error::Style)?,
            #[cfg(test)]
            style_fault: None,
            guarantees: style_zones::guarantees,
        })
    }
    /// Test seam (P-MAPGEN-GUARANTEES-1): the end of an option-on attempt runs `lookup`'s guarantees instead of the
    /// registered ones (`style_zones::guarantees`).
    #[cfg(test)]
    pub(crate) fn with_guarantees(
        mut self,
        lookup: fn(Zone) -> &'static [style_zones::Guarantee],
    ) -> Self {
        self.guarantees = lookup;
        self
    }
    pub fn plain_attempt(
        &self,
        seed: i64,
        number: u64,
        options: Options,
    ) -> Result<Option<GameMapData>, Error> {
        Ok(self
            .build_attempt(seed, number, options, false, &mut |_, _, _| {})?
            .map)
    }
    pub fn plain_attempt_with_trace(
        &self,
        seed: i64,
        number: u64,
        options: Options,
    ) -> Result<(AttemptReport, Vec<Trace>), Error> {
        let mut trace = Vec::new();
        let report =
            self.build_attempt(seed, number, options, false, &mut |phase, rng, pool| {
                let mut next = rng.clone();
                trace.push(Trace {
                    phase,
                    continuation: core::array::from_fn(|_| next.next_u32()),
                    pool: pool.to_vec(),
                });
            })?;
        Ok((report, trace))
    }
    pub fn certified_plain(
        &self,
        seed: i64,
        options: Options,
    ) -> Result<Option<GameMapData>, Error> {
        self.first_plain(seed, self.limits.certified_attempts, options)
    }
    pub fn generate_plain(
        &self,
        seed: i64,
        number: Option<u64>,
        options: Options,
    ) -> Result<GameMapData, Error> {
        if let Some(n) = number {
            let report = self.build_attempt(seed, n, options, false, &mut |_, _, _| {})?;
            return report
                .map
                .ok_or_else(|| Error::AttemptRefused(report.refusal.expect("refused attempt")));
        }
        self.first_plain(seed, self.limits.generate_attempts, options)?
            .ok_or(Error::Exhausted)
    }
    /// Complete source styling; the main map stream is shared with the plain orchestrator.
    pub fn styled_attempt(
        &self,
        seed: i64,
        number: u64,
        options: Options,
    ) -> Result<Option<GameMapData>, Error> {
        Ok(self
            .build_attempt(seed, number, options, true, &mut |_, _, _| {})?
            .map)
    }
    pub fn styled_attempt_with_trace(
        &self,
        seed: i64,
        number: u64,
        options: Options,
    ) -> Result<(AttemptReport, Vec<Trace>), Error> {
        let mut trace = Vec::new();
        let report = self.build_attempt(seed, number, options, true, &mut |phase, rng, pool| {
            let mut next = rng.clone();
            trace.push(Trace {
                phase,
                continuation: core::array::from_fn(|_| next.next_u32()),
                pool: pool.to_vec(),
            });
        })?;
        Ok((report, trace))
    }
    pub fn certified_styled(
        &self,
        seed: i64,
        options: Options,
    ) -> Result<Option<GameMapData>, Error> {
        first_attempt(self.limits.certified_attempts, |n| {
            self.styled_attempt(seed, n, options)
        })
    }
    pub fn generate_styled(
        &self,
        seed: i64,
        number: Option<u64>,
        options: Options,
    ) -> Result<GameMapData, Error> {
        if let Some(n) = number {
            let report = self.build_attempt(seed, n, options, true, &mut |_, _, _| {})?;
            return report
                .map
                .ok_or_else(|| Error::AttemptRefused(report.refusal.expect("refused attempt")));
        }
        first_attempt(self.limits.generate_attempts, |n| {
            self.styled_attempt(seed, n, options)
        })?
        .ok_or(Error::Exhausted)
    }
    fn first_plain(
        &self,
        seed: i64,
        limit: u64,
        options: Options,
    ) -> Result<Option<GameMapData>, Error> {
        first_attempt(limit, |n| self.plain_attempt(seed, n, options))
    }
    /// The settled ground of a natural map's Frost lakes (`style_rime::Bed`): the camps and the borders are fixed, nothing
    /// else stands yet. The cave is landed on a bare copy of the stage to read its mouth.
    fn lake_bed(
        &self,
        frame: &attempt::AttemptFrame,
        key: (u32, u32),
    ) -> Result<Option<super::style_rime::Bed>, Error> {
        let s = &frame.state;
        let bare = self
            .landmarks
            .apply_with(frame, |_, _, _| {})
            .map_err(Error::Input)?;
        let Some(mut bare) = bare else {
            return Ok(None);
        };
        let cave = self
            .signature
            .apply_only(frame, &mut bare, Zone::Frost)
            .map_err(Error::Input)?;
        let slot = s
            .order
            .iter()
            .position(|f| *f == crate::content::FactionId::Frost);
        let (Some(cave), Some(slot)) = (cave, slot) else {
            return Ok(None);
        };
        let clear = vec![0; W * H];
        let camps: Vec<usize> = s.layout.camps.iter().map(|c| c.site).collect();
        let mut hard = self
            .spawns
            .style_protect(&s.layout.camps, &clear, &vec![0; W * H], &clear);
        for t in s.reserved.iter().flat_map(|r| r.plot_tiles()) {
            hard[t] = 1;
        }
        let starts = spawns::starts(
            &self.spawns,
            &spawns::PoolInput {
                tiles: &bare.state.tiles,
                zone: &s.partition.zone,
                landmark_near1: &bare.masks.near1,
                camps: &s.layout.camps,
            },
        );
        Ok(super::style_rime::Bed::plan(
            &super::style_rime::Land {
                fixed: self.fixed,
                tiles: &s.tiles,
                zone: &s.partition.zone,
                slot: slot as u8 + 1,
                camps: &camps,
                hard: &hard,
                anchor: &cave.frames[0].anchor,
                starts: &starts,
                routes: &super::style_rime::Routes::new(self.fixed, &bare.state.tiles),
            },
            crate::rng::hash_seed(key.0, key.1, 0x6265_6400, 0),
        ))
    }
    /// A pool round the Frost lakes: of a few, the first with players at home whose walks are of a length and cross little
    /// water, else the best.
    fn pool_beside(
        &self,
        bed: &super::style_rime::Bed,
        open: spawns::PoolInput<'_>,
        random: &mut impl FnMut() -> f64,
    ) -> Result<Option<spawns::PickedPool>, Error> {
        let pools = super::style_rime::bed_pools();
        let loose = self.spawns.with_least(pools.least);
        let least = self.shared.spawns.pool_min;
        let routes = super::style_rime::Routes::new(self.fixed, open.tiles);
        let home = |t: usize| bed.home(open.zone, t);
        let mut best: Option<(super::style_rime::Worth, spawns::PickedPool)> = None;
        // The walk of the first pool with too few at home; the next are picked on rings round Frost's own ground.
        let mut away = None;
        let mut wet = Vec::new();
        for (n, crossing) in pools.crossing.into_iter().enumerate() {
            // Walks across any water cut the lake: only where no pool was found otherwise.
            if crossing == usize::MAX && best.as_ref().is_some_and(|b| b.0.fair()) {
                break;
            }
            let mut closed = open.landmark_near1.to_vec();
            bed.close_spawns(&routes, crossing, &mut closed);
            if crossing != usize::MAX {
                wet.iter().for_each(|&t: &usize| closed[t] = 1);
            }
            let input = spawns::PoolInput {
                landmark_near1: &closed,
                ..open
            };
            let mut ringed = closed.clone();
            if let Some(walk) = away.filter(|_| crossing != usize::MAX) {
                let mut homes = spawns::starts(&loose, &input);
                homes.retain(|&t| home(t));
                bed.ring_home(&routes, &homes, walk, n, &mut ringed);
            }
            let ring = spawns::PoolInput {
                landmark_near1: &ringed,
                ..open
            };
            let Some(mut pool) = spawns::prepare_and_pick(&loose, &ring, random) else {
                continue;
            };
            let walk = routes.walk(pool.pool[0]);
            let [even, uneven, last] = pools.even;
            spawns::seat_at_home(&loose, &input, &mut pool, home, pools.homes, uneven);
            for (wanted, even) in [(pools.full, even), (pools.enough, uneven), (least, last)] {
                if pool.pool.len() < wanted {
                    spawns::fill_pool(&loose, &input, &mut pool, home, pools.full, even);
                }
            }
            if pool.pool.len() < least {
                if !pool.pool.iter().any(|&t| home(t)) {
                    away = away.or(Some(walk));
                }
                continue;
            }
            let walks = spawn_walks(open.tiles, &pool.pool, self.fixed.inside())?;
            wet.extend(bed.too_wet(&walks));
            let worth = bed.judge(&walks, home);
            if worth.homes < pools.homes {
                away = away.or(Some(walk));
            }
            if best.as_ref().is_none_or(|b| worth > b.0) {
                best = Some((worth, pool));
            }
            if worth.good() {
                break;
            }
        }
        Ok(best.map(|b| b.1))
    }
    // One orchestrator owns both modes, including the same main RNG, original pool masks and tail.
    fn build_attempt(
        &self,
        seed: i64,
        number: u64,
        options: Options,
        styled: bool,
        observe: &mut impl FnMut(Phase, &Mulberry32, &[usize]),
    ) -> Result<AttemptReport, Error> {
        // P-MAPGEN-SIG-RESERVE-1: with the signature option on a styled attempt, the Prefix reserves each styled zone's
        // landmark site before its camps; otherwise this is exactly `begin_attempt`.
        let Some(mut frame) = attempt::begin_attempt_signature(
            &self.prefix,
            seed,
            number,
            options.signature && styled,
        )
        .map_err(Error::Input)?
        else {
            return Ok(AttemptReport::refused(Refusal::Prefix));
        };
        let natural = if options.signature && styled && !options.decor {
            self.natural
        } else {
            super::geography::Parts::none()
        };
        let natural_key = (seed as u32, number as u32);
        let mut straight_borders = false;
        if natural.borders {
            // The Prefix has fixed the camps, the landmark sites and their fans and has made its draws; no reader of the
            // zones has run yet, so the landmark stage, the spawns, the stylers and the repair all see these borders.
            straight_borders = !super::geography::contour_borders(
                &mut frame.state,
                self.fixed,
                &self.zones,
                natural_key,
            );
        }
        observe(Phase::Prefix, &frame.rng, &[]);
        let mut bed = if natural.pools {
            self.lake_bed(&frame, natural_key)?
        } else {
            None
        };
        let Some(mut landmark) = self
            .landmarks
            .apply_with(&frame, |zone, rt, inputs| match &bed {
                // The lake settles Frost's towers; every other zone, and Frost without a lake, keeps its natural siting.
                Some(bed) if zone == Zone::Frost => {
                    self.recipes
                        .towers_beside(rt, inputs, &bed.lake, bed.kept());
                }
                _ if natural.places => {
                    self.recipes
                        .apply_natural(rt, inputs, &frame.state.reserved);
                }
                _ => self.recipes.apply(rt, inputs),
            })
            .map_err(Error::Input)?
        else {
            return Ok(AttemptReport::refused(Refusal::Landmarks));
        };
        // G1/G2: the signature landmarks join the Landmarks phase before spawns and stylers; own stream only (G6).
        let mut placed = if options.signature && styled {
            // The sites were reserved with the definition this phase builds with (`AttemptContext::with_signature`).
            assert_eq!(
                self.prefix.signature_definition(),
                self.signature.definition(),
                "the Prefix and the Landmarks phase read one signature definition"
            );
            match self
                .signature
                .apply(&frame, &mut landmark)
                .map_err(Error::Input)?
            {
                Some(p) => Some(p),
                None => return Ok(AttemptReport::refused(Refusal::Signature)),
            }
        } else {
            None
        };
        observe(Phase::Landmarks, &frame.rng, &[]);
        let prefix = &frame.state;
        let mut camps = prefix.layout.camps.clone();
        let order: Vec<Zone> = prefix
            .order
            .iter()
            .map(|f| match f {
                crate::content::FactionId::Fire => Zone::Fire,
                crate::content::FactionId::Sentenced => Zone::Sentenced,
                crate::content::FactionId::Plague => Zone::Plague,
                crate::content::FactionId::Frost => Zone::Frost,
                crate::content::FactionId::Holy => Zone::Holy,
            })
            .collect();
        let mut state = repair::State {
            tiles: landmark.state.tiles,
            terrain: placed
                .as_ref()
                .map_or_else(|| vec![0; W * H], |p| p.terrain.clone()),
            zone: prefix.partition.zone.clone(),
            territory_grid: prefix.layout.territory_grid.clone(),
            region_grid: vec![0; W * H],
            feature_owner: landmark.state.feature_owner,
            features: landmark.state.features,
        };
        // P-MAPGEN-SIG-SCALE-1: a reserved site with an inside camp is that camp's territory before the stylers and
        // repair read the grid. Option-on attempts only (`placed`); no draw.
        if placed.is_some() {
            crate::mapgen::landmarks::signature::relabel_sites(
                &prefix.reserved,
                &prefix.layout.camps,
                &mut state.territory_grid,
            );
        }
        let open = spawns::PoolInput {
            tiles: &state.tiles,
            zone: &state.zone,
            landmark_near1: &landmark.masks.near1,
            camps: &camps,
        };
        let mut random = || frame.rng.next_f64();
        let picked = match &bed {
            None => spawns::prepare_and_pick(&self.spawns, &open, &mut random),
            Some(bed) => self.pool_beside(bed, open, &mut random)?,
        };
        let Some(picked) = picked else {
            return Ok(AttemptReport::refused(Refusal::SpawnPool));
        };
        let pool = picked.pool;
        observe(Phase::Spawns, &frame.rng, &pool);
        let mut protect = self.spawns.style_protect(
            &camps,
            &landmark.masks.near1,
            &state.feature_owner,
            &picked.protection.halo,
        );
        if let Some(bed) = &mut bed {
            let walks: Vec<Vec<usize>> = spawn_walks(&state.tiles, &pool, self.fixed.inside())?
                .into_iter()
                .map(|w| w.1)
                .collect();
            let cave = placed
                .iter_mut()
                .flat_map(|p| &mut p.frames)
                .find(|f| f.zone() == Zone::Frost);
            if let Some(cave) = cave {
                bed.lay_way(&state.tiles, &state.terrain, &cave.anchor);
                bed.lay_second(
                    &protect,
                    &walks,
                    crate::rng::hash_seed(natural_key.0, natural_key.1, 0x6265_6400, 1),
                );
                bed.mark(cave);
            }
            bed.way.iter().for_each(|&t| protect[t] = 1);
        }
        // Stage six: callbacks use private map streams; the attempt's main stream is untouched.
        let mut props: Vec<MapProp> = Vec::new();
        let lies: Vec<super::geography::Lie> = placed
            .iter()
            .flat_map(|p| p.anchors())
            .filter_map(|a| {
                let slot = order.iter().position(|z| *z == a.zone)?;
                Some(super::geography::Lie {
                    zone: a.zone,
                    slot: slot as u8 + 1,
                    front: a.front,
                    footprint: a.footprint,
                })
            })
            .collect();
        let mouth: Vec<usize> = placed
            .iter()
            .flat_map(|p| p.anchors())
            .filter(|a| a.zone == Zone::Frost)
            .flat_map(|a| &a.entrance)
            .map(|t| t.y as usize * W + t.x as usize)
            .collect();
        if styled {
            let before = state.tiles.clone();
            let mut style = style_runtime::State::new(
                W,
                H,
                core::mem::take(&mut state.tiles),
                core::mem::take(&mut state.terrain),
                props,
                core::mem::take(&mut state.features),
                core::mem::take(&mut state.feature_owner),
            )
            .map_err(Error::Style)?;
            let members: Vec<i32> = pool.iter().map(|&t| t as i32).collect();
            let result = self.styles.apply(
                &style_zones::Input {
                    w: W,
                    h: H,
                    seed,
                    attempt: number,
                    order: &order,
                    zone: &state.zone,
                    territory: Some(&state.territory_grid),
                    camps: &prefix.style_camps,
                    protect: &protect,
                    spawns: &members,
                    centre_walk: Some(&picked.preparation.centre_walk),
                    decor: options.decor,
                    no_block: None,
                    no_prop: None,
                    caps: None,
                    // P-MAPGEN-LANDMARK-FRAME-1: the signature landmarks (`None` with the option off).
                    landmarks: placed.as_ref().map(|p| p.frames.as_slice()),
                },
                &mut style,
            );
            #[cfg(test)]
            let result = match self.style_fault {
                Some((n, e)) if n == number => Err(e),
                _ => result,
            };
            let layers = style.into_layers();
            state.tiles = layers.tiles;
            state.terrain = layers.terrain;
            state.features = layers.features;
            state.feature_owner = layers.feature_owner;
            props = layers.props;
            // A styler that cannot build round a signature landmark refuses the attempt (no later draw on this
            // attempt; the next re-seeds); any other styler error is a fault and fails the call.
            match result {
                Ok(_) => {}
                Err(style_runtime::Error::Landmark) => {
                    return Ok(AttemptReport::refused(Refusal::StyleLandmark));
                }
                Err(e) => return Err(Error::Style(e)),
            }
            if !options.decor {
                props.clear();
            }
            // The source observes this lap before refusing a breach and before T8 (which uses no RNG).
            observe(Phase::Styler, &frame.rng, &pool);
            if natural.pools {
                let inside = self.fixed.inside();
                let walks = spawn_walks(&state.tiles, &pool, inside)?;
                let gates = self.fixed.gates.iter().flat_map(|g| &g.tiles);
                let arena: Vec<usize> = gates
                    .map(|t| t.y as usize * W + t.x as usize)
                    .chain([inside.y as usize * W + inside.x as usize])
                    .collect();
                super::geography::shape_pools(
                    &mut state,
                    &lies,
                    &super::geography::Kept {
                        walks: &walks.into_iter().map(|w| w.1).collect::<Vec<_>>(),
                        arena: &arena,
                        boxes: &landmark.masks.boxes,
                        protect: &protect,
                        pool5: &picked.protection.pool5,
                        mouth: &mouth,
                        bed: bed.as_ref(),
                    },
                    natural_key,
                );
            }
            if let Some(breach) = style_contract::check(
                &style_contract::Input {
                    before: &before,
                    tiles: &state.tiles,
                    terrain: &state.terrain,
                    zone: &state.zone,
                    protect: &protect,
                    order: &order,
                    features: &state.features,
                    feature_owner: &state.feature_owner,
                    gates: options.shape_gates,
                },
                &self.terrain,
            )? {
                return Ok(AttemptReport::refused(Refusal::StyleBreach(breach)));
            }
            style_contract::clear_pool_hazards(
                &mut state.terrain,
                &picked.protection.pool5,
                &self.terrain,
            )?;
        }
        if let Some(bed) = &bed {
            bed.kept().for_each(|t| protect[t] = 1);
        }
        let empty = vec![Vec::new(); zones::ZONES];
        let input = repair::Input {
            styled,
            order: &order,
            camps: &camps,
            clearing: &prefix.clearing,
            pool: &pool,
            protect: &protect,
            landmark_box: &landmark.masks.boxes,
            crates_by_zone: &empty,
            buildings: &landmark.buildings,
        };
        let rd = repair::default_definition(&terrain_gate::GENERATOR_TILE_CLASSES);
        let mut nets = match repair::safety_nets(&rd, self.fixed, &mut state, &input)
            .map_err(|_| Error::Leaf("safety nets admission"))?
        {
            Ok(v) => v,
            Err(r) => return Ok(AttemptReport::refused(Refusal::Repair(r))),
        };
        observe(Phase::Nets, &frame.rng, &pool);
        spots::camp_spots(
            &self.zones,
            &mut camps,
            &mut || frame.rng.next_f64(),
            &self.spots,
        )
        .map_err(|_| Error::Leaf("camp spots admission"))?;
        // No crate stands on a landmark's plot: to the crates it belongs to no region.
        let mut crate_zone = state.zone.clone();
        for t in signature::plot::on_map(&state.features, &state.tiles) {
            crate_zone[t] = 0;
        }
        let crates = spots::weapon_crates(
            spots::CrateInput {
                fixed: self.fixed,
                tiles: &state.tiles,
                terrain: &state.terrain,
                zone: &crate_zone,
                feature_owner: &state.feature_owner,
                features: &state.features,
                pool: &pool,
                camps: &camps,
                styled,
            },
            &mut || frame.rng.next_f64(),
            &self.spots,
        )
        .map_err(|_| Error::Leaf("crates admission"))?;
        if crates.refusal.is_some() {
            return Ok(AttemptReport::refused(Refusal::Crates));
        }
        let crates_by_zone: Vec<_> = crates.zones.into_iter().map(|z| z.chosen).collect();
        let all_crates: Vec<_> = crates_by_zone.iter().flatten().copied().collect();
        observe(Phase::Crates, &frame.rng, &pool);
        let input = repair::Input {
            styled,
            order: &order,
            camps: &camps,
            clearing: &prefix.clearing,
            pool: &pool,
            protect: &protect,
            landmark_box: &landmark.masks.boxes,
            crates_by_zone: &crates_by_zone,
            buildings: &landmark.buildings,
        };
        if natural.formations {
            super::geography::raise_formations(
                &mut state,
                self.fixed.inside(),
                &mut nets,
                &input,
                &lies,
                &picked.protection.pool5,
                natural.places,
                natural_key,
            );
        }
        // After all reserved sites are known, before the standard infill ownership,
        // reachability, area repair, loot, and final hard gates.
        // Without natural rock nothing takes floor from a region, and the temple's twelve piers leave the Holy one too much
        // (P-MAP-FAITH-2): a map with landmarks that would be refused for it gets the banks alone. No draw.
        if natural.banks || (placed.is_some() && super::geography::uneven(&state)) {
            super::geography::bank_walls(
                &mut state,
                &input,
                &nets,
                &picked.protection.pool5,
                &mouth,
                natural_key,
            );
            if let Some(bed) = &bed {
                bed.open_way(&mut state.tiles);
            }
        }
        if natural.corners {
            super::geography::join_corners(&mut state, &input, &nets, &picked.protection.pool5);
        }
        if natural.outcrops {
            super::geography::add_outcrops(
                &mut state,
                &input,
                &nets,
                &picked.protection.pool5,
                natural_key,
                self.tail.wall_piece_min,
            );
        }
        let post = match repair::post_repair(
            &rd,
            &repair::SharedDefinitions {
                zones: &self.shared.zones,
                camps: &self.shared.camps,
                spawns: &self.shared.spawns,
            },
            self.fixed,
            &mut state,
            &input,
            &nets,
        )
        .map_err(|_| Error::Leaf("post repair admission"))?
        {
            Ok(v) => v,
            Err(r) => return Ok(AttemptReport::refused(Refusal::Repair(r))),
        };
        observe(Phase::Post, &frame.rng, &pool);
        tail::clear_terrain(
            &self.terrain,
            styled,
            &state.tiles,
            &mut state.terrain,
            &mut props,
        )
        .map_err(|_| Error::Leaf("terrain cleanup admission"))?;
        observe(Phase::Terrain, &frame.rng, &pool);
        let ground = spots::ground_spots(
            spots::GroundInput {
                fixed: self.fixed,
                tiles: &state.tiles,
                terrain: &state.terrain,
                terrain_on: &self.terrain_on,
                landmark_box: &landmark.masks.boxes,
                clearing: &prefix.clearing,
                crates: &all_crates,
                pool: &pool,
            },
            &mut || frame.rng.next_f64(),
            &self.spots,
        )
        .map_err(|_| Error::Leaf("ground admission"))?;
        if ground.refusal.is_some() {
            return Ok(AttemptReport::refused(Refusal::Ground));
        }
        let ground_spots: Vec<_> = ground.chosen.into_iter().map(world).collect();
        observe(Phase::Ground, &frame.rng, &pool);
        let avoid =
            tail::clear_loot_decor(&self.tail, &pool, &all_crates, &ground_spots, &mut props)
                .map_err(|_| Error::Leaf("loot decor admission"))?;
        if options.bushes {
            bushes::place_elite_bushes(
                &self.bushes,
                &bushes::BushInput {
                    w: W,
                    h: H,
                    seed,
                    attempt: number,
                    tiles: &state.tiles,
                    terrain: &state.terrain,
                    zone: &state.zone,
                    territory_grid: &state.territory_grid,
                    protect: &protect,
                    pool5: &picked.protection.pool5,
                    avoid: Some(&avoid),
                    camps: &camps,
                    order: &order,
                    terrain_none: 0,
                },
                &mut state.features,
                &mut state.feature_owner,
            );
        }
        observe(Phase::Bushes, &frame.rng, &pool);
        let gate = spawn_gate(
            &state.tiles,
            &state.terrain,
            &state.zone,
            &pool,
            self.fixed.inside(),
            &self.shared.spawns,
            &self.terrain,
        )?;
        let kept = match gate {
            Ok(v) => v,
            Err(r) => return Ok(AttemptReport::refused(r)),
        };
        observe(Phase::SpawnGate, &frame.rng, &kept);
        if natural.formations || natural.outcrops || (self.sheltered_camps && placed.is_some()) {
            shelter::Clearing {
                state: &state,
                pool: &kept,
                crates: &all_crates,
                landmark: &landmark.masks.boxes,
                crate_buffer: self.spots.crate_spot_margin,
                reach: self.shared.zones.camp_radius.ceil() as usize,
                safe: self.shared.spawns.safe_separation,
            }
            .arrange(&mut camps);
        }
        if state.features.len() > self.limits.features_max {
            return Ok(AttemptReport::refused(Refusal::Features));
        }
        let record_buildings: Vec<crate::mapdata::TileRect> = landmark
            .buildings
            .iter()
            .map(|b| {
                Ok(crate::mapdata::TileRect {
                    x: b.x,
                    y: b.y,
                    w: u32::try_from(b.w).map_err(|_| Error::Leaf("building width"))?,
                    h: u32::try_from(b.h).map_err(|_| Error::Leaf("building height"))?,
                })
            })
            .collect::<Result<_, Error>>()?;
        let mut map = records::finalize(
            &self.records,
            &self.shared.zones,
            self.fixed,
            &records::Input {
                seed,
                attempt: number,
                tiles: &state.tiles,
                terrain: &state.terrain,
                props: &props,
                region_grid: &state.region_grid,
                zone: &state.zone,
                order: &order,
                camps: &camps,
                reach2: &post.reach2,
                pool: &kept,
                crates_by_zone: &crates_by_zone,
                landmark_box: &landmark.masks.boxes,
                buildings: &record_buildings,
                ground_spots: &ground_spots,
                drafts: &state.features,
                feature_owner: &state.feature_owner,
            },
            &mut state.territory_grid,
        )
        .map_err(|_| Error::Leaf("records admission"))?;
        if let Some(p) = &placed {
            self.signature.finish(&mut map, &p.frames);
        }
        observe(Phase::Records, &frame.rng, &kept);
        if options.shape_gates {
            if let Some(r) =
                tail::shape_gate(&self.tail, &map.tiles, &map.feature_grid, &state.zone)
                    .map_err(|_| Error::Leaf("shape admission"))?
            {
                return Ok(AttemptReport::refused(Refusal::Shape(
                    r.source_reason().into(),
                )));
            }
        }
        if !terrain_gate::validate(
            &map,
            &terrain_gate::Options {
                styled,
                prop_kinds: None,
            },
        )
        .map_err(|_| Error::Leaf("terrain gate admission"))?
        .is_empty()
        {
            return Ok(AttemptReport::refused(Refusal::Terrain));
        }
        if let Some(p) = &placed {
            // G5: a signature map is kept only whole and certified clean; otherwise the next attempt is tried.
            if !self.signature.intact(&map) || !certifies(&map) {
                return Ok(AttemptReport::refused(Refusal::SignatureDiscarded));
            }
            // P-MAPGEN-GUARANTEES-1: then each landmark frame's zone's guarantees, frames in placement order, each list
            // in order; the first that fails names the refusal. Pure reads of the finished map: no draw.
            for f in &p.frames {
                let zone = f.zone();
                if let Some(g) = (self.guarantees)(zone).iter().find(|g| !(g.check)(&map, f)) {
                    return Ok(AttemptReport::refused(Refusal::Guarantee {
                        zone,
                        rule: g.rule,
                    }));
                }
            }
        }
        observe(Phase::Gates, &frame.rng, &kept);
        Ok(AttemptReport {
            map: Some(map),
            refusal: None,
            straight_borders,
        })
    }
}
fn world(t: usize) -> WorldPt {
    WorldPt {
        x: (t % W) as f64 * TILE + TILE / 2.0,
        y: (t / W) as f64 * TILE + TILE / 2.0,
    }
}
/// Zero failures under the strictest certification (every zone strict).
fn certifies(map: &GameMapData) -> bool {
    super::certify::certify(
        map,
        &super::certify::Options {
            styled: true,
            zone: true,
            strict: super::certify::Strict::All,
        },
    )
    .is_ok_and(|c| c.failures.is_empty())
}
fn first_attempt<T, E>(
    limit: u64,
    mut attempt: impl FnMut(u64) -> Result<Option<T>, E>,
) -> Result<Option<T>, E> {
    for n in 0..limit {
        if let Some(map) = attempt(n)? {
            return Ok(Some(map));
        }
    }
    Ok(None)
}
/// Length and tiles of each spawn's walk to the tile `inside` the arena, in pool order; no tiles when there is no walk.
fn spawn_walks(
    tiles: &[u8],
    pool: &[usize],
    inside: TilePt,
) -> Result<Vec<(f64, Vec<usize>)>, Error> {
    let view =
        TileMap::new(W as u32, H as u32, tiles.to_vec()).map_err(|_| Error::Leaf("spawn view"))?;
    let to = Vec2 {
        x: f64::from(inside.x) * TILE + TILE / 2.0,
        y: f64::from(inside.y) * TILE + TILE / 2.0,
    };
    let mut pf = Pathfinder::default();
    let mut walks = Vec::new();
    for &t in pool {
        let w = world(t);
        let from = Vec2 { x: w.x, y: w.y };
        let path = pf.find_path(&view, from, to, PLAYER_RADIUS);
        let mut prior = from;
        let mut length = 0.0;
        let mut seen = vec![false; W * H];
        let mut crossed = Vec::new();
        let mut a = t;
        for p in path {
            let dx = p.x - prior.x;
            let dy = p.y - prior.y;
            length += (dx * dx + dy * dy).sqrt();
            let b = (p.y / TILE).floor() as usize * W + (p.x / TILE).floor() as usize;
            spawns::walk_segment(
                (a % W) as i32,
                (a / W) as i32,
                (b % W) as i32,
                (b / W) as i32,
                |x, y| {
                    let i = y as usize * W + x as usize;
                    if !seen[i] {
                        seen[i] = true;
                        crossed.push(i);
                    }
                    false
                },
            );
            a = b;
            prior = p;
        }
        walks.push((length, crossed));
    }
    Ok(walks)
}
fn spawn_gate(
    tiles: &[u8],
    terrain: &[u8],
    zone: &[u8],
    pool: &[usize],
    inside: TilePt,
    d: &spawns::SpawnDefinition,
    kinds: &terrain_gate::TerrainGateDefinition<'_>,
) -> Result<Result<Vec<usize>, Refusal>, Error> {
    let walks = spawn_walks(tiles, pool, inside)?;
    if walks.iter().any(|(_, crossed)| crossed.is_empty()) {
        return Ok(Err(Refusal::SpawnWalk));
    }
    let hazard = |i: usize| {
        matches!(
            kinds.kinds[terrain[i] as usize].key,
            "ember" | "bog" | "ice"
        )
    };
    let hazards: Vec<u32> = walks
        .iter()
        .map(|(_, crossed)| crossed.iter().filter(|&&i| hazard(i)).count() as u32)
        .collect();
    let lengths: Vec<f64> = walks.into_iter().map(|(length, _)| length).collect();
    Ok(
        spawns::gate_spawn_walks(d, pool, &lengths, &hazards, |t| zone[t])
            .map(|indices| indices.into_iter().map(|i| pool[i]).collect())
            .ok_or(Refusal::SpawnRatio),
    )
}
#[cfg(test)]
mod style_refusal_tests;
#[cfg(test)]
mod tests;

/// P-MAPGEN-GUARANTEES-1: the guarantees' place in the pipeline, through the `with_guarantees` seam (no attempt of
/// seeds 1-96 fails a pool rule, and none fails two guarantees, so only a seam shows the refusal and the order).
/// Replaces the two pipeline tests of P-LAND-PLAGUE-1-fix-2 that used the old pool-detour seam.
#[cfg(test)]
mod guarantee_tests {
    use super::*;
    use crate::mapdata::FeatureKind;
    use crate::mapgen::landmarks::signature::frame::LandmarkFrame;
    use crate::mapgen::style_warren::is_styler_bog;
    use crate::mapgen::style_zones::{guarantees, walk_growth, Guarantee};

    fn on() -> Options {
        Options {
            decor: false,
            signature: true,
            ..Options::default()
        }
    }

    /// The pipeline runs a zone's guarantees once per landmark frame, and only the reserving zones have a frame. A list
    /// registered for any other zone would never run: this fails first, and the author of that zone's landmark packet
    /// adds its zone to `signature::reserved_zones` (or changes this test with the reason).
    #[test]
    fn only_zones_with_a_frame_have_guarantees() {
        use crate::mapgen::landmarks::signature::reserved_zones;
        for zone in [
            Zone::Fire,
            Zone::Sentenced,
            Zone::Plague,
            Zone::Frost,
            Zone::Holy,
        ] {
            if !reserved_zones().contains(&zone) {
                assert!(
                    guarantees(zone).is_empty(),
                    "{zone:?} has no landmark frame, so its {} registered guarantee(s) would never run",
                    guarantees(zone).len()
                );
            }
        }
    }

    /// `"pool-walks"` with a detour of -1: every finished map with a reachable Plague spawn fails it.
    fn walks_strict(m: &GameMapData, _: &LandmarkFrame) -> bool {
        walk_growth(m, Zone::Plague, |i| is_styler_bog(m, i))
            .iter()
            .all(|&g| g <= -1)
    }

    /// The registered `"pool-wet"`.
    fn wet(m: &GameMapData, f: &LandmarkFrame) -> bool {
        let g = guarantees(Zone::Plague)
            .iter()
            .find(|g| g.rule == "pool-wet")
            .expect("registered");
        (g.check)(m, f)
    }

    fn never(_: &GameMapData, _: &LandmarkFrame) -> bool {
        false
    }

    fn always(_: &GameMapData, _: &LandmarkFrame) -> bool {
        true
    }

    // The lookups below return promoted literals: no `const` item (`tests/content.rs` reads every one as a tunable).

    /// The registry with the Plague list's `"pool-walks"` at a detour of -1.
    fn strict_pools(zone: Zone) -> &'static [Guarantee] {
        match zone {
            Zone::Plague => &[
                Guarantee {
                    rule: "pool-walks",
                    check: walks_strict,
                },
                Guarantee {
                    rule: "pool-wet",
                    check: wet,
                },
            ],
            z => guarantees(z),
        }
    }

    /// A Plague rule and a Frost rule that both fail.
    fn plague_and_frost_fail(zone: Zone) -> &'static [Guarantee] {
        match zone {
            Zone::Plague => &[Guarantee {
                rule: "plague-fails",
                check: never,
            }],
            Zone::Frost => &[Guarantee {
                rule: "frost-fails",
                check: never,
            }],
            _ => &[],
        }
    }

    /// Every zone with a frame has a failing rule.
    fn every_zone_fails(zone: Zone) -> &'static [Guarantee] {
        match zone {
            Zone::Fire => &[Guarantee {
                rule: "fire-fails",
                check: never,
            }],
            z => plague_and_frost_fail(z),
        }
    }

    /// One zone with a passing rule, then two failing ones.
    fn two_fail_in_frost(zone: Zone) -> &'static [Guarantee] {
        match zone {
            Zone::Frost => &[
                Guarantee {
                    rule: "frost-holds",
                    check: always,
                },
                Guarantee {
                    rule: "frost-second",
                    check: never,
                },
                Guarantee {
                    rule: "frost-third",
                    check: never,
                },
            ],
            _ => &[],
        }
    }

    /// Seed 1's kept attempt with the registered guarantees, option on, and its map.
    fn seed_1_kept(p: &Pipeline<'_>) -> (u64, GameMapData) {
        (0..16)
            .find_map(|n| {
                p.styled_attempt(1, n, on())
                    .expect("generator error")
                    .map(|m| (n, m))
            })
            .expect("seed 1 lands with the option on")
    }

    /// The refusal of seed 1's kept attempt under `lookup`.
    fn refusal_under(lookup: fn(Zone) -> &'static [Guarantee]) -> Option<Refusal> {
        let fixed = super::super::coliseum::fixed_layout();
        let (n, _) = seed_1_kept(&Pipeline::new(&fixed));
        let (report, _) = Pipeline::new(&fixed)
            .with_guarantees(lookup)
            .styled_attempt_with_trace(1, n, on())
            .expect("a refusal is not an error");
        assert!(report.map.is_none());
        report.refusal
    }

    #[test]
    fn the_pipeline_discards_a_finished_map_a_guarantee_refuses_and_never_errs() {
        let fixed = super::super::coliseum::fixed_layout();
        let today = Pipeline::new(&fixed);
        let strict = Pipeline::new(&fixed).with_guarantees(strict_pools);
        let seed = 1;
        let (n, m) = seed_1_kept(&today);
        assert!(
            m.features.iter().any(|f| f.kind == FeatureKind::BogPool),
            "precondition: the map has pools"
        );
        assert!(
            !walk_growth(&m, Zone::Plague, |i| is_styler_bog(&m, i)).is_empty(),
            "precondition: a Plague spawn's walk is measured"
        );
        let (report, trace) = strict
            .styled_attempt_with_trace(seed, n, on())
            .expect("a refusal is not an error");
        assert_eq!(
            report.refusal,
            Some(Refusal::Guarantee {
                zone: Zone::Plague,
                rule: "pool-walks"
            }),
            "seed {seed} attempt {n}: the end-of-attempt pool guarantee refuses"
        );
        assert!(report.map.is_none());
        assert_eq!(
            trace.last().map(|t| t.phase),
            Some(Phase::Records),
            "refused after records, before the gates are observed, like SignatureDiscarded"
        );
        // A refused attempt is `Ok(None)` to `certified_styled`'s loop (`first_attempt`), which then tries the next one.
        assert_eq!(
            strict
                .styled_attempt(seed, n, on())
                .expect("never an error"),
            None,
            "no map, and no repaired or downgraded one"
        );
    }

    #[test]
    fn option_off_maps_never_run_the_guarantees() {
        let fixed = super::super::coliseum::fixed_layout();
        let today = Pipeline::new(&fixed);
        let off = Options {
            decor: false,
            ..Options::default()
        };
        for strict in [
            Pipeline::new(&fixed).with_guarantees(strict_pools),
            Pipeline::new(&fixed).with_guarantees(every_zone_fails),
        ] {
            for seed in 1..=2 {
                let a = today.certified_styled(seed, off).expect("generator error");
                assert!(a.is_some(), "seed {seed}: an option-off map");
                assert_eq!(
                    strict.certified_styled(seed, off).expect("generator error"),
                    a,
                    "seed {seed}: option off, no frame, the guarantees never run"
                );
            }
        }
    }

    #[test]
    fn frames_run_in_placement_order_and_each_list_in_its_order() {
        // Plague is placed before Frost (`signature::reserved_zones`): its failure is reported.
        assert_eq!(
            refusal_under(plague_and_frost_fail),
            Some(Refusal::Guarantee {
                zone: Zone::Plague,
                rule: "plague-fails"
            })
        );
        // Fire is placed first of all.
        assert_eq!(
            refusal_under(every_zone_fails),
            Some(Refusal::Guarantee {
                zone: Zone::Fire,
                rule: "fire-fails"
            })
        );
        // Within one zone, the first failing rule of its list; a passing rule before it does not refuse.
        assert_eq!(
            refusal_under(two_fail_in_frost),
            Some(Refusal::Guarantee {
                zone: Zone::Frost,
                rule: "frost-second"
            })
        );
    }
}
