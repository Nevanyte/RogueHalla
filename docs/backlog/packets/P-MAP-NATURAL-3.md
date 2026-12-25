# P-MAP-NATURAL-3: rock in natural maps stands in a few long formations with a cause

- **Serves:** not in the plan: owner direction 2026-12-22 (natural shapes for the whole map; art theme "Fog Hill of the
  Five Elements x Breath of the Wild": a few big readable forms, calm ground between), relayed by the coordinator.
- **Implementer tier:** implementer-opus
- **Reviewer:** reviewer-opus
- **Integration base:** `packet/P-MAP-NATURAL-2` (stacked). Gate commands take `--base packet/P-MAP-NATURAL-2`; once the
  implementation of P-MAP-NATURAL-2 is reviewed, rebase onto it.
- **D-rules touched:** D1 natural mode has no legacy counterpart, default maps keep parity · D2 generated-map sweep ·
  D5/D6/D9 none

## 1. ID and outcome

Today a natural map's rock is about 25 small lenses at an even density. After this packet, in natural mode only, the
stylers' loose rock is lifted and laid again as formations, each along a cause:

| Region | Big | Small |
|---|---|---|
| Fire | one spine running down from the volcano, one arc at the cone's foot | |
| Plague | one ridge down from the great stump | two root ridges, 1 to 2 wide |
| Frost | two valley walls down the slope from the cave | none: a moraine arc made the shore fuller (calm ground 0.274 with it, 0.290 without; 31 against 24 of 192 deals short) |
| Holy | one mesa along the wind | two keels along the wind |
| Sentenced | one ridge down the slope | two lane banks |

A formation is 12 to 35 tiles long, bends gently, varies from 1 to about 6 tiles in width and is broken by passes. One side
is sheer and clean, the other ragged. Fallen blocks lie only below the sheer side and thin out with distance. Field fences
jog with the ground, and every forge and watchtower that stands is whole. Slope and wind come from the landmark's
`front` (`signature::wind_dir16`), so the scenery packet and the client agree with the rock.

## 2. Dependencies

P-MAP-NATURAL-2 (borders, banks, corners, pools, the `Lie` of each region) and its base `lay/P-MAP-NATURAL`.

## 3. Relevant legacy paths

Natural mode has none. What is lifted comes from the ported stylers (`packages/shared/src/mapgen.ts:309-324`): Barrow
(`crates/rh-sim/src/mapgen/style_warren/shape.rs`), Headland and Spire (`style_rime/shape.rs`). The land recipe is
`.agent-runs/land-20261222/LAND_ARCHETYPES.md`, sections 0, 1.3 and 9.3 (the coordinator's research, not in git).

## 4. New paths

- `crates/rh-sim/src/mapgen/geography/formations.rs` (stub in place)

## 5. Exclusive write scope

- `crates/rh-sim/src/mapgen/geography/{mod,formations}.rs` and P-MAP-NATURAL-2's shared field file
- `crates/rh-sim/src/mapgen/pipeline/mod.rs`: the hook is in place; change it only if the signature must change
- `crates/rh-sim/tests/content.rs`: rows for new `const` items only

## 6. Contracts and references

C-MAP, C-RNG, C-PARITY. Owner decisions kept: no single-tile rock, the crater rule (a crater clear of lava and on its camp),
Holy's pier grid, the signature landmarks.

**Where it runs, and why.** After the weapon crates, before wall banks, joined corners and the final repair. Camps, spawns
and crates have made their draws by then, so none changes, and repair, loot and every hard gate still judge the result.

**Outcrops.** `Parts::all()` drops WORLD-02's border outcrops: formations and their blocks replace them, and small lenses on
every border are the litter this packet removes. `Parts::land()` keeps them, so their test still holds. This changes
DEV-045; the proposed row is in section 10. Packs still turn towards shelter.

## 7. Behaviour to preserve

- Natural mode off: every map byte-identical. No gameplay draw added, removed or reordered.
- Landmarks, camps, chests and weapon crates stand where the same attempt puts them without formations.
- Every certify gate; every crate still leans on a wall or stands clear.
- Room to fight: a clear square of 11 tiles or more in every region.

## 8. Acceptance checks

`crates/rh-sim/tests/world_natural_formations.rs`, seeds 1 to 8. "Trial" is the prototype, which passes.

| Check | Today | Trial | Floor | Why this floor |
|---|---|---|---|---|
| Longest free-standing rock, middle of the eight maps, by region | 5, 5, 10, 9, 5 | 19, 17, 22, 26, 23 | 14 | The research asks 14 to 30. Above every region of today. |
| Regions with none 12 tiles long, of 40 | 39 | 5 | 6 | Some ground has no room beside its camps and spawns. **Tight: beating the trial is the aim.** |
| Loose rock (pieces under 18 tiles) within 6 tiles of a larger piece | 21% | 85% | 70% | The research's own figure. |
| Loose share of free-standing rock | 42% | 10% | 20% | Few large pieces carry the picture. |
| Long pieces within 30 degrees of their cause (Plague, Holy, Sentenced) | 17 of 38 | 79 of 81 | 80% of at least 45 | Chance gives a third. Fire and Frost have two causes at right angles, so a test there says little. |
| Fences dead straight | 118 of 118 | 39 of 123 | 60% | **Guess**: enough to break the grid, some rows stay as owner decisions want fences regular. |
| Huts with four corners | 21 of 21 | 2 of 24 | all | Coordinator, 2026-12-23: the client draws the sculpted model only over the whole floor plan; until there is a ruined model none is broken (was: at most 50%). |

Guards, green today: 10 attempts for the sweep, at most 14 (trial 10); every map certifies; floor at least 82% (today 87.0,
trial 83.1); walk stretch at most 1080 permille and 1015 on average (today 1063 and 1004, trial 1059 and 1007); clear square
at least 11 (today 13, trial 13; 11 on seeds 1 to 40); draws up to the crates.

**Since 2026-12-24** (coordinator) fences, huts and walks are judged on 200 maps and no longer on eight, where chance decided
(`world_natural_rates.rs`): at least 5 fences a map; a walk over 1080 permille on at most 8 of 200 maps, none over 1130, 1010
on average. For a saved map 1080 stays strict (P-MAP-ACCEPT-1).

The orientation spread between regions is not a test: five causes that differ by construction give it.

- `scripts/gate.sh --quick --base packet/P-MAP-NATURAL-2 --oracle packet/P-MAP-NATURAL-3` passes.
- Render seeds 1 to 8 and put the pictures in the hand-off: the picture decides, the numbers only hold it.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/world_natural_formations.rs`
- `docs/backlog/packets/P-MAP-NATURAL-3.md`
- P-MAP-NATURAL-2's oracle files stay read-only too; `crates/rh-sim/tests/support/natural_shape.rs` serves both.

### Existing tests that pin what this changes

- `crates/rh-sim/tests/world_geography.rs`: already amended by P-MAP-NATURAL-2 to pin `Parts::land()`; no conflict.
- `crates/rh-sim/tests/mapgen_land_fire.rs` (craters), the Holy and Haunted land tests: natural mode off, unaffected.
- `crates/rh-server/tests/world_natural.rs`, `crates/rh-server/src/map_pool/natural_tests.rs`: natural mode against itself. Not
  run on the trial.

Pinned files: as in P-MAP-NATURAL-2, none is generated in natural mode and none is regenerated.

## 9. Validation commands

- `cargo test --locked -p rh-sim --test world_natural_formations --test world_natural_borders --test world_geography --test content`
- `cargo test --locked -p rh-server --test world_natural`
- `scripts/gate.sh --quick --base packet/P-MAP-NATURAL-2 --oracle packet/P-MAP-NATURAL-3`

## 10. Risk and suggested model tier

Opus: big rock moves spawn walks, floor share and camp territory at once. Proposed DEVIATIONS change: DEV-045 reworded to
"rock formations by region, laid from the stylers' loose rock, in place of border outcrops" (Proposed; owner signs).

Seeds 1 to 40: today 105 attempts and a map for every seed; trial 138 attempts, one seed with none in 16, nearly all of it from
P-MAP-NATURAL-2's borders. Report the number in the hand-off.

## 11. Known traps

- The prototype is on `proto/P-MAP-NATURAL` (never merge it): `geography/formations.rs`; pictures in
  `docs/evidence/map-natural-proto/`. Its knobs are environment variables; the simulation may not read them.
- Every candidate is checked against all spawns' walks before it stays (4% longer at most, ratio at most 1.17). Without that,
  one spawn walked 17% further and attempts rose from 10 to 17.
- A zone has at most one infill feature, made by `post_repair` from tiles that were floor in `Nets::before_nets`. Lifted rock
  must be written back there as floor, or new rock on old rock has no owner.
- A lifted feature leaves the feature list, and every owner id above it moves down.
- Crates are placed against the stylers' rock: keep a rock whose removal leaves its crate neither against a wall nor clear.
- Fire has the least floor (the volcano), so it has little budget under the 1.15 floor-share gate: lay it last.
- Every rock piece has at least 6 tiles. Blocks smaller than that, and low rock at a formation's gentle side, do not exist in
  the simulation: low tiles must be lava, fence or water. A low-rock terrain would be its own packet (certifier, content
  identity, wire, Unity).

### Weak spots of the trial, worth beating

- Fire's crater rims are still thin one-tile hooks spread evenly; they are the last litter on the map.
- Seed 4: Holy and Sentenced get no formation, because no candidate passes the walk check.
- Large ice lakes still show the stylers' straight cuts where they meet reserved ground.

## Notes from previous attempts
