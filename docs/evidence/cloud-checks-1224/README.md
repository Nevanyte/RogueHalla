# Cloud checks and the Fire hero's leap, 24 December 2026

Two things on one page: every check that does not need Unity, and a measurement of the Fire hero's leap
(`P-FIRE-LEAP-1`) for a later balance update. No game code was changed and nothing was tuned.

**Measured state:** `fc142594f`, the start of `cloud/checks-1224`. `integration/cloud-1224` has moved on since: `7d9c85dbd`
repairs the content-hash pins, and `abb2ad4a2` changes only what watchers are told about a leap that was broken off.
**Compared with:** `origin/feature/unity-rework` at `2428b75ee`. **Machine:** x86-64 Linux, 4 cores, Rust 1.97.0.

## 1. What failed

| # | Check | What it says | Alone too? | On `feature/unity-rework`? | Cause |
|---|---|---|---|---|---|
| 1 | `rh-sim` `frost_wall_content` (1 test), `regolden_content` (6), and `tools/unity-browser-reload-proof` test 51 | `check.mjs` and `normal-companion.mjs` (same tool folder) and `BakedContent.cs` hold the old content hash `cb811d19ebed6dfe`, the code's is `9ff492ac959a4de0` | yes | no | Known. With the three files from `7d9c85dbd` all eight pass (tried here). |
| 2 | `rh-server` `map_pool::touch_guard_tests::a_chest_spawn_or_camp_may_not_move_onto_a_bush` | "no chest was refused for the bush itself" | yes, with and without PostgreSQL | the test does not exist there | Known, with the maps lane. Not looked into. |
| 3 | `camp_bench --pvp --check` (feature `elite-bench`, in no gate) | "25ms fire wand response window or reactive effect": the first contact to down takes 4.175 s, at least 4.75 s is asked | yes, every time | **no, it passes there** (4.875 s) | **New.** Not the leap: it fails the same without it. The cause is `P-AUG-HITS-1`, which now scales the whole weapon hit: with the old `cards/on_hit.rs` and `modifiers/mod.rs` the check passes and prints the same numbers as `feature/unity-rework`. Duels with augments became shorter (median 11.45 → 9.00 s), the ones without are unchanged. Someone has to decide: a new lower bound, or a balance change. |
| 4 | `rh-sim` `walk_hint` `active_hint_…allocate_zero` and `disabled_hint_…allocate_zero` (`#[ignore]`, in no gate) | allocations `[0, 1, 1]` instead of `[0, 0, 0]` | yes, every time | yes | The test, not the game: its schedule log reserves 256 entries the first time it is cleared after a copy (`TraceLog::clear`), inside the measured window. |
| 5 | `scripts/readability_check.py` and the test that runs it | `art/` has no `README.md` and is not named in the root `README.md` | yes | yes | A README for `art/` and a line in the root one. |
| 6 | `tools/unity-readiness/check-inventory.test.mjs` tests 8 and 9 (in no gate) | "source differs from reviewed revision `5a42cf59…`" instead of the expected message | yes | yes | An old pin of a reviewed revision. |
| 7 | `rh-headless` `elite_bench` `the_whole_sample_regenerates_identically` (`#[ignore]`, in no gate, 13 minutes) | the 80 sampled bot matches no longer give the builds in `tools/balance-camps/minute5_builds.json` | yes | yes | The file is from 19 November and the bots' matches have changed since. `camp_bench`'s `bot_sample` column therefore shows old builds. Regenerate it before the balance update. |

**Red once, but not a fault of the code:**

- Four tests failed only while the machine was overloaded, and pass alone (two or three times out of as many):
  `rh-load` `bad_credentials_and_overload_…`; `rh-server` `kick_and_ack_are_idempotent_…`,
  `a_resync_is_answered_with_a_full_snapshot_…` and `full_wish_hidden_player_reference_…`. All four wait for wall-clock windows.
- `rh-server` `database_stopped_during_a_match_…` needs the locale `en_US.UTF-8` and a user other than root. With both it
  passes, three times out of three.

## 2. What ran

Every count is in `tables/checks.csv`. All tests ran to the end, also after a failure.

| Area | Result |
|---|---|
| `cargo fmt`; clippy with `-D warnings`, default and all features | clean |
| `rh-sim` library with `trusted-status-probes` | 1,607 passed, 20 ignored |
| `rh-sim` 120 test files, same feature | 648 passed, 7 failed (row 1), 19 ignored |
| `rh-sim` allocation tests that must run alone, two feature-free files, documentation tests | 19 passed, 2 failed (row 4) |
| `rh-protocol`, `rh-policy`, `rh-parity` (with `fire_roam`), `rh-persist`, `rh-headless`, `rh-mapdress`, `rh-alloc-count` | 1,705 passed |
| `rh-load` | 38 passed, 1 only under load |
| `rh-server`, default features (with `percept_witness`) | 537 passed, 1 failed (row 2), 3 only under load |
| `rh-server` with PostgreSQL 16 | 617 passed, 1 failed (row 2), 1 only here (locale, root) |
| `rh-placement` with PostgreSQL 16 and fault injection | 236 passed |
| Release-only tests of `rh-headless` and `rh-sim`, also the slow `#[ignore]` ones | 137 passed, 1 failed (row 7) |
| The release suite of `rh-sim`, `rh-policy`, `rh-headless` that `determinism.yml` runs | 3,364 passed in 222 files, 7 failed (row 1), 42 ignored |
| Parity report; determinism sweep; three headless runs | 109 scenarios and 300 path queries match; 6 scenarios with 16 restores identical; clean |
| The legacy simulation captured again | matches all 124 checked-in files |
| Status corpora (4), `map-bench`, abilities with `schedule-trace`, hosting node tests | passed |
| C# library; `sync-net.sh --check` | 2,827 passed; in step |
| JS decoder checks (7), Unity tool tests, release identity | passed, except rows 1 and 6 |
| Checks against the legacy sources that need only Node 22.23.4 | 44 of 44 passed |
| Offline checks of the gate and CI | passed, except row 5 |

## 3. The Fire hero's leap

**In short**

- **Decided duels: no gain.** Fire wins about 80 % of its decided duels between live bots, with or without the leap. With the axe
  nothing changes; with the sword it wins 4 points less, only just outside the noise.
- **Stand-offs: gone.** One of the four bot temperaments used to break off and wait. With the leap Fire closes in, and its undecided
  duels fall from about 12 % to 0. This alone raises its wins from 71 to 83 % (axe) and from 70 to 77 % (sword).
- **Normal camps: next to nothing.** Of six cases one moved beyond noise: axe with 6 camps banked, 0.3 s (3 %) faster. Fire was
  1.1 to 2.0 times faster than the others and still is.
- **Elite camps: faster.** Axe 1.7 s (11 %), sword 1.4 s (8 %). Fire's lead grows from 1.3 to 2.2 times to 1.4 to 2.5 times.
- **Worth a look before tuning:** a leap whose smash hits nobody leaves the burst charged, so the next press leaps again. With the
  sword two of three leaps between live bots missed; a third of these duels had five leaps or more, one had 26.

A number in brackets is the 95 % range over the seeds. A change whose range includes 0 is noise.

### Duels

`leap_lab duels`: open practice arena, 8 to 14 tiles apart, bare fighters, live pace, 100 seeds. Everybody first stands still
for 21 s, so that Fire starts charged (the burst needs 20 s without combat). Each faction meets the other four from both sides: 800 duels a cell. The fighters
are the live server's kind of bot (`HumanBot`) at the hardest tier, both with the same temperament. A duel without a death after 90 s counts as undecided.

| Fire against the other four | axe without | axe with | change | sword without | sword with | change |
|---|---|---|---|---|---|---|
| won % | 71 (66 to 76) | 83 (80 to 85) | +11 (+6 to +17) | 70 (65 to 75) | 77 (74 to 79) | +7 (+1 to +12) |
| died alone % | 14 (12 to 16) | 15 (13 to 17) | +1 (−2 to +4) | 16 (14 to 19) | 22 (19 to 24) | +5 (+2 to +9) |
| undecided % | 13 (8 to 18) | 0 (0 to 0) | −13 (−18 to −8) | 12 (8 to 17) | 0 (0 to 1) | −12 (−17 to −8) |
| damage a second | 21.4 (19.5 to 23.3) | 25.9 (25.1 to 26.7) | +4.5 (+2.9 to +6.0) | 20.4 (18.7 to 22.0) | 25.1 (24.5 to 25.7) | +4.7 (+3.3 to +6.2) |
| **only duels decided in both variants:** won, points | | | +0.1 (−2.7 to +3.2) | | | −4.4 (−8.4 to −0.3) |
| damage a second in these | 26.5 | 26.5 | 0.0 (−0.9 to +1.0) | 24.5 | 25.6 | +1.1 (+0.4 to +1.8) |

| All five, with the leap in the game | won % axe | died alone % axe | won of the decided % axe | damage/s axe | won % sword | died alone % sword | won of the decided % sword | damage/s sword |
|---|---|---|---|---|---|---|---|---|
| Fire | 83 (80 to 85) | 15 (13 to 17) | 83 | 26 | 77 (74 to 79) | 22 (19 to 24) | 77 | 25 |
| Plague | 39 (35 to 43) | 22 (21 to 24) | 63 | 12 | 45 (41 to 49) | 11 (9 to 13) | 80 | 11 |
| Holy | 24 (21 to 26) | 41 (38 to 45) | 35 | 12 | 18 (16 to 21) | 43 (39 to 47) | 30 | 11 |
| Frost | 20 (17 to 23) | 44 (41 to 47) | 31 | 14 | 14 (11 to 17) | 48 (45 to 52) | 22 | 12 |
| Sentenced | 10 (8 to 12) | 53 (50 to 56) | 16 | 11 | 15 (13 to 18) | 45 (42 to 49) | 25 | 11 |

- Half of the duels without Fire stay undecided (1,211 of 2,400): these bots break off and never close in again. So the table shows the
  bots' behaviour as much as the factions' strength. Fire's duels are decided because Fire goes in.
- Fire against Plague with the sword is the one pairing that got worse: won 50 → 44 % (change −16 to +5, noise), died 40 → 54 %.
- **As a second opinion, two scripted fighters that stand and trade blows** (800 duels a cell): no change with the axe; with the sword Fire
  wins 50 → 42 %, all of it against Plague (99 → 69 %). These fights hardly vary from seed to seed, so a small delay turns whole
  pairings: read them as "who is a blow ahead", not as win rates.

### Camps

`leap_lab camps`: one fighter against one camp from 10 tiles, 20 normal and 10 elite kinds, `camp_bench`'s scenes and fighters, live
pace, charged at the start. Fire: 8 seeds with and without; the others: 4 seeds, and one control seed that is byte-identical in both.

Clear time in seconds. The change counts only camps cleared both with and without the leap, so that a death does not blur it:

| Fighter | Weapon | Fire without | Fire with | change | Sentenced | Plague | Holy | Frost |
|---|---|---|---|---|---|---|---|---|
| normal camps, bare | axe | 10.2 | 10.2 | 0.0 (−0.2 to +0.2) | 11.5 | 13.3 | 14.0 | 17.0 |
| normal camps, bare | sword | 11.3 | 11.3 | 0.0 (−0.1 to +0.1) | 13.0 | 14.3 | 16.1 | 19.9 |
| normal camps, 6 camps banked | axe | 8.8 | 8.5 | −0.3 (−0.4 to −0.2) | 9.4 | 11.2 | 11.7 | 14.1 |
| normal camps, 6 camps banked | sword | 9.6 | 9.7 | +0.1 (−0.2 to +0.3) | 10.8 | 12.2 | 13.6 | 16.2 |
| elite camps, 12 camps banked | axe | 15.5 | 13.8 | **−1.7 (−1.8 to −1.5)** | 22.5 | 23.3 | 29.8 | 36.4 |
| elite camps, 12 camps banked | sword | 16.3 | 15.4 | **−1.4 (−1.9 to −0.9)** | 24.2 | 25.7 | 33.1 | 38.4 |

Damage a second and deaths:

| Fighter | Weapon | | Fire without | Fire with | change | Sentenced | Plague | Holy | Frost |
|---|---|---|---|---|---|---|---|---|---|
| normal, bare | axe | damage/s | 181 | 182 | +1 (−3 to +4) | 159 | 126 | 130 | 112 |
| normal, bare | sword | damage/s | 162 | 163 | +1 (−1 to +2) | 137 | 118 | 110 | 91 |
| elite, 12 banked | axe | damage/s | 239 | 267 | **+28 (+24 to +32)** | 168 | 151 | 128 | 109 |
| elite, 12 banked | sword | damage/s | 222 | 243 | **+21 (+15 to +27)** | 154 | 144 | 113 | 96 |
| elite, 12 banked | axe | deaths % | 10 (5 to 15) | 15 (9 to 23) | +5 (−3 to +14) | 0 | 20 | 0 | 0 |
| elite, 12 banked | sword | deaths % | 20 (15 to 25) | 23 (16 to 31) | +3 (−4 to +10) | 0 | 20 | 0 | 0 |

How many times faster Fire clears than each other faction, same seeds and camps:

| Camps | Weapon | Sentenced | Plague | Holy | Frost |
|---|---|---|---|---|---|
| normal, bare | axe | 1.15 → 1.15 | 1.33 → 1.32 | 1.40 → 1.39 | 1.70 → 1.70 |
| normal, bare | sword | 1.17 → 1.16 | 1.29 → 1.28 | 1.44 → 1.43 | 1.79 → 1.78 |
| elite, 12 banked | axe | 1.37 → 1.55 | 1.58 → 1.76 | 1.76 → 1.99 | 2.17 → 2.45 |
| elite, 12 banked | sword | 1.33 → 1.42 | 1.56 → 1.66 | 1.76 → 1.88 | 2.14 → 2.28 |

- Every fight has exactly one leap and it always hits. The first hit comes about 0.35 s later, and the burst deals the same damage.
- So the gain in elite camps is not the burst. Probably Fire lands closer to the pack and hits more of it with each blow; not proven.
- In elite camps Fire also takes a little more damage with the leap: +35 (+11 to +62) with the axe, +31 (+5 to +57) with the sword.
- A second, cruder fighter in normal camps shows no change from the leap either (`tables/camps.txt`).

### What the two asked-for benches say

`balance_lab --human-seats`, 8 live raid bots, 20 minutes, seeds 1 to 12 with and without the leap (18 Fire seats each; ranges for the change):

| With the leap, compared with without | Fire | the four others |
|---|---|---|
| camps a living minute | 0.50 vs 0.49: +3 % (−16 to +28) | 0 % (−14 to +17) |
| camps a minute of camp fight | 2.98 vs 2.84: +5 % (−18 to +34) | −6 % (−16 to +4) |
| deaths a seat | 0.44 vs 0.44: 0 % (−58 to +125) | +7 % (−10 to +30) |
| elite kills a seat | 6.4 vs 7.8: −17 % (−46 to +17) | +21 % (−24 to +77) |

- **All of this is noise.** One different step changes the rest of a match, and factions the leap does not touch move just as far: Plague −27 %
  and Holy +47 % in camps a living minute. These bots also fight mostly with fists, bow or wand. What stays true in both variants: Fire clears
  1.4 times as many camps a living minute as the others, and 2.4 to 2.7 times as many a minute of camp fight.
- `camp_bench` cannot see the leap. Its normal mode plays the old pace, and in every mode the fighter starts uncharged and never gets 20
  quiet seconds. Its reports with and without the leap are byte-identical: normal camps (seed 1), elite camps (seeds 1 and 2, 500 fights each) and `--pvp`. That is why the numbers above come from `leap_lab`.

## 4. What could not be run here

- **Unity** EditMode tests, builds and the newest client: not here by design.
- **The 96 source witnesses that run in Docker** (`tools/*/capture*.sh --check`), the two NPC context runs and `hosting/infra/fleet/validate.sh`:
  there is no Docker daemon here. The 44 witnesses that need only Node ran.
- **Determinism against arm64:** one architecture here; the sweep passes on x86-64.
- **Browser proof and perfproof:** not started. They need a server and a client build together and prove nothing about these two questions.
- **Tests that need foreign tools:** `age` (3), the glbridge binary (1), the two durable PostgreSQL clusters (2), valgrind measurements (1).
- **Left out on purpose:** helpers that print or rewrite pins, maps and reports; `hosting/scripts/test-aws-scripts.sh`, which rehearses deployments.

## 5. Files and how to repeat

- `tables/checks.csv`: every check with its counts. `tables/duels.txt`, `tables/camps.txt`: all cells with their ranges, also the ones not shown above.
- `tables/duels_by_seed.csv`, `tables/camps_by_seed.csv`, `tables/lab_seats.csv`: the raw sums a seed.
- `scripts/leap_lab.rs`: the harness. Copy it to `crates/rh-headless/examples/` and build
  `cargo build --release -p rh-headless --example leap_lab`; for "without", let `fire_leap::enabled` return `false` in a second worktree
  with its own target folder. Then `leap_lab duels --seeds 1..101` and `leap_lab camps --seeds 1..9 --factions fire`.
- `scripts/ll_table.py`, `camps_paired.py`, `raw_tables.py`, `lab_table.py`: the tables. `balance_lab` ran once a seed, as in `P-FIRE-LEAP-1`'s command.
