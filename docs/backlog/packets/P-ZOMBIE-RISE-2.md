# P-ZOMBIE-RISE-2: the companion's row tells his growth and since when he rises (protocol 25)

- **Serves:** not in the plan: owner request 2026-12-23 (the Plague companion with his own rising and growth); small wire packet decided
  by the coordinator 2026-12-24
- **Implementer tier:** implementer-opus (wire, three decoders) · **Reviewer:** reviewer-opus
- **Integration base:** the merge of P-ZOMBIE-RISE-1 (branch `packet/P-ZOMBIE-RISE-2-v2`, stacked on `packet/P-ZOMBIE-RISE-1-v2`)
- **D-rules touched:** D1 n/a (no legacy behaviour) · D2 n/a · D5 owner-directed · D6/D9 none
- **Lands with:** the client packet that draws him (`P-ZOMBIE-LOOK-1`). A build with only one of the two refuses the other's protocol.

## 1. ID and outcome

Everybody who sees a Plague companion learns from his row, in the live world:

| Fact | Range | For |
|---|---|---|
| stage of growth | 1 to 3; second from 3 bodies, third from 6 (`PLAGUE_STAGE_BODIES`) | moss, mushrooms, size, height of the name plate |
| a further body joined him | a counter modulo 4 that goes on by one with each body | the short growing clip |
| the tick he was called in, while he rises | the low byte of the server tick | who comes into sight half-way sees the scene from there |

No outcome changes. **His health stays 8% of his owner's**: the owner does one balance update later (2026-12-24).

## 2. Dependencies

P-ZOMBIE-RISE-1.

## 3. Relevant paths

Legacy has none of this. The pattern is P-NET-DRAWAHEAD-1a (commit cf21211bc, the walk hint): the same files, one field further.

## 4. New paths

`protocol/fixtures/v25.json`, made by `cargo run -p rh-protocol --bin protocol-fixtures`.

## 5. Exclusive write scope

- `crates/rh-protocol/src/**` (field instead of the stub accessors, masks, both codecs, samples, version, the module text of `lib.rs`)
- `crates/rh-sim/src/observe.rs`, `crates/rh-sim/src/systems/plague_zombies.rs`
- `crates/rh-policy/src/delivery/projection.rs`, `crates/rh-policy/src/lib.rs` (`POLICY_CONTRACT_VERSION`)
- `client-unity/RoguehallaNet/**` and its Unity copy (`bash client-unity/sync-net.sh`), `client-unity/RoguehallaNet.Tests/**`
- (the C# type is declared by the stub; `WireActor.Companion` becomes a decoded field)
- (the Unity copy under `client-unity/UnityProject/Assets/RoguehallaNet/` is written by the script only; everything else in Unity is the client packet)
- `crates/rh-server/web/probe.html`, `tools/protocol-js/**`, `tools/unity-browser-reload-proof/**` (version stamps)
- the version pins named in section 8; `protocol/README.md`

## 6. Contracts and references

C-NET, C-OBS, ADR 0011 (masks are append-only; a new bit needs a version), `crates/rh-protocol/AGENTS.md`.

### Decisions

| Question | Decision | Reason |
|---|---|---|
| Version | 24 -> 25 | protocol 24 is on origin; a decoder refuses a mask bit it does not know |
| Layout | Full actor mask bit 16 and actor-delta bit 19, after the walk hint: `stage \\| bodies << 2 \\| rising << 4` (bits 5 to 7 zero), then `rise_tick` u8 | two bytes, only on a companion's row, only when they change |
| Absent | no companion facts; a delta that takes them away sends `0, 0` | as the walk hint |
| Beginning, not elapsed time | the client reckons `(tick - rise_tick) mod 256` | an elapsed time would change on every tick and be sent every time; 256 ticks are 6.4 s at 40 a second, a rising takes 1.8 s |
| Refused by every codec | on a kind other than 2; stage 0; bits 5 to 7; a tick without the rising bit | `BadValue("companion")` / `BadField("companion")`; the kind is checked on the rebuilt row, as for the quest giver |
| Counter modulo 4, not the number of bodies | the number stays the owner's own fact (`SelfView::corpse_stacks`) | C-OBS. A watcher learns the stage and that a body was eaten, both of which he sees on the figure |
| Which worlds | where he rises (`plague_zombies::rises`), the live one; elsewhere no facts | recorded observations of the default world stay as they are |
| A fallen companion | keeps stage and counter, no rise tick | he lies there as he was |
| New state | none: all three follow from the owner's bodies and `ZombieRt.rising_until` | no save, no state hash, no checkpoint format |
| Identities | `OBSERVATION_VERSION` 37 -> 38, `POLICY_CONTRACT_VERSION` 33 -> 34 (or the next free ones) | a new observation field moves both |

**Not needed on the wire** (his artist, 2026-12-24): healing, which shows as steps of `hp_pct`; the place of a further body.
A client that sees him for the first time takes over stage and counter without playing anything.

### For the client packet that stands on this one

- **C# names** (declared in the stub, always null until this packet is implemented): `WireCompanion { byte Stage; byte Bodies; byte? RiseTick; }` with
  `RisingFor(tick)`, `WireCompanion? Companion` on `WireActor` and on `InterpActor`, the row `Session` hands on.
- The implementer turns `Companion` into a public **field** on both structs: the client packet's test for a late viewer
  (`ZombieRiseOracleTests.WhoComesLaterSeesTheRest`) is skipped while it is a property without a setter. `SnapshotBuffer` copies it from the
  newer snapshot next to `DisplaceSeq`, and it goes into every row the client keeps for a creature.
- Scene time = `RisingFor(Snapshots.Newest.Tick)` x tick length: the newest snapshot's tick, never one worked out from milliseconds. "Dead with health above 0" stays true while he rises.
- His facing is fixed from the first tick of the rising to the last; he may turn from the tick in which he stands.
- **The body and his row.** The server takes the corpse away and raises him in one step and sends both in one push: first the State frame
  without the corpse (its owner alone had it), then the snapshot with his row. But the client applies a State at once and draws actors in the past
  (`SnapshotBuffer`), so the corpse would vanish a moment before he is drawn. Keep the fallen figure until his row is drawn. (Read in
  `room/step.rs`, not tried in a running client.)

## 7. Behaviour to preserve

Every other row keeps its bytes: the v24 frames of players and mobs are the same in v25 but for the version. No RNG draw, no allocation.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-ZOMBIE-RISE-2-v2 --regen-fixtures`, `dotnet test client-unity/RoguehallaNet.Tests`,
  `node tools/protocol-js/check-vectors.mjs`.
- Golden vectors to add: `snapshot_companion` (one rising, one of stage 3), a delta chain `companion_delta`; refused:
  `snapshot_companion_stage_0`, `_spare_bits`, `_tick_without_rising`, `_on_a_player`. The vectors that stand for "an unknown mask bit" move on
  to the next unused bit.

Existing tests that pin what changes. None is an oracle of this packet: the implementer raises the number and says so in the hand-off.

| Test | Pins |
|---|---|
| `rh-protocol` `tick_rate_wire`, `quest25_wire`, `wire19_readouts` (also the file name `v24.json`), `heal_prop_wire`, `marked_wire`, `src/tests.rs` (last mask bit) | protocol 24 |
| `rh-server` `protocol_18_stamp`, `ending_metadata`, `walk_hint_wire` | protocol 24 |
| `rh-protocol` `size.rs`, `delta.rs` | largest actor record, `AD_ALL` |
| `rh-sim` `observe/{hud_clock,panel,panel_tooltip,readouts_view}_tests.rs`, `reward_chests/trophy_observer_tests.rs`; `rh-policy` `hud_roam_terms.rs` | observation 37, contract 33 |
| C# `GarbageTests.cs` `WireActorIsAPackedValueType` | `WireActor` 40 bytes, `InterpActor` 48: a nullable field makes both larger: raise the two numbers to the measured sizes |
| `parity/abilities/hash-tape.json` | the observation version (`scripts/regolden-content.sh`) |
| `tools/unity-browser-reload-proof/protocol-23-stamp.test.mjs` and the stamps beside it | protocol |

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/systems/plague_row_tests.rs`: stage, counter, beginning of the rising, no other row, no other world
- `crates/rh-protocol/tests/companion_wire.rs`: version, Full and delta frames, size, refusals, golden vectors
- `docs/backlog/packets/P-ZOMBIE-RISE-2.prototype.patch`
- `crates/rh-server/tests/companion_row_wire.rs`: a real kill, body and rising through the publisher to a watcher and a late one

## 9. Validation commands

- `cargo test -p rh-sim --lib plague_row`; `cargo test -p rh-protocol`; `cargo test -p rh-server --test companion_row_wire`

## 10. Risk and suggested model tier

Opus: small, but three languages must agree, and a delta rebuilt on a wrong base would show only in play.

## 11. Known traps

- The delta reader does not know the kind of the row: the kind rule needs the rebuilt row (`server_msg.rs`, where the quest giver is checked).
- The stub's `with_companion` must be able to hold an impossible value, so that the encoder refuses it.
- `mob_view(w, mob, now)` is called by existing tests (`observe/tests.rs`, `observe/barrier_tests.rs`): keep its three arguments and add the facts at
  its production callers (`observe_into`, and `observe/public.rs` for the public snapshot).
- `rise_tick` is the tick of the step in which the body was consumed, not the first tick somebody saw him.

**Tried.** `P-ZOMBIE-RISE-2.prototype.patch` beside this file (it also applies on top of the four elites' prototypes) is a rough Rust version of P-ZOMBIE-RISE-1 and of this packet together (applies to
this branch; no C#, no JS, no vectors). With it the 13 tests of the rising, the 3 of the row, the delivery test and 4 of the 5 wire tests are green;
the fifth waits for `v25.json`. It shows the places; write the real thing cleanly.

## Notes from previous attempts
