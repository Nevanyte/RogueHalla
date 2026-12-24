# P-MAP-ACCEPT-1: one answer to "is this finished map good enough to be saved"

- **Serves:** not in the plan: owner approval 2026-12-22 and 2026-12-23 (chat; OWNER_DECISIONS "Matches use 50 saved
  maps"): "Generate a LOT of maps then choose 50 of the absolute best then change minor details about them where
  needed. Please have a sub agent rigorously review each one."
- **Implementer tier:** implementer-opus (two crates, the generator's last gates)
- **Reviewer:** reviewer-opus
- **Integration base:** tmp/world-merge-1223i @ 2e63e55a2
- **D-rules touched:** D1 loose proof · D2 n/a · D5/D6/D9 none (no tick, state, wire or client change)

## 1. ID and outcome
One public function judges a finished map and returns a readable list of everything that is wrong with it. The
generator, `touch::check`, `map_atlas candidates`, `touch`, `save` and `check` all ask it. A map with an empty list may be
one of the 50. No generated map, draw or state hash changes.

## 2. Facts
- The generator's last gates are inline in `Pipeline::build_attempt` (`crates/rh-sim/src/mapgen/pipeline/mod.rs:737-793`);
  `spawn_gate` (`:937`) runs before them and is private.
- `touch::check` (`crates/rh-server/src/map_pool/touch.rs:330-402`) is a copy kept by hand ("A gate added there must be
  added here"). It has no `spawn_gate`: a moved spawn, or a wall that lengthens a walk, is not checked again.
- `map_atlas` `judge` (`crates/rh-server/examples/map_atlas.rs:996`) asks only: certified, loads, 64 boards. It stops at
  the first refused board and writes `refuses board 2`: neither the quest nor any other fault is named.
- Boards: `quests/board/placement.rs` draws 2 of 5 quests per region. A quest that finds no place refuses every board
  that holds it. The 64 board seeds hold every quest, but not every ordered pair of one region.
- Frost lake rule: `style_rime::{mouth_lake_holds, dry_way_holds, second_lake_holds}`, public.
- Way round the lava: `signature/flow.rs:1096` `detour` holds the field to 50 steps when it is laid; nothing asks again
  after later steps put rock beside it (`tests/mapgen_lava_field.rs:612` allows 55 on the finished map). The owner's
  limit is 50 (OWNER_DECISIONS, "The volcano and its lava").
- Borders: `scores.csv` has `longest_border` and no limit. P-MAP-NATURAL-2 asks for at most 42% of a map's border in
  straight runs of 6 or more; the map review asks for no straight run over 16.
- Legacy has no saved maps and no such function (DEV-049): there is no legacy behaviour to port.
