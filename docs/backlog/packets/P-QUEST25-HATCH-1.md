# P-QUEST25-HATCH-1 — Animate the Rebirth Egg across public pickup renewals

## 1. ID and outcome

P-QUEST25-HATCH-1 serves phase 3 items 16 and 16a. In two generated
Gatecrasher raids the same visible shell went from planted to hatching
between ticks 140 and 141. Its handle changed from 7 to 13 or 14. The
painted plates jumped straight to the raised pose. Render the existing
short opening motion once for this observed transition.

## 2. Dependencies

P-SCULPTED-HATCH-1 at a0ca6695d. This follow-up applies to that artwork.
The observed Gatecrasher trial also exercises the quest presentation
from P-QUEST25-SCENES-1. No change to another branch is required.

## 3. Relevant legacy paths

The legacy K1 reward model in packages/ predates this quest. DEV-040 and
the Top 25 spell design govern. See crates/rh-sim/src/item_view.rs at
460–477 and 546–598 for the public shell flag and replacement of the
whole block of pickup handles on a changed cue. See
crates/rh-sim/src/quests/board/special/egg.rs for visibility and revival.

## 4. New paths

One EditMode test class and its metadata. Use real collection ticks and
the delivery sequence captured on the local server.

## 5. Exclusive write scope

This packet and these paths below client-unity/UnityProject/Assets only.

- Tests/Editor/QuestEggRenewalTests.cs and its .meta
- Scripts/Presentation/Fieldwork/HatchInk.cs
- Scripts/View/ArenaView.cs

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10.
The approved hatch is visual. The client must never infer a death,
select a target or schedule a resurrection from these cues.

## 7. Behaviour to preserve

Keep the articulated mesh, existing opening curve, glow, ring, ground
position, sorting, culling, reduced motion, pooling and first sight
rules. Use only public rows to recognize the same visible effect.
A presentation cue cannot change a handle or carry a pickup command.
Keep chest and reward keys separate.

## 8. Acceptance checks

- See a closed shell and the next public hatching row at the same point
  under the two real renewal sequences. Start at zero rotation, show a
  partial lift and settle at the already published open pose.
- Starting in the open state, returning to view, ambiguous stacked eggs,
  a different point, stale samples or entering a different map cannot
  start a lift. A renewal during opening must not restart it.
- Run the existing hatch and field tests untouched. Inspect both natural
  and reduced motion in muted Unity Web replays. Check the final removal
  and the owner returning at the original spot with the weapon intact.

## 9. Validation commands

Use scripts/gate.sh --quick --base a0ca6695d for the Unity-only test
branch. Run the focused EditMode suite. On the implementation add
--oracle packet/P-QUEST25-HATCH-1 and run the quick and full checks,
including local PostgreSQL. Compare the two original player views in
the Web build with the quest fixes applied in an isolated export.

## 10. Risk and suggested model tier

Medium. Use the current Unity development model. The same ring and the
same mesh pool serve other props. Keep the public pickup system unchanged.

## 11. Known traps

A handle names a specific offer. It normally changes when the egg
starts to open and can also change while it remains open. The animation
is a response to a public change at an unambiguous visible point. A
first sighting must display the current state immediately.
