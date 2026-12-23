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

**Changed by the owner on 2026-12-22 after the first pictures:** "The 5 character splash arts look good, but I want the characters
themselves doing the action, with some idle animation. With the background colours moving slowly".
And then: "The art style looks REALLY good. Please lean into it and have the swoops look more like the characters R or character. Eldra
doing a dash with painted red streaks behind her. Solvis swoop behind her head looks good. Have torven smashing the ground for frost
wall, the frost wall being some blue ink and black coming up. Vars mark and maybe circle of purple around him. Have idle animations for
each characters splash art".

## Wanted
From back to front, to the right of the panel:
1. **The landscape**, clearly visible, sliding to the region of the chosen faction as it does now.
2. **A wash**: a loose watercolour bleed in the region's colours, so the champion stands out from any ground.
3. **Brush strokes** in the shape of the champion's R ability (`MoveBook.Wish`), with splashes and flecks:
   - Eldra, Blaze: a dash; long red streaks behind her along her path, vermilion into gold, black dry ends, embers.
   - Varr, Trial: a circle of purple ink round him on the ground, in perspective, broken and dripping; his mark painted large.
   - Moss, Swarm: a swirling cloud of green ink with moths and rats made of single brush marks.
   - Torven, Frost Wall: he smashes the ground; a wall of blue and black ink rises from the blow.
   - Solvi, Last Stand: the sun ring and swoop behind her head, a curl of sand, gold with a teal accent.
   An inked echo of the champion's pose close behind it is allowed where it adds speed, not as a second person.
4. **One champion**, the game's own 3D model in full colour, live and large, holding the key pose of the R ability, turned so
   that face and weapon read at once. Head, hands and weapon stay in the window and off the panel.
5. **A few flecks in front**, and the name in large brush lettering with the house, the weapon and one short line.

It lives. While the champion holds the pose it breathes and shifts its weight, hair, cloth and weapon move, eyes, crystals or flame
glow; each champion has a habit of its own. The colours behind move slowly (paint flowing along the strokes, the ring turning, washes drifting; one cycle in 20 to 40
seconds), calm enough never to pull the eye off the champion.

When a faction is picked the ink of the last champion is wiped away, the new strokes are painted along their path in about a third
of a second, the champion performs the R once with the game's own animation and settles into the held pose without a cut. It
performs it again every 10 to 14 seconds. Reduced motion: the finished picture at once, in the action pose, no movement.
Low quality: no more than 15 drawings a second and no drifting flecks.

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
