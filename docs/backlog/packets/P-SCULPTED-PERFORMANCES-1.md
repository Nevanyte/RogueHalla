# P-SCULPTED-PERFORMANCES-1

## ID and outcome

P-SCULPTED-PERFORMANCES-1 serves phase 3 items 16 and 16a. Finish the overlapping combat
poses from the 3D conversion. Preserve a readable cast through ordinary incoming hits.
Polish the class weapon grips and arcs in moving combat without changing contact timing.

## Dependencies

codex/sculpted-atrium at 2c719e9f0. Cast and Ink presentation, five class banks and current
armament, Wish and visibility records. The live Swarm and Freeze reviews exposed the overlap.

## Relevant legacy paths

- packages/client/src/render/FxView.ts lines 1–5 for the local and delayed receipt clocks
- packages/client/src/render/WishFx.ts lines 1–8 and 42–49 for cast warnings and receipt lifetime
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs for current pose precedence

## New paths

Editor presentation tests and refined champion tracks.

## Exclusive write scope

Under client-unity/UnityProject/Assets with Unity-generated metadata where applicable.

- Scripts/Presentation/Sculpture/** and Scripts/Presentation/WishFxPresenter*.cs
- Scripts/Presentation/SpriteActorPresenter.Sculpture.cs, SpriteActorPresenter.CombatCues.cs,
  SpriteActorPresenter.Cast.cs and SpriteActorPresenter.Thunderbrush.cs
- Resources/Sculpture/ hero motion banks only
- Tests/Editor/SculptedPerformance*Tests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-PARITY, D1, D5, D6, D7, D9, D10 and R-AUTH. Viewer art only.

## Behaviour to preserve

Respect all confirmed weapon marks, cast termination, explicit interruption, death, concealment,
motion reduction and the original time, heading, target and placement of each public action.
Keep hit colours readable. No new gameplay, target inference or inputs.

## Acceptance checks

- An ordinary hit can currently replace the first visible Freeze pose. The frozen test must fail
  on the base and pass once that pose survives the hit.
- Exercise overlap, movement, interruption, retirement and reduced motion in the real presenters.
- Preserve grip contact, root and marked timing on equipment changes. Review the axe offhand
  throughout its stroke and sample weapon arcs at multiple headings and travel directions.
- Run Unity, WebGL and a real local match. Keep live evidence separate from directed posing.

## Validation commands

- scripts/gate.sh --quick --base 2c719e9f0 on the packet branch
- scripts/gate.sh --quick --base 2c719e9f0 --oracle packet/P-SCULPTED-PERFORMANCES-1 on implementation
- scripts/gate.sh --base 2c719e9f0 --oracle packet/P-SCULPTED-PERFORMANCES-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artists with manager review. Verify hand contact and action timing by eye
and by measurement against animated meshes.

## Known traps

Repeated ordinary hit poses can mask a whole warning even when the target flash remains visible.
A cast ending in a fizzle must never show a landing. Bow draws and explicit weapon releases are
separate receipts. An extra grip fit on one frame can kink the neighbouring keys.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedPerformanceOracleTests.cs and its generated meta
