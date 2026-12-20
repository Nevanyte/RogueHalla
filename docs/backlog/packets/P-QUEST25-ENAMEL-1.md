# P-QUEST25-ENAMEL-1 — Sculpted quest signs and permanent awards

## 1. ID and outcome

P-QUEST25-ENAMEL-1 serves phase 3 items 16 and 16a. Match the quest
offer and journal illustration to the articulated 3D sign for all 25
quests. Give the seven permanent grants legible, distinct silhouettes.

## 2. Dependencies

This private local draft starts from 6352826ad. It pairs Grand-Draft01
(b8399e11c server tree) with the released Assets Draft01 client
(bcd175d9d client-unity tree) and the nine quest packet briefs. The
two clients' map layout edits were reconciled in that release.
No canonical admission or shared asset edits are in scope.

The deployed paper motifs in the study use a skull for both
Smuggler's Run and Barrow Run. Warm Coat is a folded rectangle, and
several awards reuse a quest motif. The original 13 Quest Goods are
keyed to different definitions. FieldObjects.Quests.cs currently
presents each board award with the general Seal collection.

SculptedQuestsTests.cs lines 85–118 assert the 25 definition suffixes,
unique marks, command silence and clearing. SculptedHallTests.cs
lines 126–142 protect the original lookups. QuestScenesMotionTests.cs
lines 280–319 pin a fixed and a moving mesh per quest, volume, fog,
calm, reuse and disposal. Lines 338–354 require a reliable award notice
and preserve both Lost Brother seals. No expectations change.

## 3. Relevant legacy paths

- packages/client/src/ui/questDialog.ts lines 1–2 describe the offer.
- crates/rh-sim/src/quests/board/placement.rs lines 305–310 and 576–625
  supply locations, including contact sites without additional actors.
- client-unity/UnityProject/Assets/Scripts/UI/PaperHallSelectors.cs
  lines 282–351 identify the reward and quest art.
- The scene timing and the state of each contact stay in the existing
  FieldObjects.Quests.cs, under Presentation/Fieldwork.

## 4. New paths

QuestArt includes original geometry for the Enamel shader and a small
sheet of rendered motifs. Add selectors for the signs and illustrations
and an EditMode test exercising resource selection and disposal.

## 5. Exclusive write scope

All paths below are relative to client-unity/UnityProject/Assets except
the brief at docs/backlog/packets/P-QUEST25-ENAMEL-1.md.

- Resources/QuestArt/** and Resources/QuestArt.meta
- Scripts/Presentation/Fieldwork/FieldBook.cs, FieldObjects.Quests.cs,
  QuestCarving.cs, QuestCarving.Models.cs, QuestCarving.Enamel.cs and
  its .meta
- Scripts/UI/QuestOfferCard.cs, QuestJournalView.cs, QuestEnamel.cs
  and its .meta
- Tests/Editor/QuestEnamelTests.cs and its .meta

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY and D1/2/5/6/9. Only presentation of
previously delivered facts changes. Reuse the existing RHF2 reader and
field shader. The mesh palette is authored in sRGB.

## 7. Behaviour to preserve

Keep existing icon keys, regional rigs, order of actions, notice
matching, animation lifetime, the reliable pair of draughts, public
visibility, held progress and controller input. Preserve calm mode,
the passive HUD, classic presentation and existing art as fallback.
Do not turn a location into a new actor or an undisclosed pickup.

## 8. Acceptance checks

- Prove that all seven owner awards use original three-dimensional
  models and dispose with the arena. Equipped spells keep their own
  lookups. Quiet and unknown messages show no permanent award.
- Give every board sign and secondary form an individual model with a
  separate articulated part. The offer and journal use the same motif.
- Inspect compact-scale illustrations, contrast and motion among the
  new landmarks in muted play. Check the 25 routes, reward effects,
  held progress and stale state separately. A model preview alone is
  insufficient for the final game verdict.

## 9. Validation commands

Run QuestEnamelTests, QuestScenesMotionTests, QuestScenesOracleTests,
SculptedQuestsTests and SculptedHallTests in muted Unity EditMode.
Run scripts/gate.sh --quick --base 6352826ad on the test branch and
scripts/gate.sh --base 6352826ad --oracle packet/P-QUEST25-ENAMEL-1
on the implementation. Use a private server and a muted local client.

## 10. Risk and suggested model tier

Moderate. Pay particular attention to the low graphics setting, memory
use and labels at short window heights. Current development model and
independent local review by the project coordinator.

## 11. Known traps

A quest and its award can have the same name. A lost or expired row
does not imply a reward. Contacts are public points with no implicit
combat or collision. Do not reuse caster icons for permanent bonuses.
Keep dormant models out of runtime memory and avoid shared asset churn.
