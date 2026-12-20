# P-SCULPTED-RESPONSES-1

## ID and outcome

P-SCULPTED-RESPONSES-1 serves phase 3 items 16 and 16a under D10.
Move incoming contact keys from a fixed lift to the currently visible torso.
Keep one jade healing mark, its delivered number and its plate. Use the
existing strong-hit response and colour break. Keep the existing weapon
motion, windup, warning, reach, LOS and ground contact drawing.

## Dependencies

codex/sculpted-wandwork at ff33dc00b. Uses the RH01 field surfaces,
CH01 champion joints, published actor poses and existing FX receipts.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts and FxView.ts
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Fx.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/Thunderbrush/
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/

## New paths

ResponseAnchor.cs, InkCanvas.Recipient.cs and editor tests for moving contacts.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/{FieldRig,SculptedActor,ResponseAnchor}.cs
- Scripts/Presentation/SpriteActorPresenter.Sculpture.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.{Contact,Recipient}.cs
- Scripts/View/ArenaView.{Fx,Thunderbrush}.cs
- Tests/Editor/SculptedResponsesTests.cs
- Frozen oracle on the packet branch at Tests/Editor/SculptedResponsesOracleTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep the current wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep reference weapon sizes and projected movement unchanged. Measurements
use the visible artist-authored torso after posing. Never infer the simulation
collision point, attack angle for SigHit, a critical bit, enemy location,
reveal, duration or damage from this anchor. Preserve sprite fallback,
the reserved kind 5 path and restrained reduced motion.

## Acceptance checks

- Baseline must miss the six moving posed target checks. Leave their assertions fixed.
- Test the projected torso through turns, lateral movement and crowd scaling.
  Keep the sort row at the base and colour in the same short impact window.
- Exercise current named impact codes, ordinary hit, glance, shield deflection,
  stagger and heal. Check hidden, invalid, reduced and reused figures.
- Review both cameras with the sculpted poses and painted maps. Compare the
  release and contact rows and run local WebGL room checks after the build.

## Validation commands

- scripts/gate.sh --quick --base ff33dc00b on the packet branch
- scripts/gate.sh --quick --base ff33dc00b --oracle packet/P-SCULPTED-RESPONSES-1
- scripts/gate.sh --base ff33dc00b --oracle packet/P-SCULPTED-RESPONSES-1 with local PostgreSQL

## Risk and suggested model tier

A long weapon, wings or an overhead can pull aggregate bounds away from
a small body. Verify the torso mapping independently and avoid allocations
during pose sampling. Unity graphics and client tier.

## Known traps

Leave the origin at the feet for movement, outgoing strokes and draw ordering.
A server contact carries a recipient, without an anatomical contact coordinate.
Do not infer an impact from a windup, a weapon trace or a missing attacker.
