# ANIM10 — Ease a cancelled windup back to the stride

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, presentation and small-screen combat readability.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 plus ANIM06 through ANIM09.
- **D-rules** D1 preserve existing parity, D2 inapplicable, D5 and D6 untouched. D9 and D10 leave all game decisions with the server.

## 1. ID and outcome

ANIM10 gives a heavily turned gripping hand, forearm or elbow enough time to retract when the server interrupts a preparation. Keep the last seen posture, the authored onset delay and the same return deadline.

## 2. Dependencies

Existing CreatureTravel tables and SculptedActor.Footwork. The revised ANIM06 traction layer operates after the cancelled pose has been blended into the current stride.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts` separates visible movement from the attack outcome. Preserve the current server and presentation event clocks. This is a visual refinement to the port's skeletons.

## 4. New paths

Under `client-unity/UnityProject/Assets`, one new interruption test and corresponding Unity metadata.

## 5. Exclusive write scope

- Scripts/Presentation/Sculpture/CreatureTravel.cs only for implementation.
- On the packet branch, this brief and the read-only oracle pair below.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY and ADRs 0008 and 0024. Leave movement, range, protocol, timing tables, mesh resources and game logic alone.

## 7. Behaviour to preserve

SculptedFootworkTests and SculptedMotionStateTests pin the start pose, order of hits, cancellation, interruptions and the floor. Continue to display the immediate observed action, including a second cue during the return. Preserve cuts and reduced motion. An interruption never launches a strike.

## 8. Acceptance checks

- At 30 Hz reproduce the reversing interrupted windup on the Executioner, Pardoner, Rot Monk and Frostbow Sentry. Limit each peak angle to less than 39, 39, 30 and 23 degrees respectively.
- Keep all other joint schedules, the instant of interruption and the original finish. A follow-up strike must still be the first strike.
- No new per-frame allocations or scans. Inspect the rendered cleaver and recheck body motion after the change.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/InterruptedStrokeOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'InterruptedStrokeOracleTests;SculptedFootworkTests;SculptedMotionStateTests' --output /tmp/rh-anim10.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM10`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM10` with isolated PostgreSQL 16.

## 10. Risk and suggested model tier

Focused Unity pose change with independent review. Avoid smoothing the target move itself or retiming the boss. Check for extreme interpolated positions and rotations near the floor.

## 11. Known traps

A captured gesture is the actual visible pose, which can be a partial windup. The target is already moving. Do not replay an authored windup to approximate it. Handle a missing optional sidecar safely.
