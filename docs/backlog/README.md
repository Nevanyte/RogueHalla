# Roguehalla migration: remaining-work backlog

Written for a team that has only this repository (no chat history). Stage 1 built the Rust foundation. This file retains both current work and historical planning rows;
the latest MIGRATION checkpoint and backend workplan distinguish implemented work from actual remaining scope. Read first: [../CONTRACTS.md](../CONTRACTS.md) (invariants `C-*`), [../adr/README.md](../adr/README.md),
[../../parity/README.md](../../parity/README.md), [../legacy/INVENTORY.md](../legacy/INVENTORY.md) (legacy systems and numbers,
and section 9 "stale-doc discrepancies": the legacy `docs/legacy/CLAUDE_LEGACY.md` is a map, **code wins**).

**Historical foundation inventory (superseded by the current checkpoint; do not re-plan these components):** `rh-sim` slice (core layout: [ADR 0009](../adr/0009-core-layout.md) and `crates/rh-sim/README.md`) = lobby -> active -> ended, movement + A* pathfinding (exact legacy port),
fists/sword/shield/axe melee with zero-windup player swings and lag-compensated rewind, pickup/swap/drop, the damage ledger (PvP factor at card power 0,
mitigation, PvP hit cap, simultaneous resolution, kill credit, bounty + announcements, GV, win bonus gate), leaving (MIA),
observations (current sight only), replays and checkpoints; `rh-parity` (the legacy slice scenarios and 300 `findPath` queries match; `cargo run -p rh-parity --bin parity-report`);
`rh-protocol` v6 + C#/JS mirrors; `rh-server` (WSS, admission, resume, drain, limits, interest-managed replication, fill bots on
the policy seat contract, off-tick result sink, private replays); `rh-persist` (Postgres, fenced leases, idempotent
results, atomic achievements, legacy import); `rh-headless`; `tools/browser-proof`; `client-unity` (RoguehallaNet tested;
actual Unity 6000.0.85f2 Web build and the selected MVP match loop verified, including HUD, rewards/results and reconnect).
Initial loot discovery and all seven reliable views are integrated; broader content and cloud deployment remain open. The ported tick order is the table `schedule::PHASES` in `crates/rh-sim/src/schedule.rs` (run by `systems::update_active`); unported
rows are `Pending("P-...")` entries there, named after the legacy rows, and [../CONTRACTS.md](../CONTRACTS.md) C-TICK describes them.

## Backend continuation (owner instruction, 2026-11-09 America/Edmonton)

Remaining Rust gameplay, bots and quest backend preparation are active in a separate lane alongside Claude's
Unity/networking effort. DeepSeek implements Rust; Sol/Luna handle most architecture, inventory, plans and independent
review; Codex coordinates, admits changes and updates shared records. Work starts from committed backend `4151b3af`
in `codex/backend-gameplay-quests`, leaving Claude's primary checkout and active branches untouched.

Completed private admission: [P-BOT-MEMORY-ADMISSION-1](packets/P-BOT-MEMORY-ADMISSION-1.md), integrated as `8a2d3c6c`
after independent review of DeepSeek `0ea1589a` and its new-base focused tests/lint. The
[quest architecture](../coordination/QUEST_BACKEND_REWORK.md) and [P-QUEST-BACKEND-1](packets/P-QUEST-BACKEND-1.md)
have frozen actual-source evidence (`c605f2fb`); Stage0 is independently admitted and integrated as `8a11520d` + `56843a8e`, with content `8edd862f48ffa100` and unchanged schemas. The behavior-preserving objective/reward extraction is independently admitted as `ad98c441` + `9debd3e2`. The repaired [notice continuation](packets/P-QUEST-NOTICE-CONTINUATION-1.md) is independently admitted as `51a43597` + `0085ff79`; Root's combined check passes6 new and1 unchanged test. Its six-case witness does not establish complete181-record transport or browser quest parity. The reviewed test-only [Room delivery proof](packets/P-QUEST-ROOM-DELIVERY-1.md) is now dispatched from `9ee84dfe` to `backend-quest-room-delivery`; native completion/Outbox/privacy evidence remains to be produced.
[P-BOT-STRATEGY-1](packets/P-BOT-STRATEGY-1.md) is independently admitted through `2b05e607`; the later Send/mutable-goals composition bridge `96905908` is admitted as `04577169` + `030b3be8`. [P-BOT-TACTICS-1](packets/P-BOT-TACTICS-1.md) native `cdf5b70f` is admitted as `df62934a`, with154/720 source,238 author library tests and18 Root integrated focused tests. [P-BOT-MODULES-1](packets/P-BOT-MODULES-1.md) native `0c6dcee4` is independently admitted as `721d04da`:255/3259 source,24 intake negatives,28 semantic controls,354 author library tests and unchanged shared-engine overlaps/lint/format. Root's combined policy check at `721d04da` passes389/389, plus format and strict default/all-feature lint.

Full Brain source `6aaa4c6d` is independently released as `5a5a28c6` + `8fa97f24`; the Hand feature gate `76f8a9aa` is admitted as `483c1490` + `2436ed80`. The separate [path allowance bridge](packets/P-BOT-PATH-BUDGET-1.md) `5d351cb5` is admitted as `07babf29` + `6b4dbfad`, with3 Root tests. The [native Brain plan review](../evidence/bot-brain-native-plan-review/README.md) requires exact service/module/config identity and all-command Memory.noteSent. Its final four-file interface lease is reviewed and Root-approved; full private Brain is dispatched at `c050d938` to isolated `backend-bot-brain-native`. No native Brain admission is claimed. Potion-fact proof `aa05af1c` is admitted as `ae29dc1b` with5 Root tests at `06833e40`, limited to actual Active samples and explicit Ended/missing-owner refusal. The fair activation plan is reviewed at `10e9a901`; missing publication/binding work remains open.

Earned NPC bleed restore is independently admitted from `0be00f95` as `dedb8658`, with6 NPC and2 crash tests passing on Root's combined tree. Card feedback is still being implemented and reviewed in `backend-card-bleed-feedback`; its canonical amounts, viewer privacy, source comparison and measured capacity gates are not yet admitted. The morning instruction is backend development until **10:30am Edmonton November10 (17:30UTC)**, no Claude communication before then, followed by final merge/verification and the authorized `play.rougehalla.com` test deployment targeting11am. Standing owner approval applies; exact artifacts, the full client checklist and final Opus review remain required.
Use the [reconciled workplan](../coordination/BACKEND_GAMEPLAY_WORKPLAN.md) for this lane's queue and scopes.
Full live bot activation remains dependent on legitimate shared observations; no hidden-state shortcut,
protocol change or new quest design is implied. Treat older broad completion/partial rows below as historical until
reconciled with code and current evidence; neither a `Partial` comment nor an existing module alone establishes status.

## Historical November9 coordinator checkpoint

The [current migration checkpoint](../MIGRATION.md) supersedes the older version/status lists below:14/29/23/21/15/content7c6a633f68c2cc72. Native SlowStarter/complete MarkTax/PackLeader/readonly WalkHint and source timings are integrated with63 strict source cases and a derived native tape. Actual Training90 passes its frozen engine cut; layout/complete browser remain open. Pure owned-seat resume/checkpoint storage and private socket components are reviewed, with UI adoption/new-page proof and full fact/Brain activation still separate. Owner scope is the **full original port**, including durable regional hosting and matched M5 Pro performance; the earlier playable-core scope is historical. AWS login renewal is owner-deferred. Consult PROJECT_COORDINATION before allocating work; do not duplicate released components.

## Historical November 8 integration handoff

Use the superseding [migration checkpoint](../MIGRATION.md#consolidated-working-checkpoint-2026-11-08),
[lead/worker ownership and priorities](../PROJECT_COORDINATION.md) and
[protocol11 decision](../adr/0021-protocol11-union.md). The descriptive v6/foundation list above is historical; the union
now uses protocol11/checkpoint24/replay18/observation17/policy13 and includes native cards, arena/training, quests/traders,
bot planning/fill/tournament and faction/consumable continuations. Audit each packet's remainder before allocating work.

Keep active workers isolated. DeepSeek handles fixed-interface Rust ports, fixtures and mechanical tests; the lead owns
architecture/privacy/protocol decisions, merges, shared records and Cargo.lock. Current gates are Knowledge RNG/rounding/
null repair, the proposed fair observation leaves, safe opt-in bot learning, remaining native strict parity and complete
public Wish/Trophy/quest/trade/fact transports. The Unity art lane is independently proving a browser match and1440p
performance; local latency evidence is candidate-specific. Durable cloud/account/regional and matched full-game release
gates remain open. The removed Calgary MVP and old benchmarks do not satisfy those gates.

## How to pick up work

**Current first-release scope (owner decision 2026-11-05): playable core first.** Complete one browser match with
combat, mobs, a small card/chest selection, a functional Unity HUD and one AWS staging region. Quests, traders,
advanced bots, visual polish and large-scale hosting tests are deferred; this backlog retains the full original scope
for later milestones. Work only on dependencies needed for that loop now, preserving focused parity and regression
checks. See the concrete finish line in [MIGRATION](../MIGRATION.md#first-playable-release-scope--owner-decision-2026-11-05).

**Full-port continuation (owner2026-11-06):** continue this goal beyond the playable-core milestone. Deferred content,
complete browser/account flows, durable cloud progression and regional scaling remain required later work. Rust
gameplay/parity/headless lead; CAD20 total remains unchanged. The bounded Calgary run is now removed after verified cleanup.

**Current MVP gate:** the local and public Calgary Unity loop now passes, including loot/chest choice, results and
reconnect; [cloud evidence](../evidence/first-playable-calgary/README.md) records the temporary single-host deployment.
The bounded owner playtest and verified cleanup are complete at13:03:33UTC on2026-11-06. The practice deployment is
removed. Managed GameLift, persistent progression, full browser/content coverage and matched legacy performance remain
required full-port gates.

**First Claude handoff integrated (owner request 2026-11-05).** PR25–27 from
[P-CLAUDE-INFRA-1](packets/P-CLAUDE-INFRA-1.md) are integrated with coordinator repairs; the broad reservation is closed.
See [external integration evidence](../evidence/stage2-external-integration/README.md). Same-volume recovery, account
routes, local lifecycle/load/placement tests and infrastructure preparation are implemented. Durable placement restart
recovery, real cloud adapters/deployment and full-game capacity remain open. New work requires its own bounded packet.

**Parallel Kimi handoff (owner request 2026-11-05).** [P-KIMI-VERIFY-1](packets/P-KIMI-VERIFY-1.md) reserves new
headless determinism-sweep files, `tools/determinism/**` and `.github/workflows/determinism.yml` for a separate Kimi
branch. **Integration update:** PR24 is merged as `1d26fd61`; the exclusive reservation is complete. Native Linux
x86_64/aarch64 comparison and both replay directions passed at `3558f83a` (CI `42093826602`); the merged revision
refresh is tracked in MIGRATION. Kimi implements bounded Rust verification and native architecture checks, with no gameplay/shared-library
changes. Codex independently reviews results and retains shared status/contract/lockfile ownership. Both native architectures, exact comparison and foreign replay directions also passed at merge `1d26fd61`
(CI `42101769249`); this closes the implemented-domain P-CI-2 gate, not full-game determinism.

**External milestone handoffs (owner request 2026-11-05).** Both bounded handoffs are integrated after independent
review and coordinator repairs: [P-CLAUDE-PLACEMENT-2](packets/P-CLAUDE-PLACEMENT-2.md) provides the locally verified
durable placement library; [P-KIMI-FOLD-1](packets/P-KIMI-FOLD-1.md) provides the pure stat-fold kernel. Their external
write reservations are closed. Neither completes gameplay, cloud deployment or client flows. Codex retains shared
integration and the remaining backlog; provider/authentication/scheduler work remains P-PLACEMENT-3.

**Dependency order (earliest first).** A packet may start once everything it depends on is merged; "Ready packet" items have a
full spec in `packets/<ID>.md`, "Coarse" items need a packet written (copy the section list below) before they start.

| Wave | Items | Why this order |
|---|---|---|
| 0 | P-CAPTURE-1 | Every mechanic packet needs the generalised capture tool and the re-capture CI job (the Rust CI baseline, `.github/workflows/rust.yml`, already exists) |
| 1 (parallel; P-COMBAT-2 merges after P-COMBAT-1 for the sword/shield cases) | P-COMBAT-1, P-COMBAT-2, P-MAP-1, P-ARENA-1, P-UNITY-1, P-HOST-1, P-PERSIST-2, P-NET-1, P-BOTS-1 | No hard dependency on each other; they touch different crates. Shared files (below) are merged one at a time |
| 2 | P-COMBAT-3 (after COMBAT-2), P-FACTION-1 (after COMBAT-1), P-MOBS-1 (after COMBAT-1/2, owns the camps part of `rh-map/2`), P-STATUS-1, P-VISION-1 | Locks need ranged aim; signatures need hit events with weapon info; mobs need weapons and camps |
| 3 | P-ABIL-1, P-CARDS-1, P-FACTION-2..5, P-TERRAIN-1, P-LOOT-1, P-CONS-1, P-TRADE-1, P-MOBS-2, P-ARENA-2 | Build on waves 1-2 |
| 4 | P-CARDS-2/3, P-QUEST-1, P-BOTS-2..7, P-NET-3..6, P-UI-*, P-OPS-*, P-LOAD-* | Need the mechanics they present or measure |
| 5 | P-MIG-*, P-OSS-*, P-ML-* follow-ups | Cutover and release; several are owner decisions |

**Shared-file rule.** These files change in almost every mechanic packet; merge those packets one at a time and rebase,
never in parallel: `crates/rh-sim/src/schedule.rs` (the tick as data: **never reorder rows**; a mechanic flips its rows
from `Pending("P-XXX-n")` to `Ported(fn)` at their legacy position, and `crates/rh-parity/tests/schedule.rs` fails when a
table stops matching `parity/schedule/legacy_schedule.json`), `crates/rh-sim/src/content.rs` (and `content_hash`),
`crates/rh-sim/src/observe.rs` (`OBSERVATION_VERSION`), `crates/rh-protocol/**` + `client-unity/RoguehallaNet/Protocol/**` +
`protocol/fixtures/v<PROTOCOL_VERSION>.json` (current v6, golden vectors in Rust/C#/JS), `crates/rh-server/src/wire.rs`,
`Cargo.toml`/`Cargo.lock`, and `parity/legacy-capture/capture.ts`. **A mechanic is a new file, not an edit of a monolith:**
`crates/rh-sim/src/systems/<mechanic>.rs` (every entry point `fn(&mut Cx)`) plus its rows in `schedule.rs`; its state goes
in `state.rs` (hashed and checkpointed), its per-tick working sets in `scratch.rs`, and a hook link it ports is a `fn(&mut
Hx, &HookArgs)` in its own file, fired by the call site that legacy has (`hooks::fire`). `sim.rs` is a facade and `Cx::submit`
is the only input path inside the tick ([ADR 0009](../adr/0009-core-layout.md)); a `Command` can only come from `validate` (it is
opaque, and decoding re-validates), so a new command variant is a `RawCommand` variant plus its `validate` arm.
Every sim-editing packet also keeps these green: per-tick lists live in `TickScratch` (never serialized), `crates/rh-sim/tests/no_alloc.rs`
stays at zero allocations per step, new content is registered in `content.rs` (and `content_hash`), every new serialized field
is covered by `tests/hash_coverage.rs` (each leaf must change the state hash), new state with an invariant gets a rule in
`check_world` (`checkpoint.rs`, one refusal test each), and `crates/rh-parity/tests/schedule.rs` and `tests/content.rs`
classification still pass. Update `what_the_slice_has_ported_stays_ported`
in the schedule test for the rows you flip.

**Status records.** Only the coordinator updates shared status records: the `docs/MIGRATION.md` checkpoint (referenced by
`AGENTS.md`, `CLAUDE.md`, `CONTRIBUTING.md` and `docs/REQUIREMENTS.md`), the
status table in [../CONTRACTS.md](../CONTRACTS.md), and `Cargo.lock` (`AGENTS.md`: a packet that adds a crate or dependency
lists it in its hand-off and the coordinator regenerates the lock). A worker updates only its packet's exclusive write
scope plus the row of the item in this file it finishes (status -> "Done (<commit>)"), and reports evidence (commands run
and results) in its hand-off.

**Adding a packet.** Create `packets/<ID>.md` with exactly these sections: ID and outcome; Dependencies; Relevant legacy paths
(verified with `rg`); New paths; Exclusive write scope; Contracts and references; Behaviour to preserve; Acceptance checks;
Validation commands (only commands that exist, or "to be created by this packet"); Risk and suggested model tier; Known
traps. Then change the item's status here from "Coarse" to "Ready packet". Cite real files; do not invent numbers.

**Cross-cutting rules every packet inherits.**
- Parity policy ([../../parity/README.md](../../parity/README.md)): discrete outcomes exact; continuous values within 2e-6
  after the fixture's 1e-6 rounding; a tolerance that hides a changed hit, winner, reward or timing is a harness bug.
- Randomness (C-RNG): the core reads no entropy or clock; every new stream is a new field of `Secrets` with its own seed;
  secrets never appear in observations, snapshots, events or public exports; the public map seed never reproduces
  gameplay randomness. Legacy streams: `docs/legacy/INVENTORY.md` section 4.
- Numbers (C-NUM, ADR 0007): f64, legacy evaluation order, no FMA, transcendentals only through `rh_sim::math`
  (`libm`). JSON checkpoints/replays need `serde_json` with `float_roundtrip`.
- New public data needs an observation field (C-OBS leak tests stay green), a protocol addition (version bump, C# mirror,
  golden vectors) and a content-hash update; legacy events emitted between ticks travel with the next step.
- Optimization (R-OPT-2): any change justified by speed or size records observed cost, mechanism, behavioural risk and
  before/after evidence (revision, hardware, workload, build mode); existing tools: `cargo run --release -p rh-parity --bin
  parity-bench -- crowded_8 20` vs `npx tsx parity/legacy-capture/bench.ts --scenario crowded_8`, and `cargo run --release -p
  rh-server --bin wirebench`. Complexity without demonstrated value is removed.
- Policies and ML seams: architecture only. **No training, rewards, datasets, model runtimes, Python bindings, inference
  services or GPU resources** anywhere in this backlog.

## Backlog

Status: **Ready packet** (spec in `packets/`), **Coarse** (outcome known, packet to be written), **Blocked** (external gate).
Paths are relative to `packages/` unless they start with `crates/`, `docs/`, `deployment/`, `client-unity/`, `scripts/` or
`parity/`. `shared` = `packages/shared/src`, `server` = `packages/server/src`.

### 1. Simulation mechanics

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-QUEST25-BOARD-1 | [Ten shared offers, two in each starting zone](packets/P-QUEST25-BOARD-1.md) | K1 and styled maps | In progress, owner-approved Top 25 program (2026-11-18) | quests.ts and the Top_25 workbook |
| P-QUEST25-ATTEMPTS | [Personal objectives, retries and completion](packets/P-QUEST25-ATTEMPTS.md) | BOARD-1 | Implemented on the Top 25 playtest branch | quest objective and credit hooks |
| P-QUEST25-REWARDS | [Named spells, permanent rewards and loot choices](packets/P-QUEST25-REWARDS.md) | ATTEMPTS | Implemented on the Top 25 playtest branch | Top_25 and Spell_Reworks |
| P-QUEST25-SPECIAL | [WallBuster and planted Rebirth Egg](packets/P-QUEST25-SPECIAL.md) | REWARDS | Implemented on the Top 25 playtest branch | Spell_Reworks |
| P-QUEST25-WIRE | [Owner quest state and validated actions in protocol v19](packets/P-QUEST25-WIRE.md) | ATTEMPTS, REWARDS | Implemented on the Top 25 playtest branch | quest bridge and v18 codec |
| P-QUEST25-CONTROLS | [Two quest cast bindings, weapon swap and Wish](packets/P-QUEST25-CONTROLS.md) | WIRE | Implemented on the Top 25 playtest branch | Unity game controls |
| P-QUEST25-JOURNAL | [Journal, map markers, nearby interactions and spell slots](packets/P-QUEST25-JOURNAL.md) | CONTROLS, WIRE | Implemented on the Top 25 playtest branch | Unity HUD and quest bridge |
| P-QUEST25-WORLD-CUES | [Visible spell effects and public activity markers](packets/P-QUEST25-WORLD-CUES.md) | REWARDS, WIRE | Implemented on the Top 25 playtest branch | Spell_Reworks and Unity world presentation |
| P-QUEST25-PLAYTHROUGH | [Two-seat server playthrough and reconnect](packets/P-QUEST25-PLAYTHROUGH.md) | JOURNAL, SPECIAL | Implemented on the Top 25 playtest branch | Rust room and Unity observation |
| P-COMBAT-1 | Items and the other melee weapons: pickup/swap/drop, sword stagger, shield block/riposte, axe shred, weapon specials flag, weapon racks for tests | P-CAPTURE-1 (soft) | Core and selected MVP live discovery implemented/reviewed; broader loot content remains | server/src/sim/loot.ts, weapons.ts, melee.ts; shared/weapons.ts, interactions.ts |
| P-COMBAT-2 | Projectiles: bow/wand, lead aim, wand splash, ball vs arrow, swing vs ball | P-COMBAT-1 (merge first for sword/shield cases) | Authoritative phase, lock creation and current-point projectile projection/transport implemented; stable flight presentation and remaining one-shot cues deferred | server/src/sim/projectiles.ts, weapons.ts; shared/weapons.ts, interactions.ts, policies.ts |
| P-COMBAT-3 | Target lock (wand click), committed-cast/cancel behavior and attack-move | P-COMBAT-2 | Core/policy/headless and live protocol/client target integration implemented/reviewed | server/src/sim/targeting.ts, weapons.ts; shared/constants.ts |
| P-COMBAT-4 | Loot world: weapon crates, ground spots, bodies drop weapons, loot tables, `holdBirth` | P-COMBAT-1, P-MAP-1 (crate/ground spots) | Coarse | server/src/sim/loot.ts, lootTables.ts |
| P-FACTION-1 | Faction signatures (burn, backlash, disease + execute, mark, chill) with engagement rules, lifesteal; shared engagement/Holy foundation | P-COMBAT-1 | All five base-player factions and temporal reporting implemented/reviewed in explicit default-Off modes; auxiliary/card/mob domains and producers remain | server/src/sim/factions.ts; shared/factions.ts, signatures.ts, signatureShares.ts, mark.ts |
| P-FACTION-2 | Fire roam | P-FACTION-1, P-STATUS-1 | Coarse | server/src/sim/fireRoam.ts; shared/fireRoam.ts; docs/FIRE_ROAM.md |
| P-FACTION-3 | Plague corpses, owned zombie, `consumeCorpse` | P-FACTION-1, P-MOBS-1 | Coarse | server/src/sim/plagueCorpses.ts, plagueZombies.ts; shared/plagueCorpses.ts; docs/PLAGUE_CORPSES.md |
| P-FACTION-4 | Sentenced hunt (`huntTarget`) | P-FACTION-1 | Coarse | server/src/sim/sentencedHunt.ts; shared/sentencedHunt.ts; docs/SENTENCED_HUNT.md, SENTENCED_REDESIGN.md |
| P-FACTION-5 | Bruiser/champion passives | P-FACTION-1, P-CARDS-1 | Coarse | server/src/sim/bruiserPassives.ts; shared/championPassives.ts; docs/BRUISER_PASSIVES.md |
| P-STATUS-1 | Status runtime (14 kinds, `STATUS_RULES`), fields (areas), `displace`, effect bits | P-COMBAT-1 | Core integrated/reviewed:79 Sim +1 role source cases,14 privacy pairs,1,252-test workspace and WSS proof pass. Selected live status/field transport implemented; remaining mechanic producers and one-shot cues are P-NET-3 | server/src/sim/status.ts, fields.ts, displace.ts; shared/status.ts |
| P-ABIL-1 | Cast pipeline and five Wishes (`freeze`, `swarm`, `trial`, Fire's Blaze Step `blaze`, `lastStand`), stock clocks and wish lock | P-STATUS-1, P-COMBAT-3; P-ARENA active collision/teleport seams | [Ready packet](packets/P-ABIL-1.md);Bounded five-Wish native kernel integrated/reviewed with genuine Cast/refund,53 main cases+six companions. Full INCOMPLETE: exactten coupled card/player-reset/training/NPC cases and public transport. [Evidence](../evidence/stage2-abilities/native/README.md) | server/src/sim/abilities.ts; shared/abilities.ts, blink.ts |
| P-CARDS-1 | Stat mirrors and the `foldRows` build fold, card catalog (80 cards), card hooks, on-hit pipeline, guards G1-G13, PvP factor beyond power 0 | P-COMBAT-1, P-STATUS-1; in-flight Wish card-memory seam | [Full packet](packets/P-CARDS-1.md);409-case catalog/reward source accepted and coordinator pinned check passes. Native Slow Burn/Pocket Sand/Siphon plus shared stat/farm consumers remain the active subset; full runtime/hooks remain | server/src/sim/mods.ts, cardHooks.ts, cardState.ts, onHit.ts, vsProbe.ts, buffs.ts; shared/cards.ts, effects.ts, mods.ts, rules.ts |
| P-KIMI-FOLD-1 | Pure stat fold, mirrors and numeric chest boosts; 4,096-case CI differential plus 100,000-case bounded stress inventory | Reviewed integration `5b1a7aae`; independent of pending runtime | Pure kernel integrated at `7f294cc7`; 1,031-test workspace, Rust/C#/browser CI and all six native determinism jobs passed. Does not complete P-CARDS-1 | shared/mods.ts, effects.ts, chestBoosts.ts, constants.ts |
| P-BALANCE-1 | Rust duel/matrix balance harness: every weapon edge x faction mirror, legacy verdict thresholds (0.6 / 0.5 / 0.5), cell-by-cell legacy comparison; verification tool only | P-COMBAT-1, P-FACTION-1 (integrated), P-CAPTURE-1 | Parked 2026-11-10 by owner direction ([spec](packets/P-BALANCE-1.md)); oracle and legacy capture kept on `packet/P-BALANCE-1` as a loose reference | server/src/harness/{duel,matrix,report}.ts; shared/weapons.ts |
| P-BALANCE-2 | Camp-clear bench: each faction and weapon clears each camp kind under `LegacyCircle` and `Archetypes`; ticks, damage, healing, control seconds; verification tool only | none | Done (eff7384a; [spec](packets/P-BALANCE-2.md)) | shared/constants.ts (camp and mob multipliers); server/bench |
| P-BALANCE-3 | Walk-time table: whole-map greedy camp tour over N styled seeds, leg times in seconds at base speed, contested share; verification tool only | none | Ready packet (owner request 2026-11-13; [spec](packets/P-BALANCE-3.md)) | none (new measurement) |
| P-HOLY-DEMON-BLOOD-1 | Holy camp lifesteal (0.005 per eligible camp clear) in combat and in build marks; closes DEV-012 | none | Done (3ce3c031; [spec](packets/P-HOLY-DEMON-BLOOD-1.md)) | shared/championPassives.ts, constants.ts; server/src/sim/factions.ts; shared/combatReadability.ts |
| P-SIM-BUILDSUMMARY-1 | Pure server-side GAINED strip values and mob-bonus rows for one player (no state, observation or wire change) | P-HOLY-DEMON-BLOOD-1 | Done (1639287d; [spec](packets/P-SIM-BUILDSUMMARY-1.md)) | client/src/ui/buildModel.ts, buildHud.ts |
| P-WIRE17-MAP-1 | Protocol 17: map blob carries camp markers, coliseum and gates, concealment bushes; reserved prop and ground-variant sections | P-HOLY-DEMON-BLOOD-1 | Done (b2305100; [spec](packets/P-WIRE17-MAP-1.md)) | shared/schema.ts (map never synced); client/src/ui/minimapMarkers.ts |
| P-WIRE17-HUD-1 | Protocol 17: camp rewards, ward verdict and expiry, owner-only build summary (GAINED values, mob-bonus rows); observation 25, policy 19 | P-WIRE17-MAP-1, P-SIM-BUILDSUMMARY-1 | Done (e018b7fe; [spec](packets/P-WIRE17-HUD-1.md)); the negative vectors note is folded into P-WIRE17-HUD-2 | client/src/ui/buildModel.ts, championCombatModel.ts; client/src/render/CampWards.ts, CampBuffs.ts |
| P-WIRE17-HUD-2 | Protocol 17: champion panel values (per-hit split, attacks/s, passive numbers, roam charge) in the owner summary; weapon scaling terms in Welcome; negative vectors for the HUD-1 fields | P-WIRE17-HUD-1 | Brief ([spec](packets/P-WIRE17-HUD-2.md)); needs oracle | client/src/ui/championCombatModel.ts |
| P-UNITY-HUD-BUILD-1 | Unity GAINED strip and mob-bonus row from the owner build summary | P-WIRE17-HUD-1 | Ready packet ([spec](packets/P-UNITY-HUD-BUILD-1.md)) | client/src/ui/buildModel.ts, buildHud.ts, mobStatsHud.ts |
| P-UNITY-HUD-CAMPS-2 | Unity camp reward badges and ward beacons on the minimap, Tab map and in the world | P-WIRE17-HUD-1, P-UNITY-HUD-CAMPS-1 | Ready packet ([spec](packets/P-UNITY-HUD-CAMPS-2.md)) | client/src/render/CampBuffs.ts, CampWards.ts; ui/minimapMarkers.ts |
| P-REGEN-COMBAT-1 | No passive regeneration in combat as `SimConfig::regen_in_combat` (default `Legacy`; live profiles `Off`); DEV-017 | none | Done (cloud session, merged 88265fb2; [spec](packets/P-REGEN-COMBAT-1.md)); fix: [P-REGEN-COMBAT-1-fix](packets/P-REGEN-COMBAT-1-fix.md) Ready | shared/constants.ts:665, server regen.ts |
| P-LEECH-GROUPING-1 | Leech score summed in legacy order | none | Done (cloud session, merged 88265fb2; [spec](packets/P-LEECH-GROUPING-1.md)) | server/src/sim/killAugments.ts |
| P-SIGNATURE-1 | `--map-pool --signature-landmarks`: volcano, church, bog tree, frozen cave as real terrain on pooled maps (off by default) | P-MAP-3 | Done (cloud session, merged 88265fb2; [spec](packets/P-SIGNATURE-1.md)); fixes: [P-SIGNATURE-1-fix](packets/P-SIGNATURE-1-fix.md) Ready; P-SIGNATURE-2 (owner wording) to write | none (new terrain) |
| P-BOT-BRAIN-LIVE-1 | Drive the ported Brain live and headless through the seat contract | P-BOT-FAIR-ACTIVATION-1 | Ready packet ([spec](packets/P-BOT-BRAIN-LIVE-1.md)); left to the cloud session card (start in one place only) | server bots |
| P-LOBBY-TIMING-1 | Owner rule 2026-11-10: 15 s lobby, bots fill at second 13 when no human match formed; legacy timing stays the default mode | none | Done (23781a6a; [spec](packets/P-LOBBY-TIMING-1.md)) | shared/constants.ts (lobby), server/src/sim/step.ts, bots/brain/types.ts (BOT_FILL_DEFAULTS) |
| P-LOBBY-ACTIVITY-1 | Public lobby activity endpoint and hub presence (who is in a game, who is waiting); roster delivered in the lobby phase | none | Done (3ce3c031 batch; [spec](packets/P-LOBBY-ACTIVITY-1.md)) | server/src/index.ts (lobby routes), guards/lobbyStatus.ts; shared/messages.ts |
| P-CARDS-2 | Camp chests, `choose`, augments, stat chests/crates, chest boosts, skip heal/GV | P-CARDS-1, P-MOBS-1 | MVP stat/elite chests, offers/choose/skip and eight boosts implemented; actual Unity choice/build proof passes; remaining pool remains open | server/src/sim/chests.ts; shared/rewards.ts, chestBoosts.ts |
| P-CARDS-3 | Kill augments and mob stat stacks (`MOB_KILL_STACKS` 3) | P-CARDS-1; P-MOBS-1 actor/combat stages for runtime capture | Coarse | server/src/sim/killAugments.ts, mobStats.ts; shared/killAugments.ts, mobStats.ts; docs/MOB_PROGRESSION.md |
| P-CONS-1 | Consumables: stored potions, wind emblems, 75 s cannons, `useConsumable` | P-LOOT-1 or P-COMBAT-4, P-MOBS-1 | Small potion storage/use/healing implemented with source/restore/headless/Unity proof; wind, other potions and cannons remain deferred | server/src/sim/consumables.ts; shared/consumables.ts |
| P-TRADE-1 | Neutral traders and per-run stat exchanges, `trade` | P-CARDS-3 | Coarse | server/src/sim/traders.ts; shared/traders.ts |
| P-QUEST-1 | K1 quests (20 defs, 10 known), accept, carriers, hidden offers, lifecycle | P-MOBS-1, P-CARDS-3, P-MAP-1 | Native lifecycle, givers, public actions and selected notices0/4 implemented/reviewed. Grand Tour mask repair admitted on backend lane; objective/reward extraction independently admitted in [P-QUEST-BACKEND-1](packets/P-QUEST-BACKEND-1.md). Notices1/2/3/5 repaired native consumer `e499d865` is independently admitted and integrated; complete public/Claude-owned client flow acceptance remains. Future quest design is not invented. | server/src/sim/quests.ts; shared/quests.ts; docs/quests.md |
| P-VISION-1 | Vision: actual 30 s private trail, owned wards, restore, bushes (`bushConceals`) | P-MAP-1 (bush layer), P-NET-3 | Trail/bush/attack-exposure prerequisite implemented and reviewed; remaining producers/dynamic geometry in [packet](packets/P-VISION-1.md) | server/src/sim/vision.ts; shared/vision.ts, bushes.ts |
| P-TERRAIN-1 | Hazards: ember burn, bog slow, ice slide (`walkFighter`), light heal; faction exemptions | P-MAP-1 (terrain layer), P-FACTION-1 | Bounded native kernel integrated/reviewed;20 born cases fully match and1 retains exact card-pool gap. Full packet INCOMPLETE: arena/training/full NPC/public-fact requirements remain. [Evidence](../evidence/stage2-terrain/README.md) | server/src/sim/terrainEffects.ts; shared/terrain.ts, walk.ts |
| P-ARENA-1 | Planning phase + spawn deal from a private stream, coliseum schedule/teleport/gates, patience, sudden death | Complete map layers and bounded terrain kernel integrated | Bounded native authority integrated/reviewed: planning/deals, lifecycle, collision/history and native observers. Full packet INCOMPLETE: full card hooks/arena-owned projection, wire/client and durable shutdown/MIA; genuine Wish/refund prerequisite now separately passes. [Evidence](../evidence/stage2-arena-native/README.md) | server/src/sim/planning.ts, arena.ts, step.ts; shared/planning.ts, coliseum.ts, rules.ts |
| P-ARENA-2 | Training rooms and the `train` console (card/stat/camp/chest/clear) | P-CARDS-2, P-MOBS-1 | Coarse | server/src/sim/training.ts; shared/training.ts |
| P-MOBS-CATALOG-1 | Pure typed 30-type/five-role catalog and draw-injected roster helpers; no actor/runtime or native RNG claim | Existing source and capture baseline | Integrated after independent acceptance and actual content registration; 322 +120 source cases, 327 aggregate checks, 1,207-test workspace gate passed. See stage2-mob-catalog evidence | shared/mobs.ts, rosters.ts, rng.ts |
| P-MOBS-1 | Full regional mob runtime: true non-seat actors, shared NPC combat/AI, camp lifecycle and applied rewards | P-MOBS-CATALOG-1; P-STATUS-1 for actor integration; staged card/stat producers for completion | Selected shared-actor Holy/Fire/Plague PvE and camp lifecycle/rewards implemented with source/headless/Unity proof; full regional runtime/scale gates remain open | server/src/sim/mobAI.ts, mobLife.ts, camps.ts; shared/mobs.ts, rosters.ts |
| P-MOBS-2 | Camp-clear heal, wards, elite chests, regen, `campCleared` hook chain | P-MOBS-1, P-CARDS-2 | Coarse | server/src/sim/campHeal.ts, regen.ts, camps.ts |
| P-AUG-RULES-1 | Elite/augment rework seam: `SimConfig::augments` / `elites` (`Legacy` default, `Rework` live), a rule-aware card `Tuning` on `MatchStatic`, and an elite seam; empty overrides | none | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 1) | shared/cards.ts, constants.ts |
| P-CONTENT-REGOLDEN-1 | One documented command that recomputes the content hash and refreshes every pinned copy | none | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 1) | none (tooling) |
| P-AUG-UI-1 | Unity card text for the 22 retuned augments | none | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 1) | client/src/ui (card text) |
| P-AUG-CONTENT-1 | Augment_Tuning numbers as `REWORK_*` registry rows; Boom cap 2.6; helper share 12; content move 1 | P-AUG-RULES-1, P-CONTENT-REGOLDEN-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 2) | shared/cards.ts |
| P-SIM-BENCH-SEAM-1 | Feature-gated trusted build setup for headless benches | P-AUG-RULES-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 2) | none |
| P-AUG-PLANT-1 | Port Plant Your Feet's range multiplier for every weapon (all worlds) | P-AUG-RULES-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 2) | server/src/sim/weapons.ts:333-340 |
| P-AUG-TUNE-1 | Rework logic: Wishful Thinking percent, Third Time 2.5x, Gambler split chances | P-AUG-CONTENT-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 3) | server/src/sim/cardHooks.ts, onHit.ts |
| P-AUG-POOL-1 | `REWORK_POOL` (+5 built augments), faction offer rule, Eye for an Eye weighting, console pool | P-AUG-CONTENT-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 3) | shared/rewards.ts, cards.ts |
| P-ELITE-BENCH-1 | camp_bench elite mode with minute-5 builds; death-rate table | P-SIM-BENCH-SEAM-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 3) | server/bench/campDuel.ts |
| P-AUG-NATIVE-1a | Native augment ids (14), state, caps, content move 2 | P-AUG-CONTENT-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 4) | none (new augments) |
| P-ELITE-SHARE-1 | Elite helpers earn 12 themed stacks | P-AUG-CONTENT-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 4) | server/src/sim/mobLife.ts |
| P-AUG-NATIVE-1b | Native hooks, batch tables, own-only readouts; Marksman's Tally and Bastion | P-AUG-NATIVE-1a | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 5) | none (new augments) |
| P-ELITE-PICK-1 | Killer's 5 s first pick at the elite chest | P-AUG-POOL-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 5) | server/src/sim/chests.ts |
| P-ELITE-TUNE-1 | Elite Rework numbers to the owner-approved death-rate target; content move 3 | owner OK, P-AUG-NATIVE-1a | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 5) | shared/constants.ts (elite multipliers) |
| P-AUG-NATIVE-2 | Calluses, Executioner's Ledger, Eighth Strike | P-AUG-NATIVE-1b | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 6) | none (new augments) |
| P-AUG-NATIVE-3 | Pathfinder, Hazard Walker, Wish Engine, Overflow | P-AUG-NATIVE-1b | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 6) | none (new augments) |
| P-WIRE19-A | Protocol 19: native card ids and chest first-pick end time | P-AUG-NATIVE-1a, P-ELITE-PICK-1 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 6) | shared/schema.ts |
| P-AUG-NATIVE-4 | Corpse Hoarder, Stoked, Glacier, Trophy Hunter (faction-only) | P-AUG-NATIVE-1b | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 7) | none (new augments) |
| P-AUG-BOTS-1 | Bot chest scoring for pool additions, native and faction-only cards | P-AUG-NATIVE-2..4 | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 7) | server/src/bots |
| P-WIRE19-B | Protocol 19: own-only card readout rows | P-AUG-NATIVE-1b, P-WIRE19-A | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 7) | shared/schema.ts |
| P-AUG-NATIVE-5 | Marked Man: +50% kill stacks, holder always on every minimap | P-AUG-NATIVE-1b, P-WIRE19-B | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 8) | none (new augment) |
| P-AUG-UI-2 | Unity native card text, selectors, HUD readouts, first-pick countdown | P-WIRE19-B | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 8) | client/src/ui/chestPanel.ts |
| P-AUG-DOCS-1 | Docs: GAME_DESIGN §11/§12.5/GV table, MOB_PROGRESSION, quests README | all of the above | Coarse ([plan](AUGMENT_ELITE_REWORK.md), wave 9) | none |

### 1a. Live tick rate (ADR 0029, owner direction 2026-11-19)

The live server moves to a 40 Hz (25 ms) step; parity, captures and fixtures stay at 50 ms. Order and parallel groups:
[P-TICK-0](packets/P-TICK-0.md).

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-TICK-0 | ADR 0029, the C-TICK amendment and DEV-039 recorded | none | Done (owner accepted 2026-11-19; [spec](packets/P-TICK-0.md)) | shared/constants.ts |
| P-TICK-1a | `SimConfig::tick_ms` 50 or 25 in the sim core, save, restore and hash | P-TICK-0 | Done ([spec](packets/P-TICK-1a.md)) | shared/constants.ts |
| P-TICK-1b | every `rh-sim` system reads the sim's step; tick-counted rules in milliseconds | P-TICK-1a | Done ([spec](packets/P-TICK-1b.md)) | shared/walk.ts, constants.ts |
| P-TICK-2 | bots and headless read the step | P-TICK-1b | Done ([spec](packets/P-TICK-2.md)) | shared/constants.ts |
| P-TICK-3 | protocol 21: snapshot time from the Welcome rate, delta limits scaled | P-TICK-1b | Done ([spec](packets/P-TICK-3.md)) | shared/constants.ts |
| P-TICK-4 | Unity library reads the step; walk and pause vectors at both rates | P-TICK-3 | Done ([spec](packets/P-TICK-4.md)) | shared/walk.ts |
| P-TICK-5 | server rooms run at their configured step; rewind window follows it | P-TICK-3 | Done ([spec](packets/P-TICK-5.md)) | shared/constants.ts |
| P-TICK-6 | measure 25 ms on full maps, then flip the live default | P-TICK-2, 4, 5 | Done ([spec](packets/P-TICK-6.md)) | none |

### 2. Bots

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-BOTS-1 | Human-like bot brain on `rh-policy` seats: perception from `Observation` only, tiers/personas, cadence | none (grows with Observation) | Private Memory, Strategy, Tactics, Modules, Hand and required path/Strategy bridges are admitted; full Brain source is independently reproduced. Full Brain composition, fair public binding and live/headless outcomes remain; follow [current workplan](../coordination/BACKEND_GAMEPLAY_WORKPLAN.md), not the old reduced-brain proposal. | server/src/bots/brain/*, humanizer.ts, clicks.ts, tactics/ |
| P-BOTS-2 | Wish module (`abilityPolicy`) | P-ABIL-1, P-BOTS-1 | The shared cast policy/slip core and complete private source-context adapter are independently admitted in [P-BOT-MODULES-1](packets/P-BOT-MODULES-1.md) as `721d04da`, preserving the five-Wish profile and unchanged overlaps. Full Brain and fair/live binding remain. | server/src/bots/abilityPolicy.ts, brain/modules/wishes.ts |
| P-BOTS-3 | Planning, chest, hazard modules | P-ARENA-1, P-CARDS-2, P-TERRAIN-1, P-BOTS-1 | Complete private planning/chest/hazard modules, ChestHunter/card choice and shared planning/hazard cores are independently admitted as `721d04da` in [P-BOT-MODULES-1](packets/P-BOT-MODULES-1.md). Full Brain composition and fair/live binding remain. | server/src/bots/brain/modules/*, chestHunt.ts |
| P-BOTS-4 | Mob hunting, build routes, camp farming, elite rules | P-MOBS-1, P-BOTS-1 | Full private strategy/hunter/tracker/route implementation is independently admitted through `2b05e607` in [P-BOT-STRATEGY-1](packets/P-BOT-STRATEGY-1.md); complete finite source/trace/intake gates pass. Complete tactics/Brain/live integration follows. | server/src/bots/mobHunt.ts, brain/buildRoute.ts, strategy.ts, huntAdapter.ts |
| P-BOTS-5 | Learning stats store (`BotStatsStore`) off-tick, in Postgres not a file | P-PERSIST-2 | Coarse | server/src/bots/learning/ |
| P-BOTS-6 | Tournament runner on `rh-headless` (per-tier win rates, Wilson intervals) | P-BOTS-1 | Coarse | server/src/bots/tournament/ |
| P-BOTS-7 | Fill policy: `BOTS_FILL_TO`, persona/tier mix, arrival schedule, yield seat, bots never touch profiles/quests | P-BOTS-1 | Coarse | server/src/bots/BotManager.ts, callsigns.ts; crates/rh-server/src/director.rs (already fills) |

### 3. Parity and headless

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-CAPTURE-1 | Generic event canonicalisation, scenario helpers, more scenarios, CI job re-capturing and diffing when `packages/` changes | none | Implemented and reviewed (Stage 2, `optimization_port`) | parity/legacy-capture/capture.ts |
| P-CI-1 | Rust CI baseline: fmt, clippy `-D warnings`, `cargo test --workspace` with a Postgres service, parity report, headless smoke, browser proof, dotnet job | none | Done (commit 659c4cf, `.github/workflows/rust.yml`); extras are tracked in P-CAPTURE-1 (re-capture job), P-CI-2, P-UI-10, P-OSS-2 | .github/workflows/deploy.yml (legacy manual deploy; untouched) |
| P-CI-2 | Reproducible aarch64 CI run of determinism/parity | P-CI-1 | Done for implemented domain: Kimi PR24 merged at `1d26fd61`; source CI `42093826602` and merge CI `42101769249` passed all six native/comparison/replay jobs | none |
| P-HEAD-1 | Headless benches per mechanic (step cost, TTK, duel harness equivalents) as Rust benches, not Node | each mechanic packet | Coarse | server/bench/*, server/src/harness/ |
| P-PARITY-2 | Full-map and mob scenarios (real generated map, camps) once their packets land | P-MAP-1, P-MOBS-1 | Coarse | parity/legacy-capture/capture.ts |

### 4. Map

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-MAP-1 | Port the generator and the independent certifier; reproduce the pinned hashes or record an owner-approved re-pin | none | Complete implementation/review:400 original plain/styled pins+8 OPEN pins, complete DTOs and independent hard certification; measured native M5 Pro release medians 13.47 ms plain/22.21 ms styled.997-test native gate and Rust/C#/native CI passed at `d1027eac`. See [evidence](../evidence/stage2-styled-map/README.md) | shared/mapgen.ts, zones.ts, coliseum.ts, zoneStyle/*, gridOps.ts, gridTopology.ts, detMath.ts, test/mapCertify.ts, test/mapPins.ts |
| P-MAP-2 | Public layers on the wire (zones, terrain, features, camps, spawn subset): `MapBlob` v2 + C# decode | P-MAP-1 (or `rh-map/2` export), P-NET-3 | Coarse | shared/mapWire.ts, map.ts |
| P-MAP-3 | Off-tick certified-map pool (worker/thread, target 8, refill 6, fallback, hang watchdog) | P-MAP-1 | Done behind `--map-pool` (cloud session, merged 88265fb2; [spec](packets/P-MAP-3.md)); fix: [P-MAP-3-fix](packets/P-MAP-3-fix.md) Ready | server/src/mapPool.ts, mapWorker.ts |
| P-MAP-4 | Client art data: decor/props from the public seed (cosmetic, unhashed), zone art inputs for Unity | P-MAP-2, P-UI-8 | Coarse | shared/propKinds.ts, client/src/render/zoneArt/* |
| WALL-01 | A test-only table of per-cell detail shapes (thin rails, bevelled wall corners, a test-only post) and one point query over it; no production behaviour change (owner direction 2026-12-16, inside D5/D10) | none | Done (`768a52353` on `coord/WALL-01`; [spec](packets/WALL-01.md)) | shared/map.ts (whole tiles only) |
| WALL-01-fix | A terrain layer shorter than the grid reads zero; detail admission never panics on it | WALL-01 | Done (`a99d733b1` on `coord/WALL-01`; [spec](packets/WALL-01-fix.md)) | shared/map.ts |
| WALL-02a | Half-plane solids for every template and the first ray hit against them (legacy DDA visit set); test-only (owner direction 2026-12-17) | WALL-01 | Done (`89d92100b` on `coord/WALL-01`; [spec](packets/WALL-02a.md)) | shared/geometry.ts raycast |
| WALL-02a-fix | A ray starting far outside the map is an immediate contact and never overflows | WALL-02a | Done (`0e3b5a13e` on `coord/WALL-01`; [spec](packets/WALL-02a-fix.md)) | shared/geometry.ts |
| WALL-02b | Box clearance and first contact against the half-plane solids (expanded hull, interiors only) | WALL-02a | Done (`e2aa97a21` on `coord/WALL-01`; [spec](packets/WALL-02b.md)) | shared/geometry.ts boxClear |
| WALL-02c | Disc clearance and first contact (rounded expansion, vertex features) | WALL-02b | Done (`549c65dca` on `coord/WALL-01`; [spec](packets/WALL-02c.md)) | shared/geometry.ts circleClear, segmentClear |
| WALL-02d | One projection slide step of a box, at most four contacts, end always clear; fix `c46841d5e` closes its two review notes | WALL-02b | Done (`3e7f11264`, fix `c46841d5e` on `coord/WALL-01`; [spec](packets/WALL-02d.md)) | shared/walk.ts (X then Y; see owner decision 1 in MIGRATION) |
| WALL-02e | Fine detail shapes (any integer edge, 1-unit features, up to four convex parts per cell) behind a test-only admission door; points, rays and boxes over parts (owner direction 2026-12-18) | WALL-02d | Done (`2f5c752fa` on `coord/WALL-01`; [spec](packets/WALL-02e.md)) | none (legacy has no partial cell) |
| WALL-02f | Discs and the projection slide over fine detail shapes | WALL-02e | Done (`6339a95bb` on `coord/WALL-01`; [spec](packets/WALL-02f.md)) | shared/geometry.ts circleClear |
| WALL-02f-fix | A chained slide along a general face ends clear and keeps moving (reviewer-opus note on 02e/02f) | WALL-02f | Done (`1a78cff31` on `coord/WALL-01`; [spec](packets/WALL-02f-fix.md)) | shared/walk.ts |

### 5. Networking and client prediction

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-NET-1 | Prediction parity: C# pathfinding for predicted walks, render-time attack `t`, MAX_REWIND bound per measured RTT, delta-compression decision by measurement | none | Ready packet | client/src/net/localMotion.ts, localPrediction.ts, remoteDraw.ts; shared/interp.ts |
| P-NET-2 | Remote draw-ahead and the walk hint (presentation only) | P-NET-1 | Coarse | client/src/net/remoteDraw.ts; server/src/sim/walkHint.ts; docs/PLAYER_PREDICTION.md |
| P-NET-3 | Protocol additions per mechanic: fx kinds, snapshot fields, observation versions (governance of shared files) | each mechanic packet | In progress (combat v5 verified; later mechanics remain) | shared/fxCodec.ts, messages.ts, schema.ts; crates/rh-protocol |
| P-NET-ITEMS-1 | Public visible-item discovery, private self inventory, exact observer-local pickup handles, headless/live intake and reliable State/Unity integration | P-COMBAT-1; Unity bootstrap for client stage | Implemented/reviewed for selected MVP: source loot admission, shared observer intake, all7 State keys, actual Unity pickup/choice/reconnect pass; broader content remains open | crates/rh-sim/src/observe.rs; rh-policy; rh-headless; rh-server; client-unity |
| P-NET-4 | Uplink pacing: aim gate, hold gate, stall watch, order bucket tuning | P-NET-1 | Coarse | client/src/net/uplinkPace.ts, tickPhase.ts |
| P-NET-5 | Heartbeat/liveness parity (`beat`, 4500 ms timeout, close codes) | none | Coarse | server/src/rooms/RaidRoom.ts, shared/constants.ts |
| P-NET-6 | Wire-build/content-hash stale-client UX (426 equivalent, reload prompt) | P-UNITY-1 | Coarse | server/src/guards/clientBuild.ts, client/src/ui/reloadPrompt.ts |
| P-NET-7 | Protocol v5 idea (builds on the shipped v4): do not send unchanged snapshots (held marker + heartbeat). Needs an owner decision (byte/packet savings vs a protocol bump); evidence [below](#p-net-7-evidence-obs-3) | owner decision; P-NET-3 (governance of shared wire files) | Coarse (owner decision pending) | shared/messages.ts, schema.ts; crates/rh-protocol |

#### P-NET-7 evidence (OBS-3)
Source: the final efficiency review at `056bb31`; sim, server and wire numbers are deterministic counts or callgrind figures
from the review profiles (the 4.2 us user plus 4.7 us kernel per frame and the 53% kernel share are timed measurements from connheap and strace, not deterministic counts), the unchanged-snapshot rates come from a throwaway observation-statistics bin (not committed) that
ran the production `Publisher` over the wirebench match (seed1, 8 Brawler bots, 8 viewers) and the practice arena. The proposal
is **not implemented**; the gain figures are **estimates**.
- **Measured:** 41.8% of snapshots equal that viewer's previous one (self, actors, phase) on seed1 over 2,400 ticks (13.4% over
  the first 600 ticks; 22.6% on the practice arena, 8 bots, 653 steps). The lobby phase is nearly all empty frames (mean 9.9 B
  per send). The live writer costs about 4.2 us user plus 4.7 us kernel per frame and makes 1.06 `sendto` calls per
  viewer-tick; kernel and socket work is about 53% of server CPU with idle lobby clients. An empty delta is about 9 B of
  payload and about 54 B of TCP/IP/WS headers (arithmetic from the profile).
- **Not measured:** the empty-snapshot rate in a real human match (a counter on a real match is the first step).
- **Idea:** in `ConnEncoder::encode` (`crates/rh-protocol/src/delta.rs`) and the writer, when a delta would carry no self change,
  no changed or departed actor and the same phase and ack, and fewer than H ticks (about 10, below `MAX_DELTA_AGE`) have passed
  since the last frame written, write nothing. The next real delta has age > 1 (decoders accept that today, from
  backpressure skips) and a new Delta head bit `DH_HELD` (the next free bit, bit 15 unless that packet's measurement says otherwise, since a bit past 13 makes the Delta head three bytes; per [ADR 0011](../adr/0011-protocol-v4.md): bits are append-only) tells the client `SnapshotBuffer` to insert a hold copy of the base at
  tick - 1, so motion is not smeared across the gap. Bump `PROTOCOL_VERSION` to 5 (v4 shipped with L-v4), regenerate the vectors (`protocol/fixtures/v5.json`),
  update the Rust, C# and JS decoders, add a room counter `snapshotsHeld`, and add an addendum to
  [ADR 0011](../adr/0011-protocol-v4.md) and C-NET.
- **Estimate:** idle lobby up to (H-1)/H of snapshot frames (90% at H = 10), about 9 us server CPU and about 63 B on the wire per
  frame avoided; bot-like matches 13-42% of frames; a wirebench-like match about 530 B/s per player of headers and payload saved
  against 305 B/s of payload today.
- **Risk:** medium, on the client: fewer arrival samples for `RenderClock`; the hold insertion must be exact; liveness must not
  read silence as loss; the Resync rules are unchanged. No gameplay risk (the sim is untouched).
- **Owner decision needed:** is the byte/packet saving worth a protocol bump (v5) and the new client behaviour, or should
  unchanged frames stay as they are until the per-player bandwidth or packet rate is a measured problem?
- **Proof plan when taken:** encoder tests (identical snapshots give one frame per H ticks; the next change carries age > 1 and
  `DH_HELD`; the decoded chain equals `SnapshotData::decoded()` at every written tick); v5 golden vectors pass in Rust, C# and
  JS; a C# `SnapshotBuffer` test that a held gap followed by a move samples identically to the unsuppressed stream; wirebench
  gains held-frame counts; densitybench lobby frames per human-tick 1.09 to 0.2 or less; connheap CPU per connection-second;
  `node tools/browser-proof/proof.mjs`.

### 6. Unity client flows and visuals

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-UNITY-1 | Open the Unity project, confirm exact Unity 6 LTS + packages, fix compile errors, first Web build over wss, browser matrix, budgets, adaptive quality | none (Unity install/license now available) | Selected protocol6 MVP loop and M5 Pro baseline verified; cloud hosting, browser matrix and adaptive quality remain | client/src/main.ts, scenes/RaidScene.ts |
| P-UNITY-PERF-1 | Unity client efficiency: instanced remote-actor draws (also fixes a Mesh leak), skip Fx decode without a consumer, allocation-free receive/send path, WebGL compression and size settings, GPU fill settings. Packet estimates require Editor/browser measurement; the .NET numbers carry a JIT caveat | P-UNITY-1 (F2 and F4 are library-only) | Ready packet ([spec](packets/P-UNITY-PERF-1.md)); Editor/license available in Stage 2 | client/src/render/*, net/connection.ts (behaviour reference only) |
| P-UNITY-TIMER-1 | Top-centre clock counts down to the coliseum (gate lock, then sudden death); lobby and planning countdowns | none | Done (c048ed72; [spec](packets/P-UNITY-TIMER-1.md)) | client/src/ui/hud.ts |
| P-UNITY-WAND-LOCK-1 | Wand click locks the nearest valid target within the legacy snap radius; never an unlocked shot; instant ring | none | Done (948ad221; [spec](packets/P-UNITY-WAND-LOCK-1.md)) | client/src/render/targeting.ts; shared/constants.ts |
| P-UNITY-MOB-DEATH-1 | A killed mob keeps its art across id changes and plays its death clip once, in full | none | Done (334cd073, fix 3bf92d8f; [spec](packets/P-UNITY-MOB-DEATH-1.md)) | client/src/render/MobView.ts (timing reference) |
| P-UNITY-SENTENCED-READ-1 | Sentenced wall tops, rims and fences meet a 3:1 contrast against the floor | none | Done (2f894a75, fix in 3ce3c031 batch; [spec](packets/P-UNITY-SENTENCED-READ-1.md)) | client/src/render/zoneArt/palette.ts, zoneStyle.ts |
| P-UNITY-SWING-FOLLOW-1 | Swing zones follow the attacker's drawn position; predicted position for the local player | P-UNITY-WAND-LOCK-1 | Done (4758fd5a; [spec](packets/P-UNITY-SWING-FOLLOW-1.md)) | client/src/render/FxView.ts |
| P-UNITY-OVERHEAD-1 | Overhead HUD in the legacy order and positions; Unity-only additions removed | P-UNITY-MOB-DEATH-1 | Done (ebc11c7a; [spec](packets/P-UNITY-OVERHEAD-1.md)) | client/src/render/PlayerView.ts, StatusArt.ts, MarkPlate.ts |
| P-UNITY-PROP-FADE-1 | One definition of tall; tall props fade for a visible actor behind or inside them | P-UNITY-SENTENCED-READ-1 | Done (3ce3c031 batch; [spec](packets/P-UNITY-PROP-FADE-1.md)) | none (Unity presentation rule) |
| P-UNITY-RANGE-IND-1 | Weapon range indicator: bow lane, wand circle, melee arc, from the server weapon table | P-UNITY-SWING-FOLLOW-1 | Done (3ce3c031 batch; [spec](packets/P-UNITY-RANGE-IND-1.md)) | client/src/render/WeaponRangeView.ts |
| P-UNITY-LOBBY-ROSTER-1 | Lobby lists seated players (roster, bot tags); hub shows "Active game" and "Waiting in the hub" from the public lobby endpoint | P-LOBBY-ACTIVITY-1, P-UNITY-TIMER-1 | Done (3ce3c031 batch; [spec](packets/P-UNITY-LOBBY-ROSTER-1.md)) | client/src/ui/lobbyActivity.ts, net/lobby.ts |
| P-UI-1 | Hub/menu/profile flows: claim, sign-in links, shop, cosmetics, achievements, leaderboard, faction picker | P-UNITY-1, P-PERSIST-2 | Coarse | client/src/scenes/HubScene.ts, hub/, ui/menu.ts, ui/hub/; shared/cosmetics.ts, achievements.ts |
| P-UI-2 | Matchmaking and region selection UI, latency probes, queue states | P-UNITY-1, P-HOST-3 | Coarse | client/src/net/lobby.ts, ui/lobbyActivity.ts |
| P-UI-3 | Reconnect UX (banner, resume, TooSlow, stale client) | P-UNITY-1 | MVP banner/resume/rejoin verified; broader error UX remains | client/src/ui/banner.ts, net/errors.ts |
| P-UI-4 | Results screen (outcome, GV breakdown, win bonus why, killed by bot tag) | P-UNITY-1 | MVP authoritative outcome/results verified; full breakdown remains | client/src/ui/results.ts |
| P-UI-5 | HUD: vitals, weapon bar, Wish slot, cards row, build strip, minimap, chest panel, quest log, toasts, potion cue | each mechanic; P-UNITY-1 | MVP vitals/inventory/build/chest choice/potion feedback verified; Wish/minimap/quest/full cards deferred | client/src/ui/hud.ts, cardsRow.ts, buildHud.ts, minimap.ts, chestPanel.ts, questLog.ts, weaponBar.ts, abilitySlot.ts |
| P-UI-6 | Planning screen and hold-Tab map, route drawing | P-ARENA-1, P-MAP-2 | Coarse | client/src/ui/planning.ts, route.ts, mapHold.ts, mapPainter.ts |
| P-UI-7 | Combat presentation: projectiles, telegraphs, status art, hit numbers, juice (reduced-motion safe) | P-COMBAT-2, P-STATUS-1 | Coarse | client/src/render/* |
| P-UI-8 | Visual upgrade per [../VISUAL_DIRECTION.md](../VISUAL_DIRECTION.md) (exists: quality tiers, budgets to establish) | P-UNITY-1 | Ready packet ([spec](packets/P-STORM-HAUNTED-PRESENTATION-1.md), display-only identity pass) | client/src/render/zoneArt/*, hub/hubArt.ts |
| P-STORM-CHURCH-AUTHORING-1 | Artist-owned church family defaults, stable slot overrides, contact handles and candle spill | P-STORM-CHURCH-ART-1, P-STORM-CHURCH-PIERS-1 | Ready packet ([spec](packets/P-STORM-CHURCH-AUTHORING-1.md)) | Unity church presentation data |
| P-STORM-CHURCH-WALL-FINISH-1 | Decorated nave walls on the delivered Rust solid cells | P-STORM-CHURCH-PIERS-1 | Ready packet | [spec](packets/P-STORM-CHURCH-WALL-FINISH-1.md) |
| P-STORM-CHURCH-PEWS-AISLE-2 | Painted overhead oak banks and worn slate aisle | P-STORM-CHURCH-WALL-FINISH-1 | Aisle accepted at `69bb16a1e`, awaiting integration | [spec](packets/P-STORM-CHURCH-PEWS-AISLE-2.md) |
| P-STORM-CHURCH-RENDER-VIEWS-1 | Project continuous floor axes, resolve upright directional art and separate the movable main candle flame | P-STORM-CHURCH-AUTHORING-1 | Ready packet ([spec](packets/P-STORM-CHURCH-RENDER-VIEWS-1.md)) | Unity church presentation rendering |
| P-STORM-HOLY-OASIS-SAND-1 | Painted dry sand along the Holy oasis and temple approach | P-STORM-HOLY-HALL-1 | Art approved | [spec](packets/P-STORM-HOLY-OASIS-SAND-1.md) |
| P-STORM-HOLY-OASIS-SHRUB-1 | Painted Holy shrubs in oasis groves and concealment patches | P-STORM-HOLY-OASIS-SAND-1 | Art approved | [spec](packets/P-STORM-HOLY-OASIS-SHRUB-1.md) |
| P-STORM-FROST-PINES-1 | Snow-loaded spruce and wind-trained pine at the Frost lakeshore | P-STORM-HOLY-OASIS-SHRUB-1 | Art approved | [spec](packets/P-STORM-FROST-PINES-1.md) |
| P-STORM-FIRE-ROCK-FIELD-1 | Loose scree and fractured bedrock at the volcano | P-STORM-FROST-PINES-1 | Art approved | [spec](packets/P-STORM-FIRE-ROCK-FIELD-1.md) |
| P-STORM-FIRE-THORN-COVER-1 | Charcoal thorn scrub on volcanic concealment tiles | P-STORM-FIRE-ROCK-FIELD-1 | Art approved | [spec](packets/P-STORM-FIRE-THORN-COVER-1.md) |
| P-STORM-COLISEUM-GATES-1 | Limestone posts and iron closures at the four delivered openings | P-STORM-FIRE-THORN-COVER-1 | Web and Unity visual checks and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-COLISEUM-GATES-1.md) |
| P-STORM-COLISEUM-LIMESTONE-1 | Matte limestone at arena thresholds and on the fighting floor | P-STORM-COLISEUM-GATES-1 | Web and Unity visual checks and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-COLISEUM-LIMESTONE-1.md) |
| P-STORM-COLISEUM-STANDARD-1 | Faded cloth arena standard beside the northeast wall | P-STORM-COLISEUM-LIMESTONE-1 | Web and Unity visual checks and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-COLISEUM-STANDARD-1.md) |
| P-STORM-COLISEUM-TORCH-1 | Painted arena fire baskets with a separate flame and editable light | P-STORM-COLISEUM-STANDARD-1 | Web and Unity visual checks and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-COLISEUM-TORCH-1.md) |
| P-STORM-COLISEUM-RACK-1 | Low oak rack displaying the shared equipment art | P-STORM-COLISEUM-TORCH-1 | Web and Unity visual checks and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-COLISEUM-RACK-1.md) |
| P-STORM-BIOME-EDGES-1 | Weathered material boundaries and foreground dressing | P-STORM-HAUNTED-FLAGSTONES-1 | Ground implemented; integrated visual and foreground checks in progress | [spec](packets/P-STORM-BIOME-EDGES-1.md) |
| P-STORM-SAVED-DRAFTS-1 | Preserve the saved Storm Ink artwork | P-STORM-BIOME-EDGES-1 | Five editable environment studies and one actor sheet | [spec](packets/P-STORM-SAVED-DRAFTS-1.md) |
| P-STORM-WARDEN-LASH-1 | Chain Warden weighted manacle lash | P-STORM-SAVED-DRAFTS-1 | Implemented draft, gameplay review open | [spec](packets/P-STORM-WARDEN-LASH-1.md) |
| P-STORM-WISH-FROST-WALL-1 | Crosswise and receding Frost Wall shelves | P-STORM-SAVED-DRAFTS-1 | Implemented draft, gameplay contrast review open | [spec](packets/P-STORM-WISH-FROST-WALL-1.md) |
| P-STORM-HAUNTED-FLAGSTONES-1 | Dark grey, umber and plum painted square courses | P-STORM-REGIONAL-GROUND-1 | Implemented, awaiting visual check | [spec](packets/P-STORM-HAUNTED-FLAGSTONES-1.md) |
| P-STORM-REGIONAL-GROUND-1 | Five painted faction grounds and their walkable joins | P-STORM-COLISEUM-LIMESTONE-1 | Implemented, awaiting native and joined Web visual checks |
| P-STORM-COLISEUM-PARAPET-1 | Painted limestone coping and worn arena frieze on delivered solid cells | P-STORM-COLISEUM-RACK-1 | Visual checks passed on `6465b287d`; integrated gate pending owner confirmation | [spec](packets/P-STORM-COLISEUM-PARAPET-1.md) |
| P-STORM-PROP-ATLAS-LIFETIME-1 | Stable registration of painted props across Editor asset cleanup | P-STORM-CONCEALMENT-CANOPY-1 | Full Unity suite and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-PROP-ATLAS-LIFETIME-1.md) |
| P-STORM-MARSH-DRESSING-REVIEW-1 | Ordinary tree, crowded mushrooms, ferns and repeat defects on the marsh route | P-STORM-PLAGUE-TREE-1, P-STORM-PLAGUE-MUSHROOM-VARIATION-1, P-STORM-PLAGUE-FERN-1, P-STORM-PLAGUE-RUBBLE-1 | Joined visual review recorded | [spec](packets/P-STORM-MARSH-DRESSING-REVIEW-1.md) |
| P-STORM-PLAGUE-ROOT-BANK-1 | Distinct exposed root silhouettes along the marsh bank | P-STORM-MARSH-DRESSING-REVIEW-1 | In production | [spec](packets/P-STORM-PLAGUE-ROOT-BANK-1.md) |
| P-STORM-PLAGUE-BOG-WILLOW-1 | Low painted willow for Plague decoration and marsh cover | P-STORM-MARSH-DRESSING-REVIEW-1 | In progress | [spec](packets/P-STORM-PLAGUE-BOG-WILLOW-1.md) |
| P-STORM-CONCEALMENT-CANOPY-1 | Taller regional hiding places at fighter scale | P-STORM-PLAGUE-BOG-WILLOW-1 | Five regional Web routes, opponent visibility, timing and full project gate passed on `ed680e11d` | [spec](packets/P-STORM-CONCEALMENT-CANOPY-1.md) |
| P-STORM-SURFACE-LIGHT-REVIEW-1 | Verify ice registration and local light on ground and actors | existing regional surface and lighting art | In progress | [spec](packets/P-STORM-SURFACE-LIGHT-REVIEW-1.md) |
| P-UI-9 | Settings, accessibility, input rebinding, audio decision | P-UNITY-1 | Coarse | client/src/settings.ts, ui/settingsPanel.ts |
| P-UI-10 | Unity batchmode tests + build in CI | P-UNITY-1, P-CI-1 | Coarse | none |

### 7. Persistence and accounts

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-PERSIST-2 | Wire `rh-server` to `rh-persist` in production: Postgres auth, lease renewal, achievements port, faction/weapon in results, profile REST API port | none | Achievements/catalog/live renewal/ending metadata, same-volume process recovery and profile REST implemented/reviewed; production database/host-loss/failover proof remains | server/src/persistence/ProfileStore.ts, index.ts (`/api/profile*`, `/api/leaderboard`), shared/achievements.ts, cosmetics.ts |
| P-PERSIST-3 | Leaderboard months, shop catalog parity, cosmetics `look` word in `rh-protocol` | P-PERSIST-2 | Catalog/validated look packing (57 entries,301 legacy cases) and monthly leaderboard/shop routes implemented/reviewed; wire/Unity presentation and production proof remain | ProfileStore.ts, shared/cosmetics.ts |
| P-PERSIST-4 | Aurora failover and pool-exhaustion tests; retry/backoff sizing | P-PERSIST-2 | Coarse | none (ADR 0006 "not yet tested") |
| P-PERSIST-5 | New-profile rate caps and passcode equivalents at the edge | P-PERSIST-2, P-HOST-2 | Coarse | server/src/guards/*, config.ts |

### 8. Hosting, regions and scaling

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-HOST-1 | Go SDK bridge sidecar + control API session endpoints + run `docs/hosting/STAGING_EXPERIMENT.md` when authorized | none (AWS gate) | Local bridge/control API implemented/reviewed; actual managed-fleet experiment remains open under CAD20 total cap | deployment/cloudflare/src/containerLifecycle.ts (legacy analogue) |
| P-CLAUDE-PLACEMENT-2 | Durable placement ownership, fenced claims and abrupt process restart/reconciliation over PostgreSQL | Reviewed integration `5b1a7aae` | Integrated after independent repairs/review: schema 3, 236 placement tests, 1,196-test workspace gate; Rust/C#/browser CI42147913799 passed. No cloud deployment | crates/rh-placement/src/service.rs (new adapter infrastructure) |
| P-PLACEMENT-3 | Authenticated placement/release API, real provider adapters, explicit bounded reaper cadence/backoff and unresolved-obligation monitoring; preserve indefinite ambiguity and original-zone cleanup | P-CLAUDE-PLACEMENT-2, P-HOST-2, P-HOST-3 | Coarse; required before deployment | crates/rh-placement/src/service/{mod,run}.rs; future adapter/wrapper |
| P-HOST-2 | TLS and DNS: wildcard cert, per-placement record, rustls serving | P-HOST-1 | Coarse | none |
| P-HOST-3 | Region set, HTTPS latency endpoints, queue config, `PlayerLatencies` | P-HOST-1 | Coarse | scripts/latency-probe.mjs, network-probe.mjs |
| P-HOST-4 | Autoscaling, scale-in protection, warm capacity, drain on deployment | P-HOST-1, P-LOAD-2 | Coarse | none |
| P-HOST-5 | Deployment and rollback pipeline (image build, fleet update, health gates) | P-HOST-1, P-CI-1 | Coarse | scripts/deploy*.mjs, .github/workflows/deploy.yml |
| P-HOST-6 | ECS-on-EC2 fallback decision record if staging fails | P-HOST-1 | Coarse | docs/hosting/GAMELIFT_EVALUATION.md section 6 |

### 9. Load testing

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-LOAD-1 | Load client: current protocol sessions with scripted policies over WSS | P-CI-1 | Implemented/reviewed in `rh-load`; full-game scenarios remain | server/bench/netProbe*.ts, bandwidth.ts |
| P-LOAD-2 | Scenario runner at the **provisional** 200 matches / 1,600 players (an assumption, not authorization to spend) | P-LOAD-1, P-HOST-1 | Coarse | none |
| P-LOAD-3 | Final Rust + actual Unity/C# runtime efficiency pass versus legacy TypeScript/Colyseus/Phaser on matched M5 Pro workloads (R-OPT-4), coordinating client frame/memory/loading checks with P-UNITY-PERF-1; report server CPU, sustained FPS/CPU/GPU frames, memory/GC and network separately. Legacy server gates were avg <5 ms /p99 <15 ms tick and <20 KB/s per client | mechanic packets and representative full client | Coarse; explicit final owner gate | server/bench/stepBench.ts, bandwidth.ts; `parity-bench`, `wirebench` |

### 10. Operations

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-OPS-1 | Metrics, structured logs, tracing, tick-deadline misses, per-room stats export | P-HOST-1 | Coarse | server/src/rooms/tickPacer.ts (`tickStats`), index.ts `/readyz` |
| P-OPS-2 | Bounded operational and debugging events for future anti-cheat (order-budget hits, rejects, rewind clamps, impossible-input counters; no learned detectors) | P-OPS-1 | Coarse | server/src/sim/trace.ts, rooms/traceWriter.ts |
| P-OPS-3 | Telemetry port (balance data): recorder, sinks, analysis | mechanic packets | Coarse | server/src/sim/telemetry.ts, server/src/telemetry/, shared/telemetry.ts, deployment/cloudflare/src/telemetry/, docs/TELEMETRY.md |
| P-OPS-4 | Dashboards, alerts, runbooks | P-OPS-1 | Coarse | deployment/cloudflare/src/dashboard/ |
| P-OPS-5 | Secrets and config management (DB URL, salts, tokens) | P-HOST-1 | Coarse | server/src/config.ts |
| P-OPS-6 | Private replay store, retention and access control | P-OPS-1 | Coarse | crates/rh-server (take_replays) |

### 11. Migration and cutover

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-OPEN-ALPHA-HANDOFF-1 | Reproducible combined source, Fable stop points and production launch plan | Local integration 88, UI wave 4, integration 89 preview | [Handoff](../coordination/OPEN_ALPHA_HANDOFF_2026-11-24.md) · [packet](packets/P-OPEN-ALPHA-HANDOFF-1.md) | Cloudflare Worker and Rust/Unity release path |
| P-MIG-1 | Profile export from the legacy store (R2 `profiles/current.json` snapshot / `STASH_FILE`), dry-run import rehearsal, reconcile report | P-PERSIST-2 | Coarse | deployment/cloudflare/src/profileSnapshots.ts; crates/rh-persist (`import-legacy`) |
| P-MIG-2 | Staged rollout plan: shadow matches, cohort cutover, rollback (needs the ORIGINAL profile file, tokens are hashed) | P-MIG-1, P-LOAD-2 | Coarse | docs/CLOUDFLARE_PUBLIC.md |
| P-MIG-3 | Retire the legacy Cloudflare deployment (Worker, Container, R2, telemetry DO, DNS) | P-MIG-2 | Coarse | deployment/cloudflare/*, Dockerfile, .github/workflows/deploy.yml |
| P-MIG-4 | Freeze/retire `packages/` after parity sign-off (owner decision) | P-MIG-3 | Coarse | packages/* |

### 12. Open-source readiness

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-OSS-1 | License decision for project-authored code | owner | Resolved 2026-11-05: MIT; dependency/asset audit remains P-OSS-2 | docs/legacy/INVENTORY.md section 8 |
| P-OSS-2 | Asset and dependency audit: cargo (`cargo deny`/`about`), NuGet, npm, Unity packages, fonts/art provenance, the top-level `Unfinished code/` directory | P-OSS-1 | Coarse | package.json files |
| P-OSS-3 | CODE_OF_CONDUCT, SECURITY, issue/PR templates (`LICENSE` and `CONTRIBUTING.md` exist) | P-OSS-1 | Coarse | CONTRIBUTING.md |
| P-OSS-4 | Secret scan and history audit before publishing | P-OSS-1 | Coarse | none |

### 13. ML seams follow-ups (architecture only)

Explicitly out of scope: training, rewards, datasets, model runtimes, Python bindings, inference services, GPU resources.

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-ML-1 | Policy contract compatibility matrix and version-bump rules (`POLICY_CONTRACT_VERSION`, `OBSERVATION_VERSION`) with tests | P-BOTS-1 | Coarse | none (ADR 0005) |
| P-ML-2 | Observation extension rules for new mechanics: additive fields, leak tests per field, golden observation fixtures | each mechanic packet | Coarse | crates/rh-sim/tests/observe.rs |
| P-ML-3 | Networked seat interface (the `AsyncSeat` contract over a local socket, auth and rate limits for an external seat) as a specification plus a stub transport test | P-BOTS-1 | Coarse | none |
| P-ML-4 | Replay stability guarantee across versions (replay + content hash policy) | mechanic packets | Coarse | crates/rh-sim/src/replay.rs |

### 14. Beta follow-up packets not tabled above

Rows generated on 2026-11-12 from each brief's title and dependency section and from the integration branch's merge
commits; the brief is the authority for scope and legacy references. Current state of the program is in the
[MIGRATION](../MIGRATION.md) checkpoint.

| ID | Outcome | Depends on | Status | Legacy owners |
|---|---|---|---|---|
| P-AGENT-GATE-1 | the gate compiles Unity, knows stubs from oracles, and checks its own environment | none | Done (cdb7731d; [spec](packets/P-AGENT-GATE-1.md)) | see spec |
| P-BACKEND-UNITY-PREFLIGHT-1 | P-BACKEND-UNITY-PREFLIGHT-1 — isolated backend / Unity union preflight | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-BACKEND-UNITY-PREFLIGHT-1.md)) | see spec |
| P-BOT-BRAIN-1 | complete private createBrain source composition | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-BOT-BRAIN-1.md)) | see spec |
| P-BOT-BRAIN-CONTINUITY-1 | a Brain seat keeps track of a mob from one frame to the next, so its mob goals last | P-BOT-BRAIN-RECONCILE-1 | Done (7a0e206e0; [spec](packets/P-BOT-BRAIN-CONTINUITY-1.md); worker session; the owner accepted the kite fix and the two oracle edits) | see spec |
| P-BOT-BRAIN-LIVE-2 | `BrainBot` policy, production services, shared command mapper, headless selection (piece 2 of 3, second cut) | P-BOT-BRAIN-LIVE-1 | Superseded by P-BOT-BRAIN-RECONCILE-1 (the cloud session built it) ([spec](packets/P-BOT-BRAIN-LIVE-2.md)) | see spec |
| P-BOT-BRAIN-LIVE-2a | the Brain's input side accepts everything the composer emits (piece 2, first cut) | P-BOT-BRAIN-LIVE-1 | Done (landed before the reconcile, 5d4de8ab; [spec](packets/P-BOT-BRAIN-LIVE-2a.md)) | see spec |
| P-BOT-BRAIN-LIVE-3 | `rh-server --bot-brain`, seat choice, fault fallback, learning facts (piece 3 of 3) | P-BOT-BRAIN-LIVE-2 | Superseded by P-BOT-BRAIN-RECONCILE-1 (the cloud session built it) ([spec](packets/P-BOT-BRAIN-LIVE-3.md)) | see spec |
| P-BOT-BRAIN-NATIVE-1 | compose the complete private Brain | none | Done (decf068f) ([spec](packets/P-BOT-BRAIN-NATIVE-1.md)) | see spec |
| P-BOT-BRAIN-RECONCILE-1 | one bot Brain from two sessions' work | none | Done (5d4de8ab; [spec](packets/P-BOT-BRAIN-RECONCILE-1.md)) | see spec |
| P-BOT-HAND-FEATURE-1 | preserve source feature rejection before hand work | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-BOT-HAND-FEATURE-1.md)) | see spec |
| P-BOT-LEARN-ON-1 | the headless tournament seats Brain bots and runs the legacy learner | P-BOT-BRAIN-RECONCILE-1, P-BOT-BRAIN-CONTINUITY-1 | Done (843fd9e75; [spec](packets/P-BOT-LEARN-ON-1.md); worker session) | see spec |
| P-BOT-POTION-FACT-1 | accepted owner healing predicate proof | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-BOT-POTION-FACT-1.md)) | see spec |
| P-BOT-STRATEGY-COMPOSITION-BRIDGE-1 | Send-safe callbacks and mutable module-goal services | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-BOT-STRATEGY-COMPOSITION-BRIDGE-1.md)) | see spec |
| P-BOT-TUNER-1 | an offline, seeded search over the Brain's existing tier and persona numbers | P-BOT-LEARN-ON-1, P-BOT-BRAIN-CONTINUITY-1 | Done (843fd9e75; [spec](packets/P-BOT-TUNER-1.md); worker session) | see spec |
| P-CAMP-BUFF-THEMES-1 | each zone's camps pay a themed stat, spread evenly, as a sim switch the live profiles turn on | P-WIRE17-HUD-1, P-REGEN-COMBAT-1-fix | Done (819f2cf2; [spec](packets/P-CAMP-BUFF-THEMES-1.md)) | see spec |
| P-CARD-BLEED-FEEDBACK-1 | grouped card DoT hit feedback | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-CARD-BLEED-FEEDBACK-1.md)) | see spec |
| P-DRESS-ANCHOR-1 | decoration rings are anchored on each zone's landmark, in the generator's bands | P-MAPGEN-SIG-FROST-1, P-MAPGEN-SIG-SENTENCED-1 | Done (552044db; [spec](packets/P-DRESS-ANCHOR-1.md)) | see spec |
| P-DRESS-BAKE-1 | decoration is baked on the server with each map and sent to clients in the map blob | P-DRESS-ANCHOR-1, P-WIRE17-HUD-3, P-WIRE17-MAP-2 | Done (3f2f42b8; [spec](packets/P-DRESS-BAKE-1.md)) | see spec |
| P-DRESS-ENGINE-1 | `rh-mapdress`, a pure rule engine that decorates a generated map in order | none | Done (c6b8ec55; [spec](packets/P-DRESS-ENGINE-1.md)) | see spec |
| P-DRESS-MARSH-1 | Plague marsh rings as decoration ground variants round bog terrain | P-DRESS-ANCHOR-1 | Done (86806e01; [spec](packets/P-DRESS-MARSH-1.md)) | see spec |
| P-FROST-WALL-1 | Frost Wall in the sim: a placed barrier that stops bodies and swings, as a switch the live profile turns on | P-REGEN-COMBAT-1-fix, P-CAMP-BUFF-THEMES-1 | Farmed out to a worker session ([spec](packets/P-FROST-WALL-1.md); prompt in docs/coordination/prompts/) | see spec |
| P-HOST-FLAGS-1 | the beta host can launch with the map pool, the landmarks and the 15-second lobby | none | Farmed out to a worker session ([spec](packets/P-HOST-FLAGS-1.md); prompt in docs/coordination/prompts/) | see spec |
| P-MAPGEN-SIG-FIRE-1 | the Fire volcano in the generator, with lava streams ending in pools and the zone's obstacles arranged around it | P-MAPGEN-SIGNATURE-CORE-1, P-MAPGEN-SIG-FROST-1, P-MAPGEN-SIG-STYLE-1 | Done (72189c7c; [spec](packets/P-MAPGEN-SIG-FIRE-1.md)) | see spec |
| P-MAPGEN-SIG-FIRE-2 | Fire's craters are arranged by band from the volcano by construction; streams stay two tiles wide | P-MAPGEN-SIG-FIRE-1, P-MAPGEN-SIG-FROST-1 | Done (7ba766aa; [spec](packets/P-MAPGEN-SIG-FIRE-2.md)) | see spec |
| P-MAPGEN-SIG-FROST-1 | the Frost cave in the generator, around the far elite camp, its mouth on the frozen lake | P-MAPGEN-SIG-FIRE-1, P-MAPGEN-SIG-FIRE-2, P-MAPGEN-SIG-STYLE-1 | Done (c92a0519; [spec](packets/P-MAPGEN-SIG-FROST-1.md)) | see spec |
| P-MAPGEN-SIG-FROST-2 | a Frost map whose main lake is not at the cave's mouth, or whose landmarks crowd each other's aprons, is discarded | P-MAPGEN-SIG-FROST-1 | Done (6d292323; [spec](packets/P-MAPGEN-SIG-FROST-2.md)) | see spec |
| P-MAPGEN-SIG-PLAGUE-1 | Plague's marsh pools are rings (mud, water, bog) arranged by band from the bog tree | P-MAPGEN-SIG-RESERVE-1 (P-TERRAIN-MARSH-1 is cancelled) | Brief ([spec](packets/P-MAPGEN-SIG-PLAGUE-1.md)); needs oracle | see spec |
| P-MAPGEN-SIG-SCALE-1 | the volcano, church, bog tree and cave are a lot larger, a little smaller than the Holy hall | P-MAPGEN-SIG-FROST-2, P-MAPGEN-SIG-SENTENCED-1, P-MAPGEN-SIG-PLAGUE-1 | Done (f7bf8f9d5; [spec](packets/P-MAPGEN-SIG-SCALE-1.md); the fixed 29 x 29 cave and the territory relabel) | see spec |
| P-MAPGEN-SIG-SENTENCED-1 | Sentenced's yards and guard houses are arranged by band from the church; Holy's hall is placed in the Landmarks phase | P-MAPGEN-SIG-FROST-1, P-MAPGEN-SIG-PLAGUE-1 | Oracle committed on packet/P-MAPGEN-SIG-SENTENCED-1 ([spec](packets/P-MAPGEN-SIG-SENTENCED-1.md)) | see spec |
| P-MAPGEN-SIGNATURE-CORE-1 | the generator places each zone's landmark right after the zones, and everything later is built around it | P-SIGNATURE-1-fix, P-SIGNATURE-2 | Done (17272682; [spec](packets/P-MAPGEN-SIGNATURE-CORE-1.md)) | see spec |
| P-MECHANICS-SALVAGE-1 | the on-hit rules of `fix/mechanics-sim` (Best Offense block hits, Eye for an Eye returned on-hit, axe shred k, Fire backlash as returned damage) | P-CAMP-BUFF-THEMES-1, P-FROST-WALL-1 | Done (21417e80; [spec](packets/P-MECHANICS-SALVAGE-1.md)) | see spec |
| P-MECHANICS-SALVAGE-2 | block and riposte bookkeeping from `fix/mechanics-sim` (Best Offense pending note, card weapon-hit test, riposte returned mult) | P-MECHANICS-SALVAGE-1, P-MECHANICS-SALVAGE-3 | Done (243bd561; [spec](packets/P-MECHANICS-SALVAGE-2.md)) | see spec |
| P-MECHANICS-SALVAGE-3 | camp-clear and Wish bookkeeping from `fix/mechanics-sim` (bruiser mirror rows, armWishes effect refresh, resetAll DoT crit memory) | P-MECHANICS-SALVAGE-2 | Done (447ba55c; [spec](packets/P-MECHANICS-SALVAGE-3.md)) | see spec |
| P-NPC-BLEED-RESTORE-1 | accept earned Hemorrhage bleed on regional NPC restore | none | Brief from before the beta follow-up; status not re-checked on 2026-11-12 ([spec](packets/P-NPC-BLEED-RESTORE-1.md)) | see spec |
| P-TERRAIN-MARSH-1 | mud and water ground (two new slow terrains), Plague exempt | P-WIRE17-HUD-2b | Cancelled ([spec](packets/P-TERRAIN-MARSH-1.md)) | see spec |
| P-TRAINING-CAMPS-1 | practice camps count as legacy counts them, and the console's clear resets camp progress | P-MECHANICS-SALVAGE-3 | Brief ([spec](packets/P-TRAINING-CAMPS-1.md)); needs oracle | see spec |
| P-UNITY-DECLUTTER-1 | one mark per camp (its buff) and a marker for elites; no zone shapes on camps, no per-mob role marks | P-UNITY-HUD-VISUAL-FIX-1 | Done (4899089e; [spec](packets/P-UNITY-DECLUTTER-1.md)) | see spec |
| P-UNITY-HUD-BUILD-2 | the bottom-left champion panel shows the legacy rows from the server's panel values | P-WIRE17-HUD-2 | Done (c4de710c; [spec](packets/P-UNITY-HUD-BUILD-2.md)) | see spec |
| P-UNITY-HUD-BUILD-3 | the champion panel and weapon slots draw the numbers the server now delivers | P-WIRE17-HUD-2b, P-WIRE17-HUD-2c | Done (6030df63; [spec](packets/P-UNITY-HUD-BUILD-3.md)) | see spec |
| P-UNITY-HUD-CAMPS-3 | reward chests show their remaining seconds on the maps and in the world | P-UNITY-HUD-CAMPS-2 | Done (230ab51b; [spec](packets/P-UNITY-HUD-CAMPS-3.md)) | see spec |
| P-UNITY-HUD-STATUS-1 | the top line, consumable timers and cooldown text read as legacy | P-UNITY-HUD-TERRAIN-1 | Done (bd0fb5e6; [spec](packets/P-UNITY-HUD-STATUS-1.md)) | see spec |
| P-UNITY-HUD-TERRAIN-1 | terrain chips say what the ground under you is doing | P-UNITY-HUD-BUILD-1 | Done (042989f2; [spec](packets/P-UNITY-HUD-TERRAIN-1.md)) | see spec |
| P-UNITY-HUD-TEXTSCALE-1 | the text-size setting scales every HUD label and each label still fits its box | P-UNITY-HUD-VISUAL-FIX-2 | Done (9cca8926; [spec](packets/P-UNITY-HUD-TEXTSCALE-1.md)) | see spec |
| P-UNITY-HUD-VISUAL-FIX-1 | defects seen in the first real screenshots of the Web client | P-UNITY-HUD-BUILD-2 | Done (33333cf7; [spec](packets/P-UNITY-HUD-VISUAL-FIX-1.md)) | see spec |
| P-UNITY-HUD-VISUAL-FIX-2 | what the second screenshot round still shows wrong | P-UNITY-HUD-VISUAL-FIX-1, P-UNITY-HUD-BUILD-2, P-UNITY-DECLUTTER-1 | Done (c21d662e; [spec](packets/P-UNITY-HUD-VISUAL-FIX-2.md)) | see spec |
| P-UNITY-HUD-VISUAL-FIX-3 | drawer count, readable terrain chips, Hunt card, Tab-map footer and clock, hub activity card, cannon | P-UNITY-NAME-GROUP-2 | Done (92135661; [spec](packets/P-UNITY-HUD-VISUAL-FIX-3.md)) | see spec |
| P-UNITY-HUD-VISUAL-FIX-4 | mob names read on pale ground and stay one per camp pack; terrain chip and Hunt card stop overlapping; small leftovers | P-UNITY-NAME-GROUP-2, P-UNITY-HUD-VISUAL-FIX-3 | Done (aacb7c0e; [spec](packets/P-UNITY-HUD-VISUAL-FIX-4.md)) | see spec |
| P-UNITY-INSPECTOR-1 | the enemy inspector card on hover | none | Done (980229ed; [spec](packets/P-UNITY-INSPECTOR-1.md)) | see spec |
| P-UNITY-NAME-GROUP-1 | a pack of the same mob shows one name | P-UNITY-HUD-VISUAL-FIX-2 | Done (1aff1d31; [spec](packets/P-UNITY-NAME-GROUP-1.md)) | see spec |
| P-UNITY-NAME-GROUP-2 | a pack's one name is readable and sits on the pack; in-world camp labels read on any ground | P-UNITY-NAME-GROUP-1 | Done (8b5033a7; [spec](packets/P-UNITY-NAME-GROUP-2.md)) | see spec |
| P-UNITY-NAME-LEGIBLE-1 | names read on snow and paving; an elite's name clears its camp badge; the hub card holds its text | P-UNITY-HUD-BUILD-3 | Done (20de5176; [spec](packets/P-UNITY-NAME-LEGIBLE-1.md)) | see spec |
| P-UNITY-OVERHEAD-2 | statuses are drawn on the body at fixed spots, as legacy | P-UNITY-OVERHEAD-1 | Done (e43e8cf6; [spec](packets/P-UNITY-OVERHEAD-2.md)) | see spec |
| P-UNITY-TRAINING-HUD-1 | the HUD does not vanish after the drawer and the Tab map are toggled; the training console shows all its rows | none | Done (04f43fbd; [spec](packets/P-UNITY-TRAINING-HUD-1.md)) | see spec |
| P-UNITY-WORLD-MARKS-1 | the "HUNT" label on the hunted rival's dot on the Tab map | none | Done (b4bb37bf; [spec](packets/P-UNITY-WORLD-MARKS-1.md)) | see spec |
| P-WIRE17-HUD-2b | protocol 17 carries weapon scaling terms and the Wish row numbers | P-WIRE17-HUD-2 | Done (13c58030; [spec](packets/P-WIRE17-HUD-2b.md)) | see spec |
| P-WIRE17-HUD-2c | protocol 17 carries the Fire roam line and the auto tooltip's missing numbers | P-WIRE17-HUD-2, P-WIRE17-HUD-2b | Done (183690e0; [spec](packets/P-WIRE17-HUD-2c.md)) | see spec |
| P-WIRE17-HUD-3 | protocol 17 carries the room's minimum players and the owner's healing and wind-emblem end times | P-WIRE17-HUD-2, P-UNITY-HUD-STATUS-1 | Done (49767960; [spec](packets/P-WIRE17-HUD-3.md)) | see spec |
| P-WIRE17-MAP-2 | protocol 17 carries the camp patience plane and the quest carrier's actor id | P-WIRE17-HUD-3 | Done (2c8e49013; [spec](packets/P-WIRE17-MAP-2.md); patience plane and quest carrier) | see spec |
| P-UNITY-HUD-STATUS-2 | the HUD shows the lobby's "n/min" and the healing and wind-emblem timers | P-WIRE17-HUD-3 | Done (ceeb4746; [spec](packets/P-UNITY-HUD-STATUS-2.md)) | client/src/ui/hud.ts, weaponBar.ts |
| P-UNITY-HUD-RESTING-1 | the RESTING chip: needs a wire fact (a redacted attacker and arena damage arrive as the same value, so the client cannot tell a combat hit) | P-UNITY-HUD-STATUS-2 | Coarse: no brief yet; cut from P-UNITY-HUD-STATUS-2 by its oracle author | client/src/render/zoneArt/terrainFeedback.ts |
| P-MECHANICS-SALVAGE-3-fix | the overhead build marks read the camp-clear mirror | P-MECHANICS-SALVAGE-3 | Brief ([spec](packets/P-MECHANICS-SALVAGE-3-fix.md)); needs oracle | see spec |
| P-UNITY-TRAINING-BANNER-1 | the practice screen shows legacy's "nothing here is recorded" banner, not Kills and GV | none | Brief ([spec](packets/P-UNITY-TRAINING-BANNER-1.md)); needs oracle | see spec |
| P-MAPGEN-SIG-HOLY-1 | Holy's temple hall is one fixed open-colonnade blueprint placed in the Landmarks phase, with its own reserved site | P-MAPGEN-SIG-RESERVE-1 | Brief ([spec](packets/P-MAPGEN-SIG-HOLY-1.md)); measurement first | see spec |
| P-ALLOC-CLONE-WARM-1 | the first step after a clone or a restore allocates nothing, and the test that says so runs under the gate | P-TRAINING-CAMPS-1 | Brief ([spec](packets/P-ALLOC-CLONE-WARM-1.md)); needs oracle | none |
| P-UNITY-DRESS-1 | the client draws the decoration the server sends and rolls none of its own | P-DRESS-BAKE-1 | Done (b913a74d9; [spec](packets/P-UNITY-DRESS-1.md); shipped props and ground variants drawn) | none |
| P-SIM-REPLAY-LONG-1 | a replay steps exactly as the live room does, so a long recording verifies (stale events in an uncleared buffer wake shield mobs) | none | Done (d4bc8b0ed; [spec](packets/P-SIM-REPLAY-LONG-1.md); a step reads back only its own events; the seed-3 long Brain replay verifies) | none |
| P-MAPGEN-STYLE-REFUSE-1 | a styler that cannot build round its landmark refuses the attempt; it does not fail generation | P-LAND-SENTENCED-1 | Done (5cb0bbac4; [spec](packets/P-MAPGEN-STYLE-REFUSE-1.md); map generator session; reviewer-opus LAND) | none |
| P-WIRE17-MAP-3 | the map blob carries each zone's landmark anchor, so the client can draw landmarks as landmarks | P-WIRE17-MAP-2 | Done (d02d06c15; [spec](packets/P-WIRE17-MAP-3.md); landmark anchors on the wire; note 2 (rename the C# protocol MapRect) open) | none |
| P-UNITY-WORLD-MARKS-2 | the client draws each camp's patience range and the quest carrier's flag | P-WIRE17-MAP-2 | Done (3c82dc94f; [spec](packets/P-UNITY-WORLD-MARKS-2.md); patience outlines and carrier flag) | client/src/render/CampPatience.ts, QuestView.ts |
| P-FROST-WALL-1b | Frost Wall, second sim part: fighters it lands on, walks under way, mobs and blinks | P-FROST-WALL-1 | Done (644a1e2e3; [spec](packets/P-FROST-WALL-1b.md); own full gate; reviewer-opus LAND WITH NOTES: the remaining readers and the wall's numbers go to -1c) | legacy patch 78dd8bd4 |
| P-FROST-WALL-1c | Frost Wall, third sim part: eight more readers read the wall (cannon landing, zombie placement and swing, bruiser lock, Wind spawn and pick-up, signature reach, a swing meeting a ball); no identity moves | P-FROST-WALL-1b | Done (0938f5380; [spec](packets/P-FROST-WALL-1c.md); own full gate; reviewer-opus LAND) | legacy patch 78dd8bd4 |
| P-FROST-WALL-1d | loot pick-up and its F-focus, Plague corpse consume and trader reach read the wall, as legacy's `collisionMap` readers do | P-FROST-WALL-1c | Done (4f67a2a7c; [spec](packets/P-FROST-WALL-1d.md); reviewer-opus LAND WITH NOTES, minor: no no-allocation run with traders on and a wall standing; a bot reads an unfocused body behind ice as empty) | the sim rule is complete except training-room practice placements |
| P-FROST-WALL-2a | the wall's numbers enter the content registry; the content hash moves to `7a542a13187f034c` (owner decision 2026-11-12) | P-FROST-WALL-1c | Done (b4d865e10; [spec](packets/P-FROST-WALL-2a.md); reviewer-opus LAND WITH NOTES) | content hash moves |
| P-FROST-WALL-2 | Frost Wall on the wire (observation 30, policy contract 24, field kind 3, the Welcome's Frost Wish terms, three decoders); no profile flip | P-FROST-WALL-1c, P-WIRE17-MAP-3 | Done (e7b51296c; [spec](packets/P-FROST-WALL-2.md); reviewer-opus LAND WITH NOTES; tape carried at merge) | legacy patch 78dd8bd4 |
| P-FROST-WALL-2b | the C# client state exposes standing walls (tiles as map coordinates, times, owner, `AreaKey`) and typed Frost Wish accessors | P-FROST-WALL-2 | Done (e65fe6bb0; [spec](packets/P-FROST-WALL-2b.md); reviewed LAND) | engine-free C# |
| P-FROST-WALL-PREDICT-1 | client walk prediction and click-to-move plan round standing walls (today the server corrects a predicted walk through ice) | P-FROST-WALL-2b | Named in P-FROST-WALL-2's brief; not briefed | two approaches listed there |
| P-FROST-WALL-3 | the live profiles select the wall: one line in `SimConfig::live_content()`; bot sanity run under the wall (36 matches: no fault, self-kill or stall) | P-FROST-WALL-2, P-FROST-WALL-2a, P-UNITY-FROST-WALL-1 | Done (cef3b3e31; [spec](packets/P-FROST-WALL-3.md); reviewer-opus LAND WITH NOTES) | changes what the live server plays |
| P-FROST-WALL-BOTS-1 | bots aim the wall as legacy does (`abilityPolicy.ts` `WALL_PEEL_*` in 78dd8bd4: between self and a chaser, and when escaping); the seat is told the room's Frost Wish (policy contract 25) | P-FROST-WALL-3 | Done (c6099ef80; [spec](packets/P-FROST-WALL-BOTS-1.md); reviewer-opus LAND WITH NOTES, minor). Fill bots rarely wall (legacy's fill bots are the Brain); the Brain peels | learner and tuner runs may start |
| P-ENV-RETRO-1 | the gate runs cheap checks first, `--keep-going`, artefact and mesh-colour path checks, release-only tests; a pattern-kill hook; worktree ownership; process text; owner queue and decisions index | owner instruction 2026-11-14 | Done (parts A c324ed87e, D 617bac1d5, process text 2d50c0f83; [spec](packets/P-ENV-RETRO-1.md)) | retrospective fixes 2 to 6; fix 1 (lane sessions) declined by the owner |
| P-FROST-WALL-NOWALL-1 | a Frost Wall is sent to its owner always and to any viewer who sees its first end or one of its tiles (round 13: casts by the bog tree raised walls their caster was never sent) | P-FROST-WALL-3 | Done (a74a4315d; [spec](packets/P-FROST-WALL-NOWALL-1.md); DEV-036 proposed) | Web round 13 defect |
| P-MAPGEN-GUARANTEES-1 | the Frost lake rule and the Plague pool checks are registered guarantees beside their stylers (one list entry adds a rule; no pipeline edit); kept attempts unchanged | P-MAPGEN-LANDMARK-FRAME-1 | Done (c64934582; [spec](packets/P-MAPGEN-GUARANTEES-1.md); map generator session) | owner decision 3/4 (landmarks) |
| P-MAPGEN-SIG-SCALE-4 | the Fire volcano: a 22 x 22 cone, three lava streams ending in pools, T5 exemption for its crater lake, a clear fan in front; option-off byte-identical | P-MAPGEN-GUARANTEES-1 | Done (5b49a874b; [spec](packets/P-MAPGEN-SIG-SCALE-4.md); DEV-038; map generator session) | owner decision 4 (landmarks) |
| P-LAND-FIRE-1 | Fire craters, the gentler rule: clear of the volcano's lava and on a camp are guarantees; a smaller allowed size or a bare ring before a camp goes without; the gap (about 1 camp in 20) pinned | P-MAPGEN-SIG-SCALE-4 | Done (854ecfbf7; [spec](packets/P-LAND-FIRE-1.md); map generator session) | owner decision 4 (landmarks); LAND_GENERATION_REQUIREMENTS section 3 |
| P-MAPGEN-SIG-HOLY-1 | the Holy hall as one fixed drawing (37 x 37 on a 41 site, two camps inside, spawn points on its open floor); every option-on map moves | P-LAND-FIRE-1 | Done (4abed9ba4; [spec](packets/P-MAPGEN-SIG-HOLY-1.md); map generator session) | owner decision 4 (landmarks); ADR 0028 G9 |
| P-MAPGEN-SIG-HOLY-1-fix | each signature landmark's site rules as table data (`spec::Spec`: site side, camps, spawn rule, fan, params); no map moves | P-MAPGEN-SIG-HOLY-1 | Done (841253de9; [spec](packets/P-MAPGEN-SIG-HOLY-1-fix.md); map generator session) | reviewer-opus on P-MAPGEN-SIG-HOLY-1 |
| P-LAND-FROST-1 | the Frost lake built first in front of the cave's mouth on a softly reserved room (the cave's fan, given up when it blocks camp placement); the lake rule's parts as counted targets, never a refusal; every option-on map moves | P-MAPGEN-SIG-HOLY-1-fix | Done (d540f1706; [spec](packets/P-LAND-FROST-1.md); map generator session; merged by it, integration 54) | owner decision 4 (landmarks); LAND_GENERATION_REQUIREMENTS section 3; owner 2026-11-14 "Yes to both" |
| P-CI-GREEN-3 | the `rust` CI job's recapture checks (`capture.sh --check` in the pinned Linux image): the first complete run on this branch fails at a bot private-source witness's `coverage.json`; six later steps unseen | P-CI-GREEN-2 | To start after integration 52's gate | AGENTS.md: CI is the final word |
| P-UNITY-CAMP-PATIENCE-SHOW-1 | camp patience zones are drawn only while the local player fights that camp (damage either way, 2.5 s linger); Unity only | P-UNITY-HUD-CAMPS-1 | Done (bf7dad8e1; [spec](packets/P-UNITY-CAMP-PATIENCE-SHOW-1.md); DEV-037 signed) | owner answer 2026-11-14 (Q6) |
| P-TEST-HARDEN-1 | allocation tests measure the calling thread only (`crates/rh-alloc-count`, dev-only; C# `AllocationProbe`); `terrain_no_alloc` migrated; the map decoder budget and its test read one plane-count constant | none | Done (09c2ef05d; [spec](packets/P-TEST-HARDEN-1.md)) | owner answer 2026-11-14 (Q10 to Q13) |
| P-TEST-HARDEN-2 | move the other 27 Rust allocation tests, plus `crates/rh-sim/tests/frost_wall_observe_no_alloc.rs` (written after the survey), off `dhat`'s process-wide totals and the remaining C# cases onto the helpers ; also `rh-server` `runtime_admission` `source_endpoint_hello_planning_ready_and_live_quest_trade_state`, which lost its socket once under machine load (integration 44's gate): find what closes it (mechanical for the allocation part; use `PerCall`, not `PerCallMin`, for one-off growth) | P-TEST-HARDEN-1 | Not briefed (list in P-TEST-HARDEN-1's Follow-up section) | owner answer 2026-11-14 (Q10 to Q13) |
| P-FROST-WALL-PUBLIC-1 | every standing Frost Wall is sent whole to every seated viewer (temporary terrain, public like the map); the owner stays hidden from those who do not see them | P-FROST-WALL-NOWALL-1 | Done (316723493; [spec](packets/P-FROST-WALL-PUBLIC-1.md); DEV-036 signed) | owner answer 2026-11-14 (Q7) |
| P-PROTOCOL-18-STAMP-1 | `PROTOCOL_VERSION` 18, generated `v18.json`, the three decoders and the probe; nothing on the wire changes but the version | none | Done (62c46114b; [spec](packets/P-PROTOCOL-18-STAMP-1.md)) | owner approval 9 (2026-11-12) |
| P-FROST-WALL-PREDICT-1 | the client's walk prediction and key steering know standing Frost Walls (a mirror of the server's rule, checked with Rust walk vectors) | P-FROST-WALL-PUBLIC-1 | Done (91c0879ed; [spec](packets/P-FROST-WALL-PREDICT-1.md)) | owner decision 2; DEV-036 |
| P-HOST-BOT-BRAIN-1 | host config key `bot_brain` passes `--bot-brain full` to the Source unit (default off) | P-BOT-BRAIN-LIVE-1 | Done (0b8dbde95; [spec](packets/P-HOST-BOT-BRAIN-1.md)) | owner decision 8 |
| P-BOT-BRAIN-FAULT-LOG-1 | a Brain seat's fallback to the fallback bot is logged once per seat and counted | P-BOT-BRAIN-LIVE-1 | Done ([spec](packets/P-BOT-BRAIN-FAULT-LOG-1.md)) | release checks 2026-11-14 |
| P-BROWSER-PROOF-KEYS-1 | the browser proof expects state keys 1 to 13 for a seated player | none | Done (091d3fda9; [spec](packets/P-BROWSER-PROOF-KEYS-1.md)) | release checks 2026-11-14 |
| P-CI-GREEN-1 | the card provenance pins refreshed by recapture (five tool files changed since 2026-11-08); the audit is a gate step in both modes and says what to do when red; the frozen protocol-14 test dropped from the latency CI job | none | Done (c3f631d28; [spec](packets/P-CI-GREEN-1.md)) | AGENTS.md: CI is the final word |
| P-CI-GREEN-2 | the staging preparation test reads its frozen native files at the candidate commit (CI fetches it); the NPC witness context pins no live status document; the determinism produce job gets 75 minutes; offline pin checks in the gate | P-CI-GREEN-1 | Done (50ba46e54; [spec](packets/P-CI-GREEN-2.md)) | AGENTS.md: CI is the final word |
| P-TEST-HARDEN-1b | the exact-count decode allocation tests take the minimum of several runs | P-TEST-HARDEN-1 | Done (cf399a96e; [spec](packets/P-TEST-HARDEN-1b.md)) | owner answer 2026-11-14 (Q10) |
| P-ENV-RETRO-2 | the oracle-guard hook resolves a path against the worktree that holds it (sibling worktrees covered), with a test | P-ENV-RETRO-1 | Done (9a6d6e81f; [spec](packets/P-ENV-RETRO-2.md)) | owner answer 2026-11-14 (Q20) |
| P-BOT-BRAIN-SIGHT-MEMORY-1 | legacy bots perceive a field only if they saw its first point in the last 30 s (`VisionMemory`, `vision.ts:58-62`); the Rust Brain composer has only the frame-box test. Nothing decides on fields today, in Rust or legacy, so this is recorded, not scheduled | P-FROST-WALL-PUBLIC-1 | Not briefed (only if a Brain module starts reading fields) | reviewer-opus on P-FROST-WALL-PUBLIC-1 |
| P-UNITY-WISH-TEXT-1 | in a Wall room the champion panel's Wish row, the Wish card and the cast line say Frost Wall with the wall's numbers (legacy's strings); the hub guide describes the wall | P-FROST-WALL-3 | Done (5e2a1da0c; [spec](packets/P-UNITY-WISH-TEXT-1.md); reviewed LAND; the tooltip's 51-character line to be checked in a Web look) | reviewer-opus on P-FROST-WALL-3 |
| P-UNITY-LOOK-WALL-1 | the look-capture tool renders a standing Frost Wall and its aim preview (five scenes; editor-only) | P-UNITY-FROST-WALL-1, P-UNITY-LOOK-TOOLS-1 | Done (c1f8375e4; [spec](packets/P-UNITY-LOOK-WALL-1.md); reviewed LAND WITH NOTES, minor) | first look at the wall: it works, and reads weakly on Frost ground |
| P-UNITY-FROST-WALL-READ-1 | the wall and its aim preview read on every zone's ground; vertex colours converted to linear so the constants are true sRGB | P-UNITY-LOOK-WALL-1 | Done (ae61bf501; [spec](packets/P-UNITY-FROST-WALL-READ-1.md); reviewed LAND WITH NOTES: the cast telegraph's colour needs re-choosing under true sRGB and has no capture scene; no wall capture on a dark ground; DEV-035 proposed) | before the Web round of the wall |
| P-UNITY-FROST-WALL-1 | the Unity client draws a standing Frost Wall, the cast telegraph and an aim preview (mirror checked with 13 Rust vectors; quick-cast setting; Esc only cancels the aim) | P-FROST-WALL-2b | Done (fe5d2cdeb; [spec](packets/P-UNITY-FROST-WALL-1.md); reviewed LAND WITH NOTES, folded in; not yet seen on screen) | legacy patch 78dd8bd4 |
| P-UNITY-BOG-TREE-2 | the bog tree reads as a tree: a landmark's fade set may be wider than its cover; a bald cypress with a visible trunk and a lifted, sunlit crown | P-UNITY-LANDMARK-4, P-UNITY-LOOK-TOOLS-1 | Done (434c8fd41; [spec](packets/P-UNITY-BOG-TREE-2.md); reviewed LAND WITH NOTES: the ground shadow sorts with the roof, over actors on the cover, at most 0.18 alpha; crown edges blocky; hand-off list, no fix packet) | owner preference 2026-11-13 (sunny southern bog) |
| P-UNITY-GROUND-BANDS-1 | decoration bands on the ground have soft, ragged edges (a per-variant edge kind in `GroundVariantLook`); per-tile scatter stays crisp | P-UNITY-GROUND-TINT-1, P-UNITY-LOOK-TOOLS-1 | Done (a94f4784d; [spec](packets/P-UNITY-GROUND-BANDS-1.md); reviewed LAND WITH NOTES, folded in; outline straight run 11.9 tiles to about 1.2; Web build clean; not yet seen in a Web round) | Web round 11: a square halo round each bog pool |
| P-UNITY-WEB-DRIVE-2 | a Web round finds every landmark: the probe lists anchors, `web-drive.cjs` gains `eval`, `anchors`, `where`, `goto`; `WEB_ROUND.md` corrected from round 11 | P-UNITY-LOOK-TOOLS-1 | Done (35ce3409e; [spec](packets/P-UNITY-WEB-DRIVE-2.md); reviewed LAND WITH NOTES, folded in; not yet proved by a real round) | tooling |
| P-UNITY-BOG-TREE-3 | the bog tree's crown fades only for an actor it hides (plus one row south); the ground shadow is a ground piece (`Landmark.AddGroundPiece`) under actors | P-UNITY-BOG-TREE-2 | Done (4dae62241; [spec](packets/P-UNITY-BOG-TREE-3.md); reviewed LAND WITH NOTES, folded in; two coordinator-approved amendments to `BogTreeLandmarkEditModeTests`, flagged to the owner) | Web round 11 |
| P-LAND-PLAGUE-1 (+ -fix, -fix-2, -fix-3) | Plague's bog is free pools by band from the bog tree (`BogPool`), no pool lengthens a spawn's walk past 2 (enforced at the end of the attempt), amounts at the stated floors | P-MAPGEN-SIG-SCALE-3, P-MAPGEN-STYLE-REFUSE-1 | Done (map generator session; merged 30cff171f; coordinator reviewer-opus LAND WITH NOTES, all minor) | DEV-034 proposed, unsigned |
| P-BOT-BRAIN-CHOICES-1 | a Brain tournament and a Brain tuner search play a real world (the seed1 map with the live content settings), so the Brain makes the choices the learner records | P-BOT-BRAIN-CONTINUITY-1, P-BOT-LEARN-ON-1 | Done (990a88f66; [spec](packets/P-BOT-BRAIN-CHOICES-1.md); the Brain already recorded its choices: the tournament world was empty) | server/src/bots/brain.ts |
| P-SIM-LIVE-CONTENT-1 | one definition of the live content world, used by the server, the Brain tournament and the tuner (the copy already had the wrong hitbox mode) | P-BOT-BRAIN-CHOICES-1 | Done (f25569bd7; [spec](packets/P-SIM-LIVE-CONTENT-1.md); reviewer-opus LAND WITH NOTES: two example files still copy the live world, carried into P-FROST-WALL-2) | none |
| P-BOT-BRAIN-THEMED-1 | the Brain's build route values a camp by the buff it pays (the patched legacy rule, `buildRoute.ts:180` in a7b5c4ce) | P-BOT-BRAIN-CHOICES-1 | Done (bc3dcfba6; [spec](packets/P-BOT-BRAIN-THEMED-1.md); reviewer-opus LAND WITH NOTES, minor: folded into -2) | legacy patch a7b5c4ce (not merged into `packages/`) |
| P-BOT-BRAIN-THEMED-2 | the Brain's hunt values a mob by the buff its off-theme camp pays (`mobHunt.ts:464`, `huntAdapter.ts:123-135` in a7b5c4ce); one stat-code table shared by route and hunt, checked against `HUD_STATS` | P-BOT-BRAIN-THEMED-1 | Done (36517b35a; [spec](packets/P-BOT-BRAIN-THEMED-2.md); reviewer-opus LAND WITH NOTES: a stale STUB comment at `strategy/engine.rs:1815`, no test that every farm stat has a normal type; hand-off list) | closes DEV-027's condition |
| P-BOT-TUNER-2 | the search's output can tell an improvement from noise (per-tier intervals, a held-out re-score) | P-BOT-TUNER-1 | Done (c0612c6ff; [spec](packets/P-BOT-TUNER-2.md); evidence block; the three review notes applied) | none |
| P-UNITY-LANDMARK-1 | the client draws a zone's landmark as a landmark: the framework (art derived from the delivered tiles inside the anchor's footprint; a roof that fades when you are inside) and the Frost cave | P-WIRE17-MAP-3, P-MAPGEN-SIG-SCALE-1 | Done (5a1b3496b; [spec](packets/P-UNITY-LANDMARK-1.md); framework and cave art; two look notes go to the screenshot round) | none |
| P-UNITY-DRESS-2 | on a dressed map shadows follow the shipped tall flag and the client rolls no Plague water of its own; one map-run limit in C# | P-UNITY-DRESS-1 | Done (f5d3ddd18; [spec](packets/P-UNITY-DRESS-2.md); the decoded-bytes constant left out: an existing test pins its stale value) | none |
| P-UNITY-LANDMARK-2 | the Fire volcano is drawn as a volcano (tiered cone, crater and channel glow; no roof) | P-UNITY-LANDMARK-1 | Done (0d45760c7; [spec](packets/P-UNITY-LANDMARK-2.md); three look and robustness notes go to P-UNITY-LANDMARK-SEAMS-1 and the screenshot round) | none |
| P-UNITY-LANDMARK-3 | the Sentenced church: a roofed building that fades when you are inside, the main gate, gravestones | P-UNITY-LANDMARK-1 | Done (2c6a01965; [spec](packets/P-UNITY-LANDMARK-3.md); review notes 1 and 2 applied) | none |
| P-UNITY-LANDMARK-4 | the Plague bog tree: trunk, roots and a canopy that fades when you are under it | P-UNITY-LANDMARK-SEAMS-1 | Done (e183698f8; [spec](packets/P-UNITY-LANDMARK-4.md); three review notes applied: the crown stays on its cover, build cost halved) | none |
| P-UNITY-LANDMARK-5 | the Holy hall: 32 columns, an open nave, a roofed shrine | P-UNITY-LANDMARK-1 | Done (a8a2c4188; [spec](packets/P-UNITY-LANDMARK-5.md); review notes applied, columns redrawn) | none |
| P-UNITY-LANDMARK-SEAMS-1 | the landmark framework survives a faulty art; an art can read special terrain and set its own cover (roof or canopy) | P-UNITY-LANDMARK-2, -3 | Done (ebd779375; [spec](packets/P-UNITY-LANDMARK-SEAMS-1.md); both notes applied) | none |
| P-UNITY-ZONE-CONTRAST-1 | in the Plague and Sentenced zones the subjects stand apart from the ground and from each other (owner direction 2026-11-13: "very mono coloured") | P-UNITY-LANDMARK-1 to -5 | Withdrawn 2026-11-13 ([spec](packets/P-UNITY-ZONE-CONTRAST-1.md)): its premise came from renders that were too dark; the owner approved the real look | client/src/render/palette.ts |
| P-UNITY-LANDMARK-ROOF-RETURN-1 | landmark roofs follow the owner's rule: the player under it about 10 percent, only other visible actors about half, nobody opaque | P-UNITY-LANDMARK-SEAMS-1 | Done (61839ed0d; [spec](packets/P-UNITY-LANDMARK-ROOF-RETURN-1.md); spectating with the roof at half is untraced) | none |
| P-UNITY-GROUND-SAMPLERS-1 | the ground shader compiles for the Web target, so `build-web.sh` finishes (round 9: sampler limit exceeded on gles3) | none | Done (e8940dc5a; [spec](packets/P-UNITY-GROUND-SAMPLERS-1.md); the all-four-lights variant is at 11 samplers; `build-web.sh` still to be run on the merged tree) | none |
| P-UNITY-SENTENCED-TILES-1 | the Sentenced floor's tiles vary: browns, lighter greys and purples scattered among the dark stone (owner direction 2026-11-13) | none | Reverted before push ([spec](packets/P-UNITY-SENTENCED-TILES-1.md)): in the client the tints were flat vivid fills; rebuilt as part of P-UNITY-GROUND-TINT-1 | client/src/render/zoneArt |
| P-UNITY-GROUND-TINT-1 | ground tints modulate the ground art (they do not replace it): the server's decoration bands in every zone, and the Sentenced floor's scattered tiles | P-UNITY-DRESS-1 | Done (533279d1b; [spec](packets/P-UNITY-GROUND-TINT-1.md); DEV-033 proposed; to be seen in the Web client) | none |
| P-UNITY-LOOK-TOOLS-1 | a look check any agent can run (editor capture and compare) and the Web round written down, for the tuning lane | none | Done (fcb5affc5; [spec](packets/P-UNITY-LOOK-TOOLS-1.md); the Web recipe was written from two rounds and not re-run) | none |

### 15. Balance lab, RaidBot and the balance patch (owner request 2026-11-22)

Plan of record: [BALANCE_LAB_PATCH.md](BALANCE_LAB_PATCH.md) (the packet table, waves, routing and oracles). Not in
ORDER_OF_OPERATIONS: owner approval 2026-11-22. A row moves to "Ready packet" when its brief is in `packets/`, and to
"Done (`<sha>`)" when merged.

**Resumed by the owner on 2026-11-23** ("resume"), after three pauses on 2026-11-22. Integrations 84 to 88 are
merged and the pilot has run twice ([first](../evidence/balance-patch-2026-11/pilot/README.md), [second, with
the time budget](../evidence/balance-patch-2026-11/pilot-2/README.md)); what is in flight is in the top section
of [MIGRATION.md](../MIGRATION.md).

| ID | Outcome | Depends on | Status |
|---|---|---|---|
| P-RAID-0 | [`RaidBot` skeleton](packets/P-RAID-0.md) in `crates/rh-policy/src/bots/raid/`: policy, percept, act queue, executor trait, arbiter with farm, roam and chest | none | Done (4c22ec3e9, integration 82; notes in P-RAID-0-fix) |
| P-RAID-0-fix | [Review notes](packets/P-RAID-0-fix.md): a committed fight can be pre-empted; the death model, `reward_value` and `augment_value` live in `Prices` (`values.rs`); `Executor::urgent`; mob tracking by the held lock | P-RAID-0 | Done (a4a585c7d, integration 83) |
| P-RAID-Q1 | [The quest walker](packets/P-RAID-Q1.md): accept, walk, contact, turn-in for 11 quests; an accepted quest is a commitment | P-RAID-0-fix | Done (62964a0c4, integration 84) |
| P-RAID-H1 | [Headless seat](packets/P-RAID-H1.md): `BotKind::Raid`, human seats, the lab's `raid` policy | P-RAID-0 | Done (3af033621, integration 83) |
| P-RAID-V | [The value table](packets/P-RAID-V.md): a camp-equivalent row per quest reward (25) and pool augment (33), mirrored in `data/raid_values.json` | P-RAID-0-fix | Done (52ec36ccd, integration 84) |
| P-RAID-C | [Sustain](packets/P-RAID-C.md): drink a potion, leave a lost fight, heal up on purpose; the farm prices camps with the potions held | P-RAID-0-fix, -V | Done (1282a3ba2, integration 85; its note closed by P-RAID-C-fix) |
| P-RAID-C-fix | [A leave does not outlive the Sustain goal that held it](packets/P-RAID-C-fix.md); a guard that the sustain prices equal the sim numbers they copy | P-RAID-C | Done (6fbd087aa, integration 85) |
| P-RAID-C2b | Fight movement (step out of a blow that is telegraphed, hold range with a ranged weapon), when to leave a camp it is losing, the escape Wishes and Last Stand, and a camp another player is already fighting. The parked brief and oracle of P-RAID-C2a (`packet/P-RAID-C2a` @ `1e6db412d`: use the faction kit in a camp fight) fold in: a seat's only faction ability is its Wish and no Wish shortens a camp fight, so C2a was not dispatched | P-RAID-C | Coarse |
| P-RAID-LOS-1 | A ranged lock and a fight point need line of sight: 2.4% of ranged lock thinks in the lab fire at a wall (seen while tracing P-RAID-REACH-1-fix; the scene was cut from its oracle by `f2e5faa1d`). The farm's 20 s no-contact bound caps it at a camp; an elite fight has only its 120 s give-up | P-RAID-REACH-1-fix | Coarse |
| P-RAID-Q2 | [Dwell quests](packets/P-RAID-Q2.md): Hold the Fort, Stay A While | P-RAID-Q1 | Done (c3eb0d749, integration 84) |
| P-RAID-Q3 | [Decisions](packets/P-RAID-Q3.md): the reward slot choice, picking up a dropped spell, The Bargain | P-RAID-Q1, -V | Done (4054ad8ab, integration 85; its notes closed by P-RAID-Q3-fix and -fix2) |
| P-RAID-Q3-fix | [A seat cannot freeze on a quest decision](packets/P-RAID-Q3-fix.md) (bounded waits, the token remembered); the decision prices live in `Prices`; The Bargain is valued by the trade's gain | P-RAID-Q3, -C | Done (53ca07799, integration 85; its note closed by P-RAID-Q3-fix2) |
| P-RAID-Q3-fix2 | [A pending choice's walk is priced](packets/P-RAID-Q3-fix2.md), so the leave from a lost fight outranks it from afar; the pick-up stand is bounded; The Bargain's leg is a price in the table | P-RAID-Q3-fix, -C-fix | Done (29d412b12, integration 86) |
| P-RAID-TOP25-READ-1 | [The quest bots read the quest numbers they use](packets/P-RAID-TOP25-READ-1.md) (timer base and pace, dwell seconds, contact range, The Bargain's stacks) from the sim's read-only `quests::public_rules()` instead of eight hand copies; cross-crate | P-RAID-Q3-fix | Done (bbdd24e4e, integration 86; three of the numbers are not written out in game text: a coordinator decision for the owner) |
| P-RAID-Q3b | [Two Banners and Trade Up](packets/P-RAID-Q3b.md) | P-RAID-Q3 | Done (60f432c19, integration 88; its notes closed by P-RAID-Q3b-fix and -fix2) |
| P-RAID-Q3b-fix | [A quest is priced once: the walk's death term reads the measured rows, Trade Up cashes out by its stage share, a held quest keeps its share of the bot's time](packets/P-RAID-Q3b-fix.md). Let Him Cook went from 12 of 37 completed to 40 of 41 on the same seeds: the pilot's timer failures were this pricing error | P-RAID-Q3b | Done (58e36bb96, integration 88; its note closed by P-RAID-Q3b-fix2) |
| P-RAID-Q3b-fix2 | [The walk's death term is capped at 1.5 times the measured row](packets/P-RAID-Q3b-fix2.md) (a wounded seat priced every walk as deadly) | P-RAID-Q3b-fix | Done (3618186b1, integration 88) |
| P-RAID-Q3c | A spell-reward quest is accepted beyond two held spells when its reward beats the weakest held one | P-RAID-Q2, -Q3 | Coarse |
| P-RAID-E | [Elite pricing](packets/P-RAID-E.md) (the bench's per-kind table, a weapon factor, a measured clear share), the fight (adds first) and the priced chest pick | P-RAID-C, -V, -Q1 | Done (dd65ec18c, integration 86; its notes closed by P-RAID-E-leave; the clear share is measured for two of ten kinds) |
| P-RAID-E-leave | [The leave from an elite fight](packets/P-RAID-E-leave.md): no heal-up stand beside a live elite; the attempt, leave and ban loop is bounded; the death term does not jump at a drink; the fall rule does not latch during a leave | P-RAID-E | Done (834cdd175, integration 86; its notes in P-RAID-E-leave-fix) |
| P-RAID-E-leave-fix | [A kill's chest is not lost to the leave](packets/P-RAID-E-leave-fix.md); a Plague seat's own zombie is no threat; one time-out counts as one give-up; an elite fight that stays out of reach is bounded | P-RAID-E-leave | Done (e554f117c, integration 87; its notes closed by P-RAID-E-leave-fix2) |
| P-RAID-E-leave-fix2 | [A seat stands at its chest only within the pick's reach; a ranged seat's fight is recorded when its lock names the camp](packets/P-RAID-E-leave-fix2.md) | P-RAID-E-leave-fix | Done (70c7932f1, integration 87; the merge review's note is in P-RAID-REACH-1) |
| P-RAID-REACH-1 | [A ranged seat fights from where the camp's mob can reach it](packets/P-RAID-REACH-1.md) (the sim's leash predicate over the bot's own map data; one rule for the farm and elite approach); a fight on record names its camp, and a lock counts only on that camp's mob | P-RAID-E-leave-fix2 | Done (055d3a22f, integration 88; its stall at small camps closed by P-RAID-REACH-1-fix) |
| P-RAID-REACH-1-fix | [The rule is the sim's leash at margin 0; the approach aims at the nearest cell inside it; a farm attempt with no contact for 20 s ends and the camp is set aside](packets/P-RAID-REACH-1-fix.md). The first packet's brief stated a 24 u margin the sim does not use for a chase | P-RAID-REACH-1 | Done (35ed9690d, integration 88) |
| P-RAID-HOLD-1 | [A heal-up stand ends](packets/P-RAID-HOLD-1.md) when the seat is hit by any source or cannot regenerate (locked gates): a seat stood still while its hp fell from 0.22 to 0.01 | P-RAID-C-fix | Done (8d9b279ad, integration 86; its note closed by P-RAID-E-leave) |
| P-RAID-S | [The quest spell seam](packets/P-RAID-S.md): `Act::Cast`, a ride-along executor, a rule table with one row per castable spell; four rules proven (Cleanse, Smite on an elite, ShoulderCharge while leaving, Turret at an elite) | P-RAID-Q1 | Done (14f1a628e, integration 88; its note closed by P-RAID-S-fix) |
| P-RAID-S-fix | [The dash is asked only while a mob is within reach](packets/P-RAID-S-fix.md) (it fired through the heal-up: 36 of 51) and never onto an enemy player | P-RAID-S | Done (40e8d7b1b, integration 88) |
| P-RAID-S-fix2 | Smite and Turret are cast at a camp's mob only from where the seat may fight it (inside the camp's leash band, or at a mob already on the seat): the note of integration 88's merge review | P-RAID-S-fix, P-RAID-REACH-1-fix | Reviewed LAND (`agent/sonnet/P-RAID-S-fix2` @ `3c7cd8c7e`), in the integration 89 preview |
| P-RAID-S2 | The other fifteen spell rules, one row each; the retry gate for a multi-charge spell; `urgent` while silenced | P-RAID-S-fix | Coarse |
| P-RAID-Q4, -P, -W | Kill quests; PvP, event and coliseum goals; the Whispers search; Feed or Hunt (it has no executor) | P-RAID-E, -Q1 | Coarse |
| P-RAID-LIVE | `BotBrain::Raid` behind a server flag, off by default | all `P-RAID-*` | Coarse |
| P-BAL-Q25-SEAM-1 | [Every Top 25 quest number (91) in one table](packets/P-BAL-Q25-SEAM-1.md); content hash unchanged | none | Done (10bd47797, integration 83; notes in P-BAL-PROBE-1) |
| P-BAL-ELITE-SEAM-1 | [Per-elite-kind hp and damage multipliers](packets/P-BAL-ELITE-SEAM-1.md) under Rework, empty table; content hash unchanged | none | Done (910926543, integration 83) |
| P-BAL-LAB-1 | [`balance_lab`](packets/P-BAL-LAB-1.md): observation-based metrics | none | Done (2fe5634f4, integration 82; notes in P-BAL-LAB-1-fix) |
| P-BAL-LAB-1-fix | Quest outcomes read from the sim's attempt probe on every step (completed, timer, death, unknown, open, turned in unpaid); completion-time samples; the report says what is unmeasured | P-BAL-PROBE-1 | Done (72d26ebfd, integration 85) |
| P-BAL-LAB-ELITE-1 | [The lab's elite attempts](packets/P-BAL-LAB-ELITE-1.md) end as killed, taken by another seat, died, died elsewhere, left or open; each kill's chest as taken by the killer, by another seat, by none or open; kill seconds sampled | P-BAL-LAB-1-fix, P-RAID-E | Done (c5b51f46a, integration 87; its notes closed by P-BAL-LAB-ELITE-1-fix) |
| P-BAL-LAB-ELITE-1-fix | [Chest offers and picks counted once, by chest identity](packets/P-BAL-LAB-ELITE-1-fix.md) (a row handle restarts every observation and collides across chests); `picks_unnamed`; the lab's killer is the sim's credited killer | P-BAL-LAB-ELITE-1 | Done (d52f8a769, integration 87; its memory note measured at 283 MB for the pilot and folded into P-BAL-LAB-2) |
| P-BAL-LAB-2 | Grants inside one match (granted against ungranted seats, per-seat rows: the pilot shows an unpaired comparison needs over a thousand seeds); a granted seat stays off the offer that pays its grant; deaths while holding a quest, by quest and by what killed; the time budget's missing counters (seconds walking to a camp's band, no-contact give-ups, locks that never land); an incremental chest tally; lock metrics, cast windows, encounters while questing; the README's wording (it says "the elite's killing-blow seat" where the lab names the credited killer; a turret's hits keep its owner in a fight bucket for its 25 s; a blocked attack opens no fight window) | P-BAL-PROBE-1, P-BAL-EVAL-1 | Coarse |
| P-BAL-LAB-TIME-1 | [Where a seat's time goes](packets/P-BAL-LAB-TIME-1.md): nine buckets per living second (camp, elite, quest, player, moving, resting, idle and two more), per seat and for the world; camps and kill seconds split normal and elite; elite kills credited | P-BAL-LAB-ELITE-1-fix | Done (f747f1e0f, integration 88) |
| P-BAL-EVAL-3 | Which farm rate prices a quest's time: the bot's average over the match (0.68), its rate while fighting camps (1.67), the workbook's 2.9, and for which faction (Fire 1.37, the others 0.40 to 0.66). The evaluator prints the first and the workbook's today | P-BAL-LAB-TIME-1 | Coarse (the owner's choice: owner queue Q30) |
| P-BAL-FIRE-1 | Which of Fire's mechanics makes it clear camps 1.4 to 2 times faster than the other factions (the camp bench, no bot: 13.1 s against 17.6 to 26.4 s on the same camps; in the lab a Fire seat farms at twice the rate): bench runs with the burn and with the roam burst switched off, and a lab run with the bot's match-up prices equal (measurement switches only; no game number moves) | P-BAL-LAB-TIME-1 | Coarse (after the owner's answer to Q30) |
| P-BAL-PROBE-1 | [Read-only sim probes](packets/P-BAL-PROBE-1.md) (a seat's quest attempts, the coliseum lock) and a quest-reward grant in `trusted_build`; the two P-BAL-Q25-SEAM-1 review notes | P-BAL-Q25-SEAM-1 | Done (1e906d8bf, integration 84; its review note rides P-BAL-LAB-2) |
| P-BAL-EVAL-1 | `balance_model` and `balance_eval`: lab report to the value model's verdicts | P-BAL-LAB-1 | Done (c348a5b98, integration 85; its notes closed by P-BAL-EVAL-1-fix) |
| P-BAL-EVAL-1-fix | No design number comes from a code default; an unknown growth, or a reward missing a number its kind reads, is an error; no verdict beside a blank ratio | P-BAL-EVAL-1 | Done (87099e24f, integration 85) |
| P-BAL-INPUTS-1 | `tools/balance-lab/inputs.json` carries the workbook's design numbers: 7 permanent rewards priced, 18 spell rewards by kind, 14 augments | P-BAL-EVAL-1 | Done (2eb8caeb2, integration 85) |
| P-BAL-EVAL-2 | [The model's gaps](packets/P-BAL-EVAL-2.md): every verdict at the measured farm rate and at the workbook's 2.9; an upfront cost as part of the price (The Bargain); a reusable spell's dividend; a native's own unit; `Reward` as an enum by kind | P-BAL-INPUTS-1, P-BAL-LAB-1-fix | Done (f923d62a2, integration 88) |
| P-BAL-ELITE-BOTS-1 | Bots read per-kind elite numbers: every estimate that knows the elite's kind; the camp-level share stays on the global pair (coordinator, 2026-11-22) | P-BAL-ELITE-SEAM-1 | Done (1c2c7520f, integration 84; the reader list in `docs/agent/AUGMENT_REWORK.md` is P-BAL-DOC-1's) |
| P-BAL-NATIVE-TEXT-GUARD-1 | Guard on the numbers in native card text against the Rust table (a Rust test, `crates/rh-sim/tests/native_text_guard.rs`) | none | Done (932dde409, integration 85; numbers only; a fifteenth native would not be caught) |
| P-BAL-DOC-1 | `docs/agent/BALANCE_LAB.md` | P-BAL-LAB-2 | Coarse |
| P-BAL-NUM-ELITE-1, -Q25-1, -AUG-1, P-BAL-DEV-1 | The measured numbers (per-elite, quests, augments) and their proposed DEVIATIONS rows; the quest packet also folds the 39 quest numbers the content hash misses today | the baseline measurement | Coarse |

Lane packets merged by the coordinator (owner-started lanes from the 2026-11-22 audit; R-OPT for the backend ones):

| ID | Outcome | Lane | Status |
|---|---|---|---|
| P-NET-ARRIVAL-CLOCK-1 | [Snapshots timed at socket arrival; a 4 s jitter window at any tick](packets/P-NET-ARRIVAL-CLOCK-1.md) | client input | Done (3c30f3dd2, integration 82; the WebGL path not yet run in a browser) |
| P-NET-STEER-1 | [Keyboard steering re-sends on goal consumption; an aim frame meter](packets/P-NET-STEER-1.md) | client input | Done (d8b6687b0, integration 82; DEV-061 proposed; feel not yet played) |
| P-UI-INPUT-CUES-1 | [Immediate presentation-only cues](packets/P-UI-INPUT-CUES-1.md) for casts, potion, swap and pickup | client input | Done (84d666014, integration 83; not yet seen in a real build) |
| P-DB-LEADERBOARD-1 | [Leaderboard rank by two counts; one tie order](packets/P-DB-LEADERBOARD-1.md) | backend efficiency | Done (77fb24563, integration 82) |
| P-BUILD-PROFILE-1 | [LTO, one codegen unit and mimalloc measured; none adopted](packets/P-BUILD-PROFILE-1.md) | backend efficiency | Done (81c42a70a, integration 82; documents only) |
| P-DB-POOL-1 | [`--db-pool N`; admission's credential check bounded at 5 s](packets/P-DB-POOL-1.md) | backend efficiency | Done (c1bcd29be, integration 83) |
| P-DB-INDEX-1 | [The purchases-by-profile index](packets/P-DB-INDEX-1.md) (migration 0003) | backend efficiency | Done (c6df2c160, integration 84; the owner confirmed the migration on 2026-11-22) |
| P-UI-HUD-SEAMS-1 | [`MatchHud` split into concern files](packets/P-UI-HUD-SEAMS-1.md) | UI rework | Done (ea521e6aa, integration 84; its seams oracle is loosened by P-UI-HUD-SEAMS-1-fix) |
| P-UI-HUD-REGIONS-1 | [The `HudRegions` layout table](packets/P-UI-HUD-REGIONS-1.md) | UI rework | Done (ea521e6aa, integration 84) |
| P-UI-MOTION-1, -fix | [Motion helpers](packets/P-UI-MOTION-1.md) (`UiEase`, `HudClock`, `HudFade`, `HudPulses`) and [the review fix](packets/P-UI-MOTION-1-fix.md) | UI rework | Done (ea521e6aa, integration 84; "allocates nothing" not established) |
| P-UI-CAMP-LABEL-STABLE-1, -fix | [The camp badge and texts glide instead of hopping](packets/P-UI-CAMP-LABEL-STABLE-1.md) and [the review fix](packets/P-UI-CAMP-LABEL-STABLE-1-fix.md) | UI rework | Done (ea521e6aa, integration 84; "allocates nothing" not established; not yet seen in a real build) |
| P-UI-TABMAP-FLOW-1 | [Tab map: right-mouse steering, painted on the frame it opens, the camera not re-pinned](packets/P-UI-TABMAP-FLOW-1.md) | UI rework | Done (ea521e6aa, integration 84; three amended expectations for the owner; one stale minimap frame on close, P-UI-TABMAP-FLOW-1-fix) |
| P-UI-TABMAP-FLOW-1-fix | [The minimap is painted on the frame it is shown again](packets/P-UI-TABMAP-FLOW-1-fix.md) (the wave 1 merge review's note 1) | UI rework | Done (b3e3edb0a, integration 86) |
| P-UI-HUD-SEAMS-1-fix | [The seams oracle no longer pins members the next wave replaces](packets/P-UI-HUD-SEAMS-1-fix.md) | UI rework | Done (1bd9cc1dd, integration 85; an oracle amendment for the owner) |
| P-UI-TRADER-COPY-1 | [The trader window in the game's words](packets/P-UI-TRADER-COPY-1.md) | UI rework | Done (1bd9cc1dd, integration 85) |
| P-UI-QUEST-TRACKER-1 | [A tracker card of up to three accepted quests under the plate](packets/P-UI-QUEST-TRACKER-1.md) | UI rework | Done (1bd9cc1dd, integration 85; a DEVIATIONS row proposed) |
| P-UI-TABMAP-SHEET-1, -fix | [The Tab map as one sheet with a header](packets/P-UI-TABMAP-SHEET-1.md) and [its review fix](packets/P-UI-TABMAP-SHEET-1-fix.md) | UI rework | Done (1bd9cc1dd, integration 85; a DEVIATIONS row proposed) |
| P-UI-TOAST-LANES-1 | [Notices as pills in two lanes; the box in the middle of the map gone](packets/P-UI-TOAST-LANES-1.md) | UI rework | Done (1bd9cc1dd, integration 85; a DEVIATIONS row proposed; the Notices history keeps the newest 200) |
| P-UI-ABILITY-ROW-1 | [One action row of six with the quest spells as tiles](packets/P-UI-ABILITY-ROW-1.md) | UI rework | Done (1bd9cc1dd, integration 85; a DEVIATIONS row proposed; two review notes in the lane's wave 3) |
| P-UI-ALLOC-METER-1, P-UI-ALLOC-PROOF-1 | [A self-checking allocation meter](packets/P-UI-ALLOC-METER-1.md) on Unity's allocation constraint and [the lane's four allocation tests moved onto it](packets/P-UI-ALLOC-PROOF-1.md) | UI rework | Done (1bd9cc1dd, integration 85) |
| P-UI-JOURNAL-POLISH-1 | [The quest journal leads with the selected quest's live facts in the game's words](packets/P-UI-JOURNAL-POLISH-1.md); ACCEPT is disabled after one press | UI rework | Done (b3e3edb0a, integration 86; its accept guard never expires: P-UI-QUEST-OFFER-1-fix) |
| P-UI-VITALS-EASE-1 | [The plate's health and barrier bars glide; lost health lingers as a strip](packets/P-UI-VITALS-EASE-1.md) | UI rework | Done (b3e3edb0a, integration 86; a DEVIATIONS row proposed) |
| P-UI-TABMAP-MARKS-1, P-UI-ZONE-NAMES-1 | [Tab-map marks and their text grow with the map](packets/P-UI-TABMAP-MARKS-1.md); [each zone name picks a clear spot around its icon](packets/P-UI-ZONE-NAMES-1.md) | UI rework | Done (b3e3edb0a, integration 86; two DEVIATIONS rows proposed; the zone names are inert in a running build, fixed in the lane's wave 4, and that row stays unsigned) |
| P-UI-QUEST-OFFER-1 | [F beside a quest giver opens an offer card; Enter accepts, Escape or F closes](packets/P-UI-QUEST-OFFER-1.md) | UI rework | Done (b3e3edb0a, integration 86; a DEVIATIONS row proposed; the three keys wait for the owner; the merge review's note is P-UI-QUEST-OFFER-1-fix) |
| P-UI-QUEST-OFFER-1-fix | One accept latch for the journal and the offer card, and it expires: a command dropped before the sim no longer hides the retry | UI rework | In the lane (wave 4) |
| P-UI-MAP-OPEN-WORLD-1 | [The world's bars, names, rings and badges hide while the Tab map or the planning screen is open](packets/P-UI-MAP-OPEN-WORLD-1.md) | UI rework | Done (b3e3edb0a, integration 86; a DEVIATIONS row proposed) |
| P-UI-WISH-TILE-1 | [The Wish tile built like Shift and Q](packets/P-UI-WISH-TILE-1.md): name, one countdown, a wedge and a cast bar that fills | UI rework | Done (b3e3edb0a, integration 86; a DEVIATIONS row proposed; the tile no longer shows the maximum charges) |
| P-UI-ABILITY-MOTION-1 | [Wedges and the cast bar move every frame; the attack timer is a bar on the weapon in hand](packets/P-UI-ABILITY-MOTION-1.md) | UI rework | Done (b3e3edb0a, integration 86; a DEVIATIONS row proposed; the frame cost in a Web build is not measured) |
| P-UI-PLAYER-WORDS-1, P-UI-HEADING-GAPS-1, P-UI-PAIR-LANE-NARROW-1 | [The Tab map's IN VIEW list in the game's words](packets/P-UI-PLAYER-WORDS-1.md); [display headings keep the gap between their words](packets/P-UI-HEADING-GAPS-1.md); [the pickup pill and quest button stay a centred pair on a narrow window](packets/P-UI-PAIR-LANE-NARROW-1.md) | UI rework | Done (b3e3edb0a, integration 86; the font asset is a deliberate build artefact) |
| P-UI-ABILITY-ROW-1-fix, P-UI-ALLOC-METER-2, -3 | [The frame with nearby quest actions allocates nothing](packets/P-UI-ABILITY-ROW-1-fix.md); the meter's [counting form](packets/P-UI-ALLOC-METER-2.md) and [its smallest-of-three-windows rule](packets/P-UI-ALLOC-METER-3.md) | UI rework | Done (b3e3edb0a, integration 86; the windows rule loosens every meter test: an oracle amendment for the owner) |
| P-UNITY-ALLOC-TESTS-1 | The fourteen older EditMode "allocates nothing" classes move onto the lane's `AllocationMeter` (their counter reads 0 in this editor, so they pass on any code) | coordinator (found by UI rework) | Coarse (the meter's counting form, `Samples` and `AssertAtMost`, is in the tree since integration 86) |
| P-TEST-HARDEN-1d | [A diagnostic for the flaky C# probe](packets/P-TEST-HARDEN-1d.md) `AllocationProbeTests.PlainDecodeAllocatesExactly…InEveryRun` (2808.084 against 2808 in one full gate run): its 25 attempts and the collector's memory load print on a failing result | coordinator | Done (d02e55ad8, integration 86; a diagnostic only: the cause is not established and the test can still fail under load) |
| P-UNITY-TEST-ASSET-COPY-1 | Two Storm Ink EditMode tests edit a real asset and leave `ColiseumTorchArt.asset` and `ColiseumWeaponRackArt.asset` re-serialized after every run (the gate worktree is restored by hand): they edit an instantiated copy instead | coordinator | Coarse |
| P-NET-POLL-ALLOC-1 | [A wall-set change no longer clones the tile map or rebuilds the pathfinder's tables](packets/P-NET-POLL-ALLOC-1.md): 27 KB to under 1 KB on that poll standing, 667 KB to under 1 KB walking | client input (found by UI rework) | Done (4d73913d2, integration 87; the Web build's bursts are not explained by it) |
| P-NET-COLLECTIONS-ROWS-1 | A State frame allocates about 240 B per standing wall in the decode and `Collections.Apply` whether or not anything changed; the two rise-and-fall poll tests carry a 4,096 B ceiling until it is gone | client input | Coarse (after the UI lane's wave in flight: it works in the consumers) |
| P-SRV-SUMMARY-RESEND-1 | The server re-sends a seat's build summary every tick while a Fire roam charge ramps (seen by the UI lane: the HUD's handlers allocate about 6 KB a tick there); measure the bytes on the wire before deciding | backend efficiency | Coarse (candidate) |
| P-UNITY-TEST-ORDER-1 | `TrainingConsoleIntegrationEditModeTests` can fail when it runs after a class that uses `AllocationMeter` (every gate run so far is green) | coordinator (found by UI rework) | Coarse (arrives with UI wave 4) |

## Requirement coverage ([../REQUIREMENTS.md](../REQUIREMENTS.md))

| Requirement | Items |
|---|---|
| R-AUTH (Rust authority) | every section 1 item; P-NET-1 (prediction limits) |
| R-WEB (Unity Web, highest sustainable frame rate, budgets) | P-UNITY-1, P-UNITY-PERF-1, P-UI-* |
| R-AWS (hosting, regions, scaling, TLS, 200/1,600 assumption) | P-HOST-1..6, P-UI-2, P-LOAD-1..3 |
| R-GAME (continuity) | sections 1-4, P-PARITY-2, P-CAPTURE-1 |
| R-OPT (measured optimization) | P-LOAD-3, P-HEAD-1, cross-cutting rule above |
| R-VIS (creative Unity visuals with compatible open-source/original assets) | P-UI-7, P-UI-8, P-UI-9, P-MAP-4 |
| R-OSS | P-OSS-1..4, P-CI-1/2 |
| R-ML (architecture only) | P-BOTS-1, P-ML-1..4 |
| R-PERSIST | P-PERSIST-2..5, P-MIG-1 |
| R-PROC | README rules; packets never claim parity beyond what is compared |

## Owner answers and remaining questions

Owner confirmed 2026-11-05: MIT for project-authored code; Apple M5 Pro is the initial performance reference. The subsequent performance instruction supersedes the old 60 FPS goal: pursue the highest sustainable rate with intended quality intact and report browser/display limits separately. AWS staging is limited to CAD 20 total in the confirmed sandbox, using rougehalla.com. Production cutover remains a later approval. Other decisions remain as recorded below.

Each packet's "Risk" and "Known traps" name the question that blocks it. The author's consolidated list is in the hand-off
report of this backlog (license, map re-pin if hashes cannot match, hosting spend authorisation, Unity licence/hardware
naming, `packages/` retirement, bot perception window, and the doc conflicts noted there).


## Historical Stage 1 owner questions (current answers above take precedence)
1. License: none is declared (no LICENSE file; every package is `private`).
2. Whether a re-pin is acceptable if the Rust map generator cannot reproduce the legacy pinned hashes (P-MAP-1).
3. Spending authorization and a sandbox AWS account for the staging experiment; the 200 matches / 1,600 players scenario stays an assumption.
4. The named hardware for the 60 FPS target; the exact Unity 6 LTS patch and license; who approves download, memory and frame-time budgets.
5. Bot perception: keep the legacy screen-window view or adopt the observation's 900 u sight circle (P-BOTS-1 assumes the observation).
6. Where the profile REST API lives: inside `rh-server` or a separate service (P-PERSIST-2).
7. When to retire or freeze `packages/` after sign-off; the rollout and rollback policy (P-MIG-*).
8. How tightly to bound the rewind time `t` by measured RTT (P-NET-1).
9. The delta-compression threshold (P-NET-1 proposes: only if typical load exceeds the legacy 20 KB/s gate or a lower owner budget).
10. Fire roam scaling: AP (docs/FIRE_ROAM.md) or bonus Offense (legacy CLAUDE): check `packages/shared/src/fireRoam.ts`; code wins unless the owner rules otherwise.
11. `ca-west-1` and container-fleet home-Region support: unverified until the staging run.
12. Legacy callsigns are case-sensitive; the new store is case-insensitive (import reports case collisions as conflicts): choose how to resolve collisions before cutover (P-MIG-*).
13. Latency ceilings and the party rule (docs/hosting/LATENCY_PROBES.md).
14. Tie outcomes reveal bits of the secret action order (inherited from legacy; CONTRACTS C-RNG): accept it, or break ties with a separate secret stream (a deliberate legacy behaviour change, needs new fixtures).
15. Protocol v5 for unchanged snapshots (P-NET-7; v4 shipped as the lock-in bump): byte/packet savings against a protocol bump and new client behaviour.
16. Unity efficiency (P-UNITY-PERF-1) is deferred to the later Codex stage (the owner has already decided this, so it is recorded here, not open); its Unity-side numbers need an Editor profile before any budget is set.
