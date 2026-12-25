# P-QUEST25-BONUSES-1 — Inspect bonuses without attacking

## 1. ID and outcome

P-QUEST25-BONUSES-1 serves phase 3 items 16 and 16a. Make the in-match
Cards & mob bonuses summary usable while checking quest rewards.

## 2. Dependencies

P-QUEST25-SCENES-1 at adb30ffc4. The muted Web player sent attack and
release for a click on the summary after The Bargain and Tuber Eats.

## 3. Relevant legacy paths

- packages/client/src/ui/hud.ts:110–111,137,202 provides the expandable summary.
- packages/client/src/ui/mobStatsHud.ts provides the bonus readout.

## 4. New paths

A Unity EditMode test and its asset metadata under Assets/Tests/Editor.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-BONUSES-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestBonusInputOracleTests.cs and its .meta
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Legacy.cs

## 6. Contracts and references

C-INPUT, C-OBS, C-PARITY, R-AUTH and D1, D2, D5, D6, D9. Retain the
existing pointer routing in MatchHud.Features.cs and MatchClient.cs.

## 7. Behaviour to preserve

Rust owns all rewards and combat. Keep the current card stacks, counters,
full build shortcut, UI scale, player controls and GAINED fold preference.

## 8. Acceptance checks

- The summary accepts a pointer click with GAINED folded or expanded.
- Opening and closing it moves adjacent panels with the plate.
- A Web click on the summary opens the details without sending an attack.
- Verify again with muted Unity Web playback after each passive award.

## 9. Validation commands

Run QuestBonusInputOracleTests and LeftEdgeFoldEditModeTests in Unity EditMode.
Use scripts/gate.sh --quick --base adb30ffc4 on the test branch.
Use scripts/gate.sh --base adb30ffc4 --oracle packet/P-QUEST25-BONUSES-1
for the implementation.

## 10. Risk and suggested model tier

Low. A small change to a shared click target requires a real pointer test.
Use the existing development model.

## 11. Known traps

Calling Button.onClick directly bypasses raycasting. Disabled background
images pass clicks through the text to combat. The button must stay visually
transparent and cover only its own row.
