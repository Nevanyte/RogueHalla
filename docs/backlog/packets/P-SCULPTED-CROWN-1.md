# P-SCULPTED-CROWN-1

## ID and outcome

P-SCULPTED-CROWN-1 serves phase 3 items 16 and 16a under D10.
Keep health tracks and names close to the projected heads of visible 3D actors. Preserve the shape of each actor and the corners of its weapon. Keep names, hit points and jade protection together when neighbours compete for space.

## Dependencies

codex/sculpted-tutor at bd64d4374. Use the live sculpted actors, public equipped weapon, existing name ordering, track geometry and predicted view poses.

## Relevant legacy paths

The read-only packages/client/src actor presentation supplies the original information. SpriteActorPresenter, OverheadIndicators and the current native banks define the renderer and observation boundary.

## New paths

Three presentation sources with height measurements, carried clearances and nearby upper body reservations. Two editor test sources.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/SpriteActorPresenter.cs, SpriteActorPresenter.ActorArt.cs and SpriteActorPresenter.Readouts.cs
- Scripts/Presentation/OverheadIndicators.cs, SpriteActorPresenter.Crowns.cs, CarriedHeight.cs and SculptedReadoutCrown.cs
- Tests/Editor/SculptedCrownOracleTests.cs (frozen) and SculptedCrownTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Retain bar widths, colours, public amounts, hidden and defeated figures, one name per pack and control cues. Leave body placement, attack direction, visible effects, world anchors, map, fade rules, draw priority and classic fallback intact.

## Acceptance checks

Exercise the training dummy and champion, changed equipment, suppression and return. Compare controlled projections across all 38 figures, 30 hero loadouts, eight headings and nine travel choices including standing. Measure movement in packed and separated groups. Run the browser in practice and on all five approaches.

## Validation commands

- scripts/gate.sh --quick --base bd64d4374 on the packet branch
- scripts/gate.sh --quick --base bd64d4374 --oracle packet/P-SCULPTED-CROWN-1
- scripts/gate.sh --base bd64d4374 --oracle packet/P-SCULPTED-CROWN-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Separate concealed or removed objects from the figures participating in placement, including when actors are pooled. Unity graphics and client tier.

## Known traps

Silhouette clearances depend on the art bank, motion and equipment. A weapon may cross a name during a transient attack. Avoid per-frame mesh reads. Multiple actors in one spot can run out of space. No hitbox may be inferred from the painted body.
