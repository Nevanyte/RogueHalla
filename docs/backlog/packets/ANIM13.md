# ANIM13 — Hold the planted foot through a sharp turn

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, moving actors in combat on small screens.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 with ANIM06 through ANIM12.
- **D-rules** D1 retains the current proof standard, D2 is inapplicable, D5 and D6 are unchanged. D9 and D10 keep this visual and leave the simulated path alone.

## 1. ID and outcome

ANIM13 addresses a remaining sideways jump of a planted paw just after a moving attack. When the heading or path changes abruptly, let the supporting foot catch up over a short interval, with enough room to take a normal step on slow displays. Leave free feet, the body, the weapon and the movement path alone.

## 2. Dependencies

ANIM06 supplied leg measurements, rest anchors and floor checks. The previous travel direction and visible sole position belong to one appearance of one actor. No additional observations are needed.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts` draws the delivered path. The 3D creature’s leg joints are new presentation work. No outcomes or legacy captures change.

## 4. New paths

One Unity editor test source and metadata.

## 5. Exclusive write scope

- `client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Plant.cs` and `SculptedActor.Footwork.cs` in the same folder. Reuse invariant leg measurements and the shared stride phase to cover the cost of the new check.
- On the packet branch, this brief and the two oracle files.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY, ADRs 0008 and 0024. The rendered root, facing and combat cues come from the same observations as before.

## 7. Behaviour to preserve

Keep the old solver for unsupported soles. Retain the authored brace on contact. Do not move the character root, pivot the body to conceal an error, infer a contact event or modify a hit. Reset on discontinuities, pooling and reduced motion. No new managed allocation in the per-frame path.

## 8. Acceptance checks

- Follow the same material point on the lowest pad through a moving Pox Behemoth axe attack. Limit peak projected travel to 6.5 pixels at a reference height of 400 pixels, at both 30 and 60 Hz. Keep the Archon’s corner below 4.3 pixels at 30 Hz.
- Check the delivered aim and root, ground clearance, all three strikes, combat transitions and reduced motion. Limit the adjustment to the plane of the floor and to 0.06 world units. Ease it out within 100 ms.
- Compare 15, 20, 30, 60 Hz and variable intervals including stalls. Review outliers and check timing and allocations in the same local harness.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/SoleTurnOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'SoleTurnOracleTests;TractionEditModeTests;SculptedFootwork;CreatureFollowThrough;CreatureSettle' --output /tmp/rh-anim13.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM13`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM13` with isolated PostgreSQL 16.

## 10. Risk and suggested model tier

An independent motion review should compare the worst frames with ordinary walking. A smaller maximum is useful only if it preserves the feel and cost of the stride elsewhere.

## 11. Known traps

A leg can roll to a different point between frames. Track one material point across the interval. Treat the projected displacement as an estimate. Height and support are separate measurements, and a foot in flight is free to move.
