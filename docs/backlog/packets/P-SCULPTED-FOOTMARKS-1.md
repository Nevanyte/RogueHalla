# P-SCULPTED-FOOTMARKS-1

## ID and outcome

P-SCULPTED-FOOTMARKS-1 serves phase 3 items 16 and 16a under D10.
Register the optional adaptive line with each faction mark through tight
sprite trims, ground projection and local directional equipment transforms.

## Dependencies

codex/sculpted-apothecary at aae7406b3. SpriteOutline already draws a
separate sampled quad over a fixed marker. The compact frame study found
that the Plague outline was offset by more than 25 source texels.

## Relevant legacy paths

- packages/client/src/render/
- docs/adr/0024* and crates/rh-sim/src/archetype.rs
- client-unity/UnityProject/Assets/Scripts/Presentation/FactionIndicators.cs
- client-unity/UnityProject/Assets/Resources/Shaders/RhActorOutline.shader

## New paths

Reconstruct atlas pixels for both sources independently in an editor
regression and test the presenter with a changing public foot box.

## Exclusive write scope

Within client-unity/UnityProject/Assets including editor-generated metadata.

- Scripts/Presentation/SpriteOutline.cs
- Tests/Editor/SculptedFootmarks*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Rust supplies all positions and dimensions. No simulation, protocol, prediction,
command, physics or visibility changes.

## Behaviour to preserve

The default setting remains off. Preserve all six colour shapes, footmark
anchors, companion cut and union, draw order, opacity, quality settings and
the existing conversion of half-extents with the squashed ground projection.
Leave the fixed fallback for missing dimensions in place.

## Acceptance checks

- Demonstrate failure with the current trimmed shapes before the fix.
- For each mark, verify the source atlas coordinate at the centre and two
  off-centre locations. Check a rotated companion in cut and union modes.
- Show real models and isolated shapes on the same terrain at two distances,
  with explicit and fallback sizes. Check the ordinary disabled setting too.
- Exercise legacy outline and actor tests, the editor, and WebGL.

## Validation commands

- scripts/gate.sh --quick --base aae7406b3 on the packet branch
- scripts/gate.sh --quick --base aae7406b3 --oracle packet/P-SCULPTED-FOOTMARKS-1
- scripts/gate.sh --base aae7406b3 --oracle packet/P-SCULPTED-FOOTMARKS-1 with local PostgreSQL

## Risk and suggested model tier

This transform is shared with other optional sprite outlines. Unity client tier.

## Known traps

The pivot is relative to the entire sprite rectangle. The texture rectangle
begins inside that rectangle when transparent borders are removed. Neither
a symmetric padding estimate nor moving the game actor corrects this offset.
The decorative marks retain their individual silhouettes. A triangle or a
trefoil is a faction symbol. Collision still uses the supplied box.
