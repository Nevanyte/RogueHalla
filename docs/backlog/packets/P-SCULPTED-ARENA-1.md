# P-SCULPTED-ARENA-1

## ID and outcome

P-SCULPTED-ARENA-1 serves phase 3 items 16 and 16a, D10. The owner requested the full 3D art replacement, with the
actual finished class models and new directional attacks. This packet covers the observed actor layer. Display
painted 3D performances at the same ground position and with the same visibility as the existing presentation.

## Dependencies

Base codex/thunderbrush-combat at 1465e727f. Its confirmed cues and the existing observer and camera interfaces
are inputs. Use the owner's pinned art and new work produced for RogueHalla. Keep work local.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts at lines 90 and 234, player weapon and pose updates
- packages/client/src/render/MobView.ts at lines 49 and 137–163, observed mob positions and appearance
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs at lines 17–18 and 250–284, the ground projection and actor feed
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.cs at lines 119–147 and 514–541,
  eviction, final silhouette and hiding
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.CombatCues.cs at lines 82–215,
  click feedback, receipts and projectile releases

## New paths

Self-contained actor assets in Resources/Sculpture, runtime classes under Presentation/Sculpture and narrow
integration on the existing presenter. The shared palette converter may gain one explicit linear upload path.

## Exclusive write scope

All paths below are relative to client-unity/UnityProject/Assets, including Unity-generated matching meta files.

- Resources/Sculpture/** and Scripts/Presentation/Sculpture/**
- Scripts/Bootstrap.cs, Scripts/Presentation/SrgbMeshColors.cs
- Scripts/Presentation/SpriteActorPresenter.cs and its partials including new SpriteActorPresenter.Sculpture.cs
- Scripts/View/ArenaView.cs and ArenaView.Thunderbrush.cs
- Scripts/Presentation/Thunderbrush/InkCanvas.Contact.cs
- Tests/Editor/SculptedArenaTests.cs
- The packet and oracle at packet creation only

## Contracts and references

C-OBS, C-INPUT, C-TICK, C-PARITY, R-AUTH, D1, D5, D6, D9 and D10 apply. No change to movement, hits, wire,
outcome timing, rewards, camera coordinate conversion or AI. The only source of action results is server state.

## Behaviour to preserve

Do not reconstruct pose or attacks behind fog. Respect hidden actors, renewal, encounter visibility, owner privacy,
death, pool reuse, cut/reset, fade and cancellation. Keep health, aim, name and faction indicators on top. Take the
weapon direction from delivered data independently of walking. Clip the high-contrast response to the struck figure
and respect reduced motion. Preserve the existing art authoring and comparison path when the new layer is disabled.

## Acceptance checks

- The original assertion fails before implementation on a missing entry point. Run it unchanged after.
- Confirm the root of a real skinned mesh agrees with WorldPoint at a non-tile position. Test hiding and eviction.
- Check all five heroes, equipped strokes, the regional roster, overheads, reset and camera motion in the renderer.
- Exercise a real Web build against a local server and record observed coverage. No production endpoints.

## Validation commands

    bash client-unity/UnityProject/Tools/editmode.sh
    scripts/gate.sh --quick --base 1465e727f --oracle packet/P-SCULPTED-ARENA-1
    scripts/gate.sh --base 1465e727f --oracle packet/P-SCULPTED-ARENA-1

The gate's oracle-check switch supports Cargo targets. Confirm this C# oracle with EditMode tests.

## Risk and suggested model tier

Presentation integration, high risk. Reviewer should check C-OBS visibility, memory, render order and clip transitions.
Owner requested the working agent team. Independent review is due before integration.

## Known traps

A projected body and a ground footprint have different centres. Rotating a root with its feet below the quiet
position moves the visible touch point. Treat a local click and a confirmed release as distinct signals. Repeated
render samples and refreshed handles must not advance a combat sequence.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedArenaOracleTests.cs and its generated meta
