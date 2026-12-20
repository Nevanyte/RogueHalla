# P-QUEST25-COMPACT-1 — Brush search and small-screen quest journal

## 1. ID and outcome

P-QUEST25-COMPACT-1 serves phase 3 items 16 and 16a. Keep the quest
journal readable on a smaller screen. Help a player finish a hidden
token search when a region contains fewer than three bushes.

## 2. Dependencies

Private Grand draft with P-QUEST25-GRANDGUIDE-1 layered on top of
P-QUEST25-ENAMEL-1. The 640 × 400 Grand01 game shows seven offer rows
using eight-pixel lettering in a 486 × 318 window. The recorded run of
Whispers in the Brush found the last token beyond Rime while the
expanded map kept recommending Rime at two of three.

## 3. Relevant legacy paths

- packages/client/src/ui/questDialog.ts describes the quest card.
- crates/rh-sim/src/quests/board/placement.rs lines 434–460 prefer
  Rime bushes and use other regions as needed. The workbook asks for
  bushes, without requiring all three to be in a single region.
- QuestTrackerView.Draw and TacticalMapController.ShowQuestStep
  already use the common QuestDirection.Step. The full map appends
  the key in QuestMapGuide. The journal shows the raw server step.

## 4. New paths

One short display fixture. Reuse the existing UI components,
disclosed rows, brush marks, display metrics and confirmation APIs.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-COMPACT-1.md
- client-unity/RoguehallaNet/Net/Ui/QuestDirection.cs and QuestMapGuide.cs
  and their sync-net.sh copies under UnityProject/Assets/RoguehallaNet
- client-unity/RoguehallaNet.Tests/QuestDirectionTests.cs
- client-unity/UnityProject/Assets/Scripts/UI/QuestInkType.cs
  and QuestJournalView.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestCompactTests.cs
  and its .meta

## 6. Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D2, D5, D6 and D9.
All location and progress data remain owner-scoped and server driven.

## 7. Behaviour to preserve

Keep unknown targets hidden. A revealed point, actual interaction,
closed gates and a ready row take precedence. Keep the usual journal
size on large displays. Retain pointer targets, settings and reflow.
Leave common player tabs, global layout and map rendering unchanged.

## 8. Acceptance checks

- With two hidden tokens collected and no revealed point, all directions
  invite the player to check bushes beyond Rime. A disclosed objective
  supersedes that copy. The search step fits the uncut HUD text budget.
- At 640 × 400 give the journal at least 30% more physical text scale
  and use the visible space without pushing its edges off screen.
  Moving to a large screen restores the standard bounds.
- Inspect recorded web inputs, map, journal, selection and clearing on
  the paired draft at 640 × 400 and 960 × 600, including larger text.

## 9. Validation commands

Run dotnet test client-unity/RoguehallaNet.Tests and the muted
QuestCompactTests, QuestJournal, QuestScenes and SculptedQuestsTests.
Check the synchronized copies with bash client-unity/sync-net.sh --check.
Run scripts/gate.sh --quick --base d2bfff427 for the oracle and
scripts/gate.sh --base d2bfff427 --oracle packet/P-QUEST25-COMPACT-1
on the implementation.

## 10. Risk and suggested model tier

Presentation only. Use the current development model.

## 11. Known traps

A grass glyph identifies a public bush. It does not guarantee a token.
Avoid revealing how many regions are needed or which bushes contain
hidden objects. A smaller virtual rect increases wrapping. Preserve
scrolling and leave the close, turn-in and abandon areas accessible.
