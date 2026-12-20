# P-SCULPTED-LAMPS-1

## ID and outcome

Phase 3 items 16 and 16a. Project nearby corners away from visible point lights onto the ground.

This record was reconstructed on 2026-12-20 from 104-Lamps after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 103 in the private sequence. Earlier recorded revisions in stages 81, 87, 101. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-LAMPS-1.md
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/LampInk.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedLampsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedLampsTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/Relief/Landscape.shader
- client-unity/UnityProject/Assets/Resources/Relief/SculptedLight.hlsl
- client-unity/UnityProject/Assets/Scripts/Presentation/ProjectedShadowBudget.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/ProjectedFigureShadow.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/ProjectedInkMask.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs
- client-unity/UnityProject/Assets/Scripts/View/Atmosphere/LightShadowAtlas.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the existing shadow budget and light reach. Ground contact belongs to the visible caster and follows its lamp.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/104-Lamps/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedLampsOracleTests.APointLightProjectsAVisibleCornerAwayFromItsSource

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedLampsOracleTests. The original layer identities and earlier negative run are recorded in Engine/104-Lamps/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A shadow that points toward the light reverses the depth cue.
