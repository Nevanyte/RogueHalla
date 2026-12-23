# P-UI-NOTICE-1: a kill says what it gave and the total, and a mob's wind-up mark stays for the wind-up

- **Serves:** not in the plan: client review leftovers, sent by the coordinator 2026-12-22.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** `tmp/world-merge-1222c`
- **D-rules touched:** D1: the toast words differ from legacy (`mobStats.ts` notice) on purpose; the server text and history are
  unchanged. Proposed `DEVIATIONS.md` row (owner signs). D2 n/a. D5/D6/D9 none: presentation only.
- **OWNER_DECISIONS:** no row on the toast wording or the wind-up mark (searched "toast", "kill stack").

## 1. ID and outcome

1. **Kill line.** The server sends `"{Mob}: +{N} kill stack(s) · +{T} {label} total"`
   (`crates/rh-sim/src/modifiers/farm_text.rs:66-75`), where `N` is stacks gained and `T` is the cumulative bonus **from that one
   mob type** (not the player's whole stat). A camp with another type's buff sends `"... kill stacks of {Paid} · ..."`
   (`farm_text.rs:81-95`), and a focus route appends `" (Focus route +3)"` (`systems/mob_life.rs:628-630`; `N` already includes it).
   Quest payouts use the same text (`quests/rewards.rs:64`). The toast does not carry the amount one stack is worth. The client
   has it in the owner's own build summary (State key 13): the row of the paid mob has `Stacks` and `Total`
   (`crates/rh-sim/src/build_summary.rs:84-100`, `total = value * stacks`), so `gain = N * Total / Stacks`, whether the summary
   arrived before or after this kill. Lines:

   | Client knows | Line |
   |---|---|
   | the paid mob's row | `Ember Imp: +3% damage (9% total)` |
   | the row, paid is another type | `Ember Imp: +3 Offense (12 from Pardoner)` |
   | no summary, or no row for the paid mob | `Ember Imp: 9% damage total` / `Ember Imp: 12 Offense from Pardoner` |
   | focus route | the line above + ` · Focus route` |

   `T` and `label` are copied from the toast (newer than the summary can be). The gain has at most two decimals, trailing zeros
   dropped, `%` for the percent stats (`BuildHudText.cs:36,103-105` has the units). A missing row does **not** mean the gain
   equals the total: two kills of a new type in one batch arrive before the row does. Any other text that contains
   "kill stack" is shown as it is. All grants still share `KillStackKey`, so several kills count up in one line.
2. **Wind-up mark.** A mob's melee wind-up mark stays on the ground until the wind-up ends, is cancelled or staggered, the
   swing lands, or the mob dies or leaves sight. Today it lasts about one snapshot: the server gives every non-player actor a
   new id each tick (`crates/rh-sim/src/actor_refs.rs`, `ActorRefs::stage`, `renew`), the art is carried to the new id
   (`SpriteActorPresenter.VisibleMotion.cs:20-69`, `TryRenewed`; ink strokes follow through `ArenaView.Thunderbrush.cs:67-71`),
   but `HitZonePresenter` keeps `_windups[by]` by the old id and `Tick` releases it as "not delivered"
   (`HitZonePresenter.cs:189`). Order on the wire is events, fx, snapshot (`crates/rh-server/src/outbox.rs:396-418`), so a
   Cancel or Stagger of tick T names the tick-T id **before** the snapshot that carries the mark to that id. A carry that only
   re-keys the dictionary would therefore lose the cancel and leave a mark with no attack.
3. **Slow shader test.** See "Shader compile time" below.

### Checked and right today (no test)
- A second wind-up from the same id replaces the first, drawn or still waiting (`HitZonePresenter.cs:118,152-158`).
- An id is never reused by a new creature: NPC ids only count up (`actor_refs.rs`, `next += NPC_REFERENCE_BLOCK`), player ids
  belong to the roster, and a room epoch cut clears every mark (`ArenaView.Fx.cs:99`).
- A cancel or stagger for a stable id (a player) removes the mark and any waiting entry.
- A mob's death removes its mark today only because the id changes; the new tests keep it true once the mark is carried.

## Shader compile time (done by the oracle author; nothing for the implementer)
`Resources/Regions/RegionGround.shader` has one fragment program with everything in it (968 lines): a `[unroll]` loop over the
six region weights (line 698) that inlines the region ground functions per region (the plague, temple, coliseum, dry-floor
and generic paths), an `[unroll]` loop over seven terrain kinds (line 840), and a 3x3 `[unroll]` in `Worley` (line 171) that is
called many times. The test compiles one variant (all four shape lights), so variant count is not the cost. Measured with a
throwaway EditMode probe on this Mac while other sessions held the load average near 90-250, so wall times are rough:

| Change tried | Compile | Output bytes |
|---|---|---|
| none | 157.6 s | 667,403 |
| `Worley` loops to `[loop]` | 204.7 s | 617,255 |
| terrain-kind loop to `[loop]` | failed: compiler task timeout at 600 s | none |
| region loop to `[loop]` | not measured (run stopped) | |

No small change showed a cut, so the limit of the `"RegionGround"` case alone is 420 s
(`RegionShaderWebCompileEditModeTests.cs`, `oracle-amend`). The attribute was checked by giving another case 1 ms: it failed
with the timeout message. Unity's own 10-minute compiler task limit is above the new number.

## 2. Dependencies
None.

## 3. Relevant legacy paths
- `packages/shared/src/mobStats.ts:120-132` `mobStatText`; `packages/server/src/sim/mobStats.ts:8` `grantMobStat` (the notice).
- `packages/server/src/sim/weapons.ts:200,353`: the `cancel` and `windup` fx.

## 4. New paths
- `client-unity/UnityProject/Assets/Tests/Editor/WindupRenewalEditModeTests.cs`

## 5. Exclusive write scope
- `client-unity/RoguehallaNet/Net/Ui/NoticeRouter.cs`, `BuildHudText.cs` (only to share the mob names and units), and their
  synced copies under `client-unity/UnityProject/Assets/RoguehallaNet/` (`bash client-unity/sync-net.sh`)
- `client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Notices.cs` (pass `_session.Collections.Summary` to `Route`)
- `client-unity/UnityProject/Assets/Scripts/Presentation/HitZonePresenter.cs`
- `client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs`, `ArenaView.Fx.cs` (tell the marks about renewed ids)

## 6. Contracts and references
- C-OBS: only the owner's summary and delivered ids; never match a mob by position in the mark code (use `TryRenewed`).
- R-AUTH: the client computes no reward; it divides two delivered numbers for display.

## 7. Behaviour to preserve
- Server toast text, the Notices page text, toast lane, tone and family. Player marks, the 330 ms wait for an undrawn
  attacker, the swing stroke. No per-frame allocation in `HitZonePresenter.Tick` or the retain path.

## 8. Acceptance checks
- `scripts/gate.sh --quick --oracle packet/P-UI-NOTICE-1 --base tmp/world-merge-1222c` passes.

## Existing tests that pin what changes
- `RoguehallaNet.Tests/NoticeRouterTests.cs` `KillStackGrantsAreOneGoodFamily`: the server text passes through unchanged.
  Amended (coordinator asked). `ThePrefixRowsComeBeforeTheKillStackRow` stays true.
- `Tests/Editor/ToastLanesEditModeTests.cs` `KillStackGrantsCountUpInOneLine`: one line with the newest server text. Amended.
- `Tests/Editor/RegionShaderWebCompileEditModeTests.cs` `EveryRegionShader...`: the 180 s default limit. Raised for
  `"RegionGround"` only (coordinator asked).
- `RoguehallaNet.Tests/ToastLaneModelTests.cs:162-203`: pushes literal texts under a key; unaffected.
- `LegacyFactsEditModeTests` (two wind-up tests), `StormInkCombatVfxEditModeTests`, `HitZonePresenterEditModeTests`: presenter
  with stable ids; unaffected.

## Oracle files (read-only for implementers)
- `client-unity/RoguehallaNet.Tests/NoticeRouterTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/ToastLanesEditModeTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/WindupRenewalEditModeTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/WindupRenewalEditModeTests.cs.meta`
- `client-unity/UnityProject/Assets/Tests/Editor/RegionShaderWebCompileEditModeTests.cs`

## 9. Validation commands
- `dotnet test client-unity/RoguehallaNet.Tests`; `client-unity/UnityProject/Tools/editmode.sh`; `bash client-unity/sync-net.sh --check`

## 10. Risk and suggested model tier
Sonnet. The only trap is the cancel that arrives before the snapshot.

## 11. Known traps
- `Retain` can run without a following `Present` in the same call (`ArenaView.cs:393`), and `Present` ticks the marks.
- Two mobs of one look within 16 units cannot be told apart (`CarrySuccessors` carries neither): their marks may drop. That is
  accepted; do not guess.
- A wind-up still waiting for its attacker must not be lost by the change.
- A mob that dies keeps its art under the new id (`CarrySuccessors` takes the dead row), so "is it delivered" stays true: the
  mark needs `SpriteActorPresenter.IsLiving`.

## Notes from previous attempts
