# ANIM12 — Finish a cancelled swing through an old spell notice

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, actor and spell presentation.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 with ANIM06 through ANIM11.
- **D-rules** D1 retains existing proofs. D2 is inapplicable. D5, D6 and D9 stay unchanged. D10 permits visual refinement only.

## 1. ID and outcome

ANIM12 protects the visible recovery of a hero who put a weapon down. A repeated landing, a spell that expired before display or a warning that already finished must leave the hand on its current path. A new public action still takes over immediately.

## 2. Dependencies

WishFxPresenter.Accept, SpriteActorPresenter.Cast, SculptedActor.Cast, SculptedActor.HeroReturn and SculptedActor.Motion. Gesture already clears recovery on a valid interruption.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts` draws the visible actor. The sculpted hand and the return pose belong to the new presentation. No legacy outcome changes.

## 4. New paths

One Unity editor test file and its metadata.

## 5. Exclusive write scope

- Implementation in `client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Cast.cs`, in ObserveCast only.
- On the packet branch, this brief and the two oracle files.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY, ADRs 0008 and 0024. Preserve the delivered event, visibility, record ordering and both clocks.

## 7. Behaviour to preserve

Do not change warning retirement, attack release, server decisions, reduced motion, cue lifetime or message transport. A valid landing may lack a visible start. An actual interruption may share its start timestamp.

## 8. Acceptance checks

- Cancel a visible sword or wand attack. An ignored notice must leave both the sampled hand and the remaining recovery intact. Include a delayed end that matches an expired warning.
- Exercise a genuine landing and an active interruption with the same real presenters. Neither waits for the old animation.
- Observe release timing, cancellation and reduced motion with the existing cast and recovery tests.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/CastReturnOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'CastReturnOracleTests;SculptedCast;SculptedRecovery;ChampionMotionOracleTests' --output /tmp/rh-anim12.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM12`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM12` with isolated PostgreSQL 16.

## 10. Risk and suggested model tier

A small visual ordering change with separate review. The server can deliver a terminal without a corresponding active warning on the viewer. Simulated ordering tests establish how the presenter responds and say nothing about the frequency of the sequence.

## 11. Known traps

The last observed warning can outlive its pose. An end still advances the valid receipt timestamp when it matches a retired warning. Only a visual transition should take ownership of a hand.
