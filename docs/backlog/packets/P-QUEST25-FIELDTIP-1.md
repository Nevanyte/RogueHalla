# P-QUEST25-FIELDTIP-1 — A firing tip in the Warden journal

## 1. ID and outcome

P-QUEST25-FIELDTIP-1 serves phase 3 items 16 and 16a. Tell players
which weapons cross the fence and how to recover if the Warden
heals. Owner's local visual review via the manager on 2026-12-20.

## 2. Dependencies

Grand02 combined client b947de843 and the Grand-Draft02 server.
On Grand-005 the same bow fired from (3952,206) produced 134 returns
to the initial health band. From (3936,226) the target was defeated.
The advice describes a tactic. It gives no guarantee of a clear.

## 3. Relevant legacy paths

- packages/shared/src/mobs.ts defines the camp leash.
- packages/shared/src/constants.ts contains the healing radius.
- crates/rh-sim/src/quests/board/placement.rs selects the firing lane.
- crates/rh-sim/src/systems/mob_ai.rs steers the target and returns home.

## 4. New paths

No new runtime file. Add one optional field to the existing scrolling
journal with a focused fixture in its current edit-mode test class.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-FIELDTIP-1.md
- client-unity/UnityProject/Assets/Scripts/UI/QuestJournalView.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestJournalPolishEditModeTests.cs

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9.
Use only the selected row's disclosed ID and progress flags.

## 7. Behaviour to preserve

No rule, target, movement, weapon, healing, map, input, UI control or
protocol change. Preserve all delivered descriptions and the priority
of the current objective. No borrowed text on a different selection.

## 8. Acceptance checks

- The Warden offer and active journal display the bow and wand advice
  followed by what to try if the target heals.
- The tip clears for a ready row, a completed or expired offer and a
  new selection. The reward and server objective remain verbatim.
- Other quests retain the old layout and no additional button.
- Review scrolling, contrast and clearance in muted Grand03 at 640 × 400
  and 960 × 600 when a combined player is available.

## 9. Validation commands

Run the new journal edit-mode tests red first in Unity with -noaudio.
Run QuestJournal, QuestCompactTests and QuestEnamelTests after the change.
Run scripts/gate.sh --quick --base bbd0e361e and
scripts/gate.sh --base bbd0e361e --oracle packet/P-QUEST25-FIELDTIP-1.

## 10. Risk and suggested model tier

Display copy only. Use the current development model.

## 11. Known traps

Do not hard-code a coordinate. One fixed position can behave differently
for other approach paths. Never encourage a player to cross the fence.
Keep the award reachable when text is enlarged.
