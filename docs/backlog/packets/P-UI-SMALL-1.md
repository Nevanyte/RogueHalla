# P-UI-SMALL-1: the lobby reads at every supported window, and the swap control says what is true

- **Serves:** not in the plan: owner approval 2026-12-22 (chat: "continue with improvement plan on UI, animation, models, and general rust map Generation and coherent world models")
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** agent/claude/WORLD-1 (48ab78863), not docs/agent/INTEGRATION_BRANCH (gate with `--base agent/claude/WORLD-1`)
- **D-rules touched:** D1 n/a (presentation) · D2 n/a · D10 Unity visuals; no Rust, no wire

## 1. ID and outcome
At 640x360, 640x400, 800x450, 960x600, 1440x900 and 2560x1440 (art on, as shipped) every lobby label is at least
`MapMarkScale.MinLabelPx` (10 screen px), stays in the window and off other labels, and every lobby button can be hit
(at least 16 px each way, not covered). Callsign, Load, the five factions, Start Run and Training are on screen without
scrolling; other controls may sit in a ScrollRect. A Committed owner holding the first weapon is not offered a swap.

## 2. Dependencies
none (base agent/claude/WORLD-1).

## 3. Relevant legacy paths
- `packages/shared/src/interactions.ts:161-165`: `swapAllowed`: a target of slot 1 is refused when the second slot is locked; a swap from slot 1 back to 0 is allowed.
- `packages/server/src/sim/weapons.ts:160`: the server applies it with `lockSecondSlot`.
- `packages/shared/src/cards.ts:289`: Committed carries `lockSecondSlot`.
- Rust mirrors it: `crates/rh-sim/src/systems/items.rs:92-112`.

## Findings, checked
| Finding | Result |
|---|---|
| Lobby unreadable at 640x360 | Confirmed by render and measurement: the panel is drawn at 0.666 (`LaunchScreenView.ApplyViewport`), text 5.9 px, HowToPlay/Credits 15 px tall. Under 10 px also at 800x450 and, less, at 960x600 (8.8 px CALLSIGN, 8.0 px record caption). The hub room's station labels too: hints 7.4 to 9.7 px and names 8.9 px in cases up to 960x600 (`HubAtriumView.cs:333-343`, `HubAtriumView.GuildHall.cs:46-85`) |
| Swap shown while Committed | Confirmed (`MatchHud.ActionBar.cs:134-142`; `RefreshCollections` never reads the lock). The card count (id 43, State key 5) is already delivered |
| "Wait for gates to reopen" | Not confirmed. `quests/board/attempts/directions.rs:22` sends it only while `gates_locked`; the next death reopens the gates (`systems/coliseum.rs:119-145`) and quest timers pause meanwhile (`attempts.rs:495-505`). It is untrue only when that death also ends the run. Not pinned |
| Permanent gains read "kill stacks" | The words are real: `modifiers/farm_text.rs:61-92` (server toast, also used by quest payouts, where nothing was killed). Not pinned: conflicts below |
| Lost Brother's last label hard to read | Not identified. Nothing in the code says which label; needs the frame the review saw. Not pinned |
| Badges crowd or cover health bar and name | Not established. One champion's own cluster does not self-overlap by the numbers in `OverheadStack.cs`; a crowd frame was not produced. Not pinned |
| Notices stack over the fight | Not reproduced for the two toast lanes: with three event and two feedback lines at all six sizes no pill rect entered `HudRegions.CombatZone`. Existing `CompactFeedbackOracleTests` already pins the compact feedback lane. Quest receipts, tutorial and fall notices were not driven. Not pinned |

## Coordinator decision needed before a "kill stacks" packet
The client cannot tell a quest payout from a kill (same toast text), so any rewording is for both. Proposed wording:
drop "kill" ("Ember Imp: +2 stacks · +2 Offense total"). A client rewrite in `NoticeRouter` conflicts with:
- `client-unity/RoguehallaNet.Tests/NoticeRouterTests.cs:44-47` `KillStackGrantsAreOneGoodFamily`: asserts the shown text equals the sent "Ember Imp: +N kill stack(s) · +N Offense total".
- `client-unity/UnityProject/Assets/Tests/Editor/ToastLanesEditModeTests.cs:252` `KillStackGrantsCountUpInOneLine`: asserts the lane shows those strings.
Changing it in Rust instead is outside this scope and touches farm_text's source tests (`camp_buff_tests.rs:793`).
No owner decision on this wording in `docs/OWNER_DECISIONS.md`.

## 4. New paths
none required beyond new `.cs` (with `.meta`) under `Scripts/UI` if the implementer splits a file.

## 5. Exclusive write scope
Under `client-unity/UnityProject/Assets/Scripts/UI/`:
`LaunchScreenView.cs`, `LaunchUi.cs`, `HubPaint.cs`, `HubAtriumView.cs`, `HubAtriumView.GuildHall.cs`,
`HubLobbyActivityView.cs`, `GuildHall/HallStage.cs`, `MatchHud.ActionBar.cs`, `MatchHud.cs` (`RefreshCollections` only),
`MatchHud.CompactCombat.cs`, `CombatControlInk.cs`.

## 6. Contracts and references
C-INPUT/C-OBS unchanged: the client reads delivered facts only; the server still decides the swap. R-AUTH.

## 7. Behaviour to preserve
Existing tests that pin this layout (all must stay green):
- `LaunchScreenEditModeTests`: at 1280x800, 1920x1080, 2560x1440 the panel is 330 wide, 12 from the top-left, fits the height; arrangement, focus rings, theme colours; at 960x600 the first-run text is at least 15 units and wraps.
- `MatchLaunchEditModeTests.FirstVisitHintFitsItsCardAtReadableSize` (960x600, 1280x800): at least 15 px, two lines, inside its card.
- `SculptedHubTests.ShortWindowsKeepTheFinalActionRowsOnScreenAndRevertOnResize` (768x480, 800x450, 1280x800): Credits inside the stage; panel and wordmark scale 1 again at 1280x800.
- `SculptedRegisterTests.LoadingAndResettingDoNotDriftAndTheCoinStaysPassive` (640x400 and up): `Panel/RecordCard` is a direct child; with a record it is 56 + 28 (56 + 50 above text scale 1.15) tall, Profile and Credits move down by exactly that, Load does not move, the panel grows by it. A compact layout has to keep these relations.
- `HubLobbyPanelNarrowWindowEditModeTests`, `NameLegibleHubCardEditModeTests` (1024x768, 960x720 and up): activity card at least 200x100 units, clear of stations, panel and wordmark.
- `CompactCombatReadabilityTests`, `HudTextScaleEditModeTests`, `AbilityRowEditModeTests`, `TilePlatesEditModeTests`: `QSwap` exists with Key "Space" and Caption "SWAP" when unlocked.

## 8. Acceptance checks
- `scripts/gate.sh --quick --oracle packet/P-UI-SMALL-1 --base agent/claude/WORLD-1` passes.
- A look at 640x360 and 960x600 frames of the lobby.

## Oracle files (read-only for implementers)
- `client-unity/UnityProject/Assets/Tests/Editor/WindowSizeSweep.cs` (+ `.meta`)
- `client-unity/UnityProject/Assets/Tests/Editor/LobbyWindowSizeEditModeTests.cs` (+ `.meta`)
- `client-unity/UnityProject/Assets/Tests/Editor/LockedSwapEditModeTests.cs` (+ `.meta`)

Failing today: `LobbyTextIsAtLeastTheFloor` at 640x360, 640x400, 800x450, 960x600 (first run and returning);
`EveryLobbyButtonCanBeHit` at 640x360 (both) and 640x400 returning;
`LockedSwapEditModeTests.ACommittedOwnerHoldingTheFirstWeaponIsNotOfferedASwap`.
The other cases pass today and guard the reflow.

## Gate at hand-off (oracle)
`scripts/gate.sh --quick --base agent/claude/WORLD-1`: EditMode 4326 tests, 4313 passed, 13 failed: the 12 oracle cases above and
`RegionShaderWebCompileEditModeTests.EveryRegionShaderCompilesForTheWebWithAllShapeLights("RegionGround")`, which hit its 180 s timeout on a machine at load about 60.
The EditMode run rewrote `Resources/StormInk/Props/Coliseum{Standard,Torch,WeaponRack}Art.asset`; restore them, do not commit them.

## 9. Validation commands
- Unity `-batchmode -nographics -runTests -testPlatform EditMode -testFilter "Roguehalla.Client.Tests.LobbyWindowSizeEditModeTests;Roguehalla.Client.Tests.LockedSwapEditModeTests"`

## 10. Risk and suggested model tier
Sonnet. The work is a compact arrangement of the launch panel below about 1000x700: shrinking the whole panel cannot meet the floor, so it must reflow or scroll.

## 11. Known traps
- The 10 px floor also moves 960x600, which the review called fine (8.8 px there today).
- `UiScale` below 0.8 does not exist: at 640x360 the stage is 800x450 units, so 10 px is 12.5 units.
- Committed picked up while holding slot 2 must still allow the swap back.
- Station hints cannot reach 10 px inside a room scaled to about half; hiding a hint line on small stages satisfies the floor, the 13 stations must stay.
- `NameLegibleHubCardEditModeTests` pins the activity card body at 11 units or more.
- `Bootstrap.UseSculpture` is off in EditMode unless a test turns it on; the shipped lobby has it on.

## Notes from previous attempts
<!-- Coordinator appends on escalation. -->
