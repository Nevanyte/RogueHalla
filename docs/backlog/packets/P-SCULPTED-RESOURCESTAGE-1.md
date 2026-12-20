# P-SCULPTED-RESOURCESTAGE-1

## ID and outcome

P-SCULPTED-RESOURCESTAGE-1 serves phase 3 items 16 and 16a under D10.
Keep the regular 3D route independent of the old sprite sheets. Give the
soundscape and the figures their own small banks. Preserve the optional
classic and missing-art paths, including the pointer plane in the hall.

## Dependencies

codex/sculpted-lanterns at 482a26bfc. Use the same real champion and creature meshes,
depth and public cues. Retain the original catalog for the classic route.

## Relevant legacy paths

- packages/client/src for the original artwork and gesture behaviour
- client-unity/UnityProject/Assets/Resources/Showcase/Catalog.asset
- client-unity/UnityProject/Assets/Scripts/Presentation/ShowcaseCatalog.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/SpriteActorPresenter.cs
- client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs
- client-unity/UnityProject/Assets/Tests/Editor/StormHubArtworkEditModeTests.cs

## New paths

Two data-only ScriptableObjects, a manual editor import command, explicit
on-demand access for missing artwork and narrow speaker and actor lookups.
Regression coverage for actual resources, dependency closure and cold loads.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Editor/ResourceStageBuilder.cs
- Resources/Showcase/SoundBank.asset and SculptureActorFacts.asset
- Scripts/Presentation/ShowcaseSoundBank.cs, SculptureActorFacts.cs,
  ShowcaseSoundscape.cs, WorldMarks.cs, SpriteActorPresenter.cs,
  SpriteActorPresenter.ResourceStage.cs and SurfaceFx/SurfaceFx.cs
- Scripts/View/ArenaView.cs and ArenaView.Build.cs
- Scripts/UI/HubAtriumView.cs and HubAtriumView.GuildHall.cs
- Tests/Editor/ResourceStageTests.cs and ResourceStageRuntimeTests.cs
- Frozen Tests/Editor/ResourceStageBaselineTest.cs on the packet branch

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep all inputs, taps, targeting, perspective, name heights, tracking, depth,
server-independent quality settings, clock origins, animation durations,
stance, music, settings and mixer groups. Keep the server in charge of all
game outcomes. The comparison mode and missing-model fallback retain their
existing presentation. Never unship the original data still in use.

## Acceptance checks

- Confirm failure on the unchanged parent without the two separate banks.
- Generate through the Unity editor. Check exact sound identity and
  timing for all entries. Confirm both banks exclude the sprite graph.
- Check the actual sculpture player, NPC and public overhead routes. Exercise
  classic fallback, existing tests and five local WebGL approaches.
- Verify the active room keeps its projected plan, controls and quiet mode.
- Report peak resource use separately from what is still bundled.

## Validation commands

- scripts/gate.sh --quick --base 482a26bfc on the packet branch
- scripts/gate.sh --quick --base 482a26bfc --oracle packet/P-SCULPTED-RESOURCESTAGE-1
- scripts/gate.sh --base 482a26bfc --oracle packet/P-SCULPTED-RESOURCESTAGE-1 with local PostgreSQL

## Risk and suggested model tier

Fallback coupling can pull whole sprite sheets into the fight. Unity graphics and client tier.

## Known traps

A public handle carries no identity outside its observation. Do not
move animation timers or change gameplay to avoid a load. Preserve audio
asset identities. Sprite frame counts describe timing, never artwork for
the 3D bodies. Do not edit serialized assets outside the Unity editor.
