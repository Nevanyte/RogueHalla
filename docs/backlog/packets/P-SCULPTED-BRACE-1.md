# P-SCULPTED-BRACE-1

## ID and outcome

P-SCULPTED-BRACE-1 serves phase 3 items 16 and 16a, D10. Keep shield strikes legible
when the raised rim projects over the head from the north. Preserve confirmed aim,
movement, reach, acceptance, mark, root and the three-strike order.

## Dependencies

codex/sculpted-landmarks at bd1eff155. The five existing original CH01 rigs, prior
arm fittings and pose timing. The original RogueHalla north-facing left-arm studies.

## Relevant legacy paths

- packages/shared/src/weapons.ts lines 110–116 define the shield bash
- packages/client/src/render/PlayerView.ts for displayed equipment and facing
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs
  for the observed action, preparation, release, cancellation and gait clocks
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/BrushFighter.cs for grip sampling

## New paths

A small bank of left-arm rotations, an aim-sensitive sampler in the sculpted rig and
editor proofs. Keep the original hero geometry and all wardrobe masks.

## Exclusive write scope

Under client-unity/UnityProject/Assets, with Unity-generated metadata where applicable.

- Resources/Sculpture/ShieldBrace.bytes
- Scripts/Presentation/Sculpture/** for the shield visual sampler and its active pose
- Tests/Editor/SculptedBrace*Tests.cs
- Packet and failing oracle at packet creation only

## Contracts and references

R-AUTH, C-INPUT, C-OBS, C-PARITY, D1, D5, D6, D9, D10. No game rule, wire, simulation,
input, prediction, fog, bot or server edits.

## Behaviour to preserve

Use only actor state and the visible confirmed direction. The block and strike have
different clocks. Keep the underlying pose name, event, root motion and weapon range.
Zero effect outside the northward cone. No physics, target inference or hit decisions.

## Acceptance checks

- A northward strike by Eldra visibly separates the held grip and the head.
- Verify marks and grounded motion with independent travel and aim, including boundaries.
- Preserve unmodified poses, idle guard, rotation wrap, release timing, cancellation,
  hit response and attached weapon. Inspect a Web build and overhead moving comparisons.

## Validation commands

- scripts/gate.sh --quick --base bd1eff155 on the packet branch
- scripts/gate.sh --quick --base bd1eff155 --oracle packet/P-SCULPTED-BRACE-1
- scripts/gate.sh --base bd1eff155 --oracle packet/P-SCULPTED-BRACE-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artist with manager review. Match the existing overhead lens and
the simulation's weapon dimensions without changing either.

## Known traps

Screen-space lifting can make a raised shield look like a halo. A change of walking
direction must not retarget the strike. A visual variant cannot advance a combo or
restart the confirmed mark. Avoid any new frame allocation in ordinary motion.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedBraceOracleTests.cs and its generated meta
