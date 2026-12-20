# P-SCULPTED-LOOT-1

## ID and outcome

P-SCULPTED-LOOT-1 serves phase 3 items 16 and 16a, D10.
Give chest and quest reward choices the same painted edges as the new combat
controls and show the same stat emblems in rewards and the gained stat row.

## Dependencies

codex/sculpted-controls at b1e6278dd includes the stat art and action glyphs.

## Relevant legacy paths

- packages/client and packages/shared for chests, reward text and keyboard handling
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Chest.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.QuestRewards.cs
- client-unity/UnityProject/Assets/Tests/Editor/MatchHudTrophyEditModeTests.cs

## New paths

Two original painted textures and 3D client bindings for the live reward panels.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/LootInk
- Scripts/UI/LootInk*.cs, MatchHud.Chest.cs and MatchHud.QuestRewards.cs
- Tests/Editor/SculptedLoot*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
Existing server content and view models. No command or wire changes.

## Behaviour to preserve

Keep choice order, rewards, native input areas, focus, timers, keyboard shortcuts,
chest eligibility, quest reward selection and unavailable states. Preserve the
current artwork if the new pages are missing or sculpture is disabled.

## Acceptance checks

- Check the original controls for their actual painted children and hit targets.
- Exercise boosts, trophies and cards including long text at large type sizes.
- Compare the native and new views, preview the first pick and urgent countdown,
  verify flags and keyboard focus. Inspect the local Web client.

## Validation commands

- scripts/gate.sh --quick --base b1e6278dd on the packet branch
- scripts/gate.sh --quick --base b1e6278dd --oracle packet/P-SCULPTED-LOOT-1
- scripts/gate.sh --base b1e6278dd --oracle packet/P-SCULPTED-LOOT-1 with local Postgres

## Risk and suggested model tier

Compact text, focus, dimmed alternatives and state changes while the panel is
open are the main risks. Unity presentation.
