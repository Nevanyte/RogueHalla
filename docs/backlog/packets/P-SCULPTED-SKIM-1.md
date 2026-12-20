# P-SCULPTED-SKIM-1

## ID and outcome

Phase 3 items 16 and 16a. Show a short water lip on Low as the shoe pulls away.

This record was reconstructed on 2026-12-20 from 119-Skim after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 118 in the private sequence. Earlier recorded revisions in stages 78, 81, 107. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/TrailView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-SKIM-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedSkimOracleTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/AtmosphereQuality.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Still.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the current movement and the existing surface batch. Preserve stillness under reduced motion and skip extra wave uploads.

## Acceptance checks

The earlier implementation failed 2 of 2 focused cases in Engine/119-Skim/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedSkimOracleTests.LowWaterLipsFollowTravelAndRespectReducedMotion(Bog)
- Roguehalla.Client.Tests.SculptedSkimOracleTests.LowWaterLipsFollowTravelAndRespectReducedMotion(ShallowWater)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedSkimOracleTests. The original layer identities and earlier negative run are recorded in Engine/119-Skim/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A ring that runs at full cost on Low undermines the small-screen setting.
