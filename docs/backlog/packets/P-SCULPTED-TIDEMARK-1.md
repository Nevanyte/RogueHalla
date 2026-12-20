# P-SCULPTED-TIDEMARK-1

## ID and outcome

Phase 3 items 16 and 16a. Release a small water crest from a fitted wet paw.

This record was reconstructed on 2026-12-20 from 100-Tidemark after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 99 in the private sequence. Earlier recorded revisions in stages 96, 97. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/TrailView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-TIDEMARK-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedTidemarkOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedTidemarkTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/CreaturePawContacts.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedFootContacts.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Paws.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Pressure.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Use the corresponding contact slot and preserve the existing allocation limit. Stop the response with the contact's lifetime.

## Acceptance checks

The earlier implementation failed 2 of 2 focused cases in Engine/100-Tidemark/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedTidemarkOracleTests.FittedWetPawReleasesCrestsWithinItsOwnSlot(ShallowWater)
- Roguehalla.Client.Tests.SculptedTidemarkOracleTests.FittedWetPawReleasesCrestsWithinItsOwnSlot(Bog)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedTidemarkOracleTests. The original layer identities and earlier negative run are recorded in Engine/100-Tidemark/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

An extra emitter can double the water work in a crowd.
