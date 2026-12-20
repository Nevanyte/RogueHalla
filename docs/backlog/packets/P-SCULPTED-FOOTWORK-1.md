# P-SCULPTED-FOOTWORK-1

## ID and outcome

P-SCULPTED-FOOTWORK-1 serves phase 3 items 16 and 16a, D10.
Give the thirty regional enemies and the zombie directional steps and a
grounded return when an observed preparation is cancelled. Restore the
zombie's authored preparation and recovery without predicting a release.

## Dependencies

codex/sculpted-overhead at c9a781276. Use the original RH01 rig banks, the
accepted three-motion attack sequence, public movement samples and cues.

## Relevant legacy paths

- packages/client and packages/shared for the visible mob and combat sequence
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.CombatCues.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/FieldRig.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedMotionStateTests.cs

## New paths

Store four local travel directions, floor probes and return times in
CreatureTransitions beside the original banks. Read the same public display
clock and transform into the visible heading. The only drive is observed
motion relative to the current facing. No inferred cast, spawn, hit or step.

## Exclusive write scope

Under client-unity/UnityProject/Assets including generated metadata.

- Resources/CreatureTransitions with one bytes file per creature
- Scripts/Presentation/Sculpture/CreatureTravel*.cs, SculptedActor.CreatureTravel.cs,
  SculptedActor.Footwork.cs and SculptedActor.Motion.cs
- Tests/Editor/SculptedFootwork*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-TICK, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No prediction, server, policy, protocol or content changes.

## Behaviour to preserve

Keep the observed actor at the delivered position. Preserve movement while
aiming sideways and backwards, confirmed contact times, release directions,
public status, cancellations, interrupted casts, hidden state and reduced motion.
A normal hit cannot become a cancellation. Keep defeat and expiry precedence.
Restore no private pose on reappearance and never infer an attack from fog.

## Acceptance checks

- The zombie enters Windup on a real preparation. A cancel returns to the
  current stride and never advances the sequence. Sample the first frame.
- Exercise travel on all grounded and airborne rigs, moving and stationary
  interruptions, backwards movement and independent facing.
- Verify rig identities, clearance of weapons during returns and unchanged
  release times. Reject invalid extra pose data and preserve the old stride
  for rigs without extra tracks.
- Inspect actual 3D creature animation against 3D terrain and verify the
  WebGL build. Keep local bot, parity, protocol and name visibility tests.

## Validation commands

- scripts/gate.sh --quick --base c9a781276 on the packet branch
- scripts/gate.sh --quick --base c9a781276 --oracle packet/P-SCULPTED-FOOTWORK-1
- scripts/gate.sh --base c9a781276 --oracle packet/P-SCULPTED-FOOTWORK-1 with local Postgres

## Risk and suggested model tier

High. Verify in Unity with skinned meshes as well as algebraic samples.

## Known traps

Remember the pose actually on screen before the cancellation. The held blade
can dip beneath the floor during rotation even when both endpoints are clear.
Keep poses for flight, death, portals, reduced motion and idle independent.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedFootworkOracleTests.cs and its generated meta
