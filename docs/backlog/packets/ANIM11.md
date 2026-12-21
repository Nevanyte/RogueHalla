# ANIM11 — Separate the Smite bolt from a golden landing

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, visual spell animation on a small display.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 plus ANIM06 through ANIM10.
- **D-rules** D1 preserve existing comparisons, D2 inapplicable, D5 and D6 unchanged. D9 and D10 leave every action and observation with the server.

## 1. ID and outcome

On the owner’s existing Smite use notice, form a short two-part bolt beside the hand. Keep the bend distinct over gold and dark backgrounds, especially during Last Stand. Preserve the existing travel, duration, position and quiet fallback. The cue acknowledges use only.

## 2. Dependencies

MoveBook.OwnerNotice, ArenaView.StrokeFromEvent and the existing skill receipt in InkCanvas. The personal notice has no target. Hits and deaths have their own messages and presentation.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts` separates character art from gameplay. The current Smite reward is specific to the new game. There is no legacy outcome to port.

## 4. New paths

One editor test and its metadata under `client-unity/UnityProject/Assets/Tests/Editor`.

## 5. Exclusive write scope

- In `client-unity/UnityProject/Assets/Scripts/Presentation/Thunderbrush/InkCanvas.Skills.cs`, only the existing Smite receipt.
- On the packet branch, this brief and the oracle pair.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY and ADRs 0008 and 0024. Preserve clocks, owner filtering and the actual server acknowledgement. Never link a notice to an actor by proximity or recent damage.

## 7. Behaviour to preserve

Keep SculptedSkillsTests, SculptedSkillsOracleTests, SculptedSkillsEventTests and Thunderbrush tests green. Preserve hand position, canvas limits, sorting, server observations, sunset of the effect, all other receipts and all existing Last Stand visuals.

## 8. Acceptance checks

- The active mark has a bright upper facet, a warm lower facet and two ink edges. The bright halves extend in opposite directions through the middle so the bend reads at the reference projection.
- Form the bolt on either side of the owner with the original vertex budget. Never add an object, timer, public signal or unobserved destination.
- A reduced receipt stays fixed. Check normal and reduced Web output with and without Last Stand in the same seeded Smite award, including hit, death and refusal of immediate repeat. Recheck mixed backgrounds in a small Metal view.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/SmiteInkOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'SmiteInkOracleTests;SculptedSkills;Thunderbrush;WishFxPresenterEditModeTests' --output /tmp/rh-anim11.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM11`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM11` with isolated PostgreSQL 16.

## 10. Risk and suggested model tier

A focused visual refinement with independent review. Inspect the real display, including low graphics. A bright neighbouring effect can cover the receipt even if the ink is strong.

## 11. Known traps

The skill path calls SkillBolt. The older Smite helper draws a different world mark. A second position or a pointer to a guessed victim would be a misleading observation. Keep the existing anchor and owner privacy.
