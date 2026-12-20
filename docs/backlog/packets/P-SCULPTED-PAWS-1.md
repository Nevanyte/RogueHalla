# P-SCULPTED-PAWS-1

## ID and outcome

Phase 3 items 16 and 16a. Let grounded creatures leave tracks at their actual paws.

This record was reconstructed on 2026-12-20 from 96-Paws after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 95 in the private sequence. Earlier recorded revisions in stages 78. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/MobView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-PAWS-1.md
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/CreaturePawContacts.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/PawProfiles.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Paws.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedPawsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedPawsTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/CreatureTravel.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedFootContacts.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceFx.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the correct number of soles and the posed anchors for the selected creature. Avoid false prints from floating forms.

## Acceptance checks

The earlier implementation failed 7 of 7 focused cases in Engine/96-Paws/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("CinderHound","Paw",4)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("RimeStalker","Paw",4)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("Wyrmling","Claw",4)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("PoxBehemoth","Pad",4)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("RatOgre","Claw",2)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("Archon","Plate",2)
- Roguehalla.Client.Tests.SculptedPawsOracleTests.ASteppingCreatureHasTheCorrectSoles("Acolyte","Sandal",2)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedPawsOracleTests. The original layer identities and earlier negative run are recorded in Engine/96-Paws/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A generic two-step emitter gives quadrupeds an implausible gait.
