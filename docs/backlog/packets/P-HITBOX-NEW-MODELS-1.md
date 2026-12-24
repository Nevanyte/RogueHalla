# P-HITBOX-NEW-MODELS-1: a creature is hit where its new figure is drawn

- **Serves:** not in the plan: coordinator request 2026-12-24, after the companion's box was found too small for his figure
- **Implementer tier:** implementer-opus (rules content, fixtures shared with C#)
- **Reviewer:** reviewer-opus
- **Integration base:** the merge of P-MOB-BEHEMOTH-1 and P-ELITE-WINDUP-1 (branch `packet/P-HITBOX-NEW-MODELS-1-linear`, stacked on
  `packet/P-ELITE-WINDUP-1-linear`, which stands on `tmp/world-merge-1223o` @ 7a54013e6)
- **D-rules touched:** D1 loose proof · D2 `camp_bench` before and after (section 8) · D5 owner-directed · D6/D9 none

## 1. ID and outcome

Under `HitboxMode::Archetypes` (the live setting) each of the 29 creatures without a box of its own, and the Plague companion, is hit
on the body that the game's camera shows: at most 30% of the body lies outside its box (today up to 78%) and, but for
the four lowest, at most half of the box is air (today up to 89%). Heroes, the giant and the legacy circle do not change.

## 2. Dependencies

P-MOB-BEHEMOTH-1 (row 13, his mapping), then P-ELITE-WINDUP-1 (no shared line, but the same bench must be compared on top of it), then
this. The figures of `coord/creatures-1224`, the companion's new `Zombie.bytes` and the final Executioner should be in the same release;
they may merge before or after. **Before the implementer starts, run `tools/hitbox-measure/figures.py --fixture` on the merged figures**:
the Executioner was still being drawn (measured: his version 30).

## 3. Relevant legacy paths

Legacy tests every body as a disc of 12 u (`packages/server/src/sim/melee.ts:64`). The boxes are ADR 0024; the rows of today were
measured on the flat sprites of the time (`tools/hitbox-measure/measure.mjs`), and creatures share the row of a sprite they once used.

### What was measured (2026-12-24, `figures.py`; the method and the rule stand at its head)

Units; the camera draws a height of one tile as 25.7 u north of the feet. *Body* = without weapon, wings, tail, loose cloth. Box = half
width, south to north edge. *Out* = share of the body outside the box, *air* = share of the box that is air. Last column: a wand's ball
aimed at the chest hits, and an arrow that flies 6 to 14 u beside the figure hits all the same.

| Creature | body: width x height | box today | body above / beside it | out / air | box proposed | out / air | ball at the chest | arrow beside |
|---|---|---|---|---|---|---|---|---|
| EmberImp | 22 x 31, top 28 | 15, -3 to 41 | -13 / -4 | 0 / 74% | 10, 0 to 30 | 3 / 45% | 100 -> 100% | 79 -> 36% |
| CinderHound | 39 x 41, top 36 | 18, -7 to 29 | +7 / +1 | 5 / 64% | 13, 0 to 30 | 15 / 47% | 100 -> 99% | 40 -> 5% |
| MagmaBrute | 45 x 60, top 51 | 11, -2 to 34 | +17 / +11 | 39 / 17% | 15, -1 to 43 | 15 / 30% | 93 -> 100% | 4 -> 6% |
| FlameCaller | 25 x 55, top 49 | 13, -2 to 44 | +5 / -1 | 4 / 44% | 10, -1 to 47 | 4 / 30% | 100 -> 100% | 46 -> 24% |
| Bailiff | 25 x 54, top 45 | 18, -9 to 71 | -26 / -6 | 0 / 77% | 10, -5 to 43 | 2 / 32% | 100 -> 100% | 90 -> 27% |
| ChainWarden | 26 x 58, top 49 | 11, -2 to 34 | +15 / +2 | 20 / 23% | 10, -5 to 43 | 6 / 26% | 99 -> 100% | 22 -> 15% |
| Inquisitor | 27 x 55, top 45 | 13, -3 to 45 | +0 / +0 | 4 / 53% | 10, -5 to 43 | 4 / 39% | 100 -> 100% | 48 -> 23% |
| Pardoner | 24 x 56, top 48 | 13, -2 to 44 | +4 / -1 | 5 / 47% | 10, -5 to 43 | 3 / 32% | 100 -> 100% | 46 -> 23% |
| PlagueRat | 37 x 41, top 33 | 18, -7 to 29 | +4 / +0 | 1 / 65% | 13, 0 to 30 | 11 / 48% | 100 -> 100% | 46 -> 13% |
| Bloatfly | 28 x 27, top 31 | 18, -7 to 29 | +2 / -4 | 1 / 77% | 10, 0 to 30 | 5 / 52% | 100 -> 100% | 77 -> 34% |
| RotMonk | 33 x 57, top 51 | 9, 0 to 42 | +9 / +7 | 23 / 14% | 10, -1 to 47 | 10 / 21% | 99 -> 99% | 3 -> 9% |
| MiasmaWitch | 29 x 53, top 47 | 14, -1 to 55 | -8 / +0 | 3 / 59% | 10, -5 to 43 | 3 / 33% | 100 -> 100% | 56 -> 20% |
| FrostWisp | 22 x 25, top 24 | 13, -2 to 44 | -20 / -2 | 0 / 80% | 10, 0 to 30 | 0 / 60% | 100 -> 100% | 75 -> 53% |
| IceGolem | 42 x 69, top 56 | 11, -2 to 34 | +22 / +10 | 47 / 7% | 15, -6 to 48 | 13 / 25% | 84 -> 99% | 1 -> 9% |
| RimeStalker | 44 x 45, top 38 | 13, -3 to 45 | -7 / +9 | 13 / 57% | 13, 0 to 30 | 21 / 38% | 99 -> 99% | 27 -> 2% |
| FrostbowSentry | 31 x 56, top 49 | 13, -3 to 45 | +4 / +2 | 3 / 42% | 10, -1 to 47 | 7 / 27% | 100 -> 100% | 27 -> 12% |
| Acolyte | 30 x 56, top 54 | 16, -3 to 53 | +1 / -1 | 0 / 58% | 10, -1 to 47 | 6 / 26% | 100 -> 100% | 65 -> 19% |
| SeraphShard | 14 x 18, top 26 | 13, -2 to 44 | -18 / -6 | 0 / 89% | 10, 0 to 30 | 0 / 78% | 100 -> 100% | 99 -> 82% |
| Penitent | 30 x 52, top 45 | 9, 0 to 42 | +3 / +6 | 19 / 22% | 12, 0 to 40 | 6 / 28% | 99 -> 100% | 8 -> 20% |
| Zealot | 46 x 65, top 53 | 17, -5 to 65 | -12 / +6 | 6 / 51% | 15, -1 to 49 | 13 / 28% | 100 -> 99% | 37 -> 10% |
| Wyrmling (elite) | 56 x 55, top 42 | 11, -2 to 34 | +8 / +17 | 34 / 22% | 17, -5 to 31 | 14 / 34% | 98 -> 100% | 7 -> 7% |
| AshDrake (elite) | 84 x 96, top 69 | 18, -7 to 29 | +40 / +24 | 52 / 36% | 22, 0 to 44 | 30 / 38% | 83 -> 98% | 7 -> 7% |
| Executioner (elite) | 36 x 67, top 56 | 11, -2 to 34 | +22 / +7 | 39 / 24% | 13, -8 to 46 | 10 / 37% | 92 -> 100% | 2 -> 10% |
| Gaoler (elite) | 47 x 66, top 54 | 13, -2 to 44 | +10 / +10 | 22 / 13% | 13, -8 to 46 | 13 / 17% | 99 -> 99% | 7 -> 13% |
| RatOgre (elite) | 64 x 75, top 57 | 11, -2 to 34 | +23 / +21 | 65 / 6% | 22, -10 to 48 | 9 / 22% | 77 -> 100% | 4 -> 17% |
| GlacialWarden (elite) | 44 x 62, top 50 | 18, -9 to 71 | -21 / +4 | 3 / 54% | 15, -6 to 48 | 9 / 23% | 100 -> 99% | 45 -> 17% |
| AvalancheTroll (elite) | 52 x 71, top 57 | 11, -2 to 34 | +23 / +15 | 60 / 10% | 19, -4 to 52 | 10 / 26% | 75 -> 100% | 3 -> 11% |
| BloodSaint (elite) | 32 x 75, top 68 | 14, -1 to 55 | +13 / +2 | 9 / 50% | 10, -4 to 46 | 11 / 23% | 100 -> 99% | 33 -> 10% |
| Archon (elite) | 33 x 59, top 50 | 13, -2 to 68 | -18 / +3 | 5 / 55% | 10, -1 to 47 | 14 / 22% | 100 -> 99% | 32 -> 8% |
| Companion, stage 1 | 60 x 100, top 80 | 9, 0 to 42 | +38 / +21 | 71 / 31% | 17, -7 to 75 | 14 / 44% | 54 -> 100% | 1 -> 11% |
| Companion, stage 2 | 64 x 110, top 88 | 9, 0 to 42 | +46 / +23 | 75 / 32% | 17, -7 to 75 | 18 / 40% | 45 -> 99% | 1 -> 8% |
| Companion, stage 3 | 68 x 117, top 94 | 9, 0 to 42 | +52 / +25 | 78 / 34% | 17, -7 to 75 | 23 / 37% | 38 -> 99% | 1 -> 8% |

The giant's own row (44, -8 to 100), for comparison: 19% out, 23% air.

- **Too small:** companion, Rat Ogre, Avalanche Troll, Ash Drake, Ice Golem, Magma Brute, Executioner, Wyrmling. A shot through the
  companion's chest flies on and strikes the owner behind him.
- **Too large, the more common fault:** Bailiff, Seraph Shard, Frost Wisp, Ember Imp, Bloatfly, Acolyte, Glacial Warden, Archon, Zealot,
  Rime Stalker, Cinder Hound, Plague Rat, Miasma Witch: arrows that visibly miss are hits.
- The companion's three stages differ by 9 u in height and 2 u to a side: one row for all, so no new state.

### Heroes: measured, not changed

| Hero | body: width x height | box today | body above / beside it | out / air | the rule would give | out / air |
|---|---|---|---|---|---|---|
| Fire hero | 24 x 49, top 49 | 17, -5 to 65 | -16 / -5 | 0 / 76% | 10, 0 to 45 | 4 / 40% |
| Sentenced hero | 30 x 57, top 51 | 17, -5 to 65 | -14 / -2 | 0 / 69% | 10, 0 to 48 | 8 / 29% |
| Plague hero | 26 x 47, top 47 | 16, -3 to 53 | -6 / -3 | 0 / 64% | 10, 0 to 42 | 7 / 29% |
| Frost hero | 48 x 74, top 58 | 13, -2 to 68 | -10 / +11 | 23 / 35% | 17, -2 to 52 | 13 / 27% |
| Holy hero | 38 x 73, top 57 | 14, -1 to 55 | +2 / +5 | 21 / 27% | 13, -10 to 52 | 11 / 20% |

Every hero's box is larger than the figure: arrows drawn beside or above Fire hero, Sentenced hero and Plague hero hit. That is a matter of player against
player, the figures are still being worked on (carry poses), and Fire and Sentenced share a row. Own packet, `P-HITBOX-HEROES-1`, when
the five are final, and only with the owner's word (coordinator, 2026-12-24). These numbers are kept for it.

## 4. New paths

- `tools/hitbox-measure/figures.py` (committed with the oracle): the measurement and the rule.

## 5. Exclusive write scope

- `crates/rh-sim/src/archetype.rs`: rows appended after 13, the mapping, and in its test module the number of the first unknown id.
- `crates/rh-sim/tests/content.rs`: `GOLDEN_CONTENT_HASH` and rows for new consts, nothing else.
- `tools/hitbox-measure/measure.mjs`: `--check` skips rows that have no sprite sheet; `tools/hitbox-measure/README.md` if there is one.
- What `scripts/regolden-content.sh` rewrites (the list stands in P-MOB-BEHEMOTH-1, section 5).

## 6. Contracts and references

ADR 0024 (ids append-only), C-PARITY, C-OBS, C-DET. **The Welcome carries at most 32 rows** (`rh_protocol::archetype::MAX_ARCHETYPES`, the
same bound in C# and JS). A row for each creature would need 44 and a protocol bump, so creatures of nearly the same size share one: 15 new
rows, 29 in all. Rows 6 to 12 are then used by nobody; they stay, and heroes or later creatures can be given them.

### The rule, one for all

1. What looks like a hit on the body is a hit. Cloth, hair, weapons, wings and tails do not count.
2. No box grows into air: it takes in a strip only where body is seen in more than three pictures of ten (standing and walking, eight
   directions). The limit is set so that the rule returns the giant's row (44, 54, 46): it gives 45, 52, 42.
3. Never narrower than the feet (10), because the feet are what walls stop.
4. Never lower than 30 u: a hero's shot flies 30 above its ground line, and the bots aim at the ground a creature stands on. Without this
   the bench fighter with a wand lost 17 of 70 camps, all against the lowest creatures.

### The rows (`boxes(id, key, half width, half height, centre)`), proposed

| Row | Numbers | Creatures |
|---|---|---|
| 14 `small` | 10.0, 15.0, 15.0 | EmberImp, Bloatfly, FrostWisp, SeraphShard |
| 15 `beast` | 13.0, 15.0, 15.0 | CinderHound, PlagueRat, RimeStalker |
| 16 `wyrmling` | 17.0, 18.0, 13.0 | Wyrmling |
| 17 `pilgrim` | 12.0, 20.0, 20.0 | Penitent |
| 18 `coat` | 10.0, 24.0, 19.0 | Bailiff, ChainWarden, Inquisitor, Pardoner, MiasmaWitch |
| 19 `stone` | 15.0, 22.0, 21.0 | MagmaBrute |
| 20 `drake` | 22.0, 22.0, 22.0 | AshDrake |
| 21 `headsman` | 13.0, 27.0, 19.0 | Executioner, Gaoler |
| 22 `slender` | 10.0, 24.0, 23.0 | FlameCaller, RotMonk, FrostbowSentry, Acolyte, Archon |
| 23 `saint` | 10.0, 25.0, 21.0 | BloodSaint |
| 24 `ogre` | 22.0, 29.0, 19.0 | RatOgre |
| 25 `ice` | 15.0, 27.0, 21.0 | IceGolem, GlacialWarden |
| 26 `zealot` | 15.0, 25.0, 24.0 | Zealot |
| 27 `troll` | 19.0, 28.0, 24.0 | AvalancheTroll |
| 28 `companion` | 17.0, 41.0, 34.0 | the companion |

`docs/backlog/packets/P-HITBOX-NEW-MODELS-1.prototype.patch` holds them; it applies on top of the two prototype patches beside it.

**Proposed DEVIATIONS row (unsigned):** none new: the live boxes are ADR 0024's deviation; its row gets the new source of the numbers.

**Content hash: changes. Save, state hash layout, wire format: do not.** Do not bump `PROTOCOL_VERSION`, `CHECKPOINT_FORMAT`,
`REPLAY_FORMAT` or `OBSERVATION_VERSION`.

## 7. Behaviour to preserve

- `LegacyCircle` bit for bit; heroes, dummies, quest givers and the giant keep their rows; foot boxes, paths, spacing, reach, timing.
- No RNG draw, no allocation.

### What gets more dangerous or easier

`camp_bench`, release, seed 1, today's boxes against the proposed ones, both on top of the two prototypes before this packet:

| | cleared | died | time to clear | health lost |
|---|---|---|---|---|
| 600 fights, ordinary camps, no build | 514 -> 514 | 83 -> 80 | 21.9 -> 22.2 s | 597 -> 601 |
| of these Fire / the other four, time | | | 13.3 -> 13.2 / 24.2 -> 24.6 s | |
| bow / wand (100 each) | 79 -> 80 / 70 -> 67 | 21 -> 17 / 29 -> 33 | 25.5 -> 26.0 / 26.6 -> 27.6 s | |
| Frost Wisp, Seraph Shard, Acolyte (30 each) | 85 -> 85 | 4 -> 3 | 19.1 -> 20.8, 28.5 -> 30.0, 25.4 -> 27.2 s | |

Elite camps (`--elite --fighter both`, 9000 fights), deaths: Duelist with 12 camps banked 15.6 -> 15.3%, Brawler 21.1 -> 20.2%; no
elite moves by more than 4 points (Glacial Warden 15.6 -> 12.2 and 23.3 -> 20.0). So the camps stay as hard as they are; the bench's fighters aim
at the ground, a player who aims at the picture gains more from the large bodies and loses the arrows that visibly miss.


- **Blows meant for somebody else.** The companion takes blows from 20 u further to the north and south and 8 u to the sides: he shields
  his owner better, and he is caught by more swings aimed at the owner.
- **A creature in front shields the one behind it** from shots. Smaller boxes (Bailiff, Acolyte, hounds) let more shots through to the
  second row, larger ones (Ogre, Troll) fewer.
- Creatures' own shots leave from the centre of their box: archers' and casters' shots are drawn 1 to 8 u lower or higher. Hits on
  heroes do not change, since every such height lies inside every hero's box.

### The companion's kill times with a box that fits

One hero without a build strikes or shoots him, mean of four factions and three directions; aimed at the chest as drawn. Sword and axe do not depend on
the box at this distance. Without the new box a wand needs about twice as long and a bow from the side **never** hits (it hits the owner).

| Share of the owner's health | Bodies | His health | Sword | Axe | Bow | Wand | Wand, today's box |
|---|---|---|---|---|---|---|---|
| 8% (today) | 1 / 3 / 6 | 109 / 195 / 365 | 0.6 / 1.5 / 3.0 s | 0.5 / 1.3 / 2.6 | 1.1 / 1.8 / 3.1 | 1.4 / 2.1 / 3.6 | 2.3 / 3.8 / 6.9 |
| 15% | 1 / 3 / 6 | 182 / 288 / 491 | 1.3 / 2.2 / 3.8 | 0.9 / 2.0 / 3.5 | 1.7 / 2.7 / 4.1 | 2.1 / 2.7 / 4.5 | 3.6 / 5.3 / 9.4 |
| 25% | 1 / 3 / 6 | 287 / 422 / 672 | 2.2 / 3.2 / 5.5 | 2.0 / 3.3 / 5.0 | 2.6 / 3.7 / 5.7 | 2.7 / 3.6 / 5.8 | 5.3 / 7.7 / 10.7 |
| 35% | 1 / 3 / 6 | 392 / 555 / 852 | 3.1 / 4.4 / 6.9 | 2.9 / 4.4 / 6.4 | 3.3 / 4.8 / 6.9 | 3.6 / 4.8 / 7.2 | 7.4 / 8.7 / - |

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-HITBOX-NEW-MODELS-1-linear --base <the merge> --regen-fixtures --allow-artefacts`.
- `scripts/regolden-content.sh --check`; the archetype golden differs only in `contentHash`, the new rows and the mapping.
- By the coordinator: `camp_bench --seed 1` and `--elite --fighter both` (release) before and after, against the table in section 7.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/creature_boxes.rs`
- `crates/rh-policy/tests/raid_sustain.rs`, `crates/rh-sim/tests/elite_windup.rs`, `crates/rh-sim/tests/frost_wall_content.rs` (`oracle-amend:`, see below)
- `crates/rh-sim/tests/fixtures/creature-bodies.json` (made by the tool, never by hand)
- `tools/hitbox-measure/figures.py`, `docs/backlog/packets/P-HITBOX-NEW-MODELS-1.prototype.patch`

### Existing tests that pin what changes

Found by running the library tests of `rh-sim`, the ten test files that read boxes or content, all of `rh-policy` and `pnet2_goldens` on the
prototype. Not run: the other files of `rh-sim`, `rh-headless`, `rh-server`, C#, Unity.

| Test | Asserts | Who changes it |
|---|---|---|
| `rh-policy` `raid_sustain.rs` `a_fight_the_death_model_says_is_lost_is_left_within_a_second` | a bot leaves a fight that is lost, over 14 seeds of one camp scene | this packet, `oracle-amend:` (coordinator, 2026-12-24); **for the owner**. The old scene (four members, full health) turned on one seed of 14; with the new boxes on none, so it tested nothing. New scene: five members, 70% health: lost on 14 of 14 with today's boxes and with the new ones. Floors unchanged. Margins: the control dies on 3 seeds today and on 2 with the new boxes (floor 2), the bot moves away at least 41 u (floor 30) |
| `rh-sim` `elite_windup.rs` `ordinary_creatures_do_not_change_in_a_single_bit` | a digest of fights with the 20 ordinary creatures | this packet, `oracle-amend:`, `35a4c2e394176879` -> `9f6aea17252c5f98`; **for the owner** |
| `rh-sim` `frost_wall_content.rs` `the_carry_changes_only...` | the archetype golden's digest without its hash | this packet, `oracle-amend:`, `f1f69d8d546a0e09` -> `7fb80fd82e74214d`; **for the owner** |
| `content.rs` `hash_golden`, both `barriers` hash guards, `hash_tape`, six of `regolden_content.rs`, `pnet2_goldens` | the content hash, its copies, the archetype golden | green again after `scripts/regolden-content.sh` |
| `archetype.rs` `legacy_mode_assigns_the_circle_to_everyone` | the first unknown id is `None` | implementer: 14 becomes 29, nothing else |
| `HitboxPresentationEditModeTests` `EverySpriteSitsInsideItsBodyBox...` | old sprites lie inside their box | Unity, not run; named in P-MOB-BEHEMOTH-1, section 12 |

Two things about that scene the owner should know. The fight is lost on arrival, not in its middle: over 16 variants of the scene (4 or 5 members,
health 0.7 to 1, start at 60 or 100 u) a fight almost never turns half-way, because the bot leaves earlier. And beyond the test's 14 seeds the bot is slow
to get away on two of 28 (seeds 16 and 26: 13 and 8 u in the first second); why was not looked into.

Both amended digests hold for exactly the rows above. If the Executioner's last version changes his row, they are taken again.

## 9. Validation commands

- `cargo test -p rh-sim --test creature_boxes`; `cargo test -p rh-sim --lib archetype`
- `python3 tools/hitbox-measure/figures.py` (numpy, scipy); `node tools/hitbox-measure/measure.mjs --check`

## 10. Risk and suggested model tier

Small in code, wide in effect: every ranged fight against creatures changes a little, and the table is read by three languages.

## 11. Known traps

- The projectile height of a creature row is its centre (`boxes`); heroes keep `PLAYER_CHEST`.
- `the_table_keeps_its_invariants` wants whole numbers and whole centres.
- `HitboxMode::LegacyCircle` must keep id 0 for everybody.
- The table order is content: append, never insert.

## Notes from previous attempts
