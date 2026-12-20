# P-SCULPTED-GREETINGS-1

## ID and outcome

P-SCULPTED-GREETINGS-1 serves phase 3 items 16 and 16a under D10.
Play the observed giver's gestures through renewals of transport actor IDs.
An uninterrupted public offer can retain its own elapsed time. Each frame
uses the currently drawn actor, current public quest row and current visibility.

## Dependencies

codex/sculpted-footmarks at 39524df7d. A local Feed or Hunt acceptance
on the preceding build delivered five different actor IDs at the same
quest position across the approach, offer, acceptance and journal.

## Relevant legacy paths

- packages/shared/src/quests.ts and packages/client/src/render/
- crates/rh-sim/src/quest_view/mod.rs and quest_view/board.rs
- client-unity/RoguehallaNet/Net/Collections.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.Visitors.cs

## New paths

Add an editor regression that renews the giver handle on every observation
and continuity checks across public-data discontinuities.

## Exclusive write scope

Within client-unity/UnityProject/Assets including editor-generated metadata.

- Scripts/Presentation/SpriteActorPresenter.Visitors.cs and SpriteActorPresenter.Sculpture.cs
- Scripts/Presentation/Sculpture/SculptedActor.Visitors.cs
- Tests/Editor/SculptedGreetings*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Rust owns all actors, rewards, quests, interactions and visibility. No wire,
identity, movement, collision, prediction or command changes.

## Behaviour to preserve

- Match by exactly one current, visible, public quest row. Require the same
  session, viewer, valid quest handle, public definition, label, coordinates,
  fitted model, adjacent frame and continuous presentation time.
- Retain no actor ID or old renderer. Never reintroduce an absent actor.
  Lose the gesture on interruption, reduced motion, disjoint visibility,
  duplicate rows or ambiguous givers. Leave the normal merchant clock alone.
- Only a confirmed ready row can start a turn-in. Keep board, remote and
  completion restrictions intact.

## Acceptance checks

- Prove the original implementation returns Idle in the renewed-handle offer
  window on both a board quest and the distinct Blight Blooms definition.
- Test continuous reception, disappearance, replaced or reordered rows,
  two simultaneous public offers, seat and room changes and reduced motion.
- Compare all joint samples from fixed and renewed observations. Exercise
  a real regional quest board in WebGL and inspect the offer and acceptance.

## Validation commands

- scripts/gate.sh --quick --base 39524df7d on the packet branch
- scripts/gate.sh --quick --base 39524df7d --oracle packet/P-SCULPTED-GREETINGS-1
- scripts/gate.sh --base 39524df7d --oracle packet/P-SCULPTED-GREETINGS-1 with local PostgreSQL

## Risk and suggested model tier

Reusing an actor handle or retaining an unseen offer would misrepresent a
public observation. Unity client tier.

## Known traps

A quest handle identifies the quest within the current public view. It has
no authority as an actor reference or a command target. Timing resumes only
when every current public check passes. A done receipt can finish a gesture
only on the same uninterrupted offer while a giver is still present.
