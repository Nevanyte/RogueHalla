# P-SCULPTED-STRIDE-1

## ID and outcome

P-SCULPTED-STRIDE-1 serves phase 3 items 16 and 16a under D10.
Remove the abrupt changes of joint pose at low speed and at the walk to run threshold. Keep the supplied positions, facing angles and attack contact poses across free movement.

## Dependencies

codex/sculpted-pigment at 3ae09c1ce. Keep the existing local rig data, recorded weapon clips and foot solver. Assets and controller timings are unchanged.

## Relevant legacy paths

Actor presentation of observed movement, existing locomotion, posture and hit registration in the Unity presentation layer. Legacy is a read-only reference for facing and travel.

## New paths

Two Unity editor test files. Use the existing motion clock, with no new state on the wire.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/BrushFighter.cs, FieldRig.cs, SculptedActor.cs, SculptedActor.Hands.cs, SculptedActor.Cast.cs and SculptedActor.Motion.cs
- Tests/Editor/SculptedStrideOracleTests.cs (frozen) and SculptedStrideTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the velocity cap, motion clock, cadence, release moment, target angle, contact point, registered combat arcs, hard cuts, visibility, death, guard, bow and reduced motion behaviour. No locomotion code outside the presentation layer.

## Acceptance checks

Require continuity immediately around the old hero and creature speed boundaries. Exercise all 35 rigs, eight travel directions, held weapons, fists, casting, hit and block, start and stop and reduced motion. Check consecutive planted feet. Review paired clips on five real terrain maps. Compare browser journeys and run the Unity suites.

## Validation commands

- scripts/gate.sh --quick --base 3ae09c1ce on the packet branch
- scripts/gate.sh --quick --base 3ae09c1ce --oracle packet/P-SCULPTED-STRIDE-1
- scripts/gate.sh --base 3ae09c1ce --oracle packet/P-SCULPTED-STRIDE-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Upper body or foot drift must never suggest contact outside the received strike. Unity graphics and client tier.

## Known traps

Sample both clips at their own clock. Never blend from the previous frame's solved pose. Hero swings still use their complete authored arc with directional feet underneath.
