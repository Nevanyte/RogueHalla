# P-SCULPTED-RESIDUE-1

## ID and outcome

P-SCULPTED-RESIDUE-1 serves phase 3 items 16 and 16a under D10.
Reveal the ten existing defeat emblems with a moving, broken edge under
the falling body. Separate the two garnet seals from the violet stone.
Keep ordinary mob flecks and the original fade timing.

## Dependencies

codex/sculpted-castfit at 4dc0075d6. Uses the existing Afterimage material property block and the field
library of regional seals.

## Relevant legacy paths

packages/client for the legacy visibility, creature identities and
defeat presentation.

## New paths

CreatureDefeatInk.cs and the two scoped test classes.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/{Afterimage,CreatureDefeatInk}.cs
- Resources/Sculpture/Figure.shader
- Tests/Editor/SculptedResidue{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Actor identity, visibility, elapsed clocks, active surfaces, transforms,
fade and sorting order. No seal on an unseen death. Keep the quiet setting
still and leave all twenty common dissolves intact. The edge never expands
the footprint. Never reveal a new figure or infer an outcome.

## Acceptance checks

- Prove the earlier emblems all lack a moving edge at 710 ms and pass
  the same test unchanged after the art change.
- Check the original fade envelope, reuse, a first sighting after defeat,
  switching reduced motion on an existing material and normal flecks.
- Compare paired native scenes with the same regional maps and bodies.
  Measure the revised garnet marks against the same underlying paving.
- Exercise local WebGL entry, movement and combat on five routes.

## Validation commands

- scripts/gate.sh --quick --base 4dc0075d6 on the packet branch
- scripts/gate.sh --quick --base 4dc0075d6 --oracle packet/P-SCULPTED-RESIDUE-1
- scripts/gate.sh --base 4dc0075d6 --oracle packet/P-SCULPTED-RESIDUE-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Fine red strokes can recede into the Sentenced paths. Unity graphics and client tier.

## Known traps

Both the actor and the seal use the figure shader. An unscoped property
change can alter living actors, shared equipment or fresh figures in the
pool. The mark can be occluded while the body is still on screen.
