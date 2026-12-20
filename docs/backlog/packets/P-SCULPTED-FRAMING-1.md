# P-SCULPTED-FRAMING-1

## ID and outcome

P-SCULPTED-FRAMING-1 serves phase 3 items 16 and 16a, D10.
Use broken brush rims on tactical surfaces and focusable controls. Keep the ledger text readable during keyboard focus, separate large hall captions, and fit the painted lobby background to its contents.

## Dependencies

codex/sculpted-quests at 217f7c249.

## Relevant legacy paths

- packages/client and packages/shared for the tactical map, route editing, planning, album selections and hall stations. See packages/client/src/ui/questMap.ts and packages/client/src/hub.
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Sheet.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Planning.cs
- client-unity/UnityProject/Assets/Scripts/UI/HubAtriumView.GuildHall.cs
- client-unity/UnityProject/Assets/Scripts/UI/HubLobbyActivityView.cs
- client-unity/UnityProject/Assets/Scripts/UI/BuildDrawer.cs
- client-unity/UnityProject/Assets/Tests/Editor/HubLobbyPanelPlacementEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/TacticalMapEditModeTests.cs

## New paths

A native map frame graphic, presentation-only helpers and tests of geometry, selection and contrast.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Scripts/UI/TacticalMapController.cs, TacticalMapController.Sheet.cs, TacticalMapController.Planning.cs and MapFrameInk*.cs
- Scripts/UI/HubAtriumView.GuildHall.cs, HubLobbyActivityView.cs and BuildDrawer.cs
- Tests/Editor/SculptedFraming*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Preserve map projection, viewer-visible state, planning and route dispatch, intervention keys, existing layout reservations, ledger navigation and lobby content. Decorations must never receive input. Keep comparison controls intact.

## Acceptance checks

- Require painted edges on live 3D map surfaces with unchanged public map geometry.
- Check route gesture, planning, minimap/counter positions and match screens at multiple resolutions.
- Test selected card contrast and inspect scaled captions, occupied and empty lobby panels.
- Use a local WebGL walk, tabs and focus changes to check the result.

## Validation commands

- scripts/gate.sh --quick --base 217f7c249 on the packet branch
- scripts/gate.sh --quick --base 217f7c249 --oracle packet/P-SCULPTED-FRAMING-1
- scripts/gate.sh --base 217f7c249 --oracle packet/P-SCULPTED-FRAMING-1 with local Postgres

## Risk and suggested model tier

Gesture interception, letter overlap, unreadable focus or a frame covering map terrain. Unity presentation.
