# P-SCULPTED-BASIN-1

## ID and outcome

P-SCULPTED-BASIN-1 serves phase 3 items 16 and 16a under D10.
Break the straight cliff foot of the volcano into leaning shoulders
and an uneven collar of cooled rock. Preserve the continuous lava
pigment, three open mouths and exact public blocker plan.

## Dependencies

codex/sculpted-carry at defe6c219. Keep the approved Scorch layout and the shared river and fall shader.

## Relevant legacy paths

The legacy signature plan and its existing public terrain export.
Only the 3D geometry describing the supporting rock changes.

## New paths

No additional meshes or imported textures. Add focused geometry
tests to the existing editor suite.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Relief/Relief.bytes
- Tests/Editor/SculptedBasin{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Pin the RHG1 record order, keep all other regions intact and preserve
the two molten records. No gameplay, layout, level or collider changes.

## Acceptance checks

- Confirm the upper shoulders leave room to break the grade.
- Check actual water, bank and path projections in all four strips.
  Ensure that raised stones stay off walkable ground, indices and
  record lengths fit, and the public channel remains visible.
- Review wide and close views, web shaders and real client routes.

## Validation commands

- scripts/gate.sh --quick --base defe6c219 on the packet branch
- scripts/gate.sh --quick --base defe6c219 --oracle packet/P-SCULPTED-BASIN-1
- scripts/gate.sh --base defe6c219 --oracle packet/P-SCULPTED-BASIN-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A displaced rock could suggest a walkable area is blocked. Unity graphics and client tier.

## Known traps

Move only the existing solid courses. Use thin chips at grade.
Retain the contact between the molten geometry and flowing ground.
