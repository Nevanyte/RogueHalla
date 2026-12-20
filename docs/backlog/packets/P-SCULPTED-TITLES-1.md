# P-SCULPTED-TITLES-1

## ID and outcome

Phase 3 items 16 and 16a. Distinguish known wardrobe titles with individual drawn signs.

This record was reconstructed on 2026-12-20 from 93-Titles after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 92 in the private sequence. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/ui/hub/titlesPanel.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-TITLES-1.md
- client-unity/UnityProject/Assets/Scripts/UI/WardrobeTitleInk.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedTitlesOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedTitlesTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/UI/HubCosmeticsView.Cards.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Map only recognised titles to their own sign. Preserve the plain fallback, displayed text and ownership state.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/93-Titles/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- SculptedTitlesOracleTests.RecognisesTheRookieAndTheJudgeWithoutClaimingAnUnknownTitle

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedTitlesOracleTests. The original layer identities and earlier negative run are recorded in Engine/93-Titles/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

A catch-all seal can imply a title the player never earned.
