# P-SCULPTED-BEACONS-1

## ID and outcome

Phase 3 items 16 and 16a. Keep a cold bank and a crowded cluster of hot lights in the same local field.

This record was reconstructed on 2026-12-20 from 106-Beacons after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 105 in the private sequence. Earlier recorded revisions in stages 104. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-BEACONS-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedBeaconsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedBeaconsTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/Relief/SculptedLight.hlsl
- client-unity/UnityProject/Assets/Scripts/View/Atmosphere/SculptedLightGrid.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Preserve neighbouring sources and the existing quality limits when the grid fills. Compare a crowded tile with its quiet neighbour.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/106-Beacons/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedBeaconsOracleTests.AColdBankAndANinthHotLightStillShareTheGrid

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedBeaconsOracleTests. The original layer identities and earlier negative run are recorded in Engine/106-Beacons/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A global priority cut can extinguish an isolated source at the edge of the camera.
