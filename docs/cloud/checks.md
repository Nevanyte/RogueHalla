# Cloud lane: checks and one measurement

You run the complete non-Unity checks on the combined state and measure one new attack. You change no game code; small scripts and one
evidence folder are fine.

**Start:** `git fetch origin && git checkout -b cloud/checks-1224 origin/integration/cloud-1224` (not from `main`). Read `AGENTS.md`,
`CONTRIBUTING.md` (commands) and `docs/agent/README.md` (the gate).

1. **The checks,** in parts that don't depend on each other, side by side as far as the machine allows: fmt; clippy `-D warnings` for the
   workspace with default and with all features; all Rust suites (`rh-sim` with every feature set the gate uses, `rh-protocol`,
   `rh-policy`, `rh-server`, `rh-persist` and `rh-placement` with a local PostgreSQL 16 through `tools/pgtest/start.sh` if it runs here,
   `rh-headless`, `rh-parity` including `--test fire_roam` and `percept_witness`, `rh-load`, `rh-mapdress`); the determinism sweep; the
   parity report; the engine-free C# library (`dotnet test client-unity/RoguehallaNet.Tests`, if .NET 8 can be had); the JS decoder
   checks; and the release-only tests no gate runs. A list: what ran, passed, failed, was skipped and why; for every failure the
   assertion, whether it fails alone too, and whether it fails on `origin/feature/unity-rework` as well.
2. **A measurement for a later balance update** (nothing is tuned now): the Fire faction's charged leap (`P-FIRE-LEAP-1`, brief in
   `docs/backlog/packets/`). With `balance_lab` and `camp_bench` compare the state with the leap against the same state without it (switch
   it off locally in a throwaway commit you don't push). For all five factions: camp clear times, duels, deaths, damage a second with axe
   and sword, with seeds and spread, so that one sees what is noise. Fire already cleared camps 1.4 to 2 times faster than the others.

**Done:** `cloud/checks-1224` pushed with `docs/evidence/cloud-checks-1224/` (one readable page plus small raw tables), and the report:
failures first, then the leap's numbers, then what could not be run here. Allocation tests can fail on a loaded machine: repeat such a
failure alone before you report it.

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
