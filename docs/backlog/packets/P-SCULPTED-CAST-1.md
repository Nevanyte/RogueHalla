# P-SCULPTED-CAST-1

## ID and outcome

P-SCULPTED-CAST-1 serves phase 3 items 16 and 16a. Continue the owner-directed art overhaul.
Give the observed caster an anticipation that fits the public windup, a distinct confirmed release
and an interrupted return. Refine the five heroes' gestures and their leg motion while moving.

## Dependencies

Base codex/sculpted-hall at 1ee3b83d6. Use the existing observed Wish cues, per-hero pose banks,
palette and brush artwork, leg solver and presentation clocks.

## Relevant legacy paths

- packages/client/src/render/WishFx.ts lines 1–17 and 42–49, windup lifetime, interruptions and presentation
- packages/client/src/render/FxView.ts lines 160–161, handoff to the Wish presenter
- client-unity/UnityProject/Assets/Scripts/Presentation/WishFxPresenter.cs, accepted public cue records
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs, pose precedence

## New paths

Visual cast timing per observed figure, authored motion banks and tests of the live presenters.

## Exclusive write scope

Under client-unity/UnityProject/Assets with generated metadata where applicable.

- Scripts/Presentation/Sculpture/**
- Scripts/Presentation/SpriteActorPresenter.{Sculpture,CombatCues,Cast,Thunderbrush}.cs
- Scripts/Presentation/WishFxPresenter.cs and WishFxPresenter.*.cs
- Scripts/View/ArenaView.Thunderbrush.cs and Scripts/Presentation/Thunderbrush/InkCanvas.Quests.cs
  for fitting the existing owner-only stroke to the moving hand
- Resources/Sculpture/{Eldra,Varr,Moss,Torven,Solvi}.bytes
- Tests/Editor/SculptedCast*Tests.cs except the frozen oracle
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-TICK, C-PARITY, R-AUTH, D1, D5, D6, D7, D9, D10 and ADR 0024.
This is visual only. Retain the existing server observation boundary and comparison path.

## Behaviour to preserve

- Only a delivered cue concerning a visible actor can start its performance. Do not play a
  release from a local timer, cancelled cast, stale receipt or inferred outcome. A visible
  ground effect can still outlive its caster. Preserve the existing visibility of its geometry.
- Use existing movement and facing. No root displacement from animation and no local combat logic.
  A new action, death, disappearance or reset must not leave a stale cast in the next pose.
- Reduced motion must distinguish preparation from release. Preserve the existing warning information.
- Refine the motion around marked frames. Preserve the marked release, equipment, lower-body data,
  unrelated channels and all attack poses in the stored banks.

## Acceptance checks

- Cancel a visible Frost cast by an accepted WishEnded shortly after the start. Its Freeze pose
  must clear immediately. This fails on the packet base.
- Cover six Wish performances, reduced motion, starts with different durations, interruptions,
  missing or delayed records, movement, competing cues and observer visibility.
- Attach a personal invocation to its displayed hand while keeping its symbol upright beside the caster.
  A private notice carries no target point. Never draw an inferred destination.
- Review every supported gesture on the sculpted actors and painted 3D ground. Keep controlled
  review and evidence from ordinary Web client play distinct.

## Validation commands

- scripts/gate.sh --quick --base 1ee3b83d6 on the packet branch
- scripts/gate.sh --quick --base 1ee3b83d6 --oracle packet/P-SCULPTED-CAST-1 on implementation
- scripts/gate.sh --base 1ee3b83d6 --oracle packet/P-SCULPTED-CAST-1 with local Postgres

## Risk and suggested model tier

High. Owner-requested artists with manager review. Pay special attention to time bases, presentation
ordering, channel interruption and moving attacks.

## Known traps

The public event clock is in milliseconds. Pose time is in seconds. A landed Wish may have no visible
caster. A queued telegraph may be removed before its caster leaves the presentation dictionary.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedCastOracleTests.cs and its generated meta
