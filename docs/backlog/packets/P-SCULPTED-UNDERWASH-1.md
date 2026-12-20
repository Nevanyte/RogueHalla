# P-SCULPTED-UNDERWASH-1

## ID and outcome

Phase 3 items 16 and 16a. Keep a dark sole readable under the small bright transfer from a wet foot.

This record was reconstructed on 2026-12-20 from 118-Underwash after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 117 in the private sequence. Earlier recorded revisions in stages 114, 115. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/TrailView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-UNDERWASH-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedUnderwashOracleTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Pressure.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Retain the paired heel and toe edges, fade time and original foot origin. Keep the value beneath the hero softer than the silhouette.

## Acceptance checks

The earlier implementation failed 3 of 3 focused cases in Engine/118-Underwash/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedUnderwashOracleTests.SoleHasAReadableDarkBody(Wet,Mud,0.021f,146)
- Roguehalla.Client.Tests.SculptedUnderwashOracleTests.SoleHasAReadableDarkBody(Mud,Mud,0.028f,209)
- Roguehalla.Client.Tests.SculptedUnderwashOracleTests.SoleHasAReadableDarkBody(Grass,Grass,0.025f,197)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedUnderwashOracleTests. The original layer identities and earlier negative run are recorded in Engine/118-Underwash/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A dark full-strength stamp can be mistaken for a new obstacle on pale ground.
