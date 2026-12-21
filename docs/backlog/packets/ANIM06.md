# ANIM06 — Give the field figures weight

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a. Local animation work requested by the owner on 20 December 2026.
- **Implementer tier** implementer-sonnet, split into three independent passes. **Reviewer** reviewer.
- **Integration base** feature/unity-rework via the private Grand05 stack at cfda8ae7adf8c3008ad8364730c3d46eedec84ee.
- **D-rules** D1 preserves existing comparisons. D2 is not applicable to presentation. D5 and D6 are untouched. D9 and D10 keep the client cosmetic.

## 1. ID and outcome

ANIM06 gives moving creatures a bearing foot through a change of direction, eases the return of heavy arms after a blow and lets small figures react and breathe through their own joints. Show a distinct gesture when the quest giver sees a returning player.

## 2. Dependencies

Use the Grand05 RH01 poses and directional tracks, plus the presentation clocks and public cues. The review comparisons are design references. No preview data ships.

## 3. Relevant legacy paths

- `packages/client/src/render/MobView.ts:60-63,219` separates hit flash from the actor.
- `packages/client/src/render/PlayerView.ts:25,108` separates the visible outline and bow pull from attack reach.

## 4. New paths

Under `client-unity/UnityProject/Assets/`, within Scripts/Presentation/Sculpture and Tests/Editor as below. New scripts include Unity metadata.

## 5. Exclusive write scope

- Traction worker owns SculptedActor.Footwork.cs, CreatureTravel.cs, SculptedActor.CreatureTravel.cs, SculptedFootContacts.cs and new *Brake* or *Plant* files in Sculpture. Tests named *Traction*.
- Recovery worker owns new CreatureSettle.cs and *FollowThrough* files in Sculpture and corresponding *Settle* and *FollowThrough* tests.
- Coordinator owns FieldRig.cs, new FieldPerformance* scripts in Sculpture, and FieldPerformance* tests. Only the coordinator wires load hooks and runs Unity.
- This brief and the initial tests belong to the packet branch. Further independent presentation changes get a separate packet.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-INPUT, C-PARITY, ADR 0008 and 0024. No change to protocol, simulation, content hash, collision or original resources. No legacy deviation or shared record change.

## 7. Behaviour to preserve

- SculptedFootworkTests pins cancellations, directional gait, line of sight, preparations and the airborne exemption.
- SculptedMotionStateTests pins the ordinal, contact, interruptions and ground through direction changes. SculptedResponsesOracleTests keeps the visible hit anchor. SculptedPinionsOracleTests requires confirmation and keeps the hinge.
- SculptedCompanyGiverTests and SculptedGreetingsOracleTests protect the owner row, public clock, lost sight, remote objectives and event order. Retain reduced motion, the original release, held weapons and end poses. No stale state across a cut.

## 8. Acceptance checks

- In the Penitent travel sample reduce median sole slip below 0.018 scene units per 60 Hz step. Check turning and moving-attack sequences, including their worst steps. Preserve the attacking upper body outside deliberate follow-through.
- After release, Magma Brute and Ice Golem return their arms without any original 112 or 59 degree frame jumps. Keep contact through its first following key and return to the authored guard.
- Previously rigid idles and hit reactions articulate. All six archivists distinguish an offer and a return. Preserve loop joins, stance, action duration and the body root.
- Rerun prior tests, inspect posed and in-game motion at small size and record limitations. Full gate on the combined tree.

## Oracle files (read-only for implementers)

Under `client-unity/UnityProject/Assets/Tests/Editor/`: TractionEditModeTests.cs, CreatureSettleOracleTests.cs, CreatureFollowThroughOracleTests.cs, FieldPerformanceOracleTests.cs and their metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'TractionEditModeTests;CreatureSettleOracleTests;CreatureFollowThroughOracleTests;FieldPerformanceOracleTests' --output /tmp/rh-anim06.xml -- -buildTarget WebGL -nographics -noaudio`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM06`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM06` with isolated Postgres.

## 10. Risk and suggested model tier

Unity implementation with independent review. Stronger weight must keep the animation fast to read under the 640 × 400 camera. Check that incremental work scales to a crowd.

## 11. Known traps

The projected ground is tilted. Track one material point across samples, not the next frame's lowest vertex. Respect the difference between an authored release key and the cue in a viewer recording. A quest return is ready for hand-in, not a receipt.
