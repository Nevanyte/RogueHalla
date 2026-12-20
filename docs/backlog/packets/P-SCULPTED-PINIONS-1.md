# P-SCULPTED-PINIONS-1

## ID and outcome

Phase 3 item 16. Give the Archon's six wings a single forward fold around each confirmed sword stroke. The silhouette should read as one cut at combat scale, with the same visible sword contact. Keep the windup and existing travel movement.

## Dependencies

Private sculpted study through 121. The existing rig banks and actor presenter, the public weapon guides and the fixed-seed Grand map as local rehearsal inputs. The joint Web player retains its existing source.

## Relevant legacy paths

packages/client/src/main.ts enters the legacy map. Public attacks, weapons and body heights already arrive from Rust. Use the current Unity rig and event stream for presentation. No changes to legacy code.

## New paths

- docs/backlog/packets/P-SCULPTED-PINIONS-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SculptedPinionsOracleTests.cs and generated metadata
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedPinions.cs and generated metadata

## Exclusive write scope

Private art study only. The new paths and the following under client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture.

- SculptedActor.Portents.cs
- SculptedActor.Motion.cs

Local controls, evaluation scripts and receipts accompany the source. No edit to an existing test, imported source asset, rig, cue, map, gameplay, client staging for the joint player or shared worktree.

## Contracts and references

R-AUTH, C-OBS, ADR 0008 and D9. This is a visual response to delivered input. The joint movement cannot start an attack, move or select a target, make a hidden subject visible, change a hitbox or provide gameplay collision.

## Behaviour to preserve

Use the freshly evaluated pose each frame. Restrict movement to the six known terminal wing branches and the 240 ms following an actual release. Keep the contact key, weapon, feet, movement, other figures and reduced poses identical. Preserve the existing three paired layers, checking each pivot and parent. The wing bases cannot translate. Cover still, windup without release and interrupted follow-through.

## Acceptance checks

Use SculptedPinionsOracleTests before applying the proposed change, then again on the final study. Keep its code and metadata fixed. Check the production mesh and all three sword cuts at 60 Hz, including a moving subject at three headings on Grand terrain. The protected joints, untouched inputs, contacts, still and unconfirmed controls must match. Compare visibility at two scales. Check the deformed tips, direction of motion and return to the original silhouette.

## Validation commands

Unity EditMode filters SculptedPinions, SculptedPortents, SculptedMotion, SculptedCreature, SculptedPaws, SculptedBody, SculptedConfluence, SculptedEdgefit. Run the fixed field rehearsal from the same map and camera, verify the measured transforms, check the whole private source stack and retain the evidence. Project adoption and the full release gate remain separate.

## Risk and suggested model tier

Animation and presentation. The screen view is steep. A symmetrical wing rotation can move both crests toward the ground, obscure the target or look like a second strike. Reject the change if the image disagrees with the measured movement.

## Known traps

A contact in the supplied local test arc establishes only the visibility and position of the demonstration. Only a live server can decide whether a blow lands. Only the three delivered attacks should advance the sequence.
