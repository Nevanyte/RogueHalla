# P-SCULPTED-HANDOFF-1

## ID and outcome

P-SCULPTED-HANDOFF-1 serves phase 3 items 16 and 16a under D10.
Keep confirmed weapon motion and its recovery intact across rejected cues. Give each delivered signature and Wish a distinct stroke, clarify moving champions against varied terrain, and preserve authoritative timing, silhouette and aim.

## Dependencies

codex/sculpted-standard at 234054700.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts, FighterArt.ts, FxView.ts, StatusArt.ts and WishFx.ts
- client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.Thunderbrush.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedContactTests.cs

## New paths

Focused editor regressions for recovery, sequence count, ink, timing, costume and surface-aware edge rendering.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Scripts/Presentation/ConfirmedWishPresenter.cs, WishFxPresenter*.cs and SpriteActorPresenter.Cast.cs and SpriteActorPresenter.Sculpture.cs
- Scripts/Presentation/Sculpture/SculptedActor.cs and its Cast, Motion and Edge partials
- Scripts/Presentation/Thunderbrush/InkCanvas.Contact.cs, InkCanvas.Gather.cs and InkCanvas.Launch.cs
- Scripts/Presentation/SurfaceFx/SurfaceFx.cs and Resources/Sculpture/Figure.shader
- Scripts/View/ArenaView.cs, ArenaView.Fx.cs and ArenaView.Thunderbrush.cs
- Tests/Editor/SculptedHandoff*Tests.cs, ReleaseSequenceOracleTests.cs, SignatureImpactTests.cs, UltimateGatherTests.cs, FittingPigmentTests.cs and ImpactTimingTests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. The accepted records govern.
Leave Rust, public data, world geometry, prediction, game rules and the protocol unchanged.

## Behaviour to preserve

Confirmation is the only release trigger. Cancelling or ignoring a stale cue never grants a third hit. Visible status, warning, hit, death, projectile and reduced-motion paths keep their existing source. Preserve the owner's look, unarmed path, cover, observation limits and the original alternate presentation.

## Acceptance checks

- On the prior client, demonstrate a cancelled return lost to a cue for the wrong tool and an absent rejected-windup guard.
- Measure held tools and cancellation across all five champions and six loadouts while facing and moving independently.
- Exercise signature identities, spell gatherings, confirmed impacts, falls and weapon fittings. Verify reduced motion and visibility guards.
- Compare the five full 3D bodies at play and close view across five grounds. Check the live WebGL sequence against a local Rust match.

## Validation commands

- scripts/gate.sh --quick --base 234054700 on the packet branch
- scripts/gate.sh --quick --base 234054700 --oracle packet/P-SCULPTED-HANDOFF-1
- scripts/gate.sh --base 234054700 --oracle packet/P-SCULPTED-HANDOFF-1 with local PostgreSQL

## Risk and suggested model tier

A late cue can erase a different weapon's release or replay a flash. A colour addition must not take ownership of hit, wardrobe or death paint. Unity client tier.

## Known traps

Check the held weapon and event age before dropping strokes. Keep the ordinary StartStroke call shape intact. A third confirmed pose is separate from a critical damage event. Avoid overlaying an extra projectile head or moving attack geometry.
