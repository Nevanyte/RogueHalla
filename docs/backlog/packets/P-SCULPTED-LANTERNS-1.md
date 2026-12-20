# P-SCULPTED-LANTERNS-1

## ID and outcome

P-SCULPTED-LANTERNS-1 serves phase 3 items 16 and 16a under D10.
Set the champion in a painted 3D colonnade. Keep a light, open walking
surface, draw the station names over carved indigo enamel and add a short
brush reveal to the existing public lobby strip.

## Dependencies

codex/sculpted-receipts at 825417dcc. Preserve the native Guild Hall bank, its station plan,
manual lens and all five fitted champion rigs.

## Relevant legacy paths

- packages/client/src and packages/shared/src for the lobby, guild hall and launch flow
- client-unity/RoguehallaNet/Net/Ui/HubAtriumMotion.cs
- client-unity/UnityProject/Assets/Scripts/UI/HubAtriumView.cs
- client-unity/UnityProject/Assets/Scripts/UI/GuildHall/HallStage.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedAtriumTests.cs

## New paths

A second indexed set of painted architectural meshes with a separate
practice entrance. The hall owns the lighting phase. A small passive
reveal belongs to the current lobby strip. Editor regression tests.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/GuildHall/Lanterns.bytes, Resources/GuildHall/Arcade.json,
  Resources/GuildHall/Mineral.shader and Resources/GuildHall/Lacquer.shader
- Scripts/UI/GuildHall/HallStage.cs and Scripts/UI/GuildHall/HallLanterns.cs
- Scripts/UI/HubAtriumView.GuildHall.cs, Scripts/UI/HubLobbyActivityView.cs
  and Scripts/UI/LobbyBrush.cs
- Tests/Editor/SculptedLanternsTests.cs and SculptedLanternsLayoutTests.cs
- Frozen Tests/Editor/SculptedLanternsOracleTests.cs on the packet branch

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the world and trading post dimensions, fixed taps, keyboard and pointer
routes, facing, selection, walking bounds, fallback and player focus. The
practice door and its ornament must disappear together. Keep account and
lobby services, poll times, callsign handling and session permissions intact.
Keep the champion ahead of the floor paint and behind solid geometry where
its depth requires. Never draw a busy motif over the walking champion.

## Acceptance checks

- Verify the current parent lacks the modeled hall layer and noninteractive
  arrival mark. Run the original red tests unchanged.
- Examine every station, narrow and large views, the currently chosen house,
  reduced motion, missing art and all rotation and movement tests.
- Keep the render target private, explicitly free the new meshes and
  materials, and ensure a closed hall does no animation work.
- Use the actual camera for the art review. Exercise live lobby and arena
  controls and the five local WebGL approaches.

## Validation commands

- scripts/gate.sh --quick --base 825417dcc on the packet branch
- scripts/gate.sh --quick --base 825417dcc --oracle packet/P-SCULPTED-LANTERNS-1
- scripts/gate.sh --base 825417dcc --oracle packet/P-SCULPTED-LANTERNS-1 with local PostgreSQL

## Risk and suggested model tier

Small text, blocked entrances and overbright paving can erase the hero.
Keep a quiet middle, pronounced edge silhouettes and short motion there. Unity graphics and client tier.

## Known traps

Match the original projected feet and the 896 by 576 plan. Protect the
existing stamp art and the offscreen room's layer. Do not move station
buttons to fit decorative props. Never request a new lobby response for
a paint change.
