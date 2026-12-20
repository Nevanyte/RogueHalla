# P-SCULPTED-REWARDVIEWPORT-1

## ID and outcome

P-SCULPTED-REWARDVIEWPORT-1 serves Phase 3 item 16. Keep the single live camp-reward strip under the tactical map across resizing. Attach its position and visible portion to the real compact scroll content.

## Dependencies

Private 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 pins Grand03 tree 3c05f96585ac990260e5861bce69448e10f660d3. Reproduce on the unchanged client before the correction.

## Relevant legacy paths

packages/client/src/main.ts starts the arena. Existing CampAmountKey, public camps and TacticalMapController define the Unity map facts and drawing surface. The legacy map input and the public player state are unchanged.

## New paths

- docs/backlog/packets/P-SCULPTED-REWARDVIEWPORT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/RewardViewportOracleTests.cs and .meta

## Exclusive write scope

The new paths plus these runtime files.

- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.CompactKey.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Wayfinding.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008, the existing SculptedWayfindingTests, CompactMapReadabilityEditModeTests and CompactMapFailingOracle. No server, prediction, input, quest, text or map-plane changes.

## Behaviour to preserve

One public fact per fixed reward. The same physical cells move back to Key on wide screens. The compact list still scrolls under its original heading, from Next step to the delivered contacts. The text and underlying ink must respect the actual viewport. Tab close and reopen retains the scroll offset and clipping. Planning and classic layouts remain available.

## Acceptance checks

Reproduce the failure before implementation. Exercise all nine cells and their graphics along the scroll path. Include full and partial clipping, reopening, both text sizes, high pixel ratio and a wide restore. At 960×600 100% with the nine-camp fixture all nine icons remain fully visible through all 49 stops. Keep that behaviour. At 960×540 100% require partial and full clipping in the same column. The measured control cases also cover 640×400 and 960×600 enlarged. Keep all original fixtures byte-identical.

## Validation commands

- Unity EditMode filter RewardViewportOracleTests before and after, then the compact map, camp, wayfinding and Tab map suites.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-REWARDVIEWPORT-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-REWARDVIEWPORT-1 with private PostgreSQL.

## Risk and suggested model tier

Focused Unity presentation correction. Review with a native canvas and the existing browser scroll sequence.

## Known traps

A visible second strip duplicates public facts. Moving the real strip out of its parent breaks resize. A disconnected unmasked panel covers controls, and stale culling after wide restore can hide the reused cells.
