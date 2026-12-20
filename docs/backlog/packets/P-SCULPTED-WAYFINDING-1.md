# P-SCULPTED-WAYFINDING-1

## ID and outcome

P-SCULPTED-WAYFINDING-1 serves phase 3 items 16 and 16a, D10.
Make the 3D planning and small tactical maps legible against actual camp populations. Fit the hall movement hint within the smaller play area.

## Dependencies

codex/sculpted-readouts at 8f790b508.

## Relevant legacy paths

- packages/client and packages/shared for ui/mapPainter.ts, ui/mapRoster.ts, ui/minimap.ts, ui/campInfo.ts and ui/hub navigation. CampAmountKey and the current client remain the reference for varying and unrecognised rewards.
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.CampKey.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapMarks.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapMarks.CampTexts.cs
- client-unity/UnityProject/Assets/Scripts/UI/HubAtriumView.cs
- client-unity/UnityProject/Assets/Tests/Editor/CampKeyEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedFramingTests.cs

## New paths

A compact reward key, passive mark and label spacing, an adaptive station prompt and dedicated Unity tests.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Scripts/UI/TacticalMapController*.cs, TacticalMapMarks*.cs, TacticalMapSurface*.cs, MapFrameInk*.cs and Wayfinding*.cs
- Scripts/UI/HubAtriumView*.cs
- Tests/Editor/SculptedWayfinding*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Only the 3D presentation changes. Group fixed amounts with the same stat symbol and key text as the public camp set, and explain the elite mark. Leave varying or unknown amounts on their camps. Keep plan choices, times, actions, objectives, contacts, scroll and focus, mark coordinates, owner-only information and the comparison mode intact. No change to map or hall input.

## Acceptance checks

- Reproduce repeated reward lettering on the 3D planning map before implementation. Test bosses, variable rewards, compact and full-size Tab maps, resizes, rebinds, active timers, hidden facts and the older route.
- Check the projection and active controls, mounted key, artwork, hall movement prompt and keyboard access on small and large windows at multiple text sizes.
- Check live WebGL planning and play against a local Rust server and compare across five regions.

## Validation commands

- scripts/gate.sh --quick --base 8f790b508 on the packet branch
- scripts/gate.sh --quick --base 8f790b508 --oracle packet/P-SCULPTED-WAYFINDING-1
- scripts/gate.sh --base 8f790b508 --oracle packet/P-SCULPTED-WAYFINDING-1 with local Postgres

## Risk and suggested model tier

A map key can conceal facts when offscreen. Only remove repeated text when the complete compact or standard key can be displayed. Never change the reward or a click location. Unity presentation.
