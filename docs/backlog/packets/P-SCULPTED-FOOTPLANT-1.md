# P-SCULPTED-FOOTPLANT-1

## ID and outcome

P-SCULPTED-FOOTPLANT-1 serves phase 3 items 16 and 16a under D10.
Time a visible impression to the actual plant of a supported foot on
the final skinned pose, including side steps, attacks and backpedals.

## Dependencies

codex/sculpted-impressions at a6dc1e714. Use the existing stride solver, validated boot samples and
the pressure marks on visible surfaces.

## Relevant legacy paths

packages/client movement cues. FootTracker remains responsible for
sounds, idle ripples and wakes. Use the current public walk and facing
from the actor presenter.

## New paths

Boot samples for five heroes, a pose contact reader and two focused
test classes.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/{ChampionSoles,SculptedActor,SculptedFootContacts}.cs
- Scripts/Presentation/SpriteActorPresenter.cs
- Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- Tests/Editor/SculptedFootplant{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Displayed movement, root transform, actual hit volumes, travel,
public actor availability, sound cadence and time of release. Clear
contacts on cuts, invisible actors and defeat. Keep a distance route for
unmapped skeletons, the legacy renderer and reduced motion.

## Acceptance checks

- Require boot contacts from the pose just sampled. Use the same
  oracle before and after. Check reseeding and repeated support edges.
- Confirm marks on the five heroes at six aims including all equipment
  and unarmed, four travel directions and free and attacking states.
  Verify support, position and motion through a stop.
- Run seven floor studies and the five live WebGL approaches.

## Validation commands

- scripts/gate.sh --quick --base a6dc1e714 on the packet branch
- scripts/gate.sh --quick --base a6dc1e714 --oracle packet/P-SCULPTED-FOOTPLANT-1
- scripts/gate.sh --base a6dc1e714 --oracle packet/P-SCULPTED-FOOTPLANT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A second presentation call or a projection error could create
a duplicate print or move a boot across the bank. Unity graphics and client tier.

## Known traps

Project onto the screen after flattening the contact onto the local
ground plane. A camera-facing billboard has different depth from the rig.
