# P-FIRE-LEAP-1: an armed Fire player's melee attack is a leap that smashes at landing (live world only)

- **Serves:** not in the plan: owner request 2026-12-23 (chat): "Please give her a custom charged attack where she jumps in
  and smashes the target. Although this might need to be tuned if she does the attack from standing or sideways."
- **Implementer tier:** implementer-opus (tick state, movement, save and hash)
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/world-merge-1223n` @ 51bc62e9a (named by the coordinator)
- **D-rules touched:** D1 loose proof; an intentional difference from legacy. D2 the balance lab, run by the coordinator
  after the merge (section 8). D5/D6/D9: no wire change, no game rule in the client.

## 1. ID and outcome

A Fire player whose roaming burst is armed and who starts an attack with fists, sword, shield or axe no longer hits in the
press's own step. She flies `FIRE_LEAP_FLIGHT_MS` towards her aim and lands with **one ordinary swing** of that weapon. If
it lands, it uses the armed burst as today. No new damage, no new button. Bow and wand (the staff) stay as they are.

| Number (`systems/fire_leap.rs`) | Default | Meaning |
|---|---|---|
| `FIRE_LEAP_FLIGHT_MS` | 400 | press to smash; the owner settles it (250 to 500) after a film. The tests hold for that range |
| `FIRE_LEAP_WAY_MIN` | 1.5 tiles | way of a standing, sideways or backward leap |
| `FIRE_LEAP_WAY_MAX` | 3.2 tiles | cap: a full sprint (8 tiles a second) for the flight of 400 ms, so that the leap never brakes her (coordinator, 2026-12-23; 2.5 before) |
| `FIRE_LEAP_STOP` | 0.8 tile | gap between her centre and the centre of a foe in the way |

Way = `clamp(speed along the aim at the press x flight time, WAY_MIN, WAY_MAX)`.

## 2. Dependencies

None.

## Relevant legacy paths

- `packages/server/src/sim/fireRoam.ts`, `packages/shared/src/fireRoam.ts`: the ramp, the armed flag and the burst
  (50 + 0.4 x bonus Offense), ported in `crates/rh-sim/src/systems/fire_roam.rs`. **Unchanged.**
- `packages/server/src/sim/weapons.ts` (`startAttack`, `land`, `releaseTrigger`, `stagger`), ported in
  `crates/rh-sim/src/systems/weapons.rs`: a player's melee has wind-up 0 (`content.rs`, `player_timings`), so it starts and
  lands in one step. Mobs already wind their swings up, so a pending `Swing` with `lands_at > started_at`, its cancel
  paths and its checkpoint form exist.
- Legacy has no leap. `docs/OWNER_DECISIONS.md` has no row on it, nor on the burst.

## 4. New paths

- `crates/rh-sim/src/systems/fire_leap.rs` (stub committed): numbers, `Leap`, `enabled`.

## 5. Exclusive write scope

- `crates/rh-sim/src/systems/fire_leap.rs`, `weapons.rs`, `movement.rs` (all under `systems/`)
- `crates/rh-sim/src/checkpoint.rs` (the pending-action rule), `systems/mob_checkpoint.rs` (a mob never leaps)
- `crates/rh-sim/src/state.rs`, `hash.rs`: only if the stub's `PendingAction.leap` needs a correction
- comments only: `systems/fire_roam.rs` (`hit_landed`: a melee attack no longer always lands in its own phase), `terrain.rs` (`path_generation_limit`: one re-plan per leap step)
- `docs/evidence/` is not needed; no other file.

## 6. Contracts and references

C-TICK (no row added or moved), C-RNG (no draw), C-INPUT, C-OBS, ADR 0007, `crates/rh-sim/AGENTS.md`.

### Decisions

| Question | Decision | Reason |
|---|---|---|
| Which worlds | `CombatPace::Raid`, i.e. `SimConfig::live_content()`; not the default world | the capture `fire_roam_charge_burst.json` pins the instant armed sword hit and must stay green; reusing the live pace needs no new config field in some thirty literals |
| Numbers in the content hash | not folded yet (listed in `tests/content.rs`) | the owner is still choosing; fold them once he has |
| Speed at the press | the walk of the last completed step (`movement::tick_velocity`), along the aim | it is the server's own speed including charge, slows and ice; the multiplier of the current step is only read after the weapons phase |
| Landing point | fixed at the press; even speed, reached in the last step before the smash | one number to save, and the smash is tested from where she stands |
| Steps | the flight moves her in the walk phase; she lands in the weapons phase, the smash joins that step's melee queue | the existing order, nothing moved |
| Walls, holes, water, lava, fences, barriers | whatever stops a walk (`MASK_MOVE` on the current body map) stops the leap, tested again on every step | a Frost Wall may rise in the way after the press. Walkable burning, icy or boggy ground does not stop her |
| Foes | the first hostile standing fighter in her lane (closer to the line than the stop gap, ahead of her) at the press **that she can see** (the sim's own rule for gameplay sight, `vision::gameplay_actor_visible`, or what targeting uses) | no pass through a body; a foe that moves later can be overlapped, as when walking. An unseen foe never shortens the leap: a short leap would tell her, and everybody who sees the landing area, that somebody hidden stands there (C-OBS; coordinator, 2026-12-24) |
| Already within the gap | leaps on the spot, full flight time | same warning for the foe at every distance |
| Walking input | ignored in the air; the last order is kept and re-planned from where she is, so she runs on | legacy paths are walked without a collision test, so a path planned elsewhere would cut a wall |
| Aim, facing | the press's aim; later presses turn neither the leap nor her | the foe can read it |
| Taunt (Warhorn) | ends the leap at once, with `AttackCancelled`; burst stays armed | it cancels every pending attack of its victims (corrected by P-FIRE-LEAP-1-fix; "after the landing" before) |
| Slow in flight | no effect | same |
| Root | in flight: takes the rest of the way, the smash still comes on time; at the press: no way | a root stops walking and never the weapon |
| Stagger, stun, death, weapon change, own cast | break it off through the existing cancels; burst stays armed | fair. Stagger immunity protects her as it protects any pending swing |
| Hook, shove, cannon, any displacement | break it off in the next weapons phase, with `AttackCancelled` | `displace_seq` differs from the leap's; watchers must learn that no blow comes |
| Stasis | ends the leap at once, with `AttackCancelled` | it cancels its caster's pending attack when cast (corrected by P-FIRE-LEAP-1-fix) |
| After a break | she stays where it caught her; the cooldown is not given back | as a cancelled mob swing today |
| Buffering | unchanged (150 ms, or the held trigger) | |
| Cooldown | from the press, as today, but the next attack is ready at the earliest one step after the smash | the burst is spent late in the smash's step; a blow started in that step would read "armed" and leap again |
| Attack speed, wind-up bonuses | shorten the cooldown, never the flight | a body falls at one speed |
| Reach bonus (Plant Your Feet), damage packet | decided at the press, as for a bow's draw | `range_mult` and `packet` already travel with the action |
| Critical | rolled on contact, as today | same draws in the same order, later |
| Burst damage | bonus Offense when the smash lands, as today | `hit_landed` is untouched |
| Lag compensation | one step only at landing | her press's lag would put her own origin back into the air |
| Others see | `Windup` with the flight time at the press, positions, then `Swing`; or `AttackCancelled` / `Stagger` | exists on the wire |
| Bots | nothing new to know; their presses and walk orders behave as a human's | |

### State, save, hash

`PendingAction.leap: Option<Leap { to, displace_seq }>`, written only while she flies, so every other checkpoint and state
hash keeps its value and `CHECKPOINT_FORMAT` stays. `checkpoint.rs` must refuse a leap that is not an armed Fire player's
`Swing` (a mob's action never holds one), whose world does not play leaps, or whose landing is not finite or lies more than `FIRE_LEAP_WAY_MAX` from her.

## 7. Behaviour to preserve

- Other factions, unarmed Fire, bow and wand, and every world without `CombatPace::Raid`: same positions, clocks and blows
  (`guard_nobody_else_leaps_and_nothing_else_moves`, pinned before any leap code).
- No allocation per step (re-planning uses the pathfinder's own buffers), no RNG draw, no wire change.

Existing tests that pin what this packet touches; none has to change:

| Test | Asserts |
|---|---|
| `crates/rh-parity/tests/fire_roam.rs`, `parity/fixtures/fire_roam_charge_burst.json` | the armed sword hit lands in the press's tick and its burst one tick later. **Conflict with the leap, avoided by the world gate** |
| the same, `fire_roam_ranged_arm.json` | the armed bow shot |
| `crates/rh-server/tests/percept_witness.rs` | a fists press emits `Windup` |
| `crates/rh-headless/tests/tick_ms_digest_guard.rs` | the default world's state hash and outcome |
| `crates/rh-sim/tests/hash_coverage.rs` | every written field of a pending action moves the hash |
| `crates/rh-headless/src/pvp_bench.rs` (`camp_bench --pvp --check`, feature `elite-bench`) | live pace; "charged Fire attack must deal its burst damage". Not a gate test; the coordinator runs it |

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-FIRE-LEAP-1` passes, apart from the two tests of `world_natural_borders.rs`
  that are red on the base.
- **Balance, by the coordinator:** the lab on the base and on the implementation, same seeds, one job:
  `cargo run --release -p rh-headless --bin balance_lab -- --human-seats --seeds 1..41 --jobs 1 --seat 0=raid ... --seat 7=raid`.
  Compare, Fire against the mean of the other four: `seats[].camps_normal` per living minute, `deaths`, `elite_kills`, and
  `world.normal_clear_secs_by_minute`. Expected: Fire no faster than before. Look again if her camps per living minute rise
  by more than 5%, or fall by more than 10%, against the others' own change.
- The camp bench is **not** a measure of this packet: it plays the default pace, where nobody leaps.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/systems/fire_leap_tests.rs`
- `crates/rh-headless/tests/fire_leap_bots.rs` (a second file, because `rh-sim` cannot depend on the bots)

## 9. Validation commands

- `cargo test -p rh-sim --lib fire_leap`
- `cargo test -p rh-headless --test fire_leap_bots`
- `cargo test -p rh-parity --test fire_roam`
- `cargo test -p rh-sim --test hash_coverage --test no_alloc --test content`

## 10. Risk and suggested model tier

Opus: movement, weapon clock, checkpoint and hash together. A path left stale by a cancel deep in the ledger, or a second
leap on one burst, would not show in a normal match.

## 11. Known traps

- The oracle author ran a throwaway implementation against the tests (not committed): all 17 `fire_leap` tests pass with the
  flight at 250, 280, 300, 333, 400 and 500 ms, and the bots' 24 matches gave 22 leaps, 22 smashes, 14 hits. The same tree
  kept `rh-parity --test fire_roam`, `hash_coverage`, `no_alloc` and `tick_ms_digest_guard` green.

- The `Windup` event and the bush exposure read `lands_at` in the start step: the flight time must be in the timings before
  `start_attack`, not patched in afterwards.
- `weapon_stopped` returns before a landing: look for the break-off before it.
- The cancels do not know the leap. Re-planning her path after every flight step keeps it valid whichever cancel ends it.
- Clear `motion.slip` in flight, as `displace` does.

## Findings for the owner

1. **The cap follows a full sprint** (settled by the coordinator, 2026-12-23): fully charged she runs 255 units (8 tiles) a
   second, 3.2 tiles in 400 ms. A cap of 2.5 would have braked her in the very case the leap is made for.
2. **The leap is a real loss in a melee.** The armed blow comes 400 ms later and can be dodged, staggered or stunned.

**Proposed DEVIATIONS row** (owner signs; next free number at the merge):
`| DEV-<n> | combat | An armed Fire melee attack lands in the tick of the press (packages/server/src/sim/weapons.ts). | In the
live world it flies 400 ms and 1.5 to 3.2 tiles towards the aim, then lands as one ordinary swing with the armed burst. |
Owner request 2026-12-23 | P-FIRE-LEAP-1 tests; parity fixtures keep the instant hit. | Make fire_leap::enabled return
false. | Proposed |`

## Notes from previous attempts
