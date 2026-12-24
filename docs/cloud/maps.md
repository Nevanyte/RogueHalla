# Cloud lane: maps

You implement five packets one after the other in the Rust map generator, as `implementer-opus` (`CLAUDE.md`, `AGENTS.md`,
`crates/rh-sim/AGENTS.md`). There is no Unity here and none is needed.

**Start:** `git fetch origin && git checkout -b cloud/maps-lake origin/cloud-task/P-MAP-LAKE-1` (not from `main`).

0. **First, small: the map tests judge the arena that is served.** The widened tests in `crates/rh-sim/tests/world_natural_rates.rs` and
   `crates/rh-mapdress/tests` build on the old octagon; the server makes grand maps with `round_layout()`. Move them to the round arena
   (`field` in `tests/support/natural_shape.rs` starts at the middle, which is stone there: start at the tile inside) and set the limits by
   the same reckoning as in their comments. Measured there: calm ground 57 short deals of 960 (limit 55 was reckoned for the octagon's 29),
   seed 70 has no shrine, seed 14 no barrows (of 300 maps five without barrows, two without a shrine). Decided: the generator may miss a
   quest's place on at most 3 maps in 100; the strict rule (every quest accepted) belongs to saved maps, so to packet 2. Commit as
   `oracle-amend:`, each test shown to still catch the fault it was made for. Also `crates/rh-server/examples/world_survey.rs`, option
   `round`: its comparison with the un-natural map is outdated and stops at seed 1: remove the comparison, keep the walks.
1. **P-MAP-LAKE-1:** the Frost lake keeps the owner's rule by the way it is laid, and with it both watchtowers stand (today 143 of 639
   maps refuse the Watchtowers quest). Brief `docs/backlog/packets/P-MAP-LAKE-1.md`; the failing tests are in the `oracle:` commits of
   the start branch and read-only for you. An unreviewed prototype, moved to this base and **not compiled there**:
   `origin/cloud-proto/P-MAP-LAKE-1-b`. Read it with your own eyes, take what is right, say what you changed. It has to call
   `spawns::prepare_from` and walk to `coliseum.inside()`, because the arena's middle tile is stone.
   Not in the brief: every number in it comes from the old octagon, so take its table anew first, on the base and on the prototype
   (`world_natural_lake -- --include-ignored print_the_measures`), also the limit of 748 attempts; `examples/lakeprobe.rs` still measures
   the octagon; Frost with a lake uses `towers_beside`, everything else keeps `apply_natural`; once both towers stand, the filter that
   leaves the Watchtowers out in `tests/support/natural_quests.rs` goes. Branch `cloud/maps-lake`.
2. **P-MAP-ICEHALL-1:** the ice hall stands on a new plan, `docs/cloud/icehall-plan.txt` (29 x 29, the present one is
   `docs/landmarks/blueprints/cave.txt`; it opens 30 wall tiles at the edge). No packet yet: write a short brief and red tests first
   (own commits, `brief:` and `oracle:`, in the form of the other packets), then build. Watch: `geography::banks::cave` counts every floor
   gap in the edge of the box as a mouth, so the notches have to be left out; the lake of packet 1 must still find its way to the real
   mouth (`D`); a free place of 5 x 5 tiles near the hall is reserved for a marker that comes later (it was free on 104 of 128 maps);
   signature pins and digests are renewed by their documented commands only. Say clearly in the report that this may land only together
   with the client's new model. Branch `cloud/maps-icehall`, on top of `cloud/maps-lake`.
3. **P-MAP-LAVA-3:** one fixed volcano on a new plan with a yard. Brief and tests `origin/cloud-task/P-MAP-LAVA-3`, prototype
   `origin/cloud-proto/P-MAP-LAVA-3` (older base, not reviewed). First amend its tests (`oracle-amend:`): they build the octagon and walk
   from `coliseum.centre`; they need `round_layout()` and `inside()`, and new before-figures. The rock formations and barrows are newer than
   the prototype and must keep off the yard outside the volcano's box. Also only together with the client's model. Branch
   `cloud/maps-lava`, on top of the ice hall.
4. **P-MAP-FAITH-2:** temple and church stand on their new plans, `docs/cloud/temple-plan.txt` (37 x 37) and
   `docs/cloud/church-plan.txt` (29 x 29); both designs are approved by the owner. No packet yet: brief and red tests first, as with the
   ice hall. *Temple:* 20 of the 32 piers go; "32" is fixed in `mapgen_signature_hall.rs` (glyph counts, `art_faults`, feature
   parameters) and in a test of `ruins.rs`; the 180 new floor tiles raise the bar for every region's floor share, so check the rates of
   `world_natural_rates.rs` for the formations elsewhere. *Church:* the fences round the graves go, 18 low bench tiles come; benches need a
   sign of their own in `spec.rs`, because `+` belongs to the graveyard; check the certifier's fence rules against them. *A free place of
   7 x 7 tiles near the church* is reserved by the generator for a marker. **It does not turn with the building** (it follows the sun, which
   is the same on every map). In tiles from the middle of the 29 x 29 plan, x east, z south, as on the finished map: door south or north
   `x 20.5 to 27.5, z 0.5 to 7.5`; door west or east `x 16.5 to 23.5, z 4.5 to 11.5`. So every church needs that room inside the map to its
   east. Only together with the client's models. Branch `cloud/maps-faith`.
5. **P-MAP-ACCEPT-1, last,** because the others change the maps and with them its guard digest: one shared judgement about a finished map,
   with strict rules for every saved map (every quest accepted; calm ground of at least 0.22 in every region; no start walks more than
   1080 permille round natural rock). Brief and tests `origin/cloud-task/P-MAP-ACCEPT-1`, prototype `origin/cloud-proto/P-MAP-ACCEPT-1-b`
   (**not compiled** on this base). Not in the brief: `rh-sim` can't see the props, so the server asks for calm ground
   (`review::judge_served`), and a touched-up map is judged with `SavedMap::dressing()`; `judge` chooses the layout by
   `coliseum.is_round()`; seed 1027 in section 8 is from the old maps, choose a new one; the pass rates are old, too. Branch
   `cloud/maps-accept`.

Push after each packet; the coordinator has each one reviewed as it comes, you go on meanwhile.

**What matters:** determinism. No new or reordered RNG draw for maps without the natural option, their digest tests stay green to the
byte, ordered iteration, no platform math. No oracle file changed, nothing outside the brief's write scope. Attempts per map may rise by
up to 12 %; no map is refused for missing the lake rule; camps stay where the plain map has them.

**Checks,** in parts side by side: fmt, clippy `-D warnings` for the touched crates with all features, the packet's tests in debug and
release, then `rh-sim`, `rh-policy`, `rh-server` (Postgres suites may be skipped, say so), `rh-mapdress`, `rh-parity`, `rh-headless`;
`scripts/gate.sh --quick --oracle <task branch>` where it works without Unity.
**Numbers** over at least 300 seeds in release: maps found, attempts per map, share that holds the whole lake rule, share that accepts
every quest including the Watchtowers, before and after; pictures of maps 1 to 6 if the repository's map drawing example runs, small,
under `docs/evidence/cloud-maps/`.

**Done:** the five branches pushed, one or two commits each (`P-MAP-LAKE-1: ...`), and a report for each.

## Rules for every cloud lane

- The repository is PUBLIC. Push only your own branches named below, never `main`, `feature/unity-rework`, `integration/**` or
  anybody else's branch. No force-push, no pull request, no merge, no deploy, no workflow change.
- No edits to `packages/`, `hosting/`, `.github/`, `.claude/`, any `AGENTS.md` or `CLAUDE.md`, `parity/**`, `protocol/fixtures/**`.
- Nothing about the game's story in comments, commit messages, names or documents. No attribution lines in commits. No secrets, no
  personal data.
- `integration/cloud-1224` holds the newest server, maps and network library on top of `feature/unity-rework`. The newest Unity client
  and art are deliberately not here. If something you need is missing, say so instead of inventing it.
- The coordinator is a session on the owner's Mac. It fetches your branches, has them reviewed and merges them. End with the hand-off
  report of `AGENTS.md` as your last message and as `HANDOFF.md` in the evidence folder of your branch.
