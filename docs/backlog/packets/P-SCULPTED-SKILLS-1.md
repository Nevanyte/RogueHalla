# P-SCULPTED-SKILLS-1

## ID and outcome

P-SCULPTED-SKILLS-1 serves phase 3 items 16 and 16a under D10.
Distinguish the two potion strengths, seven reward signs and three
owner gestures with original moving brush marks. Leave the combat
silhouette readable at gameplay size.

## Dependencies

codex/sculpted-collapse at 91aba5761. Use the current confirmation decoder, stable owner identity,
sculpted actor path and pooled ink meshes.

## Relevant legacy paths

packages/client reward and drink feedback. Follow the live notice
and ability dispatch for the current wire version.

## New paths

The sculpted skill and quest ink, two presenter integrations and
three sets of editor checks.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/View/ArenaView.Thunderbrush.cs
- Scripts/Presentation/SpriteActorPresenter.Cast.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.{Quests,Skills}.cs
- Tests/Editor/SculptedSkills{OracleTests,Tests,EventTests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Rust decides what was awarded or consumed. Keep recipient visibility,
alive status, existing clock, receipt text and cooldowns. Honour reduced
motion and ignore failed, unknown or other players' acknowledgements.

## Acceptance checks

- Show the old potion silhouettes collide and the same oracle then
  separates them. Verify geometry and exact owner notice handling.
- Compare twelve cues on real sculpted models and check expiry,
  orientation and reduced motion in paired Unity frames.
- Test the five live regional approaches in the WebGL client.

## Validation commands

- scripts/gate.sh --quick --base 91aba5761 on the packet branch
- scripts/gate.sh --quick --base 91aba5761 --oracle packet/P-SCULPTED-SKILLS-1
- scripts/gate.sh --base 91aba5761 --oracle packet/P-SCULPTED-SKILLS-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A stale confirmation could repeat a reward on the wrong fighter. Unity graphics and client tier.

## Known traps

Do not treat an input, an offer or a dead address as confirmation.
Large pose gestures must not obscure the heading of the next attack.
