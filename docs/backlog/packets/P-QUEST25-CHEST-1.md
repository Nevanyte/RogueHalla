# P-QUEST25-CHEST-1 — Explain how to reach a dropped reward

## 1. ID and outcome

P-QUEST25-CHEST-1 serves phase 3 items 16 and 16a. Tell a player who
defeats an elite from outside the loot ring to move closer to the chest.

## 2. Dependencies

P-QUEST25-FORAGE-1 at a37080049. In a muted Web match the Barrow Archer
dropped a chest at (4496, 4784). The player at (4251, 4822) had first
pick. All three options and the title read unavailable. In Elite Slayer
the choices changed from enabled to unavailable on the way to the giver.

## 3. Relevant legacy paths

- packages/client/src/ui/chestPanel.ts lines 1–13 use the last confirmed
  player position and limit keyboard picks to a focused chest.
- crates/rh-sim/src/reward_chests/observer.rs supplies the current player's
  pick state, eligibility and first-pick window.

## 4. New paths

A Unity EditMode test with its asset metadata.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-CHEST-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestChestRangeOracleTests.cs and its .meta
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Chest.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.cs

## 6. Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D2, D5, D6 and D9. Follow the
existing WorldIndicatorRules.ChestRange used to draw the ring.

## 7. Behaviour to preserve

Keep the visible panel, expiry, first pick, keyboard focus, choice and skip
interactions, paid receipt and loot art. Only Rust can permit a pick.

## 8. Acceptance checks

- Outside the ring, an unopened offer with disabled choices says to move
  closer. Returning inside updates the title even if CanChoose stays false.
- A delivered choice, skip, or open offer takes precedence. Do not prompt
  a dead player or a viewer without a position to move.
- Exercise the muted Web HUD on an actual kill and verify the ring and
  the choice prompt without changing the quest reward or selection rules.

## 9. Validation commands

Run QuestChestRangeOracleTests and the receipt and trophy tests in
Unity EditMode. Run scripts/gate.sh --quick --base a37080049 on the
test branch and scripts/gate.sh --base a37080049 --oracle packet/P-QUEST25-CHEST-1
on the implementation.

## 10. Risk and suggested model tier

Low. Only the presentation changes. Use the current development model.

## 11. Known traps

The countdown can be visible beyond the ring. A disabled offer inside the
ring may reflect another player's priority, line of sight or delivery time.
The title must never promise that moving will make a choice valid.
