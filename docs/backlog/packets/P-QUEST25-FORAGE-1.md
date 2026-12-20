# P-QUEST25-FORAGE-1 — Keep the forager marked while carrying feed

## 1. ID and outcome

P-QUEST25-FORAGE-1 serves phase 3 items 16 and 16a. In a direct Web match
the map said "Feed the Warren Forager" and "Here" at a spare feed pickup,
more than a thousand units from the forager. Use the destination supplied
by Rust for the HUD, the map pin and the primary field sculpture.

## 2. Dependencies

P-QUEST25-CARDTEXT-1 at 9fd1fdf67 and P-QUEST25-SCENES-1.

## 3. Relevant legacy paths

The legacy packages have no matching Feed or Hunt direction. Follow
crates/rh-sim/src/quests/board/attempts/directions.rs and the server's
per-owner order of objectives for this quest.

## 4. New paths

One engine-free C# test file. No new state or wire fields.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-FORAGE-1.md
- client-unity/RoguehallaNet.Tests/QuestForageOracleTests.cs
- client-unity/RoguehallaNet/Net/Ui/QuestDirection.cs
- client-unity/UnityProject/Assets/RoguehallaNet/Net/Ui/QuestDirection.cs via sync-net.sh

## 6. Contracts and references

C-OBS, R-AUTH, D9. Use only the owner's current observations.

## 7. Behaviour to preserve

Keep the nearby gather button available and preserve the handling of
other multi-site quests, including Ember Walk. Rust controls interactions,
orders the objectives and alone decides what the player is carrying.

## 8. Acceptance checks

- A spare pickup stays usable while the map keeps pointing to the forager.
- The actual contact shows arrival at the first matching objective, even
  with unrelated quests listed first. Gathering still works at its own pin.
- Replay a spare pickup in muted Unity Web and check the caption and field.

## 9. Validation commands

Run dotnet test client-unity/RoguehallaNet.Tests --filter FullyQualifiedName~QuestForageOracleTests.
Run scripts/gate.sh --quick --base 9fd1fdf67 on the test branch and
scripts/gate.sh --base 9fd1fdf67 --oracle packet/P-QUEST25-FORAGE-1 on the fix.

## 10. Risk and suggested model tier

Low, presentation only. Use the current development model.

## 11. Known traps

The forager only leads the list while the player has feed and the actor
is available. Treat the server's ordering as authoritative in every state.
Do not identify the actor from English text or from distance.
