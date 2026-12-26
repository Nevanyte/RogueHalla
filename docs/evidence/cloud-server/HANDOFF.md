# Hand-off of the server lane: new elites, new hit areas and the Plague companion

**Merged into `feature/unity-rework` on the owner's word (2026-12-25).** The merge brings the working state of `integration/cloud-1224` with it, on which the seven stand. What the joining
needed, what was run on the joined code and what is still open: [After the merge](#after-the-merge). Start of the lane: `cloud-task/SERVER-1224` @ 696e0c5e7. The measurements are in
[README.md](README.md); they were taken before the merge, with the old hero kits.

**These seven may go into the game only together with the client's new figures** (`P-ZOMBIE-LOOK-1` and the client packets named in section 12 of the
briefs). An old client refuses protocol 25, the Glacial Warden's feet would slide, and creatures would be hit where no figure is drawn.

| Packet | Tip | Pushed as | Review | Whole suites |
|---|---|---|---|---|
| P-FIRE-LEAP-3 | 842b083d1 | `cloud/server-leap` | LAND | run |
| P-MOB-BEHEMOTH-1 | 9439de9c8 | `cloud/server-behemoth` | LAND WITH NOTES (1) | run |
| P-ELITE-WINDUP-1 | 7e4ff05b0 | `cloud/server-windup` | LAND WITH NOTES (1) | run, three red ones explained below |
| P-HITBOX-NEW-MODELS-1 | 2d09824f4 | `cloud/server-rise-2` | LAND WITH NOTES (1) | run, one red one explained below |
| P-ELITE-SPEED-1 | af4c7184a | `cloud/server-rise-2` | LAND | run on the end state |
| P-ZOMBIE-RISE-1 | ec61ab445 | `cloud/server-rise-2` | judged right and complete | run on the end state |
| P-ZOMBIE-RISE-2 | 9a056830d | `cloud/server-rise-2` | REJECT, repaired, then LAND | run on the end state |

"Run" is fmt, both clippy runs, all 401 test programs, the parity report, the determinism sweep, the JS decoder and `sync-net.sh --check`. The commits with measurements had a review of their
own; its six notes were about wording and are worked in.

## Step 0: is the ground firm?

Yes, no repair commit was needed. On 696e0c5e7 everything compiles (401 test programs), clippy is clean, `sync-net.sh --check` and the JS decoder agree, and the whole
C# library is green: 2827 of 2827 in one run. The two red ones of the earlier run did not come back, so the unnamed one stays unnamed. The new tests of the six packets are red by
assertion, none by a compile error. The baseline: 4698 passed, 39 failed; 37 of the red ones are the oracles of these packets, the other two stand under "Known red".

## Hand-off reports

### P-FIRE-LEAP-3

```
PACKET:          P-FIRE-LEAP-3 — not in the plan: follow-up of P-FIRE-LEAP-1 (owner request 2026-12-23), named by the coordinator
BRANCH:          cloud/server-leap @ 842b083d1
GATE:            PASS (whole suites: 4704 passed, 38 failed; the red ones are the oracles of later packets and the known bush test)
CHANGED:         rh-sim: systems/{weapons,items,cannons,mob_life}.rs, systems/status/mod.rs, traders/runtime.rs, lifecycle.rs,
                 quests/board/rewards/effects.rs; tests in fire_leap_tests.rs and rewards/effects/tests.rs; the brief
D-RULES:         D1: legacy has no leap, ordinary attacks end as silently as before (guard tests); D2 n/a; D5 owner-directed
DEVIATIONS:      none new: the leap's own row is proposed in P-FIRE-LEAP-1
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: how it looks. The client's hit zones do not react to `Death` (client library, not touched)
RISKS:           a leap still ends silently when she leaves for good or drops out, when the match ends while she flies, and when a
                 teleport moves her: outside the brief, at most 440 ms of a drawn area each time
```

### P-MOB-BEHEMOTH-1

```
PACKET:          P-MOB-BEHEMOTH-1 — not in the plan: owner direction 2026-12-23
BRANCH:          cloud/server-behemoth @ 9439de9c8
GATE:            PASS (whole suites: 4714 passed, 30 failed; the red ones are the oracles of later packets and the known bush test;
                 `pox_behemoth_camp` behind the feature `elite-bench` 2 of 2)
CHANGED:         rh-sim: manner.rs (new), lib.rs, archetype.rs, combat_policy.rs, constants.rs, content/fold.rs,
                 systems/{fire,ledger,melee,mob_ai,mobs,plague,signatures,weapons}.rs; rh-policy raid/values.rs (his row);
                 tools/hitbox-measure/measure.mjs; by script: BakedContent.cs, hash-tape.json, archetypes_v1.json, check.mjs,
                 normal-companion.mjs; docs/evidence/behemoth-giant-2026-12/
D-RULES:         D1: loose proof against a deliberate difference, the legacy circle bit for bit; D2: his camp within 15 %
                 (28.1 to 27.1 s, health lost 749 to 714); D5 owner-directed
DEVIATIONS:      proposed, unsigned: section 6 of the brief. Its words are older than the rule: add "his blow turns with the target for two thirds of
                 the warning, then stands"
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: a save and restore in the middle of his blow has no test of its own (no new field: the blow was in the save before)
RISKS:           note of the review, for a packet of its own: a stun (systems/status/mod.rs) and giving up or going home (mob_ai.rs, `disarm`)
                 end a raised blow without telling the watchers. With warnings of 0.80 to 1.10 s that shows. Smallest repair:
                 `Event::AttackCancelled` for creatures with a row, one test each
```

A number of the brief that was wrong: with its prototype the oracle `he_strikes_at_a_hero_who_runs_round_him` is red, because a direction fixed at the start of
1.10 s never meets a runner. WINDUP's rule (turn for two thirds, then stand) cures it and was brought forward into this packet.

### P-ELITE-WINDUP-1

```
PACKET:          P-ELITE-WINDUP-1 — not in the plan: owner direction 2026-12-23 and 24
BRANCH:          cloud/server-windup @ 7e4ff05b0
GATE:            FAIL by three tests, see the table below. Whole suites 4715 passed, 30 failed; the others are oracles of later packets and
                 the bush test. That run found a fourth, repaired since: the policy library alone is 717 of 717 on the repaired commit
CHANGED:         rh-sim: manner.rs, systems/{weapons,sentenced}.rs, tests/elite_windup.rs (oracle-amend at the coordinator's request);
                 rh-policy raid/values.rs (all ten rows) and exec/elite_tests.rs (one number that repeats the Archon's row; outside the
                 write scope, it follows from the new row); by script the five copies of the content hash; docs/evidence/elite-windup-2026-12/
D-RULES:         D1: loose proof, ordinary creatures and heroes bit for bit (digest); D2: ten elite camps, 1200 fights: 222 deaths before, 190 after, clear time -1 %, health lost -2 %.
                 Over 15 %: one, the Rat Ogre, health lost 75 to 63 % (-16 %)
DEVIATIONS:      proposed, unsigned: section 6 of the brief
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: what people make of it: the bench's fighters do not step out of a warning, the bots hardly
RISKS:           note of the review, for a packet of its own: the Rat Ogre's 1.05 s never reach the client. A bow announces nothing: it sends no
                 `Windup`, and the start of the draw is told to its owner only. Smallest repair: send `Windup` for the draw of a creature with a row.
                 Without it the largest warning of the shooters stays unseen
```

**Three tests are red on this branch, and I left them alone.** None of them shows a fault of the packet:

| Test | Why it is red | Red until | What it needs |
|---|---|---|---|
| `rh-sim` `elite_windup.rs` `ordinary_creatures_do_not_change_in_a_single_bit` | it already holds the value after the new hit areas; here it still reads the old one, `35a4c2e394176879`, so ordinary creatures are unchanged | P-HITBOX-NEW-MODELS-1, green there | nothing, the brief says so |
| `rh-headless` `elite_bench.rs` `the_non_elite_camp_bench_output_is_byte_identical_to_before` | the golden `tests/fixtures/camp_bench_quick_400.json` holds four fights with the Wyrmling in the live hit areas; they change with his warning. Every other fight in it is the same here | the golden is written again; red on every branch from here on, seen up to P-HITBOX-NEW-MODELS-1, which changes ordinary fights in it as well: write it once, after the last packet | the golden written again: `cargo run -p rh-headless --bin camp_bench -- --quick --seed 1 --max-ticks 400`. No brief names this file, and the lane may write only goldens a brief names |
| `rh-policy` `raid_spell_reach.rs` `a_sword_seat_casts_smite_at_the_camp_50_elite_only_from_where_it_can_reach` | the bot kept the rule. Traced: at tick 483 its goal was camp 11 and it aimed at that camp's Executioner, standing inside his band. The test ignores the `id` in the command and takes the elite nearest to the caster: camp 50's stood 271 u away, camp 11's 273 u | green from P-HITBOX-NEW-MODELS-1 on, by chance of the scene | an amendment by the coordinator: read the target from the `id` of the cast |

The table asked for by the coordinator (every time a multiple of 0.05 s, the step of 20 Hz) is in the code and in the test `a_blow_lands_on_exactly_the_step_its_warning_announced`,
which runs at steps of 50 and 25 ms. The message that asked for it could not be answered from here. One value is not the nearest: the law gives the Avalanche Troll 1.02 s, the table says 1.05. Chill and
attack slow still move a blow off the grid.

### P-HITBOX-NEW-MODELS-1

```
PACKET:          P-HITBOX-NEW-MODELS-1 — not in the plan: coordinator request 2026-12-24
BRANCH:          cloud/server-lane-open @ 2d09824f4
GATE:            FAIL by one test, the bench golden (table at P-ELITE-WINDUP-1). Whole suites 4722 passed, 23 failed; the others are oracles of
                 later packets and the bush test. Run on a commit that differs in evidence text only
CHANGED:         rh-sim: archetype.rs; tools/hitbox-measure/measure.mjs; by script the five copies of the content hash
D-RULES:         D1: loose proof, the legacy circle bit for bit; D2: ordinary camps as in the brief (514 / 514 won,
                 83 / 80 died, 21.9 / 22.2 s), no elite moves by more than 6 %
DEVIATIONS:      none new. DEV-009 needs the new source of the numbers (figures.py), DEV-010 the new heights: the text says 11 to 31
SHARED RECORDS:  proposed: ADR 0024, "a row's key is a catalog key of the client" no longer holds for rows 13 to 28
LEGACY DOUBTS:   none
NOT ESTABLISHED: the boxes against the figures. `figures.py --fixture` needs `Resources/Sculpture/*.bytes`, which is not in this repository, so the
                 numbers were taken from the brief. `measure.mjs --check` is red on the base and equally red here
RISKS:           for the client packet (note of the review): HitboxPresentationEditModeTests.cs:131 goes newly red, lines 114, 148 and 255 since the giant.
                 Look creatures up by kind and type, and ask rows 1 to 12 and the heroes only
```

### P-ELITE-SPEED-1

```
PACKET:          P-ELITE-SPEED-1 — not in the plan: coordinator 2026-12-23, from the owner's direction that weight must be felt
BRANCH:          cloud/server-lane-open @ af4c7184a
GATE:            whole suites on the end state of the lane, not on this commit (After the merge)
CHANGED:         rh-sim: constants.rs, manner.rs; by script the five copies of the content hash; docs/evidence/elite-speed-2026-12/
D-RULES:         D1: loose proof, the legacy circle bit for bit; D2: his camp within 1 % in all four groups (limit 15 %);
                 his `kind_death` row did not move and stays
DEVIATIONS:      proposed, unsigned: section 6 of the brief
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: the walk to the new pace (client)
RISKS:           the floor of all slows (0.35 of the common pace) is absolute, so stacked slows bite sooner on him and on the giant
```

### P-ZOMBIE-RISE-1

```
PACKET:          P-ZOMBIE-RISE-1 — not in the plan: owner request 2026-12-23
BRANCH:          cloud/server-lane-open @ ec61ab445
GATE:            whole suites on the end state of the lane, not on this commit (After the merge)
CHANGED:         rh-sim: systems/{mobs,mod,plague_zombies}.rs, systems/plague_rise_world_tests.rs (new)
D-RULES:         D1: the corpse fixtures keep the instant raising; D2 n/a; D5 owner-directed
DEVIATIONS:      proposed, unsigned: at the end of the brief
SHARED RECORDS:  none
LEGACY DOUBTS:   none
NOT ESTABLISHED: the teleport into the Coliseum is tested by its hook, not by a whole event; the clock of the rising is tested at 20 Hz only
RISKS:           a Frost Wall raised over a rising companion does not push him out; a stagger pauses his disease for 500 ms, not 200
```

Found in review and repaired, both tests red before: the live map took a checkpoint with an impossible rising, and a companion who was rising when the Coliseum
moved his owner stood up outside its locked gates.

### P-ZOMBIE-RISE-2

```
PACKET:          P-ZOMBIE-RISE-2 — not in the plan: owner request 2026-12-23, decided by the coordinator 2026-12-24
BRANCH:          cloud/server-lane-open; the packet itself is 9a056830d
GATE:            whole suites on the end state of the lane (After the merge). Before the last small repairs: `rh-protocol` green, eight delivery and readout files of
                 `rh-policy` green, C# library 2839 of 2839, JS decoder and browser proof green, `sync-net.sh --check` clean
CHANGED:         rh-sim observe.rs, observe/public.rs, plague_zombies.rs; rh-protocol; rh-policy delivery and version pins; rh-server wire tests; the C# library
                 and its Unity copy (sync-net.sh); JS decoder and browser proof; protocol/fixtures/v25.json (by its command);
                 docs/evidence/cloud-server/
D-RULES:         D1/D2 n/a; D5 owner-directed
DEVIATIONS:      none
SHARED RECORDS:  proposed: docs/CONTRACTS.md:20 and docs/MIGRATION.md: protocol 25, observation 38, policy contract 34; checkpoint 39 and replay 28 stay
LEGACY DOUBTS:   none
NOT ESTABLISHED: a Unity build; a real client and server together
RISKS:           pins of the live release in hosting/ still say protocol 24 (open-alpha/README.md:83, balance_release.py:29, set-live-native.py:28,
                 release-manifest.json): right for today's release, to be raised with the owner's approval when protocol 25 goes live
```

The first review rejected it: eight version pins were stale, and the delta encoders in Rust and C# took facts that do not fit their bits. Both are repaired, with two refused chains in the
golden vectors for all three languages; the second review says LAND.

## Smaller findings of the reviews (no packet)

- LEAP: the comment on `NoteOwnCancel` in `LocalMotion.AttackPause.cs` does not name the new cases.
- BEHEMOTH, WINDUP: no test asks that the live direction of a bow or a wand follows, only that it stands; a root never ends a raised blow.
- WINDUP: the policy's old Brain times creatures' draws by the weapon's numbers. It is not switched on (P-ELITE-WINDUP-BOTS-1).
- HITBOX: Zealot, Archon, Acolyte, Miasma Witch and Blood Saint shoot from another height than 30 now (ADR 0024 lists them); a hero's reach shifts with the size of the box he hits;
  the comment in `ShowcaseActorLook.cs:12-15` is out of date.
- RISE-1: old Raid checkpoints from before the live map, with a fallen companion who had health again, are refused.

## Known red, none of it from these packets

- `rh-server` `map_pool::touch_guard_tests::a_chest_spawn_or_camp_may_not_move_onto_a_bush`: red on the base (maps lane).
- `rh-server` `live` `full_wish_hidden_player_reference_becomes_a_normal_targetless_miss`: red once on the base under load, alone 3 of 3 green, green in every run since.


`python3 scripts/readability_check.py`: `art/` has no README (red on the base). `measure.mjs --check`: red on the base.

## After the merge

The merge into `feature/unity-rework` met P-BALANCE-KITS-1 (five hero kits, an upgraded RaidBot), pushed the same day: 13 files in conflict. What the joining needed beyond them:

- **The hit multiplier** is in the packet now, so the champion panel and the block no longer multiply by it. The companion takes his numbers from the kit.
- **RaidBot and Feed or Hunt:** the view of `integration/cloud-1224` lists the three portions first and the forager last, the bot expected the reverse and never fed the animal (0 of 5 seeds).
  Repaired in `quest/search.rs`.
- **`raid_sustain.rs`** keeps the lost fight of both sides. The upgraded bot leaves five members by itself, so that scene has no control any more; it asks all 14 seeds to be left within a
  second and survived.
- **Written again, each by its command and with the owner's approval:** the card provenance chain ([note](../ci-provenance-refresh-2026-12-25-server-lane/README.md)), the bench golden
  `camp_bench_quick_400.json` (only cells with the new hit areas differ), and `tools/balance-camps/minute5_builds.json` (61 builds, 66 before).

Run on the joined code: fmt, both clippy runs, all 403 test programs, the C# library, the parity report, the determinism sweep, the JS decoder, `sync-net.sh --check`, the release-only checks of
`scripts/gate.sh`, `pox_behemoth_camp`, the headless smoke. `rh-sim`, the C# library, the parity report and the sweep ran before the bot's repair, which touches `rh-policy` only.
**One test is red:** the bush test above. It comes with `integration/cloud-1224`, belongs to the maps lane, and turns the `rust` job of CI red on `feature/unity-rework`.

Reviewed as an integration merge (`reviewer-opus`): LAND WITH NOTES (3), and the commits after it LAND WITH NOTES (1, worked in). Open from the first:

- `kind_death` and `weapon_factor` in `raid/values.rs` were measured with the old kits. Bots price an elite fight the same for every hero, while Fire now hits monsters softer and Holy harder.
  Repair: `camp_bench --elite` on the merged code, then `kind_death.py`.
- `pox_behemoth_camp.rs` is green, but its two numbers were measured without the new kits.
- DEV-062 quotes 96 raids measured before this merge. Run `hero_lab` and `hero_duel` again before the row is signed.

## Not done

- The Rat Ogre's warning for other clients, the silent end of a raised blow, the client's new figures (see the packets above).
- Shared records: `docs/MIGRATION.md`, `docs/CONTRACTS.md:20` and `docs/DEVIATIONS.md` are untouched; the proposed edits stand in the reports above.

No deploy, no pull request. Not run here: Unity, the PostgreSQL suites, the source witnesses of CI except the three card captures, arm64.
