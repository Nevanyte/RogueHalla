# P-SCULPTED-HALL-1

## ID and outcome

P-SCULPTED-HALL-1 serves phase 3 items 16 and 16a. Continue the owner-directed visual overhaul
through the launch screen, hub, active HUD, cards, reward and quest choices. Keep local readability,
touch targets and native overlays over the quieter three-dimensional terrain.

## Dependencies

Base codex/sculpted-ink at c8d3d2b88. Existing client UI components, native page import,
observed status, public card and loadout identifiers. Original hero renders and painted icon plates
prepared by the art team for this project.

## Relevant legacy paths

- packages/client/src/ui/buildHud.ts, heldWeapon and BuildHud
- packages/client/src/ui/weaponIcon.ts, weaponIconSvg and weaponIcon
- packages/client/src/ui/combatIcons.ts, STAT_ICON_COLORS and STAT_LABELS
- client-unity/UnityProject/Assets/Scripts/UI/LaunchIcons.cs and MapGlyphs.cs
- client-unity/UnityProject/Assets/Scripts/UI/BuildDrawer.cs and MatchHud.ActionBar.cs

## New paths

Typed sprite lookups, bounded atlas pages and image selectors alongside current controls.
Add EditMode coverage of identity, native mapping, readability constraints and teardown.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata for new paths.

- Scripts/UI/PaperHall*.cs and Resources/PaperHall/**
- Resources/StormInk/Hub/{GuildHall,FactionPortraits,EquipmentPreviews}.png with original metadata
- Scripts/UI/{LaunchIcons,LaunchScreenView,LaunchBackdrop,MythicUi,HudActionGlyphs,MapGlyphs,BuildDrawer}.cs
- Scripts/UI/{QuestOfferCard,QuestJournalView,QuestTrackerView,InspectorCardView,CardDisplayCatalog}.cs
- Scripts/UI/MatchHud.{Features,Chest,QuestRewards,ActionBar,IconPresentation,Vitals,Readouts,PlayerFlows,TopCentre,Settlement,Accounts,LeftEdge}.cs
- Tests/Editor/SculptedHall*Tests.cs except the frozen oracle
- Packet and oracle only at packet creation

## Contracts and references

C-OBS, C-INPUT, C-PARITY, R-AUTH, D1, D5, D6, D7, D9, D10. Client presentation only.
Keep the existing trade, reward, match and account interfaces and server-owned identifiers.

## Behaviour to preserve

- Preserve labels, focus, raycast behaviour, controls, status colours, availability, native layout
  and keyboard and touch navigation. Do not add requests or infer unobserved state.
- Preserve world marker UVs independently of the map UI sprites. Do not redraw the world to fit an icon.
- Retain the fallback path when an identifier has no art. Bound lazy page storage and avoid
  allocations when an image is repeatedly requested. Preserve existing sheet dimensions and GUIDs.
- Ensure enough light and dark separation for painted shapes over the actual game client.

## Acceptance checks

- All native launch actions must resolve to individual imported artwork. At base they resolve to one
  procedural texture, which fails the check.
- Verify all documented selectors, page bounds, sprite caching, native map size and atlas import.
  Check the same HUD over a local Web match and inspect small screen usage.
- Inspect menu, inventory, build, rewards and quests at representative display sizes. Report any
  unexercised views and distinguish synthetic previews from earned outcomes.

## Validation commands

- scripts/gate.sh --quick --base c8d3d2b88 on the packet branch
- scripts/gate.sh --quick --base c8d3d2b88 --oracle packet/P-SCULPTED-HALL-1 on implementation
- scripts/gate.sh --base c8d3d2b88 --oracle packet/P-SCULPTED-HALL-1 with local Postgres

## Risk and suggested model tier

High risk. Owner-requested art team and manager review. Verify WebGL texture pressure and contrast,
particularly white ink on snow and thin, state-tinted symbols.

## Known traps

A registered image does not prove an actual control displays it. A GPU import can silently resize a page.
A quest or reward image must follow only the active option and reset on reuse.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedHallOracleTests.cs and its generated meta
