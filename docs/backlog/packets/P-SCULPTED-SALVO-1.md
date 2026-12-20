# P-SCULPTED-SALVO-1

## ID and outcome

Phase 3 items 16 and 16a. Start a spell gather from the grip currently shown on the champion.

This record was reconstructed on 2026-12-20 from 102-Salvo after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 101 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/FighterArt.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-SALVO-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedSalvoOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedSalvoTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Cast.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Keep the equipped hand pose at entry and preserve the confirmed release. Apply the performance only to the displayed actor.

## Acceptance checks

The earlier implementation failed 4 of 4 focused cases in Engine/102-Salvo/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedSalvoOracleTests.FirstGatherPreservesTheVisibleEquippedGrip(Frost,Freeze,False,250)
- Roguehalla.Client.Tests.SculptedSalvoOracleTests.FirstGatherPreservesTheVisibleEquippedGrip(Frost,Freeze,True,250)
- Roguehalla.Client.Tests.SculptedSalvoOracleTests.FirstGatherPreservesTheVisibleEquippedGrip(Sentenced,Trial,False,350)
- Roguehalla.Client.Tests.SculptedSalvoOracleTests.FirstGatherPreservesTheVisibleEquippedGrip(Plague,Swarm,False,250)

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedSalvoOracleTests. The original layer identities and earlier negative run are recorded in Engine/102-Salvo/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A reset to an empty grip can make the weapon jump between frames.
