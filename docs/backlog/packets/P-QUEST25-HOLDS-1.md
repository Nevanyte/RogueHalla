# P-QUEST25-HOLDS-1 — Show elapsed time while holding position

## 1. ID and outcome

P-QUEST25-HOLDS-1 serves phase 3 items 16 and 16a. Keep the minimap
instruction consistent with the HUD during meditation and guard duty.

## 2. Dependencies

P-CARD-SPLASH-PARITY-1 at 319cbf9e0, including P-QUEST25-SCENES-1.
In muted Unity matches Stay a While showed north at 20/30 seconds and
Hold the Fort showed west at 0/35, then "Here" at 25/35 after moving
deeper into the guard house. Moving during meditation or leaving the
guard house can cost the player their progress.

QuestScenesOracleTests checks that the minimap caption is passive.
QuestTrackerTests.Progress checks the 30 and 35 second totals, and
that a ready quest says "Turn in". Neither test reads the bearing
beside a hold instruction.

## 3. Relevant legacy paths

- packages/client/src/ui/minimapLayout.ts lines 1–16 describe mark placement.
- crates/rh-sim/src/quests/board/attempts/directions.rs supplies both
  hold instructions. The server publishes whole seconds of progress.
- client-unity/RoguehallaNet/Net/Ui/QuestDirection.cs supplies the same
  current step to the HUD and both maps.

## 4. New paths

A Unity EditMode test and its asset metadata.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-HOLDS-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestHoldBearingTests.cs and its .meta
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Quest.cs

## 6. Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D2, D5, D6 and D9. Use the
server's instruction and owner progress. Do not infer occupancy,
contestants or the passage of time from the client.

## 7. Behaviour to preserve

Leave the objective pin, journal, navigation, interaction ranges and
input unchanged. Keep the HUD progress fraction and return directions.

## 8. Acceptance checks

- Show the confirmed elapsed seconds in the bearing slot during either
  hold, including zero. Pause the display when progress stays unchanged.
- Show normal bearings again after interruption or on the return leg.
  When there is no pin, clear the bearing as usual.
- Check both routes in a muted Web build at normal and large text sizes.

## 9. Validation commands

Run QuestHoldBearingTests and the map and scene tests in Unity EditMode.
Run scripts/gate.sh --quick --base 319cbf9e0 on the test branch and
scripts/gate.sh --base 319cbf9e0 --oracle packet/P-QUEST25-HOLDS-1 on
the implementation.

## 10. Risk and suggested model tier

Low. Presentation only. Use the current development model.

## 11. Known traps

The server can confirm a hold before the first whole second. The
point stays present during both holds. A quest can also have progress
on a different step. Treat an unknown instruction as ordinary navigation.
