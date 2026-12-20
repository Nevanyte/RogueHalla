# P-THUNDERBRUSH-1

## ID and outcome

P-THUNDERBRUSH-1 serves phase 3, items 16 and 16a, D10. The owner requested a vibrant, hand-drawn combat animation replacement on 18 December. Give attacks, reactions, all five Wishes and the Frost wall variant, visible projectiles and quest abilities distinct brush choreography. Keep the scenery quiet and the fighters readable.

## Dependencies

Base 28aca146c on feature/unity-rework. Depends on Storm Ink weapon registration and VFX, delivered quest rows and the current Wish presenter. Work stays local.

## Relevant legacy paths

- packages/client/src/render/WishFx.ts and wishArt.ts
- packages/client/src/render/QuestView.ts and WeaponRangeView.ts
- packages/client/src/render/FxView.ts

## New paths

- Assets/Scripts/Presentation/Thunderbrush for the drawing vocabulary and repertoire
- Assets/Scripts/View/ArenaView.Thunderbrush.cs for confirmed cues
- Assets/Resources/Shaders/RhThunderbrush.shader and Assets/Tests/Editor/Thunderbrush* for rendering and coverage

## Exclusive write scope

This packet, plus the following under client-unity/UnityProject/Assets, including new matching Unity metadata.

- Scripts/Presentation/Thunderbrush/**, SrgbMeshColors.cs, CombatSparks.cs, StormInkWeaponMotion.cs, SpriteActorPresenter*.cs, WishFxPresenter*.cs, FrostWallPresenter.cs, HitZonePresenter.cs and StormInkHitMarks.cs in Scripts/Presentation
- Scripts/View/ArenaView.cs, ArenaView.Thunderbrush.cs, ArenaView.QuestEffects.cs and ArenaView.Fx.cs
- Resources/Shaders/RhThunderbrush.shader
- Tests/Editor/Thunderbrush*.cs

Art studies, Blender rigs and the independent 3D preview live outside the checkout. Nothing in the network library, Rust, legacy or protected paths changes.

## Contracts and references

D1, D9, D10, C-INPUT, C-OBS, C-PARITY, R-AUTH, R-VIS and ADR 0024. Read WireEvents, Collections, WishFxModel, quests/board/rewards/awards.rs, inventory.rs and casts.rs. Shapes and clocks are supplied by the game.

## Behaviour to preserve

Preserve fog and membership, registered grips, displayed attack edges, authoritative timing, owner-only and private markers, healing threshold, text, cancellation, reset and reduced motion. A keypress or disappearance alone never implies a hit. Decorative motion cannot move a simulation root. Use bounded reusable geometry and original art.

## Acceptance checks

- Run the red EditMode oracle on the base, then keep it unchanged. Exercise distinct visible drawings, strict owner notices, mesh lifecycle and reduced motion.
- Render all five Wishes, the wall variant, every weapon and reward. Check dark and pale settings, timed release, silhouette and interruption. Check playable motion in a real Unity player.
- Pass existing combat, HUD and presentation suites. Review scope and report unresolved limitations.

## Validation commands

Run from the repository root.

    bash client-unity/UnityProject/Tools/editmode.sh
    scripts/gate.sh --quick --base 28aca146c --oracle packet/P-THUNDERBRUSH-1
    scripts/gate.sh --base 28aca146c --oracle packet/P-THUNDERBRUSH-1 --keep-going

## Risk and suggested model tier

High visual and performance sensitivity. Use an experienced Unity implementer and check the actual player.

## Known traps

- Personal notices are exact strings. An unknown or changed notice must silently skip decoration.
- A wall and a freeze share a wire ID. A teleport without a subject has no drawable source.
- Keep telegraphs and vital text independent of visual capacity. A full buffer must fail closed.
- Warm caches and local WebGL captures cannot establish D7 on weak hardware.
