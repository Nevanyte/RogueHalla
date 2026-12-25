# P-ELITE-WINDUP-1: an elite winds up by its size and gets its weight back

- **Serves:** not in the plan: owner direction 2026-12-23 (chat): "Please keep warm ups for all elites proportional to size/volume. Still want every strike to feel earned. Smaller enemies may have faster attacks." and 2026-12-24, on the first film with 0.43 s: "a lot of the attacks don't have a wind up [...] on elites it's not as big of a deal [...] vs really winding up and feeling the weight."
- **Implementer tier:** implementer-opus
- **Reviewer:** reviewer-opus
- **Integration base:** the merge of P-MOB-BEHEMOTH-1 (branch `packet/P-ELITE-WINDUP-1-v2`, stacked on `packet/P-MOB-BEHEMOTH-1-v2`)
- **D-rules touched:** D1 loose proof · D2 `camp_bench --elite` before and after, then the balance lab · D5 owner-directed · D6/D9 none

## 1. ID and outcome

Under `HitboxMode::Archetypes` each of the ten elites raises its blow for **0.50 s + 0.60 s x size** (size: the cube root of its body's volume,
Pox Behemoth = 1), brought to a multiple of 0.05 s, strikes at the end of that time and only there, and turns with its target for the first two thirds of it. From blow to blow at
least **2.0 x the warning** pass for those who strike with their body (time to catch the step and shoulder the weapon again) and 1.5 x for the three
that shoot. The blow grows with the pause: damage a second on a target that stands still stays within 3%. One blow never takes more than a third of
a fresh hero's health. Ordinary creatures and heroes do not change in a bit.

## 2. Dependencies

P-MOB-BEHEMOTH-1 merged. Its table `manner.rs`, keyed by catalog type, is the mechanism; this packet adds rows and one rule (section 7).

## 3. Relevant legacy paths

- `packages/shared/src/weapons.ts:237-241`, `:273-290`: a mob's warning follows its weapon. Legacy has none per creature. Deliberate difference.
- `packages/shared/src/mobs.ts:123-170`: the ten elites, two a region, their weapons and roles.

### The table

Volumes measured on the newest models (2026-12-23). Today's numbers from `content.rs` (rate, boost, floor) and `constants.rs:305-315`, confirmed in a
practice room. "One blow, share": the heaviest blow of a practice elite on a fresh hero without cards, worst of the five factions (always Fire).

| Elite, weapon | size | warning today | new | pause today | new | one blow | share |
|---|---|---|---|---|---|---|---|
| Pox Behemoth, axe | 1.00 | 0.097 | 1.10 | 0.386 | 2.200 | x5.70 | 3.6% |
| Rat Ogre, bow | 0.92 | 0.255 | 1.05 | 0.277 | 1.600 | x5.78 | 2.6% |
| Avalanche Troll, axe | 0.87 | 0.250 | 1.05 | 1.587 | 2.100 | x1.32 | 5.9% |
| Glacial Warden, shield | 0.81 | 0.100 | 1.00 | 1.389 | 2.000 | x1.44 | 6.5% |
| Archon, sword | 0.66 | 0.100 | 0.90 | 0.490 | 1.800 | x3.67 | 6.8% |
| Wyrmling, axe | 0.59 | 0.250 | 0.85 | 1.190 | 1.700 | x1.43 | 3.8% |
| Blood Saint, wand | 0.57 | 0.400 | 0.85 | 0.638 | 1.300 | x2.04 | 4.7% |
| Gaoler, shield | 0.57 | 0.100 | 0.85 | 0.658 | 1.700 | x2.58 | 3.9% |
| Executioner, sword | 0.54 | 0.100 | 0.80 | 0.490 | 1.600 | x3.27 | 4.7% |
| Ash Drake, wand | 0.48 | 0.400 | 0.80 | 1.010 | 1.200 | x1.19 | 3.3% |

**Every warning and every pause is a multiple of 0.05 s** (amended 2026-12-24 at the coordinator's request; seven of the ten were not):
the server steps in 0.05 s, live raids in 0.025 s, and the client's figure waits for a picture when a warning ends between two steps. The blow follows
from the pause, so its last two columns moved with it (computed from the first table, not measured again).

**The limit of a third is nowhere near**, so it never argues with the pause. Not measured: elites late in a match, whose damage grows; the limit is
meant for a fresh hero. Attack speed (chill lifted, blessings) never shortens a pause below the table: `floor` is the pause itself.
The bow gives no `Windup` event: its warning is the visible draw, in legacy and here.

Who uses an elite's timing: camp, quest (any elite, the Warden of the board, the drakes) and raid elites and the practice console all are
`Mob`s of a catalog type and pass `systems/weapons.rs` and `mob_ai.rs`. One table reaches all of them. The step of 25 ms (live raids) is in the oracle.

### What a prototype measured

`P-ELITE-WINDUP-1.prototype.patch` applies on top of the Behemoth's prototype patch and makes the oracle green.

**Does a longer warning make an elite harmless?** A practice hero stands 90 u off, walks straight out a fixed time after each warning and comes back;
blows that hit him in 16 s, of blows raised:

| Elite | today, reacts in 0.25 / 0.40 s | new, 0.25 s | new, 0.40 s | new, he runs round instead, 0.25 / 0.40 s |
|---|---|---|---|---|
| Pox Behemoth | 20 of 21 / all | 0 of 8 | 0 of 8 | 7 / 7 of 8 |
| Rat Ogre (bow) | all / all | 7 of 10 | 9 of 10 | 7 / 6 of 10 |
| Avalanche Troll | all / all | 0 of 9 | 0 of 9 | 8 / 8 of 9 |
| Glacial Warden | all / all | 1 of 9 | 0 of 9 | 8 / 8 of 9 |
| Archon | all / all | 1 of 9 | 1 of 9 | all |
| Wyrmling | all / all | 0 of 10 | 0 of 10 | 9 / 9 of 10 |
| Blood Saint (wand) | 13 of 14 / 11 of 12 | 8 of 14 | 5 of 13 | 5 of 13 / 8 of 14 |
| Gaoler | all / all | 3 of 10 | 2 of 10 | 9 / 9 of 10 |
| Executioner | all / all | 0 of 10 | 0 of 10 | 9 / 9 of 10 |
| Ash Drake (wand) | 11 of 12 / 10 of 11 | 10 of 14 | 12 of 13 | 3 of 13 / 11 of 13 |

So **a hero who answers every warning by walking straight out takes nothing from the seven who strike with their body**. The way out is about 34 u,
0.2 s: he may answer as late as 0.6 s (Executioner) to 0.9 s (Behemoth) after the start. That is the price of blows one can read. It is not free:
who steps out does not strike meanwhile, and the camp's others shoot. Who stays, comes late or runs round is hit as before.
Fixing the direction later (three quarters instead of two thirds) changes nothing here, tried on the same table: these blows cover 45 to 90 degrees
to each side and are left outwards, not sideways. So two thirds stay. **The cure, if play asks for one, is reach**, the optional number in the row. To hit
a hero who answers after 0.40 s from 90 u, reach would have to be warning minus 0.40 s, times 170 u, plus 73 u: about 145 u for the Executioner and
190 u for the Behemoth, more than their figures can show. So no reach is changed here; it belongs to the owner's balance update.

**The sideways step.** With the direction fixed for the last third a hero moves 45 u (0.80 s) to 62 u (1.10 s). At 95 u that is 27 to 37 degrees; the blows cover 45 (sword),
60 (shield) and 90 degrees (axe) to each side. So a step aside does not leave a melee blow, only stepping *out* does; it does leave an arrow or a bolt. The law's
sentence "so that stepping aside works" is true for the three ranged elites alone. Kept as it is: narrower blows would be a new rule for the weapons.

**The camps: measure this first, again.** The table is the one of 2026-12-23 with warnings of 0.80 s x size (0.40 to 0.80 s) and pauses of 1.75 x; it shows which camps
are touchy, not where they stand now. The implementer runs the command of section 8 before and after with the new numbers. `camp_bench --elite --fighter duelist --seeds 4`, 12 camps banked, base `bc7b4c710` / prototype of both packets; 1200 fights each. All together: 222 / 197 died, clear
time 30.0 / 29.8 s, health lost 82% / 81%.

| | died | clear time | health lost, of full |
|---|---|---|---|
| wyrmling | 26 / 19 of 120 | 15.6 / 15.6 s (+0%) | 99% / 98% (-1%) |
| ashDrake | 30 / 28 of 120 | 15.4 / 15.2 s (-1%) | 87% / 89% (+2%) |
| executioner | 2 / 1 of 120 | 24.3 / 24.2 s (-1%) | 64% / 63% (-1%) |
| gaoler | 31 / 31 of 120 | 38.8 / 38.7 s (-0%) | 112% / 111% (-1%) |
| ratOgre | 11 / 8 of 120 | 31.8 / 32.9 s (+3%) | 75% / 64% (-14%) |
| poxBehemoth | 17 / 11 of 120 | 28.7 / 27.0 s (-6%) | 58% / 57% (-2%) |
| glacialWarden | 30 / 25 of 120 | 42.4 / 43.7 s (+3%) | 99% / 100% (+0%) |
| avalancheTroll | 60 / 59 of 120 | 58.0 / 57.0 s (-2%) | 116% / 117% (+1%) |
| bloodSaint | 7 / 7 of 120 | 28.2 / 28.6 s (+2%) | 42% / 44% (+6%) |
| archon | 8 / 8 of 120 | 29.9 / 28.9 s (-3%) | 67% / 66% (-1%) |
| fire | 57 / 48 of 240 | 17.4 / 17.5 s (+1%) | 81% / 80% (-1%) |
| sentenced | 46 / 42 of 240 | 27.0 / 27.1 s (+0%) | 76% / 75% (-1%) |
| plague | 63 / 60 of 240 | 24.8 / 24.7 s (-0%) | 78% / 77% (-1%) |
| frost | 15 / 14 of 240 | 41.3 / 40.7 s (-1%) | 61% / 60% (-1%) |
| holy | 41 / 33 of 240 | 37.2 / 37.2 s (-0%) | 113% / 112% (-1%) |
| sword | 21 / 20 of 200 | 28.6 / 28.9 s (+1%) | 74% / 75% (+1%) |
| bow | 92 / 90 of 200 | 31.1 / 31.9 s (+3%) | 103% / 102% (-0%) |
| wand | 50 / 35 of 200 | 38.3 / 35.6 s (-7%) | 92% / 87% (-6%) |
| shield | 16 / 14 of 200 | 27.6 / 27.5 s (-0%) | 72% / 73% (+1%) |
| axe | 14 / 14 of 200 | 25.7 / 26.1 s (+2%) | 66% / 65% (-1%) |
| fists | 29 / 24 of 200 | 31.0 / 30.3 s (-2%) | 84% / 84% (-1%) |

Every camp stays within 15%; nearest to the edge is the Rat Ogre, -14% health lost. The duelist stands still and never steps out, so this proves the danger
over time, not what a moving player feels. The balance lab with bots was not run on the prototype.

## 4. New paths

None beyond `docs/evidence/elite-windup-2026-12/` (bench tables, lab report).

## 5. Exclusive write scope

- `crates/rh-sim/src/manner.rs` (nine rows, the aim rule), `combat_policy.rs`, `systems/{weapons,mob_ai,sentenced}.rs`, `constants.rs` only if the rows live there.
- `crates/rh-sim/tests/content.rs`: golden hash and NON_GAMEPLAY only. The table must be **folded into `content_hash`** (a tagged visitor beside `archetype::visit_content`, or registered rows);
  a table named in NON_GAMEPLAY without a fold is a reject.
- `crates/rh-policy/src/bots/raid/values.rs`: `kind_death` measured again for all ten.
- What `scripts/regolden-content.sh` rewrites; the evidence folder.

## 6. Contracts and references

As P-MOB-BEHEMOTH-1. **Content hash changes. No save, hash layout or wire format changes:** the direction of a raised blow is the existing `PendingAction::a`.

**Proposed DEVIATIONS row (unsigned):** balance: legacy mobs warn by weapon (`weapons.ts:273-290`; sword, shield 0.10 s, axe up to 0.25, wand up to 0.40, bow up to 0.60).
Under `HitboxMode::Archetypes` the ten elites warn 0.50 s + 0.60 s x cube root of volume, in steps of 0.05 s (0.80 to 1.10 s); pause at least 2.0 x warning (1.5 x for ranged ones) with the blow scaled so that
damage a second is unchanged; the direction stands after two thirds; a stagger does not cancel the blow. Legacy circle unchanged. Reversal: empty the table.

## 7. Behaviour to preserve, and the new rule

- `LegacyCircle`, heroes, ordinary creatures, Plague companions: bit for bit. No RNG draw, no allocation.
- **The direction:** while a creature with a row raises a blow, `PendingAction::a` follows its aim until two thirds of the time between `started_at` and `lands_at`, then stands, for swing, cast and draw alike (a legacy
  draw reads the live aim when it lands). Its facing stands with it: the picture on the client follows the facing. The aim leads the target by the last third of the warning plus flight.
- **Whether to strike** asks where the target is now, not where it will be (P-MOB-BEHEMOTH-1, section 3): so for all rows.
- **No stagger cancels a row's blow.** With half of the time and more spent raising blows, a sword's hit every 1.1 s would otherwise end most of them.
- The Sentenced mark of the Executioner and the Gaoler weighs each blow by the pause (`systems/sentenced.rs:556` `npc_pulse`): it must read the row, or their
  marks lose more than half. Same for every reader listed in P-MOB-BEHEMOTH-1 section 3.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-ELITE-WINDUP-1-v2 --regen-fixtures --allow-artefacts`; `scripts/regolden-content.sh --check`.
- `camp_bench --elite --fighter duelist --seeds 4` before and after, per elite, per faction, per weapon, in the evidence folder; an elite whose clear time or health lost moves by more than 15% is named in the hand-off.
- The balance lab (`crates/rh-headless/src/bin/balance_lab.rs`, `tools/balance-lab/README.md`; elite timing by `elite_field`) on the same seeds before and after: camp clear times, deaths by elite, all five factions. No number is tuned in this packet.

## Oracle files (read-only for implementers)

- `crates/rh-sim/tests/elite_windup.rs`: the law at 50 and 25 ms; the hit falls on exactly the announced step (added 2026-12-24); damage a second within 3%; one blow at most a third of a fresh hero; the direction; the sword (a fence, green before); every ordinary creature by digest `35a4c2e394176879` (a fence; on the joined branches it pins the value after P-HITBOX-NEW-MODELS-1 and is red until that packet).
- `crates/rh-sim/tests/pox_behemoth.rs` (`oracle-amend:`, **for the owner**): `his_numbers_are_content_and_nobody_else_changes` asked for the old warning of the
  Avalanche Troll under `Archetypes`, which this packet raises to 1.05 s. It now asks it of an ordinary axe bearer in both modes and of the Troll under the
  legacy circle; the ten elites under `Archetypes` are held by `elite_windup.rs`.
- `docs/backlog/packets/P-ELITE-WINDUP-1.md`, `docs/backlog/packets/P-ELITE-WINDUP-1.prototype.patch`.

Existing tests that pin what changes: those of P-MOB-BEHEMOTH-1 (content hash and copies). Not run on this prototype: the whole suites; on the Behemoth's
prototype nothing else was red. Expect `rh-policy` live-seat tests with elites (`elite_reach_tests`, `raid_*`) to feel other timings.

## 9. Validation commands

`cargo test -p rh-sim --test elite_windup --test pox_behemoth`; `scripts/regolden-content.sh`.

## 10. Risk and suggested model tier

implementer-opus, reviewer-opus: combat timing in `rh-sim`, readers in several systems, a policy table in a second crate.

## 11. Known traps

- An event's `ms` is up to one step shorter than the warning (a blow buffered before `ready_at` starts in the past): compare `lands_at - started_at`.
- Frost stretches `started_at` and `lands_at` together (`systems/frost.rs:273`): compute the two thirds from them each step, store nothing.
- `Attack` and `Release` orders set the aim too; after the direction stands `mob_ai` must send the standing one.
- Ranged elites may walk while they raise a blow, melee ones stand: a longer warning means a slower chase.

## 12. Not here

1. **Bots (own packet, P-ELITE-WINDUP-BOTS-1, `rh-policy`, after this one).** Today no raid bot reads a warning (`bots/raid/` has no reader of `Windup`); the older Brain reads only wand casts
   (`bots/reflex.rs:85-106`, `tactics/kite.rs:428`). Stepping out of a blow is a new behaviour in a second crate with its own balance effect; mixed in here nobody could tell
   the law's effect from the bots'. Until then bots stand in the blows and take today's damage a second, so their camp prices stay right.
2. **Client packet, after this one:** `SculptedActor.Portents.cs:21-37` bends the time of each warning a second time before the clip is read. With this law the clip runs evenly from the start of the warning to
   the hit, so each case goes when its elite gets its new clips; old clips keep theirs until then. t is the share of the warning, the result is mixed with the even time (72% bent, Executioner 84%):

| Elite | bend today |
|---|---|
| Wyrmling | t^1.45: slow start |
| Ash Drake | 1 - (1 - t)^1.7: fast start |
| Executioner | smooth step over the first 52%, then waits |
| Gaoler | smooth step over the first 82%, then waits |
| Rat Ogre | 1 - (1 - t)^1.55: fast start |
| Pox Behemoth | t^1.35: slow start |
| Glacial Warden | smooth step over the first 72%, then waits |
| Avalanche Troll | t^1.85: slow start |
| Blood Saint | smooth step over the first 78%, then waits |
| Archon | t^1.30: slow start |

   `ChargeAccent` in the same file adds a pulse to the Ash Drake (joint `Coal flare`), the Glacial Warden (`Locking ice fracture`) and the Archon (wings).
3. **Ground marks and turning:** `Windup` carries the direction at the start only. A mark on the ground must follow the elite's facing until two thirds and stand then.
4. Zealot, Ice Golem and Magma Brute are as big as some elites; the owner is asked later.
