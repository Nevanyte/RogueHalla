# P-SCULPTED-READOUTS-1

## ID and outcome

P-SCULPTED-READOUTS-1 serves phase 3 items 16 and 16a, D10.
Carry the ink and ivory style through actor labels and bars, event and feedback announcements, edge threats, hit feedback, saved runs, tactical cues and persistent notices. Make nearby names readable over the 3D world.

## Dependencies

codex/sculpted-framing at 8e3c813ac.

## Relevant legacy paths

- packages/client and packages/shared for actor stacks, events, save/resume, map terrain and combat feedback. See the HUD, indicator and overlay sources.
- client-unity/UnityProject/Assets/Scripts/Presentation/OverheadIndicators.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/OverheadExtras.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.cs
- client-unity/UnityProject/Assets/Scripts/UI/ToastLane.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.TopCentre.cs
- client-unity/UnityProject/Assets/Scripts/UI/EdgeThreatView.cs
- client-unity/UnityProject/Assets/Scripts/UI/HurtVignette.cs
- client-unity/UnityProject/Assets/Scripts/UI/OrderedNoticeFeed.cs
- client-unity/UnityProject/Assets/Scripts/UI/InspectorCardView.cs
- client-unity/UnityProject/Assets/Tests/Editor/OverheadIndicatorsEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/ToastLanesEditModeTests.cs

## New paths

Actor, urgency and notice styling, original brush masks, focused Unity tests and any necessary presentation-only spacing helpers.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Scripts/Presentation/ActorOverheadInk*.cs, OverheadIndicators*.cs, OverheadExtras.cs and SpriteActorPresenter*.cs
- Scripts/UI/ToastLane.cs, MatchHud.TopCentre.cs, EdgeThreatView.cs, HurtVignette.cs, OrderedNoticeFeed.cs, MatchHud.Resume.cs, MatchHud.Terrain.cs, HudIconHint.cs and InspectorCardView.cs
- Scripts/UI/UrgencyInk*.cs, NoticeInk*.cs and Resources/UrgencyInk/** with folder metadata
- Tests/Editor/SculptedReadouts*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Use existing indicators and public visual states only. Preserve visibility, settings, order, key bindings, focus semantics, bar fill proportions, input, selection, hazard timing, reduction and consequences. Decorations remain passive. The 3D route must remain distinct from the comparison path.

## Acceptance checks

- Observe the missing native alert rim before implementation. Check every visible event slot for passive edges and shared brush textures.
- Check compact and large actor stacks, pale and dark terrain, enemy and local states, stat-variant marks, alignment and visibility.
- Check edge and damage feedback, fading, clearing, persistent history and the preserved comparison path. Verify WebGL play with a live local server.

## Validation commands

- scripts/gate.sh --quick --base 8e3c813ac on the packet branch
- scripts/gate.sh --quick --base 8e3c813ac --oracle packet/P-SCULPTED-READOUTS-1
- scripts/gate.sh --base 8e3c813ac --oracle packet/P-SCULPTED-READOUTS-1 with local Postgres

## Risk and suggested model tier

Crowded actors can overlap. Check projected names and cues including high-contrast backgrounds. Do not communicate hidden enemy information, move simulation anchors, change hitboxes or add server events. Unity presentation.
