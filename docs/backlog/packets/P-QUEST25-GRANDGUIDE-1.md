# P-QUEST25-GRANDGUIDE-1 — Explain how to use each equipped quest reward

## 1. ID and outcome

P-QUEST25-GRANDGUIDE-1 serves phase 3 items 16 and 16a. A player who
has earned a spell should know where to aim and how to use it.

## 2. Dependencies

P-QUEST25-ENAMEL-1 at 930509bab pairs the released Grand01 client and
server sources with the new quest artwork. Carry forward the paused
P-QUEST25-CASTGUIDE-1 oracle at 7afdad325 onto this pair.
In a prior muted Web match the Hold the
Fort giver stood on the east edge. Aiming at the wall preserved the
Turret charge without placing a turret. In a second match aiming at
nearby open ground placed the turret. The hover panel showed only
the hotkey, name, charge and time in both cases.

## 3. Relevant legacy paths

- packages/client/src/ui/ contains the legacy controls.
- crates/rh-sim/src/quests/board/rewards/awards.rs identifies spells.
- casts.rs, effects.rs, effects/terrain.rs and ../special/ in that
  directory define targeting and consumption for the board rewards.
- Unity MatchClient.ReadInput uses the cursor and the visible actor
  for Shift and Q. The tooltip is passive.

## 4. New paths

QuestSpellGuide.cs and its Unity asset metadata. Add tests to the
existing full HUD fixture.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-GRANDGUIDE-1.md
- client-unity/UnityProject/Assets/Tests/Editor/AbilityRowEditModeTests.cs
- client-unity/UnityProject/Assets/Scripts/UI/HudIconHint.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestRewards.cs
- client-unity/UnityProject/Assets/Scripts/UI/QuestSpellGuide.cs and its .meta

## 6. Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D2, D5, D6 and D9.
Use the delivered award only. No new input, target selection,
prediction, success signal or change to the server.

## 7. Behaviour to preserve

Keep tile labels, charge and cooldown text, choice summary and the
steady-frame allocation budget. Keep unrelated HUD hints unchanged.

## 8. Acceptance checks

- Show concise casting guidance on all 19 equipped awards in either
  slot. Distinguish actor selection, direction, placement and self use.
- Update with the delivered spell. Keep the text while recharging.
  Clear it when a slot empties. Unknown awards get no targeting advice.
- Check muted Unity Web captures at multiple sizes, including 150%
  text. Hovering the tile must submit no gameplay command.

## 9. Validation commands

Run AbilityRowEditModeTests, ChargeTilesEditModeTests and icon hint
tests in Unity EditMode. Run scripts/gate.sh --quick --base 930509bab
on the test branch and scripts/gate.sh --base 930509bab --oracle
packet/P-QUEST25-GRANDGUIDE-1 on the implementation.

## 10. Risk and suggested model tier

Low. Presentation only. Use the current development model.

## 11. Known traps

A visible spell charge does not guarantee a legal target. Smite targets
a mob, Swap-Stick a player holding a different weapon. Rebirth Egg and
the seed use the caster's feet. The two Lost Brother rewards occupy
different slots. Award IDs differ from quest definition IDs.
