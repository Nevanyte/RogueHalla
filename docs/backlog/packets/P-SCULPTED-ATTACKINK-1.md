# P-SCULPTED-ATTACKINK-1

## ID and outcome

P-SCULPTED-ATTACKINK-1 serves phase 3 items 16 and 16a under D10.
Make each third contact a legible held ink silhouette followed by a short
regional colour burst. Show local bow tension and orb travel, keep the
fencer on a narrow line and add a broken wash inside visible windups.

## Dependencies

codex/sculpted-portico at 2b0f6afb1. Depends on the posed 3D actors, delivery, receipt, reach, held shot and wake paths.
Keep the shape and ordinal data of the preceding series.

## Relevant legacy paths

packages/client and packages/shared for attack and projectile presentation.
Use crates/rh-sim/src/content.rs and client-unity/RoguehallaNet only as
read references for delivered shapes, events and visibility.

## New paths

The release, finishing and preparation helpers and the tests in the scope below.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/View/ArenaView.cs and ArenaView.Thunderbrush.cs
- Scripts/Presentation/HitZonePresenter.cs and SpriteActorPresenter.Ink.cs
- Scripts/Presentation/Sculpture/SculptedActor.Ink.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.{Finishing,Launch,Reach,Recipient,WeaponLoad,Weapons}.cs
- Tests/Editor/SculptedAttackink{OracleTests,ImpactOracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Do not infer a new melee windup. Keep bow draw private. Preserve projectile
centres, starts and destinations. Only existing receipts can colour a figure.
Preserve the pause on the third release, cancellation, actor foot position,
the complete fan edge, classic display and motion reduction.

## Acceptance checks

- On the parent, observe missing tension and warning art and a critical strike
  through the centre of the victim. Verify those tests unchanged on the candidate.
- Compare all five champions, six loadouts, three ordinals and eight headings.
  Check movement across, toward and away from aim and both chest modes.
- Inspect five regional warnings against the original mesh and paired captures.
- Check reduced motion, draw cancellation and crowded batches. Exercise
  five local WebGL routes after the native presentation tests.

## Validation commands

- scripts/gate.sh --quick --base 2b0f6afb1 on the packet branch
- scripts/gate.sh --quick --base 2b0f6afb1 --oracle packet/P-SCULPTED-ATTACKINK-1
- scripts/gate.sh --base 2b0f6afb1 --oracle packet/P-SCULPTED-ATTACKINK-1 with local PostgreSQL

## Risk and suggested model tier

High visual risk where effects cross crowded bodies and snow. Unity graphics and client tier.

## Known traps

A server projectile may arrive after the existing third-stroke
window. Keep that normal response. A body's colour splash conveys a hit,
never an extension of the damaging sector. Position and coverage are
separate checks.
