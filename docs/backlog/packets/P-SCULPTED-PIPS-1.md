# P-SCULPTED-PIPS-1

## ID and outcome

Phase 3 items 16 and 16a. Fit five distinct pictograms alongside the existing compact values.

This record was reconstructed on 2026-12-20 from 89-Pips after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 88 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/ui/hud.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-PIPS-1.md
- client-unity/UnityProject/Assets/Scripts/UI/ReadoutPipInk.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedPipsOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedPipsTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Readouts.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Keep the original text, hit targets and focus behaviour. The painted layer cannot consume input.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/89-Pips/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- SculptedPipsOracleTests.FiveBrushMarksCanShareTheOriginalTextWithoutTakingOverInput

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedPipsOracleTests. The original layer identities and earlier negative run are recorded in Engine/89-Pips/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

Decorative graphics above a button can absorb pointer events.
