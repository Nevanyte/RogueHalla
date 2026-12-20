# P-SCULPTED-PORTENTS-1

## ID and outcome

P-SCULPTED-PORTENTS-1 serves phase 3 items 16 and 16a under D10.
Distinguish the ten regional bosses as they prepare to act, without moving
a release, projecting a guessed hit or lengthening the brush past the mesh.

## Dependencies

codex/sculpted-footprints at 6dbd26f99. Uses the existing displacement-constrained approach
curves, skinned field renderer and delivered start, commit and interruption cues.

## Relevant legacy paths

- packages/client/src/render/MobView.ts and FxView.ts
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/
- client-unity/UnityProject/Assets/Resources/Sculpture/Figure.shader
- crates/rh-sim/src/ and client-unity/RoguehallaNet/Net/ for public combat shapes

## New paths

PreparationPigment.cs, SculptedActor.Portents.cs and editor tests.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Sculpture/Archon.bytes, AshDrake.bytes and PoxBehemoth.bytes
- Resources/Sculpture/Figure.shader
- Scripts/Presentation/Sculpture/FieldRig.cs and PreparationPigment.cs
- Scripts/Presentation/Sculpture/SculptedActor.cs, SculptedActor.Motion.cs and SculptedActor.Portents.cs
- Tests/Editor/SculptedPortents*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep the current wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

- Feed anticipation through the current constraint for melee. End at the
  existing pre-release sample. No bow, target, projectile or release override.
- Keep the same actor root, leg solver, heading, contact, pose index, window
  and interruption. Release follows the delivered outcome. No new timers.
- Apply ink locally on the named material or anatomical part. A cancelled
  or missing action, a dead actor or a reduced-motion view clears it.
- Leave ordinary enemy, champion and merchant poses unchanged. Keep the
  established world projection, screen priority and reaction inversion.

## Acceptance checks

- Freeze one preparation and release regression per boss.
- Exercise three confirmed actions, opposition between travel and facing,
  interruptions, re-use, reduced motion, ordinal, clocks and every ordinary rig.
- Compare numeric joint samples from the same pre-change and revised
  encounters. Require identical release matrices and follow-through.
  Check all three authored banks for changes outside RGB.
- Review gameplay and close views on five recorded maps and a local
  WebGL session for each champion.

## Validation commands

- scripts/gate.sh --quick --base 6dbd26f99 on the packet branch
- scripts/gate.sh --quick --base 6dbd26f99 --oracle packet/P-SCULPTED-PORTENTS-1
- scripts/gate.sh --base 6dbd26f99 --oracle packet/P-SCULPTED-PORTENTS-1 with local PostgreSQL

## Risk and suggested model tier

A bright preparation can disappear on a pale surface or suggest an early strike. Unity graphics and client tier.

## Known traps

Boss preparation times vary by weapon. A still pose for the Executioner can
only occupy the server's short anticipation. A visual alignment check cannot
prove an extra collision or justify moving a hit. A limb can be hidden by
the body from above. Check the Drake's neck and both edges of the ice slab.
