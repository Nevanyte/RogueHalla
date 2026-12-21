# ANIM07 — A clear sword stroke and a living guard

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, local animation work requested on 20 December 2026.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 plus ANIM06 at 7ceb6c638.
- **D-rules** D1 preserves existing comparisons. D2 is inapplicable. D5 and D6 are untouched. D9 and D10 keep all changes cosmetic.

## 1. ID and outcome

ANIM07 centres the sword when the stroke connects, gives the champions occasional quiet gestures, and lets the free parts of a figure respond to a confirmed hit during an otherwise uninterrupted attack.

## 2. Dependencies

Use the assembled CH01 and RH01 presentations, existing stroke ordinal, public impacts, and supplied facing. Keep the same equipment, durations and motion settings.

## 3. Relevant legacy paths

- `packages/client/src/render/PlayerView.ts:25,108` separates the presentation of player and weapon from attack reach.
- `packages/client/src/render/MobView.ts:60-63,219` handles visible damage feedback.

## 4. New paths

New scripts and EditMode tests under `client-unity/UnityProject/Assets` as specified below, with Unity metadata.

## 5. Exclusive write scope

- In Scripts/Presentation/Sculpture, existing SculptedActor.Motion.cs, SculptedActor.BodyTransitions.cs and SculptedActor.HeroReturn.cs. New SculptedActor.Guard.cs, SculptedActor.SwordFinish.cs and SculptedActor.HitOverlap.cs.
- On the packet branch only, this brief and the test below. No ANIM06 files.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY and ADR 0008 and 0024. No game rules, wire data, captured resources, legacy changes, shared records or new player inputs.

## 7. Behaviour to preserve

- SculptedEdgefitOracleTests and the existing shield, cast, ink, interruption, cancellation, impact and gait tests protect contact and state. Keep the same root, aim, active slot, release index, blink and stagger priority.
- Reduce motion suppresses idle and overlap motion. The quiet release gets the same placement as the moving release. Cuts and pool reuse forget secondary motion.

## 8. Acceptance checks

- Sample the real sword vertices in the overhead and displayed views. Every champion, swing and tested heading keeps the whole blade and pommel inside the supplied guide at contact. Check moving and reduced samples.
- Quiet heroes have a distinct readable glance without foot translation. Verify no catch-up after a cut or reduced presentation.
- A confirmed hit that would disappear during a committed stroke moves a free joint while preserving the action, grip, heading and timing. Reduced motion stays quiet.
- Compare contact, follow-through, fast turns and performance in the combined preview. Run the full gate on the assembled tree.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/ChampionMotionOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'ChampionMotionOracleTests;Sculpted' --output /tmp/rh-anim07.xml -- -buildTarget WebGL -nographics -noaudio`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM07`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM07` with isolated Postgres.

## 10. Risk and suggested model tier

Unity animation implementation with independent review. A pleasing pose in the face basis can cross a projected edge in the tilted view. Evaluate both.

## 11. Known traps

The old point sample is near the end of the blade. It excludes the guard and the pommel. A late observation may already be in recovery. Distinguish a release key from an arbitrary frame after it. Avoid new work for inactive actors.
