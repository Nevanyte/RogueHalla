# P-SCULPTED-EDGEFIT-1

## ID and outcome

Phase 3 items 16 and 16a. Bring the third sword pose inside the delivered attack sector.

This record was reconstructed on 2026-12-20 from 95-Edgefit after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 94 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/WeaponRangeView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-EDGEFIT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedEdgefitOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedEdgefitTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Edge.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Adjust only how the blade is shown. Preserve the contact time, aim, actor position and server range.

## Acceptance checks

The earlier implementation failed 4 of 4 focused cases in Engine/95-Edgefit/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedEdgefitOracleTests.ThirdSwordContactIsInsideTheObservedSector(3,8,False)
- Roguehalla.Client.Tests.SculptedEdgefitOracleTests.ThirdSwordContactIsInsideTheObservedSector(4,9,False)
- Roguehalla.Client.Tests.SculptedEdgefitOracleTests.ThirdSwordContactIsInsideTheObservedSector(3,8,True)
- Roguehalla.Client.Tests.SculptedEdgefitOracleTests.ThirdSwordContactIsInsideTheObservedSector(4,9,True)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedEdgefitOracleTests. The original layer identities and earlier negative run are recorded in Engine/95-Edgefit/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A strong third pose can suggest extra reach on an oblique approach.
