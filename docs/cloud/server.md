# Cloud lane: the server half of the new elites and the Plague companion

You implement seven packets one after the other in the Rust server. Six have a brief and red tests on this branch, the first is small and
gets its tests from you.

**Start:** `git fetch origin && git checkout -b cloud/server-leap origin/cloud-task/SERVER-1224` (not from `main`). Read `AGENTS.md`,
`crates/rh-sim/AGENTS.md`, `CLAUDE.md` (pipeline, tiers) and `docs/agent/README.md`.

0. **First: is the ground firm?** The 26 commits were laid onto this base by hand; `crates/rh-sim/src/hash.rs` and
   `crates/rh-sim/tests/content.rs` had to be joined with the leap attack. Everything must compile, clippy clean, and the new tests of the
   six packets must fail by assertion, not by compile error (`scripts/gate.sh --oracle-check` where it applies). Repair what the joining
   broke in one commit of its own and say what it was. The whole C# library once: an earlier run had 2 of 2802 red, one was never named.
1. **P-FIRE-LEAP-3 (`cloud/server-leap`):** a leap that ends early tells everybody who sees her. Today `Event::AttackCancelled` goes out when
   she is displaced, taunted, or uses Warhorn or Stasis, but not when she is stunned (`systems/status/mod.rs`, `on_applied`) and not when her
   weapon changes (`systems/items.rs`, `weapon_changed`, which has no event list yet; callers: swap, pickup, trader, a weapon won from a mob,
   cannon, Swap Stick). Watchers then see the threatened area for up to 440 ms with no blow to come. Only for a leap, as in
   `effects::stop_attacking`; ordinary attacks, wand and bow stay as they are. Short brief, red tests first (one for a stun, one for a
   swap between two swords, one for the cannon), then the repair. No new state, draw or wire format.
2. **P-MOB-BEHEMOTH-1 (`cloud/server-behemoth`)**, 3. **P-ELITE-WINDUP-1 (`cloud/server-windup`)**, 4. **P-HITBOX-NEW-MODELS-1
   (`cloud/server-hitbox`)**, 5. **P-ELITE-SPEED-1 (`cloud/server-speed`)**, 6. **P-ZOMBIE-RISE-1 (`cloud/server-rise-1`)**,
   7. **P-ZOMBIE-RISE-2 (`cloud/server-rise-2`)**, each on top of the one before. The `*.prototype.patch` files beside the briefs are rough,
   unreviewed and older than the leap (they meet it on one line of `systems/weapons.rs`, both lines stay): read them, take what is right.
   RISE-2 raises the protocol; its golden vectors are written by the documented command only
   (`cargo run -p rh-protocol --bin protocol-fixtures`), and the Rust, C# and JS decoders pass them in the same branch. The synced C# copy
   under `client-unity/UnityProject/Assets/RoguehallaNet` and `BakedContent.cs` are written by their scripts.
8. **Measure at the end** (nothing is tuned): `camp_bench` and `raid_sustain` with the new times as the briefs ask ("measure this first"),
   before and after, with spread; and how often a hero who walks straight out of every warning is still hit by each elite. The owner makes
   one balance update later and wants numbers, not changes.

**What matters:** determinism (no new or reordered draw where the brief names none, every new field in save, restore and hash), old replays
and parity fixtures green, no test loosened. A number in a brief that turns out wrong is reported, not bent. These packets may go into the
game only together with the client's new figures; that is the coordinator's business, say it in the report anyway.
**Checks per packet:** fmt, clippy `-D warnings`, the packet's tests, the whole `rh-sim`, `rh-protocol`, `rh-policy` and `rh-server` suites, the
determinism sweep; the C# library where the wire changes. Use Opus for the implementation and a separate reviewer for each packet if you
have sub-agents. Push after each packet; the coordinator has each one reviewed as it comes, you go on meanwhile.

**Done:** the seven branches pushed, a hand-off report for each, the measurements under `docs/evidence/cloud-server/`.

## Rules for every cloud lane

- The repository is PUBLIC. Push only your own branches named below, never `main`, `feature/unity-rework`, `integration/**` or
  anybody else's branch. No force-push, no pull request, no merge, no deploy, no workflow change.
- No edits to `packages/`, `hosting/`, `.github/`, `.claude/`, any `AGENTS.md` or `CLAUDE.md`, `parity/**`, `protocol/fixtures/**`.
  Exception for this lane: golden vectors, archetype rows and pinned hashes that a brief names, written only by their documented commands.
- Nothing about the game's story in comments, commit messages, names or documents. No attribution lines in commits. No secrets, no
  personal data.
- `integration/cloud-1224` holds the newest server, maps and network library on top of `feature/unity-rework`. The newest Unity client
  and art are deliberately not here. If something you need is missing, say so instead of inventing it.
- The coordinator is a session on the owner's Mac. It fetches your branches, has them reviewed and merges them. End with the hand-off
  report of `AGENTS.md` as your last message and as `HANDOFF.md` in the evidence folder of your branch.
