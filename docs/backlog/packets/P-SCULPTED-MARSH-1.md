# P-SCULPTED-MARSH-1

## ID and outcome

Phase 3 items 16 and 16a. Keep quiet backwaters from suggesting a footfall where nobody stepped.

This record was reconstructed on 2026-12-20 from 86-Marsh after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 85 in the private sequence. Earlier recorded revisions in stages 82. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-MARSH-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedMarshOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedMarshTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/Relief/Landscape.shader
- client-unity/UnityProject/Assets/Resources/Relief/WaterWash.hlsl

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Separate the broad moving wash from local contacts. Preserve the pool mask and frozen motion option.

## Acceptance checks

The earlier implementation failed 2 of 2 focused cases in Engine/86-Marsh/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedMarshOracleTests.QuietWaterDoesNotStampAFootfallFromTheBackwaterSheet("Landscape.shader")
- Roguehalla.Client.Tests.SculptedMarshOracleTests.QuietWaterDoesNotStampAFootfallFromTheBackwaterSheet("WaterWash.hlsl")

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedMarshOracleTests. The original layer identities and earlier negative run are recorded in Engine/86-Marsh/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A repeated bright crescent can resemble another player in the reeds.
