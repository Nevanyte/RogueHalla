# P-SCULPTED-AFTERGLOW-1

## ID and outcome

Phase 3 items 16 and 16a. Give an otherwise unlit visible combat status a short local glow.

This record was reconstructed on 2026-12-20 from 105-Afterglow after the local study. It documents the original scope and checks. It confers no additional write or release authority.

## Dependencies

Stage 104 in the private sequence. Earlier recorded revisions in stages 104. Base commit f73b49741aa1b5a3f27cec634bcdf5308fcd5200. The next stage may revise a path again. Compare the numbered layers in order.

## Relevant legacy paths

- packages/client/src/render/FxView.ts

Use the legacy presentation as a reference for what the viewer may see. Only the Rust simulation determines outcomes.

## New paths

- docs/backlog/packets/P-SCULPTED-AFTERGLOW-1.md
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.ContactLight.cs
- client-unity/UnityProject/Assets/Scripts/View/CombatContactLight.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedAfterglowOracleTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedAfterglowTests.cs

## Exclusive write scope

Original stage only, including each new Unity asset's matching generated metadata. Existing files in the stage follow.

- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Camera.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Fx.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. The study uses delivered data for presentation. Protocol, simulation, persistence, prediction and protected paths stay fixed.

## Behaviour to preserve

Preserve event timing, visibility and colour. Avoid adding a second light to a status that already emits one.

## Acceptance checks

The earlier implementation failed 1 of 1 focused cases in Engine/105-Afterglow/Checks/Original.json. Reuse the original checks and retain all assertions. Verify the delivered frame at compact scale, including the reduced setting.

- Roguehalla.Client.Tests.SculptedAfterglowOracleTests.OnlyAnUnlitVisibleStatusGetsItsOwnBriefLight

## Validation commands

- scripts/gate.sh --quick
- scripts/gate.sh

Run on a separately approved assembly with the local test database. Check the EditMode output for SculptedAfterglowOracleTests. The original layer identities and earlier negative run are recorded in Engine/105-Afterglow/Checks/Layer.json and Original.json. This dated index does not claim a new gate run.

## Risk and suggested model tier

Medium visual risk. Use the default engineering tier and inspect the result at gameplay scale.

## Known traps

Lingering duplicate light can obscure a new hit at the same location.
