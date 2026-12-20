# P-SCULPTED-SHADOWPREFIX-1

## ID and outcome

P-SCULPTED-SHADOWPREFIX-1 serves Phase 3 item 16. The existing shared colour gate found a direct live-prefix upload in the projected actor shadows. Centralise that upload while preserving the exact linear wash, alpha, live count and cost.

## Dependencies

Grand03 tree 3c05f96585ac990260e5861bce69448e10f660d3 pinned at private 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1. Keep all sealed sources intact.

## Relevant legacy paths

packages/client/src/main.ts starts the arena. Projected posed shadows are Unity presentation. The existing visual reference is the linear Color computed by ProjectedFigureShadow.Write and read by the mesh in Grand03.

## New paths

- docs/backlog/packets/P-SCULPTED-SHADOWPREFIX-1.md
- client-unity/UnityProject/Assets/Tests/Editor/ShadowPrefixOracleTests.cs and .meta

## Exclusive write scope

The new paths plus two runtime files.

- client-unity/UnityProject/Assets/Scripts/Presentation/SrgbMeshColors.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/ProjectedShadowPage.cs

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and the existing mesh colour rule in scripts/gate.sh. No changes to the gate, generated mirrors, network or gameplay.

## Behaviour to preserve

A page stores four vertices per shadow in a reusable buffer. Upload only the live prefix. The source Color is computed in linear space. Preserve the exact float channels. Existing sRGB palette and full-buffer functions keep their signatures and behaviour.

## Acceptance checks

Reproduce the missing shared prefix overload before implementation. Verify bit-equivalent colour and alpha on actual mesh readback at shrinking counts. Do not upload spare capacity or allocate per frame. Confirm the projected page uses the shared helper and run the preflight on the cumulative source.

## Validation commands

- Unity EditMode filter ShadowPrefixOracleTests before and after, plus SrgbMeshColorsEditModeTests, SculptedPenumbra and ActorShadowStripEditModeTests.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SHADOWPREFIX-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SHADOWPREFIX-1 with private PostgreSQL.

## Risk and suggested model tier

Small Unity rendering correction. Test the true upload, including partially filled buffers.

## Known traps

A second colour space conversion would darken the wash. Sending the complete array would retain unused vertices.
