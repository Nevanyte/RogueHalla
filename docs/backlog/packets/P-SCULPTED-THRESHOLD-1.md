# P-SCULPTED-THRESHOLD-1

## ID and outcome

Phase 3 items 16 and 16a. Keep a navigable arch open to the eye when the camera turns the arch stones edge on.

This record was reconstructed on 2026-12-20 from 80-Threshold after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Private stages through 79 on the signed stage 75 inputs. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MapView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-THRESHOLD-1.md
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefThresholds.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedThresholdOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedThresholdTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefArena.cs
- client-unity/UnityProject/Assets/Scripts/View/Regions/Relief/ReliefCover.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Leave the opening and its walkable floor fixed. Preserve the existing cover profile.

## Acceptance checks

The earlier implementation failed 2 of 2 focused cases in Engine/80-Threshold/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedThresholdOracleTests.EdgeOnKeystonesLeaveTheOpenPassageVisible("E")
- Roguehalla.Client.Tests.SculptedThresholdOracleTests.EdgeOnKeystonesLeaveTheOpenPassageVisible("W")

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedThresholdOracleTests. The original layer identities and earlier negative run are recorded in Engine/80-Threshold/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A keystone seen at a steep angle can resemble a blocked tile.
