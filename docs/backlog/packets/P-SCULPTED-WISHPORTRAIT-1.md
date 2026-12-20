# P-SCULPTED-WISHPORTRAIT-1

## ID and outcome

P-SCULPTED-WISHPORTRAIT-1 serves Phase 3 item 16. Give the observed Frost Wall Wish its own cached 64px face using the same drawn mark as the shared spell page.

## Dependencies

Grand03 tree 3c05f96585ac990260e5861bce69448e10f660d3 pinned at private 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1. The other weapon strip change in MatchHud.ActionBar is independent. Test both orders on the combined input.

## Relevant legacy paths

packages/client/src/main.ts starts the arena. The client reads delivered HudTerm.FrostWish. The existing AbilityTile, SculptedBrushworkTests and SculptedVotiveTests define the two presentation contracts. The original IceWall SVG is the art source.

## New paths

- docs/backlog/packets/P-SCULPTED-WISHPORTRAIT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/WishPortraitOracleTests.cs and .meta
- client-unity/UnityProject/Assets/Resources/SpellArt/FrostWall.png and .meta

## Exclusive write scope

The new paths plus these runtime files.

- client-unity/UnityProject/Assets/Scripts/UI/FrostWallInk.cs
- client-unity/UnityProject/Assets/Scripts/UI/SpellMarks.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.ActionBar.cs, only the Wish face call

## Contracts and references

R-AUTH, C-OBS, ADR 0008. No changes to ability choice, cooldown, click routes, grants, quest mechanics, public identifiers or the existing atlas.

## Behaviour to preserve

Use the HUD portrait only for the observed wall on the matching Wish. Keep the atlas lookup stable for shared spell artwork. Preserve the painted fallback if a resource is absent. Draw the dimmed and full colour phases without a texture readback or an allocation per frame.

## Acceptance checks

Reproduce the original tile failure and passing atlas test. Exercise the actual HUD for both phases, cache identity, visual route and image size, repeated alternate grants, absent terms, normal Ice, other champions and classic mode. Confirm both unmodified test suites and content paths.

## Validation commands

- Unity EditMode filter WishPortraitOracleTests before and after, plus SculptedBrushworkTests, SculptedVotiveTests and the related controls.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WISHPORTRAIT-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WISHPORTRAIT-1 with private PostgreSQL.

## Risk and suggested model tier

Small Unity UI correction. Test the icon shown through an actual MatchHud.

## Known traps

The one 48px slice in the 256px page has a separate public identity. Renaming that slice or relying on CPU access to the texture would invalidate a different contract.
