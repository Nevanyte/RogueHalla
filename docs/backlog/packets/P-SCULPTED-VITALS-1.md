# P-SCULPTED-VITALS-1

## ID and outcome

P-SCULPTED-VITALS-1 serves phase 3 items 16 and 16a, D10.
Give the new 3D presentation nine distinct painted stat identities, a long
vermilion health stroke, separate jade barrier ink, high-contrast numbers
and restrained champion identity. Start the two detailed combat readouts
folded for new 3D clients. Restore the viewer's explicit preference on return.

## Dependencies

codex/sculpted-recovery at 869ac0ece. Preserve native vitals, fold controls,
bonus counts, observer limits, stage layout and current theme selection.

## Relevant legacy paths

- packages/client and packages/shared for stat meanings and owner vitals
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Legacy.cs and MatchHud.LeftEdge.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/OwnerVitalFills.cs
- client-unity/UnityProject/Assets/Tests/Editor/LeftEdgeFoldEditModeTests.cs

## New paths

Small lazy art pages, native bindings and focused presentation tests.
Folds for users without a stored choice are a 3D presentation decision.
Keep the original classic defaults and the existing per-viewer keys.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/InkHud with the status, identity, framing and stat pages
- Scripts/UI/InkHud*.cs, HubInkPortraits.cs and Resources/HubInk/Champions.png
- Scripts/UI/MatchHud.Legacy.cs, MatchHud.Vitals.cs, MatchHud.LeftEdge.cs,
  MatchHud.Features.cs, MatchHud.IconPresentation.cs, MatchHud.Ink*.cs,
  UiDisplayPreferences.cs and PaperHallSelectors.cs
- Tests/Editor/SculptedVitals*Tests.cs
- This packet and the failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10. No Rust,
network, game-rule, telemetry, new preference key or command changes.

## Behaviour to preserve

Use received values and the existing fill anchors for HP, barrier, ghost and
overflow. Keep the detailed stats and build ledger one action away. Preserve
raycasts, fold navigation, text zoom, unknown states and classic fallbacks.
Never infer a power, map observation or hidden state from an illustration.

## Acceptance checks

- Instantiate the real HUD. Nine different stat emblems must be bound to the
  nine cells. Paint all three fill layers with separate textures or rects.
- Check consistent meanings on boost and trophy surfaces, native colour
  ownership, narrow layout, stored choices, accessibility and input.
- Compare the result in Unity and the local browser build over 3D terrain
  for all five champions and at compact and full-size viewports.

## Validation commands

- scripts/gate.sh --quick --base 869ac0ece on the packet branch
- scripts/gate.sh --quick --base 869ac0ece --oracle packet/P-SCULPTED-VITALS-1
- scripts/gate.sh --base 869ac0ece --oracle packet/P-SCULPTED-VITALS-1 with local Postgres

## Risk and suggested model tier

Sprite aliasing, clipped values, invisible small barriers, competing controls
and background contrast are the main visual risks. Unity presentation.
