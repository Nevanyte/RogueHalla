# P-QUEST25-PAIRLABEL-1 — Legible quest actions beside travel cannons

## 1. ID and outcome

P-QUEST25-PAIRLABEL-1 serves phase 3 items 16 and 16a. Make the quest
caption readable next to a focused pickup. The owner requested clear
directions on smaller screens. The manager released this isolated
post-draft study on 2026-12-20.

## 2. Dependencies

Grand03, client tree 5eda65d8193470b7c860da37352ecbc9a141698c, and
Grand-Draft02. The paired Smuggler's Run prompt at (1904, 4112) put
the full action and title in one small line at 640 × 400, despite
room for a second. Keep the frozen review build intact.

## 3. Relevant legacy paths

- packages/client/src/view/viewport.ts defines the overlay scale.
- packages/client/src/render/interact.ts draws interactable props.
- crates/rh-sim/src/quests/board/attempts/choices.rs supplies the
  parcel action in the current quest system.

## 4. New paths

Add QuestPairLabelTests in the Unity Editor test assembly. No new
runtime dependency or asset.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-PAIRLABEL-1.md
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestRewards.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestPairLabelTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestPairLabelTests.cs.meta

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6 and D9.
Use the existing caption, quest actions and pickup focus.

## 7. Behaviour to preserve

Keep the quest name, action, key labels, action picker, quest handle
and target. F keeps its pickup priority. Preserve the two independent
hit areas, minimap clearance, unpaired state and steady frame cost.
No change to rules, network traffic, map, art or protected files.

## 8. Acceptance checks

- Measure the actual glyphs of Take the parcel beside a travel cannon
  on the live HUD at 640 × 400 and 960 × 600. The narrow presentation
  uses the available second line, with legible type at both normal
  and enlarged text. Keep visible letters clear of Click and inside
  the button. Check a longer action and a switch back to a lone prompt.
- Use both buttons and inspect the separate outgoing commands.
- Run the existing prompt, action row, layout, quest and allocation
  regressions. Recheck the shared location in a muted follow-up player
  if a combined build is released.

## 9. Validation commands

Use the Unity Editor with -noaudio -batchmode -nographics -runTests
-testPlatform EditMode -testFilter QuestPairLabelTests for the red
test and repeat alongside the regression fixtures after the change.
Run scripts/gate.sh --quick --base 46d194f6a and
scripts/gate.sh --base 46d194f6a --oracle packet/P-QUEST25-PAIRLABEL-1
in the coordinated validation queue.

## 10. Risk and suggested model tier

Local display only. Use the current development model.

## 11. Known traps

A preferred width can include the key inset after wrapping at the
full width. Inspect final line count, transformed glyph bounds and
effective text size. No duplicate text or change to the action tuple.
Consider the feedback strip above the lane before changing height.
