# P-SCULPTED-MOTION-1

## ID and outcome

P-SCULPTED-MOTION-1 serves phase 3 items 16 and 16a. Continue the owner-directed 3D overhaul.
Fit the five heroes' secondary actions and their handheld objects to observed cues and give
the regional creatures distinctive death silhouettes. Keep combat, movement and disclosure unchanged.

## Dependencies

Base codex/sculpted-field at 131f0639a. Use the original RogueHalla figures, hero joint tracks,
current presentation clocks, observed poses, effects and collection identifiers only.

## Relevant legacy paths

- packages/client/src/render/FxView.ts lines 131, 205–206 and 280, death class and potion presentation
- packages/client/src/render/MobView.ts lines 139–149 and 198–205, death shrink and fade
- packages/client/src/render/ZombieView.ts lines 11 and 59, separate death presentation
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Thunderbrush.cs lines 138–154, local notifications
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs lines 447–452 and 668–677, death and carriers
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.Fade.cs, visibility and adoption

## New paths

Sculpture tracks and attachments, presenter glue, public cue tests, and supporting original geometry in
the client. No art tool, editor-only code, extra effects clock or new identity needed in the live room.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata where applicable.

- Scripts/Presentation/Sculpture/** and Resources/Sculpture/**
- Scripts/Presentation/SpriteActorPresenter.{Sculpture,Thunderbrush,CombatCues,ActorArt,Fade}.cs
- Scripts/Presentation/QuestCarrierFlags.cs
- Scripts/View/ArenaView.cs, ArenaView.{Motion,Thunderbrush,Build,Fieldwork,QuestEffects}.cs
- Tests/Editor/SculptedMotionTests.cs and Tests/Editor/SculptedMotionStateTests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, R-AUTH, C-TICK, C-PARITY, D1, D5, D6, D7, D9, D10 and ADR 0024.
Local presentation only. Preserve all outcomes, spatial and temporal bounds, identity and visibility.

## Behaviour to preserve

- Keep movement, aim and strike contact aligned when the actor travels in a different direction.
  An accepted attack and death take priority over a decorative pose. Use real public events.
- Carries belong to their delivered handles. The appearance of a row alone never proves a handoff.
- Preserve the comparison mode, reduced motion, indicator placement, hand changes, fog, pooled reuse,
  teleport resets, death acknowledgement and the existing visibility interval.
- SculptedArenaTests covers hand changes, repeated attacks, motion, reactions and actors leaving vision.
  Preserve the checks for potions, signature cues, barriers, indicators and observed loot.

## Acceptance checks

- Present a visible fighter with an observed potion receipt during movement. Its root must stay
  registered and it must perform the fitted Drink motion. The latter assertion fails at base.
- Verify the five rigs and props with movement independent of facing, across cancellations, death,
  attacks and re-entry. Check authored creature releases, marks and dissolves.
- Review on sculpted terrain and check a real local Web match. Distinguish staged triggers from live ones.

## Validation commands

- scripts/gate.sh --quick --base 131f0639a on the packet branch
- scripts/gate.sh --quick --base 131f0639a --oracle packet/P-SCULPTED-MOTION-1 on the implementation
- scripts/gate.sh --base 131f0639a --oracle packet/P-SCULPTED-MOTION-1 with local Postgres

## Risk and suggested model tier

High risk. Owner-requested art team with manager review. Check joint handedness, interrupted actions,
timers on hidden or pooled actors and the shader cost of additional marks.

## Known traps

A teleport may have only a destination observation. Disappearance alone proves neither a jump nor a kill.
Large potion receipts and small ones are separate. Never imply a change in gameplay hit, facing or reach.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedMotionOracleTests.cs and its generated meta
