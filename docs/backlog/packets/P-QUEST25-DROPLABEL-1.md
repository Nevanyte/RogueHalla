# P-QUEST25-DROPLABEL-1 — Keep ground rewards legible at one location

## 1. ID and outcome

P-QUEST25-DROPLABEL-1 serves phase 3 items 16 and 16a. Show one
ground marker when more than one reward falls at the same spot.
Keep both spell names legible. The owner requested visual checks
of every award and clear quest directions on smaller screens.
The manager released this display scope on 2026-12-20.

## 2. Dependencies

Base 9d154539a01c271b21817cea610f34647d4cf96b. The sealed Grand04
client and the joined source have the same WorldMarks.cs. Three
Lost Brother inventory choices put two rewards at the identical
coordinates. The text overlaps on the field. With room for a
spell, the nearby pickup menu shows the names separately.

## 3. Relevant legacy paths

- packages/client/src/render/QuestView.ts draws quest labels and
  checks whether a location is visible.
- packages/client/src/render/interact.ts presents nearby props.
- crates/rh-sim/src/quests/board/rewards/inventory.rs assigns the
  current drop positions on the server.
- crates/rh-protocol/src/state.rs limits one view to 256 drops.

## 4. New paths

Add QuestDropLabelTests and its Unity metadata to the Editor test
assembly. No new runtime file.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-DROPLABEL-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestDropLabelTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestDropLabelTests.cs.meta
- client-unity/UnityProject/Assets/Scripts/Presentation/WorldMarks.cs

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6 and D9.
Use only visible, delivered drops and the existing award names.
The independent model study is P-SCULPTED-DROPSTACK-1.

## 7. Behaviour to preserve

Preserve single labels, glyph anchors, visibility, pooling, combat
fades and the stored fade while presentation is paused. Keep the
pickup menu, map, item IDs, charges, positions and rules unchanged.
The presenter cannot grant, move or select an item.

## 8. Acceptance checks

- First reproduce the two names drawn over one another in the
  unmodified presenter. Exercise BlindRage and StillMind, both
  replacements, repeated spells and a change of order.
- Keep one glyph at each exact location, one bounded plate with
  two separate lines in drop index order and a count of further
  items. Check the longest relevant names, three and 256 items,
  nonadjacent drops, distinct points and removal.
- Check fog, hidden and inactive frames, combat clearance,
  reduced motion and warmed allocation counts. Recheck the three
  full-inventory cases in a muted Web player when available.

## 9. Validation commands

Run Unity -noaudio -batchmode -nographics -runTests -testPlatform
EditMode -testFilter QuestDropLabelTests before and after the
display patch. Include WorldLabelsEditModeTests and the existing
quest regressions in the focused repeat. When the manager releases
a gate slot, use scripts/gate.sh --quick --base 9d154539a and
scripts/gate.sh --base 9d154539a --oracle packet/P-QUEST25-DROPLABEL-1
for a packet run or the approved cumulative gate with a separate
oracle and scope check.

## 10. Risk and suggested model tier

Local Unity display. Use the current development model.

## 11. Known traps

The wire supplies double positions and unique indices. A float
round trip can merge distinct spots. A pooled marker can change
from two names back to one or disappear. Do not retain old text,
advance a hidden fade or allocate a fresh string on every frame.
