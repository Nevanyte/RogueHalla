# P-SCULPTED-OVERHEADVITALS-1

## ID and outcome

Phase 3 items 16 and 16a. Give overhead health, barrier and empty track their own brush silhouettes.

This record was reconstructed on 2026-12-20 from 88-Vitals after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 87 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/ui/championCombatHud.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-OVERHEADVITALS-1.md
- client-unity/UnityProject/Assets/Scripts/Presentation/ActorVitalPigment.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/ActorOverheadInk.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedVitalsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedVitalsTests.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the delivered values and the same plate size. Preserve the separate jade and vermilion readings at small sizes.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/88-Vitals/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- SculptedVitalsOracleTests.SharedSheetHasDistinctTrackHealthAndBarrierMarks

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedVitalsOracleTests. The original layer identities and earlier negative run are recorded in Engine/88-Vitals/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

Colour alone loses the boundary between a barrier and a health refill.
