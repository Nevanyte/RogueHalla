# P-SCULPTED-INLETS-1

## ID and outcome

Phase 3 item 16. Soften the square corners of the shallow-water wash on public Plague floor. Keep narrow crossings and isolated pockets legible from the combat camera.

## Dependencies

Use the local numbered private art project through stage 120. The current Landscape.shader, PlagueGround, RegionGround.Relief, the shoreline fixture and the stage 119 stream and bank views are the starting evidence. The joint follow-up player and each preceding release are independent.

## Relevant legacy paths

packages/client/src/main.ts enters the reference map scene. The Plague terrain masks, terrain codes and water currents come from the existing Unity presentation of the public map. No game operation or legacy change.

## New paths

- docs/backlog/packets/P-SCULPTED-INLETS-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedInletsOracleTests.cs and its generated metadata

## Exclusive write scope

Private study copy only. The new paths and the shallow-water wash in client-unity/UnityProject/Assets/Resources/Relief/Landscape.shader. Staging, cameras, measurement scripts and receipts stay beside the source. No work on active gate trees, packaged builds, shared clients, quest paths, map data or the renderer’s public grid.

## Contracts and references

R-AUTH, C-OBS, D9, ADR 0008. Public map cells remain the only source of terrain identity. Retain the pixel centres used for movement and foot sampling. The camera must not introduce a cue beyond what the current renderer already receives.

## Behaviour to preserve

Keep existing exact water and grass identity channels, the normal bank drift cap, hazard coverage, wet-motion mask and ground clock. Introduce no extra texture lookup, channel, supporting mesh, pass, per-frame CPU work or branching over neighbours. Restrict any new bleed to the bilinear transition on Plague floor. A wall, obstacle, bog or adjacent region must retain the old treatment.

## Acceptance checks

Run the original shader against a new failing edge test. Use the existing local wash to round inside and outside corners. Bound the change and preserve both ends of a dry-to-wet ramp. Evaluate the shader on the same public maps and fixed cameras on either side. Inspect field and close views of a narrow pool and a crossing as well as the adjacent bog. Record exact cell locations, sample counts and the rendered mask inside and outside the transition. Require unchanged cell centres and forbidden cells and retain visible single-tile water. Compare the public gameplay silhouettes by eye. Reject an improvement that makes water look like a new path or obscures a hazard.

## Validation commands

Use the Unity EditMode filters SculptedInlets, SculptedShoreline, SculptedSkim, SculptedDiffusion and the Web shader checks. Verify the editor stack through 121 and compare rendered controls with the exact same clock. Keep adoption in a player as a distinct decision after the reserved builds.

## Risk and suggested model tier

Shader and visual review. A dark pool surrounded by shallow blue has two separate boundaries. Do not resize the playable bog to hide the outline of its surrounding water.

## Known traps

The soft red channel is cleared at non-floor surfaces. A global interpolation pulls a thin stream toward those cleared texels. A global UV warp displaces the adjacent grass. Both are unsuitable.
