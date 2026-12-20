# P-SCULPTED-DIFFUSION-1

## ID and outcome

Phase 3 item 16, local visual study only. Keep an illuminated cage visible near its source, then soften it on distant wet paper. Prevent a rigid eight-point mark from competing with actors or looking like an attack warning.

## Dependencies

Stages 61–119 in the private art Unity project. The original SculptedLight.hlsl is the stage 116 file recorded in Checks/Layer.json. All Grand players and the joint team's follow-up remain separate.

## Relevant legacy paths

packages/client/src/main.ts starts the map scene. Regional lamps and this projected shading are local Unity presentation. Use the accepted lamp field and the existing posed shadow atlas.

## New paths

- docs/backlog/packets/P-SCULPTED-DIFFUSION-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedDiffusionOracleTests.cs and matching metadata

## Exclusive write scope

Private numbered study only. The new paths and the cage branch in client-unity/UnityProject/Assets/Resources/Relief/SculptedLight.hlsl. Study cameras, measurements and proof stay beside the staged client. No changes to the joint build, quests, runtime source packages or Rust.

## Contracts and references

R-AUTH, C-OBS, D9 and ADR 0008. The revision affects projected pigment only. Preserve the current lamp visibility, map coordinates, masks, back face response, wet slope, specular tier and source falloff.

## Behaviour to preserve

Keep a visible, stationary near shadow. Fade its contrast with increasing projected distance, preserving the angular average of the existing grate. No extra vertices, texture reads, passes, lights, dynamic loops or resource bindings. No change to other lamp types, the disabled pattern or the contact atlas.

## Acceptance checks

A red editor oracle requires a bounded, distance-dependent contrast envelope on the cage. Check the angular mean and near and far amplitudes derived from that expression. Render matched cameras with and without the pattern at a fixed clock. Include wet and dry terrain plus a second source. Retain a no-player control and record source position in the actual camera projection. The far band must lose most of its radial contrast while the near band retains local detail. Compare sky-only images, shadow atlas bytes, actor presence, lamp counts and source records. Inspect the result, even if the measurements pass.

## Validation commands

- Run Unity EditMode filters SculptedDiffusionOracleTests, SculptedRadiance, SculptedSheen, SculptedLamps, SculptedLamplight and region shader checks.
- Run python3 -B Source/compare.py on matched captures.
- Check the studio stack through 120. This private study requires a separately authorised player adoption before a full repository handoff.

## Risk and suggested model tier

Shader review. Direct raster comparison on the native client is needed alongside the bounded angular check.

## Known traps

Disabling the whole lamp also removes its diffuse, reflection and shadows. Disable just the pattern for the principal control. Use map-plane distances corrected for the projected aspect ratio.
