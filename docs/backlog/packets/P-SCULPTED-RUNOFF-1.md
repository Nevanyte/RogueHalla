# P-SCULPTED-RUNOFF-1

## ID and outcome

Phase 3 items 16 and 16a. Carry one molten crust along the sloping outlet and over the basin floor.

This record was reconstructed on 2026-12-20 from 82-Runoff after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 81 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-RUNOFF-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedRunoffOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedRunoffTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/Relief/Landscape.shader
- client-unity/UnityProject/Assets/Resources/Relief/LiquidPigment.hlsl
- client-unity/UnityProject/Assets/Resources/Relief/Stone.shader
- client-unity/UnityProject/Assets/Resources/Relief/WaterWash.hlsl

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Let the cracks move with the flow. Keep the common lava sampling function on the slope and the floor.

## Acceptance checks

The earlier implementation failed 2 of 2 focused cases in Engine/82-Runoff/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedRunoffOracleTests.ASlopingOutletPassesItsDirectionIntoTheCommonLavaFunction
- Roguehalla.Client.Tests.SculptedRunoffOracleTests.TheFissureLayerItselfDrifts

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedRunoffOracleTests. The original layer identities and earlier negative run are recorded in Engine/82-Runoff/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

Animating only the hot tint leaves stationary cracks that read as a second layer.
