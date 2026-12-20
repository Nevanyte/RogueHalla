# P-SCULPTED-CONTROLS-1

## ID and outcome

P-SCULPTED-CONTROLS-1 serves phase 3 items 16 and 16a, D10.
Create a consistent painted action row for the 3D client. Distinguish weapons,
Wish, quest abilities, swap, charge, cooldown, cast and potion feedback in the
approved ink palette. Keep the detailed readouts visible when opened.

## Dependencies

codex/sculpted-cartography at 84b33aeac with the previous vitals work.

## Relevant legacy paths

- packages/client and packages/shared for abilities, weapons and input
- client-unity/UnityProject/Assets/Scripts/UI/AbilityTile.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.ActionBar.cs
- client-unity/UnityProject/Assets/Tests/Editor/TilePlatesEditModeTests.cs

## New paths

A lazily loaded painted sheet, pointer-only feedback and bindings to the
existing controls. Use native text and the delivered values for all phases.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/CombatControls
- Scripts/UI/CombatControl*.cs, AbilityTile.cs, MatchHud.ActionBar.cs,
  MatchHud.Features.cs, MatchHud.QuestRewards.cs, MatchHud.LeftEdge.cs,
  MatchHud.InkVitals.cs and HudIconHint.cs
- Tests/Editor/SculptedControls*Tests.cs
- This packet and the failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10. No Rust,
wire, prediction, game state, new commands or simulation timing changes.

## Behaviour to preserve

Preserve spell eligibility, empty and unavailable states, key labels, charge
counts, cooldowns, collision-free label placement, hit regions, selectable
targets, cast feedback, reduced motion, tooltips and missing-resource fallback.
A click that opens the stats should leave the values readable. Keep keyboard
and pointer entry hints. No animation may infer acceptance of an action.

## Acceptance checks

- Drive actual AbilityTile and MatchHud controls. Check distinct painted
  states, slot changes, existing actions, fill anchors and raycasts.
- Verify no new per-frame garbage in the covered loops. Compare classic and
  absent-art fallbacks. Check focus, hover, press, cooling and cast.
- Inspect a local WebGL match with actual 3D art, including the compact
  viewport and the two native readout buttons.

## Validation commands

- scripts/gate.sh --quick --base 84b33aeac on the packet branch
- scripts/gate.sh --quick --base 84b33aeac --oracle packet/P-SCULPTED-CONTROLS-1
- scripts/gate.sh --base 84b33aeac --oracle packet/P-SCULPTED-CONTROLS-1 with local Postgres

## Risk and suggested model tier

Overlapping hints, tiny labels, dimmed actions and unwanted hit regions
are the primary risks. Unity presentation.
