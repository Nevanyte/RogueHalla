# P-SCULPTED-APOTHECARY-1

## ID and outcome

P-SCULPTED-APOTHECARY-1 serves phase 3 items 16 and 16a under D10. Give the
observed Apothecary Nyx a distinct brush-painted hat, mantle, shoulder colour
and offered tincture. Retain actor placement and the existing visitor timing.

## Dependencies

codex/sculpted-outcrops at e56cc9eb1. The runtime already has a fitted apothecary,
a regional archivist, a visitor clock and a public position join.

## Relevant legacy paths

- packages/shared/src/quests.ts and packages/client/src/render/
- crates/rh-sim/src/quests/catalog.rs, live.rs and giver.rs
- client-unity/RoguehallaNet/Net/Collections.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.Visitors.cs

## New paths

Bind the named fitted actor to the uniquely matching public collection row,
add two short gestures to the existing rig and test the actual actor presenter.
No new world spawn, quest mark or hidden owner inference.

## Exclusive write scope

Within client-unity/UnityProject/Assets including editor-generated metadata.

- Resources/Sculpture/Apothecary.bytes
- Scripts/Presentation/SpriteActorPresenter.ActorArt.cs, SpriteActorPresenter.Sculpture.cs and SpriteActorPresenter.Visitors.cs
- Scripts/Presentation/Sculpture/SculptedActor.Visitors.cs
- Tests/Editor/SculptedApothecary*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Keep visibility, input, quests, server outcomes, movement and identity authoritative.
No protocol change or inference of ownership from nearby scenery.

## Behaviour to preserve

Only the existing observed living actor may carry the new appearance. Use the
complete current actor set, exact public definition and label, visible location
and a single valid row. Keep the regional fallback for ambiguous, stale or
unavailable observations. Preserve the offered item, footing, fade, occlusion,
hidden state and reduced motion. Never wait for a gesture to finish before
honouring a disappearance.

## Acceptance checks

- Verify that the original presenter chooses the regional visitor for Nyx.
- Check exact positive identity, duplicate actors and rows, wrong labels,
  hidden, missing, non-open, reduced and remote cases.
- Confirm repeated frames retain the same root. Exercise offer and turn-in
  and verify a receipt alone cannot introduce a named visitor.
- Check native clips, visual placement on the Plague terrain, and WebGL.

## Validation commands

- scripts/gate.sh --quick --base e56cc9eb1 on the packet branch
- scripts/gate.sh --quick --base e56cc9eb1 --oracle packet/P-SCULPTED-APOTHECARY-1
- scripts/gate.sh --base e56cc9eb1 --oracle packet/P-SCULPTED-APOTHECARY-1 with local PostgreSQL

## Risk and suggested model tier

Actor and quest data arrive independently. Unity client tier.

## Known traps

A single giver cannot be identified from a regional tile alone. The Rust
completion path retires the giver. A receipt can finish an existing turn-in
only for as long as that same actor and matching row are still delivered.
