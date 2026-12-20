# P-SCULPTED-VOTIVE-1

## ID and outcome

Phase 3 items 16 and 16a. Give each equipped reward a recognisable mark at combat size.

This record was reconstructed on 2026-12-20 from 108-Votive after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 107 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/wishArt.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-VOTIVE-1.md
- client-unity/UnityProject/Assets/Resources/SpellArt/Marks.png
- client-unity/UnityProject/Assets/Scripts/UI/SpellMarks.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedVotiveOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedVotiveTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Resources/CombatControls/Atlas.png
- client-unity/UnityProject/Assets/Scripts/UI/CombatControlInk.cs
- client-unity/UnityProject/Assets/Scripts/UI/FrostWallInk.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Read the delivered reward identity. Preserve the compact control layout, shared atlas and the distinct active Wish forms.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/108-Votive/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedVotiveOracleTests.EquippedTurretHasDedicatedArtForTheSixteenPixelCorner

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedVotiveOracleTests. The original layer identities and earlier negative run are recorded in Engine/108-Votive/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

The icon in a sixteen-pixel corner must distinguish a turret from a generic reward.
