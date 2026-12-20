# P-SCULPTED-FINALCARD-1

## ID and outcome

P-SCULPTED-FINALCARD-1 serves Phase 3 item 16. Finish the existing death delay on a quiet connection. Retire the old results and spectator affordance when a reconnect assigns another room or player.

## Dependencies

Private local P-SCULPTED-REPLAY-1 at 7ed7b1822ba1282ec089ece6094381142c979a4c, tree 35d9618c828268bcdbb580e01f34887c9af57950. Its client-only patch can also be applied to Grand03 before this packet's runtime diff. No changes to the original packet or the sealed Web player.

## Relevant legacy paths

- packages/client/src/main.ts and packages/client/src/ui/results.ts display the result and leave the run.
- docs/backlog/packets/P-SPECTATE-1.md covers the later spectator feature.

## New paths

- docs/backlog/packets/P-SCULPTED-FINALCARD-1.md
- client-unity/UnityProject/Assets/Tests/Editor/FinalCardOracleTests.cs and matching .meta

## Exclusive write scope

The new paths and the following within client-unity/UnityProject/Assets/Scripts/UI:

- MatchHud.cs, delayed result display and its local receipt state
- MatchHud.Spectate.cs, eligibility for Spectate
- MatchHud.Receipts.cs, result reset within the existing timeline callback only if needed

Written scope recorded 2026-12-20 at 12:53 UTC. No edits to MatchClient, Session, joins, commands, messages, simulation, training or rewards.

## Contracts and references

R-AUTH, C-OBS, C-INPUT and ADR 0008. Only a decoded result for the current seat may supply the final card. Delayed presentation is local to the HUD. Same-seat continuity and the network's LastResult must survive a reconnect.

## Behaviour to preserve

Keep the final-death animation delay. A terminal and an open quiet connection must both show their own card at its end, without an extra event. An early frame does nothing. A stale receipt, including one still in its delay or hidden by spectating, must neither block a new avatar nor offer the old Spectate action. Do not dismiss an existing same-seat card on a valid resume. A later result can still open the card. No automatic replay.

## Oracle

Use the existing owned TrainingHudRig and decoder. Deliver a final death alone or together with MatchEnded, then advance only the HUD deadline. Replace the Welcome on the same Session with the same ID, a different player and a different match. Check the card, spectator action, retained model receipt and fresh result. Exercise the ordinary replay button.

## Validation commands

- Unity EditMode filter FinalCardOracleTests before and after. Run SculptedReplayOracleTests, MatchLaunchEditModeTests and spectator and results filters.
- scripts/gate.sh --quick --base 7ed7b1822ba1282ec089ece6094381142c979a4c --oracle packet/P-SCULPTED-FINALCARD-1
- scripts/gate.sh --base 7ed7b1822ba1282ec089ece6094381142c979a4c --oracle packet/P-SCULPTED-FINALCARD-1 with local PostgreSQL.

## Risk and suggested model tier

Client state, normal review. Preserve live-match protections and same-seat resumes. Profile repeated idle HUD refreshes.

## Known traps

A final batch can be the last network input. A new Welcome on the same object keeps LastResult. Include both facts in the regression suite. Never use affiliation, displayed name or match phase alone to infer seat identity.
