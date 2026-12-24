# P-FIRE-LEAP-3: a leap that a stun or a weapon change ends tells everybody who sees her

- **Serves:** not in the plan: follow-up of P-FIRE-LEAP-1 (owner request 2026-12-23), named by the coordinator 2026-12-24
- **Implementer tier:** implementer-opus (`rh-sim` tick)
- **Reviewer:** reviewer-opus
- **Integration base:** `cloud-task/SERVER-1224` @ 696e0c5e7
- **D-rules touched:** D1 loose proof · D2 none · D5 owner-directed · D6/D9 none

## 1. ID and outcome

A leap announces its blow a whole flight ahead (`Windup` with `ms` 400), and the clients of all who see her draw the threatened area.
When a stun ends the leap, or her weapon changes under it, they are now told at once (`Event::AttackCancelled`) that no blow
comes. Today they see the area for up to 440 ms with nothing behind it.

## 2. Dependencies

P-FIRE-LEAP-1 and its fix, both in the base.

## 3. Relevant paths

- Legacy has no leap. A legacy stun or swap cancels a pending attack without an event (`packages/server/src/sim/weapons.ts`, `cancelAction`);
  for ordinary attacks, wand and bow that stays.
- Already told: a displacement (`systems/weapons.rs`, `step_weapon`), Warhorn and Stasis (`effects::stop_attacking`), her own cast
  (`systems/abilities/mod.rs`), a stagger (`Event::Stagger`), her death.
- Not told: a stun (`systems/status/mod.rs`, `on_applied`); a change of the weapon in her hand (`systems/items.rs`, `weapon_changed`), which has no
  event list. Its callers: swap, pickup, the trader (two), a weapon won from a creature, the cannon, the Swap Stick (both seats, there and back).

## 4. New paths

None.

## 5. Exclusive write scope

- `crates/rh-sim/src/systems/{weapons,items,cannons,mob_life}.rs`, `systems/status/mod.rs`
- `crates/rh-sim/src/traders/runtime.rs`, `crates/rh-sim/src/quests/board/rewards/effects.rs`, `crates/rh-sim/src/lifecycle.rs`: the event list handed on

## 6. Contracts and references

C-TICK (no row added or moved), C-RNG (no draw), C-OBS (the event goes to whoever sees her, as today). No new state, save, hash
or wire format: `Fx 10` (`Cancel`) exists.

## 7. Behaviour to preserve

- What ends, when, and what it costs: the burst stays armed, the cooldown is not given back.
- An ordinary attack, a wand's cast and a bow's draw end as silently as today, in every world.
- One end, one event: a cannon both displaces her and lays her weapon down.

## 8. Acceptance checks

- The tests below; the whole `rh-sim`, `rh-protocol`, `rh-policy` and `rh-server` suites; the determinism sweep.

## Oracle files (read-only for implementers)

- `crates/rh-sim/src/systems/fire_leap_tests.rs`: a stun, a swap between two swords, the cannon; a guard for the wand and the bow
- `crates/rh-sim/src/quests/board/rewards/effects/tests.rs`: the Swap Stick, through the call that has no tick context

## 9. Validation commands

- `cargo test -p rh-sim --lib fire_leap`; `cargo test -p rh-sim --lib rewards::effects`

## 10. Risk and suggested model tier

Small. An event too many would be read by the client as the end of a blow that still comes.

## 11. Known traps

- `cancel_action` has no event list on purpose: creatures, the dead and the ordinary cancels use it. The leap is asked for before it is called.
- A cannon displaces first and changes the weapon after: by the weapons phase the leap is gone, so `step_weapon` says nothing more.
