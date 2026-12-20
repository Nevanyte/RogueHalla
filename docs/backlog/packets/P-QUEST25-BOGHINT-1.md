# P-QUEST25-BOGHINT-1 — Identify bog without claiming a debuff

## 1. ID and outcome

P-QUEST25-BOGHINT-1 serves phase 3 items 16 and 16a. Identify the bog
beneath a player without asserting that the player is currently slowed.
Explain the usual maximum reduction and the protection from Warm Coat.
Separate HUD study approved through the manager on 2026-12-20.

## 2. Dependencies

Grand03 client tree 5eda65d8193470b7c860da37352ecbc9a141698c paired with
Grand-Draft02. With the same 450 ms walk a player covered 53.55 units
normally and 76.5 with Warm Coat. Both players saw SLOWED. Neither
the local effects field nor terrain alone distinguishes those cases.

## 3. Relevant legacy paths

- packages/client/src/render/zoneArt/terrainFeedback.ts supplies the
  original chip and base movement multiplier.
- packages/client/src/ui/terrainChips.ts presents the terrain.
- crates/rh-sim/src/systems/terrain/mod.rs applies server-side
  resistance, Hazard Walker and the Warm Coat exception.

## 4. New paths

One Editor fixture with Unity metadata. No new runtime path.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-BOGHINT-1.md
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Terrain.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestBogHintTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/QuestBogHintTests.cs.meta

## 6. Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D2, D5, D6 and D9.
Keep the delivered ground plane, movement and actual status values.

## 7. Behaviour to preserve

The standalone terrain model describes unmodified ground effects.
Keep its preview, the home-ground exception and other terrain chips.
The live HUD cannot infer player resistances or a permanent reward from
the ground tile, owner speed, prior toast or a departed quest row.

## 8. Acceptance checks

- The active HUD on bog reads BOG. Its tooltip gives the upper bound
  of 30% and names Warm Coat. The message applies with or without
  resistance and with or without the reward.
- Moving between base terrain and player views refreshes the chip even
  on an unchanged tile. GroundTerrainOff and plain floor stay clear.
  Map-mode Plague still receives the existing home immunity note.
- Verify both actual movement cases and inspect the chip and hover on
  the muted combined Web candidate when available.

## 9. Validation commands

Run the Unity Editor with -noaudio -batchmode -nographics -runTests
-testPlatform EditMode -testFilter QuestBogHintTests before the change.
Repeat alongside TerrainChipsHudEditModeTests, HudVisualFix3EditModeTests,
HudVisualFix4EditModeTests and HudTextScaleEditModeTests afterwards.
Run scripts/gate.sh --quick --base 46d194f6a and
scripts/gate.sh --base 46d194f6a --oracle packet/P-QUEST25-BOGHINT-1
in the coordinated validation queue.

## 10. Risk and suggested model tier

Display copy only. Use the current development model.

## 11. Known traps

Resistant players may experience intermediate values. Map immunity
and complete protection also exist. The predicted ground tile can
change before the next snapshot. Never infer a new status or feed
this hint back into the movement calculation.
