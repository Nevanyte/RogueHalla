# P-SCULPTED-COMPACT-1

## ID and outcome

Phase 3 items 16 and 16a. Keep the five counter controls readable on a small tactical map.

This record was reconstructed on 2026-12-20 from 103-Compact after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 102 in the private sequence. Earlier recorded revisions in stages 91. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/ui/hub/weaponGuide.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-COMPACT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedCompactOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedCompactTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.Wayfinding.cs
- client-unity/UnityProject/Assets/Scripts/UI/TacticalMapController.cs
- client-unity/UnityProject/Assets/Scripts/UI/WeaponCounterGuide.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Preserve the action targets, scrollable viewport and weapon order. Check enlarged text at compact width.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/103-Compact/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- SculptedCompactOracleTests.SmallTacticalMapKeepsFiveReadableButtonTargets

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedCompactOracleTests. The original layer identities and earlier negative run are recorded in Engine/103-Compact/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

The top line can slip behind a heading after scrolling.
