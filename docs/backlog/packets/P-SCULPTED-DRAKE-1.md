# P-SCULPTED-DRAKE-1

## ID and outcome

Phase 3 items 16 and 16a. Give the Ash Drake a believable sequence of claw plants and lifts in each direction.

This record was reconstructed on 2026-12-20 from 99-Drake after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 98 in the private sequence. Earlier recorded revisions in stages 81, 96. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MobView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-DRAKE-1.md
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.DrakeFloor.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedDrakeOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedDrakeTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/CreatureTransitions/AshDrake.bytes
- client-unity/UnityProject/Assets/Resources/Sculpture/AshDrake.bytes
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/PawProfiles.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Retain the existing attack silhouette, body reference and timing. Check every claw through the travel cycle.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/99-Drake/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedDrakeOracleTests.EveryDrakeClawCanPlantAndLiftInEveryAuthoredDirection

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedDrakeOracleTests. The original layer identities and earlier negative run are recorded in Engine/99-Drake/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A planted foot on one heading can float after a turn.
