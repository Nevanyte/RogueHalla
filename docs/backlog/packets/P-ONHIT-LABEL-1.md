# P-ONHIT-LABEL-1 — Avoid constructing unused NPC hit labels

- **Serves** the warm-step allocation invariant in `crates/rh-sim/AGENTS.md` and R-OPT-1/2. Separate local follow-up
  authorized 2026-12-20 at 16:56 UTC after the fifth paired review. No integration or release requested.
- **Base** `fb5ff005c44b397818abc341e3e28e4a5c9698b0`, crates `88d9283a31b30dd717827f27849f0c87c4be3b1b`.
- **D-rules** D1 unchanged outcomes and captures, D2 inapplicable, D5/D10 no new design, D6/D9 unchanged.
- **Implementer and review** World in isolation, separate simulation review before integration.

## 1. ID and outcome

P-ONHIT-LABEL-1 removes a temporary allocation on an ordinary NPC hit that cannot supply an on-hit status.
Preserve every observable effect. The six additional DHAT checks on both the merged #105 unit binary and the
paired one stopped at their first nonzero step. In order, full PvE, Frost, Sentenced group, twelve sources,
Mark tax and Sentenced NPC reported 64/2, 64/2, 32/1, 48/2, 72/3 and 32/1 bytes/blocks. Plague passed.
The paired stacks reach `cards/on_hit.rs:177,248` and `state.rs:1132`. These are allocation measurements,
with no implication for rendering speed. Record comparable before and after costs and any later failure.

## 2. Dependencies

The paired build includes P-MECHANICS-SALVAGE-1 and the later block packet. Use existing training, status,
checkpoint and counting APIs. Preserve the signed server, clients, original seven probes and their evidence.

## 3. Relevant legacy paths

- `packages/server/src/sim/cardHooks.ts:116–125,186–210` applies victim reactions first and routes weapon hits,
  Eye for an Eye returns and Best Offense blocks to the on-hit routine.
- `packages/server/src/sim/onHit.ts:35–72` uses the attacker's own ID and current name for Shred and player rows.
  A nonplayer has no card rows. `packages/shared/src/weapons.ts:117–118` gives the axe its Shred special.
- `packages/server/src/sim/status.ts:53–95` queues status application during collection and retains a source
  snapshot. `training.ts:269–296`, `mobLife.ts:69–70` and `mobs.ts:35–39,143–145` in the same sim directory
  establish practice/regional names and both dummy names. See also `quests.ts:123–124` and `plagueZombies.ts:61`.

## 4. New paths

This brief and `crates/rh-sim/tests/on_hit_label_no_alloc.rs`. Commit facts first, then freeze the failing test
on `packet/P-ONHIT-LABEL-1`. It uses the existing per-thread allocator and genuine submitted commands.

## 5. Exclusive write scope

Only this packet, the new integration oracle above and `run_on_hit` in `crates/rh-sim/src/cards/on_hit.rs`.
The implementation commit changes only the function. No changes to existing tests, thresholds, shared records,
dependencies, protocol, client, content, fixtures or game rules.

## 6. Contracts and references

C-TICK, C-INPUT, C-NUM, C-RNG, C-OBS, C-PARITY and ADR 0007. `state.rs:1117–1157,1304–1306` separates
actor names from the active player store. `systems/ledger.rs:981–1041,1206–1217` emits hits and handles
death attribution independently. `systems/status/operations.rs:25–95` pays or queues the owned source.
`status_runtime/mutation.rs:41–78` inserts and refreshes it. No new state, version, balance or deviation.

## 7. Behaviour to preserve

On actual hits, retain all hook dispatch, victim reactions, standing checks, application count, numeric order
and streak reads. Skip name construction only for a nonplayer with no enabled Axe special. Preserve the
original missing-label return, Shred before player rows, and the second player lookup after Shred.
Keep the same source ID, display or catalog name, absent owner, tag, stacking and expiry for all affected
actors. Never substitute a companion's owner. Keep draw order, events, statuses, saves, restores, hashes
and replay continuation. No cache or global change to `actor_label`.

## 8. Acceptance checks

- New oracle first fails on positive allocations during genuine, positive Executioner sword hits, then passes
  with zero allocations. A real Axe attacker must retain its exact Shred source, tag and refresh with specials
  enabled. With specials off it must still hit without Shred.
- Existing `systems/sentenced/npc_tests.rs:592–656` measures live NPC steps after birth, restore and reset.
  Run every one of the seven named DHAT probes alone to completion, including the prior Plague control.
  Record the exact first remaining failure if any. No assertion or ignored-test policy changes.
- `cards/on_hit.rs` tests victim triggers and player effects, `on_hit_salvage_tests.rs` and
  `on_hit_salvage2_tests.rs` pin returned and blocked hits. `tests/items_melee.rs` checks Shred, source
  stacking, cap and disabled specials. `systems/mob_checkpoint/bleed_tests.rs` checks the bleed name across
  restore and source departure. Verify stable event and save/hash continuation with the same inputs.
- Record revision, features, host, duration, allocation totals, scope and limitations in the isolated handoff.
  Existing no-allocation, hash, content, schedule and parity checks remain required for broader acceptance.

## 9. Validation commands

Use a private target with incremental compilation off, two jobs at most and a fresh private temporary directory
per invocation. Run the new target before and after. Run only the focused tests under current authorization.

```sh
cargo test --locked --offline -p rh-sim --features trusted-status-probes --test on_hit_label_no_alloc
cargo test --locked --offline -p rh-sim --features trusted-status-probes --test items_melee
cargo test --locked --offline -p rh-sim --features trusted-status-probes --lib cards::on_hit
cargo test --locked --offline -p rh-sim --features trusted-status-probes --lib --no-run
```

Run the resulting unit executable once per exact original probe name with `--exact --ignored --test-threads=1`.
Use distinct working and profile directories. Quick, full, release or combined gates await a separate slot.
When cleared, use `scripts/gate.sh --quick --oracle packet/P-ONHIT-LABEL-1` and the corresponding full gate
with an explicit packet base and the coordinator's combined coverage.

## 10. Risk and suggested model tier

Simulation review tier. A too-early return would suppress hitTaken or NPC Shred. A late lookup could lose
the source snapshot. Preserve the reference rules and the allocation counter across both revisions.

## 11. Known traps

A positive Hit event does not itself consume a display name. Quiet statuses still do. A player can have card
effects with no weapon, and an NPC can carry an axe. Do not shortcut the hit hook or skip all nonplayers.
A genuine Axe status can require a name allocation. The broader ignored `no_alloc_training` fight exercises
additional allocation sites and is outside this narrow claim. A passing ordinary gate skips the opt-in probes.
