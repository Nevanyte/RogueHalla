# P-SCULPTED-RECOVERY-1

## ID and outcome

P-SCULPTED-RECOVERY-1 serves phase 3 items 16 and 16a, D10.
Return a hero from an interrupted attack through already shown preparation
and keep their carried weapon steady across the speed thresholds.

## Dependencies

codex/sculpted-contact at 15626068d. Retain all fitted poses and the
incoming direction, equipment, confirmed cue, visibility and stride clocks.

## Relevant legacy paths

- packages/client and packages/shared for released and cancelled actions
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.Sculpture.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs

## New paths

A short local return from the displayed hero windup to the active guard
and continuous carry motion near the walk and run thresholds.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including generated metadata.

- Scripts/Presentation/Sculpture/BrushFighter.cs and SculptedActor.cs
- Scripts/Presentation/Sculpture/SculptedActor.{Motion,Footwork,Hands,Cast,HeroReturn}.cs
- Tests/Editor/SculptedRecovery*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-TICK, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No server, prediction, protocol, content or gameplay changes.

## Behaviour to preserve

Every received release keeps its original time, sector, pose and ordinal.
An interrupted preparation must never trigger contact, a projectile, a visual
finisher or another ordinal. Face the current heading even mid-stride.
Preserve immediate equipment changes, death, occlusion and reduced motion.

## Acceptance checks

- Reproduce the abrupt return from a cancelled bow lift. Use the previously
  displayed windup and retreat without ever advancing to the release key.
- Inspect all six weapons including fists with travel, head turns, repeated
  cues, swaps, casts and cuts. Check continuity near gait boundaries.
- Run the directional reach and hand checks and a local Unity Web build.

## Validation commands

- scripts/gate.sh --quick --base 15626068d on the packet branch
- scripts/gate.sh --quick --base 15626068d --oracle packet/P-SCULPTED-RECOVERY-1
- scripts/gate.sh --base 15626068d --oracle packet/P-SCULPTED-RECOVERY-1 with local Postgres

## Risk and suggested model tier

A direct blend can swing an arm beyond its attack. Keep retraces inside the
sampled preparation. Clear stale poses on replacement. Unity presentation.
