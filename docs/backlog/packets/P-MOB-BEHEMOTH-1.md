# P-MOB-BEHEMOTH-1: the Pox Behemoth is a giant, and the rules follow his body

- **Serves:** not in the plan: owner direction 2026-12-23 (chat; "looks WAY better! Please, animate it"). The rules half of the new figure; the client half is the packet named in section 12 and lands with it.
- **Implementer tier:** implementer-opus
- **Reviewer:** reviewer-opus
- **Integration base:** `tmp/world-merge-1223o` @ 7a54013e6 (branch `packet/P-MOB-BEHEMOTH-1-v2`; first written on 1223k)
- **D-rules touched:** D1 loose proof (AGENTS.md, owner direction 2026-11-10) · D2 `camp_bench --elite` before and after · D5 owner-directed · D6/D9 none

## 1. ID and outcome

Under `HitboxMode::Archetypes` (the live setting) the Pox Behemoth has a body of three tiles, announces each blow for
1.10 s, strikes every 2.2 s with a blow about 5.7 times as heavy, reaches four tiles and walks slowly. Standing still
beside him costs the same health a second as today and his camp is as hard as today. Under `HitboxMode::LegacyCircle`
nothing changes, so every parity fixture stays valid.

## 2. Dependencies

**P-FIRE-LEAP-1 goes in first.** It and this packet's prototype meet in one place: `systems/weapons.rs`, `step_weapon`, just before
`let p = cx.w.core_mut(ix);`, where each adds one line (`let leap = ...`, `let own = crate::manner::of(cx.w, id);`). Keep both. Every other hunk
of the three prototypes (this one, P-ELITE-WINDUP-1, P-HITBOX-NEW-MODELS-1) applies to `agent/opus/P-FIRE-LEAP-1-b` @ 43ec38ddf as it is; they do not
touch `movement.rs`, `checkpoint.rs`, `hash.rs` or `state.rs`. Both also add rows to the list in `tests/content.rs`: keep both.

## 3. Relevant legacy paths

- `packages/shared/src/mobs.ts:157`: `poxBehemoth`, Plague, elite, role `brute`, weapon `axe`; `:109` brute: hp x1.4,
  damage x0.8, move x0.9.
- `packages/shared/src/weapons.ts:116` the axe (reach 112, half circle, boost 0.4, floor 0.35, dps 0.77); `:172`
  `attackInterval`; `:182` `damagePerHit` (a blow grows with its interval, so damage a second does not depend on it);
  `:237-241`, `:280-282` the mob axe warning, `min(0.25, 0.25 x interval)`.
- `packages/server/src/sim/melee.ts:64`: a swing tests every body against a disc of `PLAYER_RADIUS`.

Legacy has no timing, reach or body per creature. This packet is a deliberate difference (section 7, DEVIATIONS).

### Established facts (2026-12-23, base `bc7b4c710`)

Numbers of today, from the code: rate 1.85, axe boost 0.4: pause 1 / (1.85 x 1.4) = 0.386 s, warning a quarter of it =
0.097 s, reach 112 u, speed 170 x 0.9 = 153 u/s (4.8 tiles/s). He is melee only: he has no ranged or second attack. His
camp's other members are ordinary Plague creatures, all ranged (bow or wand).

About half of what he does to a hero is not the axe: every Plague champion works a disease beside its blows
(`systems/plague.rs:22-128`) on a target in reach, `PLAGUE_DPS` a second and more below half health. It does not depend
on the pause between blows.

Measured with `camp_bench --elite --kind poxBehemoth --fighter both --seeds 10` (release, seed1 map, camp 27, 3000
fights; 300 a line):

| Fighter, build | died | cleared | cut off | clear time | health lost | of full health |
|---|---|---|---|---|---|---|
| Duelist, 12 camps banked (the reference) | 36 | 256 | 8 | 28.1 s | 749 | 59% |
| Duelist, none banked | 170 | 130 | 0 | 41.6 s | 1063 | 102% |
| Duelist, 6 banked | 55 | 244 | 1 | 32.9 s | 894 | 77% |
| Duelist, 18 banked | 30 | 263 | 7 | 24.1 s | 614 | 47% |
| Brawler, 12 banked | 0 | 300 | 0 | 29.5 s | 684 | 54% |

Where a mob's own numbers are read today (all from `content::weapon`, the faction sheet or the role):

| What | Where |
|---|---|
| Warning and pause of a blow | `systems/weapons.rs:135` |
| Warning in the aim and in "is he in reach when it lands" | `systems/mob_ai.rs:285` into `combat_policy::decide` |
| Stopping distance and attack range | `combat_policy.rs:14` `spacing`, also `mob_ai.rs:434` (spacing band) |
| Size of a blow | `modifiers/mod.rs:693` `packet_with_sheet`, `content::damage_per_hit` |
| Reach of the swing | `systems/melee.rs:72` |
| Reach in which the disease works; trade window | `systems/signatures.rs:340`, `:356` |
| Pause of the disease after a stagger (as long as the warning) | `systems/plague.rs:163-190` |
| What Fire's backlash returns for each of his blows | `systems/fire.rs:88` |
| Walking speed | `systems/mobs.rs:236` `role_move` |

The walk hint is for players only (`systems/walk_hint.rs:58` asserts it), `systems/targeting.rs` serves players only and
`content/fold.rs:189` folds a formula with no creature in it: none of the three needs his numbers.

Feet, measured on 300 generated maps (seeds 1 to 305, five discarded; 300 camps of his, 600 elite spots of the Plague
region; tiles inside his leash that a disc of this radius can stand on and walk to, against 12 u):

| Radius | his spot is clear | ground kept, mean | worst map | can bring a 128 u blow to every spot of his camp |
|---|---|---|---|---|
| 12, 14, 16 | 300 of 300 | 100% | 100% | 300 |
| 20 | 300 of 300 | 86% | 66% | 300 |
| 24 to 47 | 300 of 300 | 83% | 63% | 300 |

So his camps lie on open ground (three clear tiles round every spot) and 38 to 40 u would fit them and every way three
tiles wide, at the price of a sixth of his ground (the tiles beside walls
and every way one or two tiles wide). It would also break three rules the code states: a foot box
inside the 12 u disc and smaller than a tile (`archetype.rs`, `the_table_keeps_its_invariants`; spawns, placement and AI
clearance count on it), and the mob spacing index, whose cell of 64 u must hold the widest pair of mobs
(`systems/mob_spacing.rs`, `the_cell_holds_the_widest_room_pair`; two rooms of 50 u are 100 u). **He keeps the shared
foot box.** Where his arms are seen in a wall is a later packet, if anyone sees it.

Who else knows him: no quest names him (`quests/catalog.rs:156` and `quests/board/catalog.rs:290` ask for any elite;
the board's three-times-health elite is a Gaoler). Elites have no own leash: 24 tiles or the camp's radius
(`mapdata/patience.rs:37`). Defence growth shares his row with the Avalanche Troll (`mob_runtime.rs:576`): unchanged.
Bots price him by a table of bench results (`rh-policy/src/bots/raid/values.rs:200`). Observations and the wire carry his
row id, the announced length of each warning and the archetype table of the Welcome: no format changes.

### The numbers, and what a prototype of them measured

`P-MOB-BEHEMOTH-1.prototype.patch` beside this file is a rough working version (applies to `bc7b4c710`). It makes the oracle
green. **The tables below were measured with a warning of 0.80 s**, the number until 2026-12-24; the owner then asked for blows that are really
wound up, and it became 1.10 s. Pause, blow and damage a second are the same, so expect the same camp; **measure the camp table first, again**
(section 8). The patch carries the new numbers. It shows the places; write the real thing cleanly.

| | today | giant | content row |
|---|---|---|---|
| Body: half width, half height, centre north, projectile height | 9, 21, 21, 21 u | 44, 54, 46, 46 u | archetype row 13, key `pox-behemoth` |
| Feet | 10 x 6 u | the same | shared `FOOT` |
| Warning | 0.097 s | 1.10 s | `POX_BEHEMOTH_WINDUP` 1.1 |
| Pause between blows | 0.386 s | 2.2 s | `POX_BEHEMOTH_INTERVAL` 2.2 |
| Shortest pause attack speed can bring | 0.35 s | 2.2 s: attack speed does not hurry him | `POX_BEHEMOTH_INTERVAL_FLOOR` 2.2 |
| Reach, half circle | 112 u | 128 u | `POX_BEHEMOTH_REACH` 128 |
| Speed | 153 u/s, 4.8 tiles/s | 90 u/s, 2.8 tiles/s | `POX_BEHEMOTH_MOVE_MULT` 0.53 |
| One blow on a bare Fire hero (950 health) | 6.1 | 34.5 (3.6% of his health) | follows from the pause |
| Axe damage a second on a hero who stands still | 15.67 | 15.69 | |
| Disease on the same hero in 12 s | 177 | 177 | |

The limit of 40% for one blow is far away: danger over time, not the limit, decides the blow. A heavier blow would mean a
harder camp or a weaker disease; neither is in this packet.

What a plain copy of the new numbers breaks, found with the prototype; each has a test:

1. **A runner would never be struck.** `combat_policy::decide` asks whether the target will be in reach when the blow
   lands. With a warning of 0.8 s that is 136 u, with 1.10 s 187 u further on for a hero who runs, so the giant never even raises his staff: no blow in
   12 s against a hero who circles him (31 today). His blow is therefore started, and aimed, at where the hero stands
   when it starts. In the prototype a hero circling at 90 to 120 u is then struck by every blow, one who circles close
   (60 u) gets behind him, and one who walks straight out in the warning goes free.
2. **A sword would switch him off.** A staggering hit cancels a blow being raised (once in 1.1 s) without giving the
   pause back, and stops the disease for the length of the warning. Harmless at 0.097 s, decisive at 1.10 s. A stagger
   does not touch him: no cancelled blow, no stopped disease, no stagger clock or `Stagger` event (his figure hardly
   jolts when hit). Stun, freeze and root work on him as before.
3. **Fire's backlash** pays the attacker's pause for each blow (`fire.rs:88`): it must read his own, or he costs Fire
   heroes a sixth of what they return today.

### The camp, before and after

`camp_bench --elite --kind poxBehemoth --fighter both --seeds 10`, 300 fights a line:

| Fighter, build | clear time, today / giant | health lost | died |
|---|---|---|---|
| Duelist, 12 banked (the reference) | 28.1 / 27.1 s (-4%) | 749 / 728 (-3%) | 36 / 20 |
| Duelist, 0 | 41.6 / 45.3 | 1063 / 1132 | 170 / 186 |
| Duelist, 6 | 32.9 / 32.1 | 894 / 905 | 55 / 30 |
| Duelist, 18 | 24.1 / 22.6 | 614 / 550 | 30 / 14 |
| Brawler, 12 banked | 29.5 / 28.0 | 684 / 664 | 0 / 0 |

Clear time and health lost hold. Deaths with a banked build fall, all of it on the wand (20 of 50 today, 0 of 50 then; the bow
goes from 16 to 20): he walks longer before he reaches a hero who shoots from 512 u. His `kind_death` row becomes about
0.62, 0.10, 0.07, 0.05 (today's row 0.533, 0.200, 0.144, 0.111, made with three seeds). If the owner wants the wand's
danger back, the lever is his speed or his camp, not the blow.

## 4. New paths

- `crates/rh-sim/src/manner.rs`: one table of rows, `Manner { ty, windup, interval, floor, reach, move_mult, steady }`, `reach` and
  `move_mult` optional (none: the weapon's and the role's). One row today. **The key is the catalog type**, read through
  the world (`w.mobs`), and only for a creature whose archetype is not the legacy circle: no new state, save or hash field.
  P-ELITE-WINDUP-1 (owner, 2026-12-23: a wind-up by size, the giant 1.10 s) adds the other nine elites as rows. Several
  of them share an archetype row, so the archetype cannot be the key. His numbers already obey that law: 1.10 s, and from
  blow to blow twice that, 2.2 s, whatever his attack speed. No creature is named in a system.

## 5. Exclusive write scope

- `crates/rh-sim/src/`: `manner.rs` (new), `lib.rs` (the `mod` line), `archetype.rs`, `constants.rs` (five rows at the
  end), `combat_policy.rs`, `systems/{weapons,mob_ai,melee,signatures,plague,fire,mobs,ledger}.rs`.
- `crates/rh-sim/tests/content.rs`: `GOLDEN_CONTENT_HASH` and NON_GAMEPLAY rows for the new id and table, nothing else.
- `crates/rh-policy/src/bots/raid/values.rs:200`: his row of `kind_death`, measured again (section 8).
- `tools/hitbox-measure/measure.mjs`: skip his key, which has no sprite sheet (its `--check` names every row without art).
- What `scripts/regolden-content.sh` rewrites: `parity/abilities/hash-tape.json`, `protocol/fixtures/archetypes_v1.json`,
  `tools/unity-browser-reload-proof/{check,normal-companion}.mjs`, `client-unity/UnityProject/Assets/Scripts/BakedContent.cs`.
- `docs/evidence/behemoth-giant-2026-12/` with the bench tables before and after.

## 6. Contracts and references

ADR 0024 (archetypes: append-only ids, row on the wire), C-PARITY, C-TICK, C-INPUT, C-DET, C-NUM, C-OBS; AGENTS.md
"Every ported mechanic comes with a loose proof". `docs/OWNER_DECISIONS.md` has no row on this creature.

**Content hash: changes** (archetype table and five registry rows). **Save, state hash layout, wire: no format changes**; do
not bump `CHECKPOINT_FORMAT`, `REPLAY_FORMAT`, `OBSERVATION_VERSION` or `PROTOCOL_VERSION`. A saved match of an older build is refused by
its content identity, as after every content change.

**Proposed DEVIATIONS row (unsigned; the coordinator gives the number):** balance: the legacy Pox Behemoth has the
shared 12 u disc and the axe's common timing (warning 0.097 s, pause 0.386 s, reach 112 u, 153 u/s;
`mobs.ts:109,157`, `weapons.ts:116,237`). Under `HitboxMode::Archetypes` he has a body box of 88 x 108 u, warns 1.10 s, strikes every
2.2 s for 5.7 times the damage, reaches 128 u, walks 90 u/s, starts his blow at where the target stands and is not
staggered. Damage a second on a target that stands still and the camp's bench results stay as they were. The legacy circle keeps the legacy
creature, so no parity filter is needed. Reversal: drop his manner row and map him to row 12.

## 7. Behaviour to preserve

- Under `LegacyCircle`: every fixture, `parity-report` and hash tape case bit for bit (only `contentHash` moves). He stands in
  `parity/fixtures/mob_camp.json` and `parity/arena/source.json`; neither is captured again.
- Under `Archetypes`: every other creature and hero bit for bit. No RNG draw is added, removed or moved. No allocation in a step.
- His health, armour, defence growth, damage factors, disease, camp, leash and reward.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-MOB-BEHEMOTH-1-v2 --base tmp/world-merge-1223o --regen-fixtures --allow-artefacts`, red only in the
  two known tests of `crates/rh-sim/tests/world_natural_borders.rs`.
- `scripts/regolden-content.sh --check` passes; the archetype golden differs from the base in `contentHash`, row 13 and his
  mapping only (digest `f1f69d8d546a0e09`, pinned in `frost_wall_content.rs`).
- `cargo run --release -p rh-headless --features elite-bench --bin camp_bench -- --elite --kind poxBehemoth --fighter both --seeds 10`:
  clear time and health lost of the Duelist with 12 camps banked within 15% of 28.1 s and 749.
- His `kind_death` row from the same command with the default three seeds and weapons, as the table was made (columns 0, 6, 12, 18); the bot suites stay green.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/pox_behemoth.rs`: body, rhythm at 50 and 25 ms, danger, reach and way out, the runner, pace, the
  sword, content rows and control creatures.
- `crates/rh-headless/tests/pox_behemoth_camp.rs`: the camp stays as hard (a fence: green before and after).
- `crates/rh-sim/tests/frost_wall_content.rs` (`oracle-amend:`, section below).
- `docs/backlog/packets/P-MOB-BEHEMOTH-1.md`, `docs/backlog/packets/P-MOB-BEHEMOTH-1.prototype.patch`.

### Existing tests that pin what changes

Found by running the suites of `rh-sim`, `rh-policy`, `rh-headless` and `rh-parity` on the prototype (all but the last map tests of
`rh-sim`). Nothing that pins behaviour went red: no parity, policy, digest or allocation test. Red were only:

| Test | Asserts | Who changes it |
|---|---|---|
| `frost_wall_content.rs` `the_carry_changes_only_the_content_hash_field...` | the archetype golden's digest without its hash, `7626003ed67bd3d7` | this packet, `oracle-amend:`, now `f1f69d8d546a0e09`; **for the owner** |
| `tests/content.rs` `hash_golden`; `src/barriers/{reach,readers}_tests.rs` hash guards; `frost_wall_content.rs` `every_pinned_copy...`; six tests of `regolden_content.rs`; `ability_hash_tape_matches_the_base`; `rh-parity` `pnet2_goldens` | the content hash and its copies, the archetype golden | green again after `scripts/regolden-content.sh` |
| `tests/content.rs` `every_const_in_the_source_tree...` | every const is a content row or explained | implementer: rows for the archetype id and the manner table |
| `src/archetype.rs` `legacy_mode_assigns_the_circle_to_everyone` | `ArchetypeId(13).get()` is `None` | implementer: 13 becomes 14 and nothing else in that test (it stands in a source file, so it cannot be an oracle file); **for the owner** |

Not run here: Unity (section 12, point 2) and `rh-server`.

## 9. Validation commands

- `cargo test -p rh-sim --test pox_behemoth`; `cargo test -p rh-headless --test pox_behemoth_camp -- --nocapture`
- `scripts/regolden-content.sh`, then `--check`; `node tools/hitbox-measure/measure.mjs --check` (needs the client art: full checkout).

## 10. Risk and suggested model tier

implementer-opus, reviewer-opus: combat inside `rh-sim`, about nine places that must agree, and a policy table in a second crate.

## 11. Known traps

- The blow is damage a second times the pause: every part of the packet is linear in the pause, so scaling `packet.raw` by own pause /
  shared pause in `weapons.rs` is enough and leaves `packet_with_sheet` and its test alone.
- Attack speed on him divides the pause, never below `POX_BEHEMOTH_INTERVAL_FLOOR` (his figure needs 1.10 s to raise the blow and time to
  get his weight back); the size of the blow uses the same floored pause. The warning never exceeds the pause. `scale_windup` still applies.
- The swing rewinds bodies by at least one step (`weapons.rs`, `land`): a hero on the edge is judged where he was a step ago.
- Keep the signatures of `combat_policy::{spacing, decide, Input}` and `content::mirror_timings`: existing test modules call
  them (`systems/walk_hint/{caller,helper}_tests.rs`, `systems/mob_spacing_tests.rs`). Add a second entry beside them.
- `returning`, stun and death during the warning end it through `cancel_action`; only the stagger path spares him.
- In reach for the disease is a separate reach (`signatures.rs:340`): forget it and he stands at 109 u of 128 with a disease
  of 112 + 12 that a step outwards ends.
- `mob_spacing` keeps 40 u between creatures: his picture overlaps his camp. Accepted; room of his own needs a larger index cell.
- A ranged hero can walk away from him: today by 17 u/s, then by 80. See "Kiting" below.

### Kiting

A throwaway fighter with bow or wand that steps away from him inside 260 u and shoots from 400 u (5 factions, 6 seeds, no
build, 30 fights each, live rules, legacy circle against giant):

| | died | cleared | cut off at 120 s | health lost, of it to him | he gave up |
|---|---|---|---|---|---|
| Bow, today / giant | 23 / 20 | 0 / 10 | 7 / 0 | 1012, 199 / 1111, 539 | 187 / 0 times |
| Wand, today / giant | 6 / 13 | 4 / 17 | 20 / 0 | 698, 305 / 1064, 492 | 318 / 0 times |

Kiting does not become free: the other creatures of his camp shoot, his reach grew, and more heroes die than before with the wand.
But it can now succeed. Today he follows the kiter out of his ground, gives up and heals to full; the giant stays in the fight.
The kiter is crude (its paths are the nearest free ones of sixteen), so read this as a direction, not as a rate.
He needs no ranged attack for the bench. The scripted bench fighters never step back, and the bots do not read his warning.

## 12. For the client packet that lands with it (not here)

1. The figure `PoxBehemoth.bytes`, its transitions for 25 joints, three pads in `PawProfiles.cs`, the honey glow before a blow, the breath
   case, name plate at about 3.3, icon, defeat mark, `SculptedCollapseTests` and `SoleTurnOracleTests`.
2. **The new key:** the server's row key picks the look. `pox-behemoth` has no sprite in the Showcase catalog, so
   `HitboxPresentationEditModeTests.EveryServerKeyInTheTableNamesACatalogLook` and
   `EverySpriteSitsInsideItsBodyBoxWithinTwoSimUnitsAtMedian` go red with this packet, and any place that looks the key up
   needs an answer. Until the client lands, do not merge this packet alone.
3. **The ground mark:** the Welcome's weapon table says 112 u for an axe. His 128 u is not on the wire: the client
   takes it from his archetype key. The length of the warning is on the wire (`Windup.ms`, 1100).
4. The blows are made anew with the whole body: a warning of 1.10 s and 2.2 s from blow to blow, so 1.1 s to get the weight back.
   The lantern lands 115 to 134 u ahead: 128 u stays. The picture may stand up to
   0.35 tile ahead of his place at the hit. That is for the eye: reach and hit area stay the server's.
5. One shape for all three blows: a half circle of 180 degrees round the aim, 128 u from his middle (the point between his feet, where
   the server has him, not where the picture leans). A hero is hit when his body box meets it, so up to about 145 u to the side.
   The aim is fixed when the warning starts. The server does not know the three clips and sends none: `Windup` carries who,
   weapon, aim and length. The client picks the clip:
   it counts first, second, third by itself (`SculptedActor.Motion.cs:93-108`).
6. The overhead and the fist blow need a shock on the ground so that the picture fills the area that is hit (the figure's designer,
   2026-12-23): a half circle, 90 degrees to each side of the aim, centred on his server place, out to 128 u and no wider, from
   the hit on, at the edge after about 0.17 s, gone within 0.75 s (times are a proposal). The round blow needs none.
7. Click area, name plate and chest height come from the body box.
