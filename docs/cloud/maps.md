# Cloud lane: maps

You implement two finished packets one after the other in the Rust map generator, as `implementer-opus` (`CLAUDE.md`, `AGENTS.md`,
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
   the start branch and read-only for you. A working, unreviewed prototype: `origin/cloud-proto/P-MAP-LAKE-1`. Read it with your own
   eyes, take what is right, don't copy what is wrong, say what you changed. It has to call `spawns::prepare_from` and walk to
   `coliseum.inside()`, because the arena's middle tile is stone.
2. **P-MAP-ACCEPT-1,** when the first is done and pushed: one shared judgement about a finished map, with two strict rules for every
   saved map (calm ground of at least 0.22 in every region; no start walks more than 1080 permille round natural rock). Brief and tests
   `origin/cloud-task/P-MAP-ACCEPT-1`, prototype `origin/cloud-proto/P-MAP-ACCEPT-1`. Both packets touch `style_rime`: lay its commits
   on top of your finished first packet (`git cherry-pick`), branch `cloud/maps-accept`.

**What matters:** determinism. No new or reordered RNG draw for maps without the natural option, their digest tests stay green to the
byte, ordered iteration, no platform math. No oracle file changed, nothing outside the brief's write scope. Attempts per map may rise by
up to 12 %; no map is refused for missing the lake rule; camps stay where the plain map has them.

**Checks,** in parts side by side: fmt, clippy `-D warnings` for the touched crates with all features, the packet's tests in debug and
release, then `rh-sim`, `rh-policy`, `rh-server` (Postgres suites may be skipped, say so), `rh-mapdress`, `rh-parity`, `rh-headless`;
`scripts/gate.sh --quick --oracle <task branch>` where it works without Unity.
**Numbers** over at least 300 seeds in release: maps found, attempts per map, share that holds the whole lake rule, share that accepts
every quest including the Watchtowers, before and after; pictures of maps 1 to 6 if the repository's map drawing example runs, small,
under `docs/evidence/cloud-maps/`.

**Done:** `cloud/maps-lake` and `cloud/maps-accept` pushed, one or two commits each (`P-MAP-LAKE-1: ...`), and the report.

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
