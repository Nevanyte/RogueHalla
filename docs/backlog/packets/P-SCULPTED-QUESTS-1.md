# P-SCULPTED-QUESTS-1

## ID and outcome

P-SCULPTED-QUESTS-1 serves phase 3 items 16 and 16a, D10.
Carry the brush-and-seal theme into quest offers, tracking, journal and Sentenced hunt. Keep urgent deadlines and action controls legible across screen sizes.

## Dependencies

codex/sculpted-ledger at efa722a00.

## Relevant legacy paths

- packages/client and packages/shared for quest objectives, accept and abandon flow, tracked progress and the Sentenced hunt. See packages/client/src/ui/questDialog.ts, questLog.ts, questModel.ts and sentencedHuntHud.ts.
- client-unity/UnityProject/Assets/Scripts/UI/QuestOfferCard.cs
- client-unity/UnityProject/Assets/Scripts/UI/QuestJournalView.cs
- client-unity/UnityProject/Assets/Scripts/UI/QuestTrackerView.cs
- client-unity/UnityProject/Assets/Scripts/UI/SentencedHuntPanel.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestOfferEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestJournalDetailsEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestTrackerEditModeTests.cs

## New paths

QuestInk artwork and presentation helpers, a failing brush frame test, and focused interaction and readout checks.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/QuestInk
- Scripts/UI/QuestInk*.cs, QuestOfferCard.cs, QuestJournalView.cs, QuestTrackerView.cs and SentencedHuntPanel.cs
- Tests/Editor/SculptedQuests*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Preserve delivered objectives, disclosed identities, quest eligibility, the shared accept latch, journal selection, keyboard focus, the abandon confirmation, the tracker limit and the hunt’s existing dispatch conditions. Keep the 2D comparison mode available.

## Acceptance checks

- Demonstrate the missing edge and confirm installation in the 3D path.
- Check accept, track, abandon, status and unavailable states on local fixtures.
- Render multiple resolutions, text at 150% and full labels in the native controls. Check the WebGL build and local match interactions.

## Validation commands

- scripts/gate.sh --quick --base efa722a00 on the packet branch
- scripts/gate.sh --quick --base efa722a00 --oracle packet/P-SCULPTED-QUESTS-1
- scripts/gate.sh --base efa722a00 --oracle packet/P-SCULPTED-QUESTS-1 with local Postgres

## Risk and suggested model tier

Misplaced seals, hidden text on long offers, player visibility, stale selection and accidental pointer interception. Unity presentation.
