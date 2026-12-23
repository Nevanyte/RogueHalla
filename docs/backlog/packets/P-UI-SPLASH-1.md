# P-UI-SPLASH-1: champion splash over the sliding landscape

Owner request, 2026-12-22: "revamp and enhance the character selection screen. I really like the old background that scrolled
over the landscape but please add a fully character portrait splash art overtop that showcases the characters in [idle] poses
with cool art around them in the style of Fog Hill of the Five Elements. Have some cool inky coloured textures around the
character doing an action pose. Should be overlayed over the sliding region effect for character selection."

Serves: the visual upgrade in the owner's plan of 2026-12-22 (UI, animation, models). Not in ORDER_OF_OPERATIONS.
Base: `tmp/world-merge-1222` @ cdd5a434c. Unity only.

## Today
The launch screen has a panel on the left (callsign, five factions, Start Run) and the walkable hall on the right. Behind both,
`LaunchBackdrop` still builds a strip of the five regions and glides the camera to the chosen one. The hall is opaque and a 60%
scrim lies over the rest, so almost nothing of that landscape is seen, and no champion is shown larger than a thumbnail.

## Wanted
From back to front, to the right of the panel:
1. **The landscape**, clearly visible, sliding to the region of the chosen faction as it does now.
2. **A wash**: a loose watercolour bleed in the region's colours, so the champion stands out from any ground.
3. **The ink painting**: the same champion in the middle of their signature attack, much larger than the live figure, painted in
   two or three tones of ink (black, the region's deep colour, its bright colour), edges broken by dry bristle.
4. **Brush strokes** that follow the weapon's path, with splashes and flecks. Each region has its own hand:
   - Eldra, Fire, axe: one great curved sweep, vermilion into gold, black dry edges, embers thrown off it.
   - Varr, Sentenced, sword: a bleeding vertical cut, violet into black, a broken rune ring behind the head, drips.
   - Moss, Plague, bow: long bamboo-like strokes and a drawn line across the picture, green ink in mist.
   - Torven, Frost, shield: short angular strokes that splinter outward, cobalt and white.
   - Solvi, Holy, wand: a sun ring and a curl of sand, gold with a teal accent.
5. **The champion**, the game's own 3D model, live, full height, head to boots, in an idle pose, turned slightly to the player.
6. **A few flecks in front**, and the name in large brush lettering with the house, the weapon and one short line.

When a faction is picked the ink of the last champion is wiped away, the new strokes are painted along their path in about a third
of a second, the champion performs the signature attack once with the game's own animation, and then stands idle. Reduced motion:
the finished picture at once, no movement. Low quality: no more than 15 drawings a second and no drifting flecks.

The hall stays, one press away: a button in the area opens it, and the same button returns to the champion. All its stations work as
before. A pedestal picked in the hall changes the champion too.

The style is an homage: brush, flat ink shapes, strong empty space, one bright colour against black. No character, frame, logo or
lettering of the film is copied.

## Notes
- `HallStage` shows how to draw a `SculptedActor` with a camera of its own into a texture. `SculptedActor.Cue` and `Present` play an attack.
- Subjects must separate from what is behind them by brightness and by hue (the owner's standing complaint about mono-coloured art).
- Textures that are painted by a script: keep the script under `tools/art/splash/`, seeded, so they can be made again.
- WebGL2. Everything the splash owns is released when the menu closes; a match must not pay for it.
- Look at the result at 1920x1080, 1366x768 and 844x390 for all five champions before finishing.

## Interface
`LaunchScreenView.Splash`, `HallOpen`, `HallToggle`, `ShowArea(bool)`; `ChampionSplash` as in the stub. `MatchHud` calls
`ShowArea` where it now shows the hall.

## Write scope
`Assets/Scripts/UI/Splash/**`, `Assets/Resources/Splash/**`, `Assets/Scripts/UI/LaunchScreenView.cs`, `Assets/Scripts/UI/LaunchBackdrop.cs`,
`Assets/Scripts/UI/LaunchCopy.cs`, `Assets/Scripts/UI/MatchHud.Accounts.cs` (the calls named above only),
`Assets/Scripts/UI/HubLobbyActivityView.cs` (placement only), `Assets/Editor/Look/SplashShots.cs`, `tools/art/splash/**`, and
`client-unity/THIRD_PARTY_ASSETS.md` if anything is not made here. New files need their `.meta`.

## Oracle
`client-unity/UnityProject/Assets/Tests/Editor/ChampionSplashTests.cs`, and this file. The numbers in it are floors for a readable
picture, not the look; the look is approved from pictures.
