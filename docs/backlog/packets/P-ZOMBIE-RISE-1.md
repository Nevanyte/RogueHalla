# P-ZOMBIE-RISE-1: the Plague companion rises at the body, takes his time, and strikes with a visible wind-up (live world only)

- **Serves:** not in the plan: owner request 2026-12-23 (chat): he wants the companion to be a tall, tanky zombie with "its
  own little animation where rats run and pile and flies and moths fly around a dead body then fade away leaving a tanky
  looking zombie"; and, the same night, "keep warm ups for all elites proportional to size/volume".
- **Implementer tier:** implementer-opus (tick state, save and hash)
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/world-merge-1223n` @ 51bc62e9a. Independent of P-FIRE-LEAP-1; both add one exception to
  `hash.rs` `skip_field` and rows to the list in `tests/content.rs` (keep both sides in the merge).
- **D-rules touched:** D1 loose proof; an intentional difference from legacy. D2 the balance lab (section 8). D5/D6/D9 none.

## 1. ID and outcome

When a Plague player consumes a body and has no living companion, he appears **at the body** instead of beside the owner.
For `PLAGUE_RISE_MS` (1,600) he is there for everybody who can see the place, but neither walks nor strikes nor can be
hurt or targeted. Then he stands with full health. After his death the next body raises him the same way, there. A body
consumed while he lives or rises makes him stronger where he is, as today. His blow winds up `PLAGUE_RAID_WINDUP_MS` (500;
today 200) at the same damage and the same one blow a second.

| Number (`systems/plague_zombies.rs`) | Default | Tests hold for |
|---|---|---|
| `PLAGUE_RISE_MS` | 1600 | 1000 to 2000 |
| `PLAGUE_RAID_WINDUP_MS` | 500, until the artist's volume is measured (0.80 s x size) | 450 to 550 |

## 2. Dependencies

None.

## 3. Relevant legacy paths

- `packages/server/src/sim/plagueZombies.ts`, `plagueCorpses.ts`, `packages/shared/src/plagueCorpses.ts`, ported in
  `crates/rh-sim/src/systems/plague_zombies.rs` (`raise_or_grow`, `beside_owner`, `update`, `attack_profile`) and
  `plague_corpses.rs` (`consume`). Legacy raises him at once, 16 to 32 units beside the owner.
- **No birth phase exists to reuse.** Regional mobs respawn whole in one step (`systems/mob_life.rs` `respawn`); the
  `MOB_REPATH_PHASE_*` constants only spread their path searches. The nearest thing is a mob that is `Dead` and still
  present: nothing walks, strikes, heals, hurts or targets it, and it is sent to whoever sees the place.
- `docs/OWNER_DECISIONS.md` has no row on the companion.

## 4. New paths

None beside the oracle file.

## 5. Exclusive write scope

- `crates/rh-sim/src/systems/plague_zombies.rs`, `plague_corpses.rs` (the body's place handed on; not its tests)
- `crates/rh-sim/src/systems/mob_checkpoint.rs` (the zombie branch)
- `crates/rh-sim/src/mob_runtime.rs`, `hash.rs`: only if the stub's `ZombieRt.rising_until` needs a correction

## 6. Contracts and references

C-TICK (no row added or moved), C-RNG (no draw), C-OBS, ADR 0007, `crates/rh-sim/AGENTS.md`.

### Decisions

| Question | Decision | Reason |
|---|---|---|
| Which worlds | `CombatPace::Raid` (the live world) | the three `corpse_*` captures pin the instant raising and must stay green |
| What "rising" is | `status = Dead` with `ZombieRt.rising_until` set and full health; `Alive` at the end of the first step whose time has reached it | every system already leaves a dead mob alone, so no new check in walking, weapons, targeting, fields or damage |
| Place | the body's own place if a fighter fits there (`circle_clear` with the player radius, `MASK_MOVE`); else the nearest free place within 32 units that the owner can reach in a straight line; else beside the owner as today | the clearances of `beside_owner` |
| Facing | the owner's | as at a revival today |
| Another body while he rises | grows him; clock and place stay | one rising |
| Another body while he lives | as today: stronger, healed by what he gains, no pause | he must not become helpless in a fight |
| Owner walks away, teleports or is moved | he finishes rising at the body, then follows, or is set beside the owner by the existing displacement rule | the animation has one place |
| Owner dies, leaves, changes faction, run ends | he is gone at once | as today |
| Statuses, damage under way | a revival starts clean, as today; damage due while he rises is lost | as for any dead mob |
| Wind-up and rate | 500 ms, interval 1,000 ms, damage per blow unchanged | the interval is at least 1.75 x the wind-up, so the damage per second stays |
| Aim | fixed when the blow starts | simpler than the law's two thirds and fairer: who steps out is not hit |
| Attack-speed effects | as today | |
| Bots | nothing to learn: they ignore companions (`ActorKind::Zombie`) and anything not alive | |

### What the client is told (no protocol change)

- **Moment and place of a rising, everybody who sees it:** an actor row of kind zombie with status Dead and **health above
  0** (a fallen one has 0). It starts when the row appears or its health jumps from 0, at the row's position, and ends when
  the status turns Alive. Somebody who comes into sight half-way sees the rest of it.
- **Further body, the owner:** the corpse row (sent to the owner alone) disappears at its place and the own body count goes
  up. Enough for the short animation.
- **Further body, everybody else: not told**, nor how many bodies he has eaten. If the others shall see the stream of the
  second animation or his three stages of growth, that needs one public number on the zombie's row (stage 1 to 3): a wire
  change of its own, `P-ZOMBIE-RISE-2`. Default: only the owner sees them.
- Today's client draws a Dead row as fallen: until the client packet lands he lies there for 1.6 s and then stands.

### State, save, hash

`ZombieRt.rising_until: Option<f64>`, written only while he rises, so every other checkpoint and hash stays and
`CHECKPOINT_FORMAT` stays. A restore refuses: a rising in a world that does not play it; a rising companion that is Alive
or without health; an end that is not finite, or later than now + `PLAGUE_RISE_MS`.

## 7. Behaviour to preserve

- Every world without `CombatPace::Raid`: raised at once beside the owner, wind-up 200 ms.
- His numbers (health, damage, regeneration, growth). **His strength is a separate question, measured, not changed here.**
- The corpse stays visible to the owner's faction rule as today (`item_view.rs`).

Existing tests that pin what this packet touches; none has to change:

| Test | Asserts |
|---|---|
| `parity/fixtures/corpse_*.json` | instant raising beside the owner, his position and state on every tick. **Conflict avoided by the world gate** |
| `plague_corpses.rs` `a_consumed_corpse_raises_one_owned_zombie...` | default world: 108.528 health with one body, instantly alive |
| `plague_corpses.rs` `stable_auto_order...`, `corpse_auto_warm_alloc` | order of consuming; no allocation |
| `systems/fighter_churn_tests.rs` | a companion raised in the middle of a tick |
| `crates/rh-sim/tests/hash_coverage.rs` | every written field moves the hash |

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-ZOMBIE-RISE-1` passes, apart from the two tests of `world_natural_borders.rs`
  that are red on the base.
- Balance, by the coordinator: `balance_lab` as in P-FIRE-LEAP-1, before and after; Plague's `deaths` and `camps_normal`.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/systems/plague_rise_tests.rs`

## 9. Validation commands

- `cargo test -p rh-sim --lib plague_`
- `cargo test -p rh-sim --test hash_coverage --test content`
- `cargo test -p rh-parity` (the `corpse_*` fixtures)

## 10. Risk and suggested model tier

Opus: a mob that is present, dead and healthy at once is a new combination; whoever reads `hp > 0` as alive is wrong.

## 11. Known traps

- `raise_or_grow` reads "not Alive" as "revive": a body consumed during the rising must not start it again.
- `update` moves him beside the owner when the owner's `displace_seq` differs: not while he rises.
- `sync_stats` runs on him every step; at the end of the rising he has full health of his size at that moment.
- `after_weapons`, `regen` and `teleported` already skip whoever is not Alive.

## Findings for the owner

1. The longer wind-up makes him miss walkers: at 500 ms a walking hero has gone 85 units, his fists reach 84. Against
   camps, which stand and fight, nothing changes. Default in force: 500 ms.

**Proposed DEVIATIONS row** (owner signs; next free number at the merge):
`| DEV-<n> | combat | A consumed body raises the Plague companion at once beside the owner; his blow winds up 200 ms
(packages/server/src/sim/plagueZombies.ts). | In the live world he rises at the body for 1.6 s, untouchable and idle, and
his blow winds up 500 ms at the same damage per second. | Owner request 2026-12-23. | P-ZOMBIE-RISE-1 tests; the corpse_*
fixtures keep the instant raising. | Make plague_zombies::rises return false. | Proposed |`

## Notes from previous attempts
