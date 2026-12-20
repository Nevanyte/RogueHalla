# P-SCULPTED-ESTUARY-1

## ID and outcome

Phase 3 items 16 and 16a. Keep the descending lava and the river underneath on one crust pattern.

This record was reconstructed on 2026-12-20 from 112-Estuary after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 111 in the private sequence. Earlier recorded revisions in stages 110. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-ESTUARY-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedEstuaryOracleTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/Relief/LiquidPigment.hlsl

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the receiving course at the transparent edge. Keep both opposed and crossing flows moving together at grade.

## Acceptance checks

The earlier implementation failed 3 of 3 focused cases in Engine/112-Estuary/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedEstuaryOracleTests.DoNotTurnASecondCopyOfTheCrustInsideTheTransparentEdge("fall")
- Roguehalla.Client.Tests.SculptedEstuaryOracleTests.DoNotTurnASecondCopyOfTheCrustInsideTheTransparentEdge("sloped")
- Roguehalla.Client.Tests.SculptedEstuaryOracleTests.OpposingCurrentAndCrossCurrentKeepTheirCourseAtGrade

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedEstuaryOracleTests. The original layer identities and earlier negative run are recorded in Engine/112-Estuary/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

Double sampling can make two sheets slide across one another at the toe.
