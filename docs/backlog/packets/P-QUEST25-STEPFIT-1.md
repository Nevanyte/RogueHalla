# P-QUEST25-STEPFIT-1 — Clear minimap directions beside a quest action

## 1. ID and outcome

P-QUEST25-STEPFIT-1 serves phase 3 items 16 and 16a. Keep the full
quest step clear of the active prompt when a player chooses a small
minimap. The owner requested clear steps on smaller screens. The
manager released this four-file study on 2026-12-20.

## 2. Dependencies

Base fb5ff005c44b397818abc341e3e28e4a5c9698b0 with PAIRLABEL,
PROMPTFIT and CHESTSEAM. Grand04 with Grand-Draft02 reproduced a
27 × 14 pixel intersection over the right button at 640 × 400
with 150% text and the 75% minimap. The 100% control was clear.
Retain the original player and both sets of evidence.

## 3. Relevant legacy paths

- packages/client/src/view/viewport.ts defines overlay scale.
- packages/client/src/ui/questLog.ts presents the quest steps.
- packages/client/src/render/interact.ts draws nearby props.
- crates/rh-sim/src/quests/board/attempts/choices.rs supplies the
  parcel action in the current quest system.

## 4. New paths

Add QuestStepFitTests and its Unity metadata in the Editor test
assembly. No new runtime file.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-STEPFIT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestStepFitTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestStepFitTests.cs.meta
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Quest.cs

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6 and D9. Presentation
only. Use the existing observed instruction, bearing and controls.

## 7. Behaviour to preserve

Keep both hit areas, the action tuple, travel priority and map
gestures. Preserve every word and existing text size. Keep the
strip passive, clear of feedback, and restore its usual layout
when space returns. Keep server decisions and prediction intact.

## 8. Acceptance checks

- Reproduce the intersection in the actual Unity HUD before changing
  production code. Compare Smuggler's Run, Letters, Two Banners and a
  long instruction with a 75% and 100% map at normal and 150% text.
  Include 640 × 360, 640 × 400 and larger screens.
- Check both controls, click-through, restored placement, bearing
  and complete instruction. Preserve the other HUD regressions.
- Revisit the three contacts in the muted paired Web player on
  release of a compatible build.

## 9. Validation commands

Use Unity -noaudio -batchmode -nographics -runTests -testPlatform
EditMode -testFilter QuestStepFitTests first. Repeat alongside the
existing prompt, map, layout and quest regressions. In the approved
gate slot run scripts/gate.sh --quick --base fb5ff005c and
scripts/gate.sh --base fb5ff005c --oracle packet/P-QUEST25-STEPFIT-1.

## 10. Risk and suggested model tier

Local display only. Use the current development model.

## 11. Known traps

Transformed button bounds include extra caption height and scaled
parents. Recheck when focus changes without a new direction. A
resized map can reuse the same step. Avoid steady-frame allocations.
