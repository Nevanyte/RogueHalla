# P-CLIENT-SESSION-1: going from match to match works and leaves nothing behind

- **Serves:** owner approval 2026-12-22 in chat ("continue with improvement plan on UI, animation, models, and general rust map Generation and coherent world models"). Not an ORDER_OF_OPERATIONS item.
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** `agent/claude/WORLD-1` @ 48ab78863 (not `docs/agent/INTEGRATION_BRANCH`); gate with `--base agent/claude/WORLD-1`.
- **D-rules touched:** D1 presentation only; item 7 restores legacy sight · D2 n/a · D5/D6 none · D9 untouched.

## 1. ID and outcome
Six client faults found by code review. Paths are under `client-unity/UnityProject/Assets/Scripts`.

1. **Play Again dies after one failed rejoin** (confirmed by reading). With the results card up over an ended session,
   `JoinOwned` bumps `_joinGeneration` (`Net/MatchClient.Accounts.cs:133`) and returns without a new session when the
   profile request fails (`:144`). `JoinFromResults` then refuses every press because the old session's generation is
   stale (`Net/MatchClient.Results.cs:32`). The reason is only painted on the hidden menu (`UI/MatchHud.Accounts.cs:252-266`).
   Wanted: the button stays, the next press sends a new request, and the results card shows why it failed
   (the existing `AccountFailureText`, `UI/MatchHud.Accounts.cs:295`). A thrown exception already returns to the menu
   with a message (`MatchClient.Accounts.cs:153-156`); the death-while-match-runs path returns to the menu with a
   message too. Neither changes.
2. **Surface effects are never disposed** (confirmed). `ArenaView.ReleasePresentation` (`View/ArenaView.cs:767-795`)
   does not call `_surfaceFx.Dispose()` (`Presentation/SurfaceFx/SurfaceFx.cs:103`), so materials and meshes outlive
   every match.
3. **"Opening the map discards a pending reward receipt": not confirmed, dropped.** Chest ink is hidden while the map
   covers the HUD and restored when it closes (`MatchHud.Visibility.cs:46` marks rewards dirty; `MatchHud.Chest.cs:271`);
   a pending death result still shows (`MatchHud.cs:347-361`); toasts pause while hidden (`ToastLaneModel.Tick`).
   The only thing dropped is the chest's 0.39 s deal animation, which `SculptedReceiptsTests` pins on purpose.
4. **Camp accents can inherit a spell's material** (confirmed by reading). `AmbiencePart`
   (`Presentation/Fieldwork/FieldObjects.Ambience.cs:45-65`) reuses a pooled slot without setting its material;
   spell bodies leave `SpellForms.Paint` on a slot (`FieldObjects.Spells.cs:34`).
5. **The launch backdrop keeps a second 3D world** (confirmed). `LaunchBackdrop.Hide` (`UI/LaunchBackdrop.cs:154-159`)
   only deactivates its root. Wanted: released when hidden (the menu hides when a match is confirmed), rebuilt when the
   menu returns.
6. **A failed relief load leaves a blank floor** (confirmed). `ArenaView.BuildRelief` rethrows
   (`View/ArenaView.Relief.cs:28-33`) after `Build` has already recorded the map (`View/ArenaView.Build.cs:22`), so the
   floor is never built. Wanted: the classic ground, and one warning whose text contains "relief".
7. **Reward chests hidden in the viewer's own camp ward** (confirmed). The server delivers chests seen by personal
   sight or by a ward (`crates/rh-sim/src/reward_chests/observer.rs:99-104`, `crates/rh-sim/src/vision.rs:348-355`).
   Legacy draws them: `canSee` is personal memory OR a live own ward's memory
   (`packages/client/src/render/RaidVision.ts:45-66`, `packages/client/src/scenes/RaidScene.ts:1100`). Unity's
   `MarkVisible` (`View/ArenaView.cs:711`) knows only personal sight, so a chest at a camp the player cleared and left
   is delivered but not drawn (`Presentation/Fieldwork/FieldObjects.Items.cs:158`). Wanted: a delivered chest inside a
   live own ward's sight is drawn. Another player's ward, an expired ward or no ward leaves it hidden.
   Ward sight is radius `VisionRule` radius from the camp with line of sight; `VisionField`/`VisionRule` already mirror it.
   Legacy applies the same `canSee` to other marks; applying wards to all of `MarkVisible` is legacy behaviour.
   Lifting the fog shading over warded ground is not in this packet.

## 2. Dependencies
None.

## 3. Relevant legacy paths
Item 7 only, cited above.

## 4. New paths
- `client-unity/UnityProject/Assets/Tests/Editor/ClientSessionOracleTests.cs` (+ `.meta`)

## 5. Exclusive write scope
All under `client-unity/UnityProject/Assets/Scripts`:
- `Net/MatchClient.Results.cs`, `Net/MatchClient.Accounts.cs`
- `UI/MatchHud.cs`, `UI/MatchHud.Settlement.cs`: the replay logic and putting the failure text in the existing
  results-card note or saved-credit text only. No rect, size or layout change.
- `View/ArenaView.cs` (`ReleasePresentation`, `MarkVisible`; if the file would pass 800 lines, move `MarkVisible` to `ArenaView.Fieldwork.cs`)
- `View/ArenaView.Fieldwork.cs`, `View/ArenaView.Relief.cs`
- `Presentation/Fieldwork/FieldObjects.Ambience.cs`
- `UI/LaunchBackdrop.cs`

Outside scope: shaders, `View/Regions/Relief`, `View/Atmosphere`, `SculptedActor.cs`, `SpriteActorPresenter*.cs`,
`ArenaView.Thunderbrush.cs`, `BrushFighter.cs`, other lobby/HUD layout files. `View/VisionFog.cs` and `RoguehallaNet/`
are not needed.

## 6. Contracts and references
R-AUTH, D9 (presentation only), C-OBS (only delivered chests are drawn).

## 7. Behaviour to preserve
- `SculptedReplayOracleTests` (replay paths, old button cannot cancel the next connection).
- Two seams added by the `stub:` commit stay, and stay where they are relative to the work they test:
  `ArenaView.ReliefFault("ground"|"structures")` is called immediately before `RegionGround.CreateRelief` and before
  `RegionRelief.Create` (both inside whatever handles the failure); `LaunchBackdrop.ArenaAdded(arena)` is called
  between adding the `ArenaView` and building it.
- `BuildRelief` attempts the load without a graphics device only while `ReliefFault` is set (the gate's EditMode run uses
  `-nographics`). Keep that condition; with no fault installed the device check is unchanged.

## 8. Acceptance checks
- The oracle class passes; the existing tests named below pass.

## Oracle tests and how each fails on the base (EditMode, namespace Roguehalla.Client.Tests)
Run 2026-12-22 on this Mac. With a throwaway version of the changes (reverted): with graphics, these and the existing
classes listed below passed 129 of 129; `Tools/editmode.sh` (the gate's suite) passed 4301 of 4302, the one failure a
180 s timeout in `RegionShaderWebCompileEditModeTests...("RegionGround")`, which compiles a shader this packet does not
touch and did not fail in the gate run on the unchanged client.
- `ClientSessionOracleTests.PlayAgainSendsANewAttemptAfterAFailedRejoin`: requests stay at 1, expected 2.
- `ClientSessionOracleTests.AFailedRejoinSaysWhyOnTheResultsCard`: the card shows no failure text.
- `ClientSessionOracleTests.ReleasingAMatchWorldReleasesItsSurfaceMaterialsAndMeshes`: 6 assets left behind.
- `ClientSessionOracleTests.TheBackdropWorldIsReleasedWhenHiddenAndBuiltAgainForTheMenu`: the hidden world still exists.
- `ClientSessionOracleTests.AFailedReliefLoadUsesTheClassicGroundAndWarnsOnce("ground"|"structures")`: the exception
  escapes `Build`. The "ground" seam call must sit inside the handler together with `CreateRelief`.
- `ClientSessionOracleTests.ADeliveredChestFollowsOwnAndWardSight("own ward",82,True)`: the chest is not drawn. The
  other five cases pass on the base and guard against drawing every delivered chest.
- `ClientSessionAccentOracleTests.ACampAccentAfterSpellsUsesTheFieldPaint`: the accent keeps "Storm Ink spells".

The results-card failure text can be chosen in `MatchHud.Settlement.cs`, which can call the private
`MatchHud.AccountFailureText` (same partial class). A test run rewrites
`Assets/Resources/Showcase/Nunito*.asset` and `Assets/Resources/StormInk/Props/Coliseum*Art.asset`: `git checkout --` them.

## Existing tests that pin what this changes (all stay as they are)
- `SculptedReplayOracleTests`: Play Again from defeat, watching and closed results; refuses unrelated seats.
- `MatchResumeEditModeTests`, `MatchLaunchEditModeTests`: join, pending and failure generations; Play Again keeps Training.
- `SculptedEnvironsTests`: camp accent names, counts and pitch.
- `SculptedFieldTests.DeliveryAcrossFogShowsOnlyTheHatchingShell`: props under fog stay hidden.
- `LaunchScreenEditModeTests`: backdrop map and drift (pure functions).
- `SculptedReceiptsTests`: chest ink, no redeal after hiding.
- `SurfaceFxEditModeTests`: surface effect behaviour.

## Oracle files (read-only for implementers)
- `client-unity/UnityProject/Assets/Tests/Editor/ClientSessionOracleTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/ClientSessionOracleTests.cs.meta`
- `docs/backlog/packets/P-CLIENT-SESSION-1.md`

## 9. Validation commands
- `Unity -batchmode -projectPath client-unity/UnityProject -runTests -testPlatform EditMode -testFilter "Roguehalla.Client.Tests.ClientSessionOracleTests;Roguehalla.Client.Tests.SculptedReplayOracleTests;..."`
- `scripts/gate.sh --quick --base agent/claude/WORLD-1`

## 10. Risk and suggested model tier
Sonnet: six small, separate client fixes.

## 11. Known traps
- In edit mode `OnDestroy` does not run for a manually woken `ArenaView`; release it explicitly, and do not call
  `Object.Destroy` there.
- A backdrop arena has its own `Light2D`s; the host arena's global light must stay the only enabled one on rebuild.
- Fault seams: an exception from either stage must dispose what was already built.

## Notes from previous attempts
Attempt 1 was rejected: releasing the backdrop destroyed the shared particle textures, and a resume could build the backdrop over a
live match. Attempt 2 fixed both and needed `View/Atmosphere/AtmosphereParticles.cs` and `Tests/Editor/ClientSessionBackdropTests.cs`,
which are added to the write scope here. The review's one note (a backdrop built during a pending join takes the match's water ripples
away when it is released) is closed by the coordinator with `NoBackdropIsBuiltWhileAJoinIsPending`.
