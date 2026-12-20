# P-SCULPTED-CARRY-1

## ID and outcome

P-SCULPTED-CARRY-1 serves phase 3 items 16 and 16a under D10.
Show a brief transfer of weight when equipment changes on a free
hero. Let body and carried gear respond to stopping, acceleration and
turning without moving the boots or changing any authored attacks.

## Dependencies

codex/sculpted-lamplight at f73b49741. Use the existing observed weapon, hero rig, heading and stance. Keep
the projected sole sampler after the final pose.

## Relevant legacy paths

Legacy movement responses and the installed free guards and combat
poses. Respect the delivered identity and weapon from each update.

## New paths

Upper body steering and weapon-specific settling, and rig composition
tests for the five existing playable heroes.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/HeroStride.cs
- Scripts/Presentation/Sculpture/SculptedActor{,.Motion,.Carry,.BodyTransitions}.cs
- Tests/Editor/SculptedCarry{OracleTests,ArtTests,RigTests}.cs
- Tests/Editor/SculptedBody{CompositionTests,MotionTests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep hand sockets, boot projection, root, visible attack volumes,
timing, stance priority, visibility and reduced motion. A change of
weapon never waits for the rendering.

## Acceptance checks

- Compare two identical held guards with a change of equipment in
  just one. Require a bounded transient followed by agreement.
- Inspect all five roles with all five weapons and fists. Measure
  the displayed hands and boots, strafe and stop and compare contacts.
- Exercise the existing direction, release, colour and travel suites,
  plus five live WebGL approaches.

## Validation commands

- scripts/gate.sh --quick --base f73b49741 on the packet branch
- scripts/gate.sh --quick --base f73b49741 --oracle packet/P-SCULPTED-CARRY-1
- scripts/gate.sh --base f73b49741 --oracle packet/P-SCULPTED-CARRY-1 with local PostgreSQL

## Risk and suggested model tier

Medium. An accidental additive lean during an attack could shift
the displayed hit. Keep the effect on fresh free poses only. Unity graphics and client tier.

## Known traps

Shield raise and the owner pickup overlay own their poses. Test cuts,
pauses and repeated poses. Do not accumulate the extra tilt.
