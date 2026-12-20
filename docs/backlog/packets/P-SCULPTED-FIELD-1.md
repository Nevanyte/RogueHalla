# P-SCULPTED-FIELD-1

## ID and outcome

P-SCULPTED-FIELD-1 serves phase 3 items 16 and 16a. Continue the owner's D10 3D replacement with the
objects people interact with. Change the forms and motion of observed world objects, traders, missiles,
camp signs and temporary quest scenery. Keep the existing ground projection, gameplay and information.

## Dependencies

Base codex/sculpted-world at 8031b7bf1, including the previous sculpture and action packets.
Use original RogueHalla work and the current public presentation channels only.

## Relevant legacy paths

- packages/client/src/render/ContainerView.ts lines 33–53 and 61 onward, timer, fade and focus
- packages/client/src/render/ProjectileView.ts, appearances, reflected and disappearing shots
- packages/client/src/render/TraderView.ts lines 11–30 and QuestView.ts, markers and trader figures
- crates/rh-sim/src/item_view.rs lines 135–178 and 341–461, published references and optional identity
- client-unity/RoguehallaNet/Net/Collections.cs lines 8–115 and 372–410, the actual public input
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs lines 493–649, objects and shots

## New paths

Use a small mesh library, pooled instances, event-driven poses and corresponding renderer in Fieldwork.
No runtime Blender or network dependency. Connect the existing pose and observation feeds to the new art.

## Exclusive write scope

Relative to client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/Fieldwork/** and Scripts/Presentation/Fieldwork/**
- Scripts/View/ArenaView.cs, ArenaView.Build.cs, ArenaView.QuestEffects.cs, ArenaView.Fieldwork.cs
- Scripts/Presentation/WorldMarks.cs, SpriteActorPresenter.Sculpture.cs and FrostWallPresenter.cs
- Tests/Editor/SculptedFieldTests.cs and Tests/Editor/SculptedFieldStateTests.cs
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, R-AUTH, C-TICK, C-PARITY, ADR 0024, D1, D5, D6, D7, D9, D10. Presentation only.
No transport changes, invented drops, eligibility rules, visibility rules, collision or simulation clocks.

## Behaviour to preserve

- The body, corpse, chest, cannon, quest, heal, egg and equipment cues keep their server position.
  Hatching is the explicit egg exception over fog. Only visible owners can supply a class for shots.
- WorldIndicatorsEditModeTests covers body labels, focused and fogged markers. WorldMarks2EditModeTests
  covers camp outlines and clear state. Use those rules unchanged, including hidden cases.
- HitboxPresentationEditModeTests covers the server-provided projectile elevation. FrostWallPresenterEditModeTests
  distinguishes an ice wall from a quest fence and counts the actual delivered tiles.
- Retain comparison mode, reduced motion, exact gate and contact times and existing UI hints.

## Acceptance checks

- A real collection includes a ground weapon. Its mesh foot follows observed ground. An empty collection
  removes it. This fails before the 3D layer is installed.
- Test distinct handle spaces, order changes, reuse, neutral fallbacks, chest and reward state, time,
  eight headings, heights, camp and trader visibility and affected fields.
- Readability review on the 3D terrain in Unity and a local Web build with actual Rust observations.
  Distinguish staged cue tests from any interactions obtained in a live match.

## Validation commands

- scripts/gate.sh --quick --base 8031b7bf1 on the packet branch. Confirm only the new C# assertion is red.
- scripts/gate.sh --quick --base 8031b7bf1 --oracle packet/P-SCULPTED-FIELD-1 on the implementation.
- scripts/gate.sh --base 8031b7bf1 --oracle packet/P-SCULPTED-FIELD-1 with the local Postgres suite.

## Risk and suggested model tier

High risk. Owner-directed art team, manager to review. Inspect draw order, ownerless projectiles,
disclosure, pool turnover, per-frame allocations, skin bounds and feathering on light snow.

## Known traps

Quest pickups in item_view are associated with the older Collect and Fetch definitions. A board objective
may have only a position. Keep a neutral parcel for ambiguous identities. Projectile height belongs above
the projected track. Do not move the actual track. A missing row or a reordered pool never proves a pickup.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedFieldOracleTests.cs and its generated meta
