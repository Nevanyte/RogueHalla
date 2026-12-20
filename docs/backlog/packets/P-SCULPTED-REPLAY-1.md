# P-SCULPTED-REPLAY-1

## ID and outcome

P-SCULPTED-REPLAY-1 serves Phase 3 item 16. Make the results card launch a new run after the server has reported a final death, including a return from Spectate. A spectator can otherwise stay in the room to watch. The original Play Again button simply calls Join, which correctly rejects an open session.

## Dependencies

Grand03 private reproduction at 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1, exact tree 3c05f96585ac990260e5861bce69448e10f660d3. P-SPECTATE-1 supplies the two results layouts. Use the existing MatchClient and TrainingHudRig lifetimes. Preserve the complete frozen pair.

## Relevant legacy paths

- packages/client/src/main.ts displays results and leaves through backToMenu.
- packages/client/src/ui/results.ts presents the result. Spectating a final death is a later client feature described in docs/backlog/packets/P-SPECTATE-1.md.

## New paths

- client-unity/UnityProject/Assets/Scripts/Net/MatchClient.Results.cs and its Unity metadata
- client-unity/UnityProject/Assets/Tests/Editor/SculptedReplayOracleTests.cs and its Unity metadata
- docs/backlog/packets/P-SCULPTED-REPLAY-1.md

## Exclusive write scope

The new paths and the results handler, existing event receipt and unbinding in client-unity/UnityProject/Assets/Scripts/UI/MatchHud.cs. Quests released the isolated path in writing at 12:25 UTC on 2026-12-20. No edits to Join, account state machines, spectator control, wire format, generated mirrors or gameplay.

## Contracts and references

R-AUTH, C-OBS, C-INPUT, ADR 0008, ORDER_OF_OPERATIONS Phase 3 item 16. Presentation follows a decoded result. Normal owned launches must still check account identity and target. No gameplay deviation or wire change.

## Behaviour to preserve

Ordinary Join refuses an open session. Only a visible results card can request a replay. An open arena needs a verified active destination, a final death for the same player in this exact match and a current displayed result. Training, other modes, a live spectator, a reconnect without a matching receipt or an obsolete card cannot retire a seat. Preserve terminal replay, explicit Leave, checkpoint handling and the normal account checks. Stop if teardown installed another launch or destroyed the current client.

## Acceptance checks

1. Exercise the real card with a decoded result and the existing in-memory transport. Reproduce defeat, Spectate, next player, Results and Play Again. Also cover direct defeat and the closed-match button.
2. Require exactly one replacement and an ended prior session. Repeat the callback while a fresh session is pending. Check ordinary Join, a missing or replaced receipt, a different Welcome, a wrong mode, a stale binding and a competing launch in teardown.
3. Run launch, settlement and resume regressions and provide the exact focused diff for independent paired browser review.

## Validation commands

- Run the Unity EditMode filter SculptedReplayOracleTests.
- Run the MatchLaunchEditModeTests, MatchSettlementEditModeTests and MatchResumeEditModeTests filters.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-REPLAY-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-REPLAY-1 with local PostgreSQL.

## Risk and suggested model tier

Client lifecycle and presentation. Use the Unity client review tier. Risk is high if replay can leave an active seat or disrupt another account operation.

## Known traps

LastResult survives a new Welcome on a reused session. Reusing only the result field or only the session object is unsafe. Leave callbacks can synchronously join another room, select a different target or cancel. A paused results animation and a spectator bar must not issue joins.
