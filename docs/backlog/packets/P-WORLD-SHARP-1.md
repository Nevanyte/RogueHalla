# P-WORLD-SHARP-1: the picture stops looking pixelated

- **Serves:** ORDER_OF_OPERATIONS phase 3, items 16 and 16a, under D10 (art)
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** feature/unity-rework, stacked on P-WORLD-DEPTH-1. This branch starts at `a1f48ee65` (that packet's tests
  and stubs). The implementer starts when P-WORLD-DEPTH-1 has landed; the coordinator says when and gives the new base.
- **D-rules touched:** D1 n/a (no legacy behaviour) · D2 n/a · D5/D6/D9 none: a picture only, D10 art

## 1. ID and outcome

Fighters, rocks, walls and leaves have stair steps. Stone that opens over a fighter shows a dot pattern and stops at a
straight tile edge. The page works out its pixel ratio once, so a resized window is drawn too coarse. When this lands:

- **Edges are smooth.**

| Level | Samples per pixel (MSAA) | SMAA | Glass | Brush lines |
|---|---|---|---|---|
| Low | 1 | no | yes | no |
| Medium | 2 | no | yes | no |
| High, Ultra | 4 | yes | yes | yes |

- **See-through stone is glass.** Every pixel is the same mix of stone and what lies behind it, with no dots. Only the nearest
  surface shows. The opening fades out over about a tile and no tile border can be seen in it.
- **Sand, snow and dry ground show the painter's brush lines**: long, soft, with the wind on sand and snow, faint elsewhere.
  They belong to the ground, never to the player. Their strength is approved: do not raise it.
- **The page follows the window and the screen.** The ratio is worked out again on a resize and when the screen's own ratio
  changes. The cap of 2560 x 1440 pixels and of ratio 2 stays. Lifting the cap waits for a browser measurement.

The coordinator approved the pictures of the prototype (see-through edge, brush lines) on 2026-12-22/23.

## 2. Dependencies

P-WORLD-DEPTH-1 merged: the brush lines on sand and snow use its functions. P-WORLD-TREE-1 will use the glass (section 7).

## 3. Relevant legacy paths

None. Presentation only.

Where today's look comes from, under `client-unity/UnityProject/Assets` at `a1f48ee65`:

- `Settings/RoguehallaPipeline.asset:28`: `m_MSAA: 1`. A render target with samples does nothing while the pipeline asks for one.
- `Resources/Relief/Stone.shader`, `ShowFooting` and `Paint`: `52.982*frac(dot(...))` against the fade is the dot pattern, and
  the `_Footing` test of the pixel's own tile is the straight edge.
- `WebGLTemplates/Roguehalla/index.html:195-201, 249`: the ratio, once at load. Unity's `SystemInfo.js` reads
  `Module.devicePixelRatio` whenever it asks, so a new number there is enough.

## 4. New paths

Under `client-unity/UnityProject/Assets/Scripts/`:

- `Presentation/PictureSharpness.cs` (stub here): gives the pipeline and one camera the level's samples and SMAA.
- `View/Regions/Relief/SeeThrough.cs` (stub here): the three sheets of glass for one stone material.
- `View/Regions/Relief/ReliefGlass.cs`: a part of `RegionRelief` that hands the sheets to stone at a fighter and takes them back.

**A working prototype is the branch `proto/P-WORLD-SHARP-1` (`ccba333d0`).** It passes every test here. It stands on a prototype
of P-WORLD-DEPTH-1, so take only the difference and review it as your own code:

`git diff 512a8a792 proto/P-WORLD-SHARP-1 -- client-unity ':!*WorldSharpTests*' ':!*SharpPictureTests*' ':!*canvas-ratio*'`

## 5. Exclusive write scope

Within `client-unity/UnityProject/Assets`, with matching editor-made `.meta` files:

- the three files of section 4
- `Scripts/Presentation/{QualityModel,ShowcaseSettings,AtmosphereQuality}.cs`
- `Scripts/View/Atmosphere/RegionAtmosphere.cs` (one global, `_RhBrushLines`)
- `Scripts/View/Regions/Relief/{RegionRelief,ReliefLibrary}.cs`
- `Resources/Relief/{Stone,Landscape}.shader`
- `Editor/Look/WorldShots.cs`
- `WebGLTemplates/Roguehalla/index.html`

`Settings/RoguehallaPipeline.asset` and `ProjectSettings/` are not in it: the level sets the samples at run time.

## 6. Contracts and references

R-AUTH, C-OBS, D9, D10, ADR 0008. `docs/OWNER_DECISIONS.md`, searched for pixel, sharp, fade, roof, canvas and quality:

- 2026-11-05 and 2026-11-09: 60 FPS is no goal; the aim is the highest sustainable frame rate. The coordinator's limit for this
  packet is still "High stays above 60 frames a second".
- 2026-11-13 and 2026-11-14: a landmark roof over your own character stays about 20 percent visible. See section 12, item 5.

## 7. Behaviour to preserve

- No change under `crates/`, `packages/` or `RoguehallaNet`.
- `_Footing` keeps its point filter and its values 255, 127 and 0. The soft edge is made in the shader from four taps.
- Fighters are never covered: they draw at sorting order 2000 and more, and lie nearer in depth than any stone (1100).
- `Landscape.shader` stays at 16 textures, and so do its tests. No new texture anywhere.
- `Figure.shader` and `Enamel.shader` are not touched.

**The glass, also for P-WORLD-TREE-1.** One renderer, one submesh, three materials of the Stone shader:

| Sheet | Queue | `_Sheet` | Draws |
|---|---|---|---|
| 1 | 3000 | 0 | only fully solid pixels; this is the shared stone material |
| 2 | 3001 | 1, `_SheetMask` 0 | depth of the nearest see-through surface, no colour |
| 3 | 3002 | 2, blend SrcAlpha / OneMinusSrcAlpha | the colour, alpha = the fade |

The tree calls `SeeThrough.Sheets(material)` and only supplies its own fade per pixel, multiplied into `fade` in `Paint`.
A fade of 0.2 to 0.6 that stays is what this is made for.

**Existing tests this packet touches.** All stay unchanged and green; the full run is in section 8.

| Test | What it pins |
|---|---|
| `WorldDriftTests.TheGroundKeepsToSixteenTexturesOnTheWeb` | the WebGL program of `Landscape.shader` has at most 16 textures. This is the guard for that rule; no second one is added |
| `SculptedFootholdTests`, `SculptedFootholdOracleTests` | `_Footing`: point filter, R8, no mips, clamp, 255/127/0; `_People`, `_Openings` and `_Footing` exist |
| `SculptedPorticoTests`, `SculptedPorticoOracleTests` | `_TempleBase` on one renderer only, through its property block; 0 on the shared material |
| `SculptedStoneTests`, `SculptedCourtOracleTests`, `SculptedResidueTests`, `SculptedResidueOracleTests`, `SculptedRunoffOracleTests`, `SculptedRadianceTests`, `SculptedMotionStateTests`, `SculptedLamplightTests` | load or read `Stone.shader`, its properties or its text |
| `SculptedConfluenceOracleTests`, `SculptedInletsOracleTests`, `SculptedShorelineTests`, `SculptedShorelineOracleTests`, `SculptedMarshTests`, `SculptedMarshOracleTests`, `SculptedLampsTests`, `SculptedReflectionTests`, `SculptedReflectionOracleTests` | text of `Landscape.shader`; the table in P-WORLD-DEPTH-1, section 7, says what each one reads |
| `WorldDepthTests`, `WorldRockTests`, `WorldShadeOracleTests` | the carved ground, the contact line, the scenery's shadow picture |
| `QualityTests` (dotnet) | the level table, the overrides and the automatic controller |

**Where this meets P-WORLD-DEPTH-1 in `Landscape.shader`** (line numbers of the prototype branch):

| Line | This packet adds | Next to, or using, P-WORLD-DEPTH-1 |
|---|---|---|
| 47 | `float _RhBrushLines;` | the line above `float _RhGroundSteps;` |
| 162-172 | `Pulled(...)`, only calls `Ink` | above "Depth of a lava bed below the ground" |
| 335 | `float brushed=...` | above `float total=...`, near its `hill` line |
| 491-492 | the snow strokes | right after `cold*=1.+packed*(...)`; use `drop`, `lies`, `HillInk` |
| 518-520 | the sand strokes | right after `dune*=1.+1.7*clamp(sand.a-wide.a,...)`; use `drop`, `lies`, `alone`, `HillInk` |
| 553-563 | the dry brush on firm ground | right after `dry*=1.+clamp(bristle*.22+...)`, a line of the base |

Both packets also add one line to `AtmosphereQuality.ApplyPasses` and one to `RegionAtmosphere.PushSwitches`. If P-WORLD-DEPTH-1
lands with other names than its prototype, use its names. At `fdab1b9d7` the names are the same and
the difference of section 4 applies with `git apply --3way` without a conflict; the two together have not been run. Nothing here changes one of its lines.

## 8. Acceptance checks

- `scripts/gate.sh --quick --oracle packet/P-WORLD-SHARP-1`, with the base the coordinator names, passes. That base must hold the fix of
  `Tools/editmode.sh` (`7da3e578b`, already in `agent/sonnet/P-WORLD-DEPTH-1` @ `fdab1b9d7`). It runs the 12 drawing tests here on a graphics
  device. Without it, as at `a1f48ee65`, they are skipped, and the step counts every skipped test as a failure.
- The existing tests above stay green with no edit.
- The browser step below.

Measured on the prototype (editor, Metal):

| What | Prototype | Limit in the test | Today (`a1f48ee65`) |
|---|---|---|---|
| Half-faded plate, worst pixel off an even mix, fade .2 / .5 / .8 | .0001 | .02 | .38 / .24 / .38 |
| Roof half way through its fade, step between neighbours | .0049 | 1.25 x the calm roof, .0091 | .109 (calm roof .0065) |
| Rock over a fighter, step between neighbours | .005 | .03 | .24 |
| Rock over a fighter, straight step along half a tile | .24 | .3 | .96 |
| Rock opened over the two fighters, square tiles | 1.13 and 1.47 | .6 each | .83 and 1.29 |
| Ground moved five tiles, mean difference (of 1) | .000003 | .0005 | .000002 |
| Strength of the strokes, sand / snow | .034 / .039 | .017 to .055 | 0 |
| Strokes steeper across the wind than along it, sand / snow | 1.64 / 1.83 | 1.25 | 0 |
| Page ratio after a resize 1512 x 982 to 800 x 600 at ratio 2 | 2 | 2 | 1.58 |

**The whole EditMode suite with the prototype on: 4488 of 4489 pass**, the 21 new tests among them, in the suite's own order (one
measure of the rock test was corrected after that run, and the 21 were run again). No existing test conflicts with this packet. The
one failure is `LookCaptureEditModeTests.TheRenderTargetIsSrgbSoAShotIsNotWrittenAsALinearPng` (depth bits 32, expected 24). It fails
the same way on this packet branch without the prototype, and passes headless, where the gate runs it: the depth format differs by device. The dotnet suite passes with the prototype: 2765 of 2765.

Frame time in ms, High, middle of three runs of 24 frames, Mac under heavy load. "Today" is the new shaders with everything off.

| Place | 1080p today | 1080p new | 1440p today | 1440p new |
|---|---|---|---|---|
| Sand | 2.7 | 4.2 | 4.1 | 6.0 |
| Frost rock | 2.9 | 5.5 | 4.3 | 7.8 |
| Sentenced wall | 2.6 | 3.7 | 3.4 | 5.1 |
| Sentenced rock | 2.6 | 3.8 | 3.7 | 5.2 |
| Under the bog tree | 3.6 | 6.6 | 5.3 | 8.6 |

MSAA 4x is 1 to 2.3 ms of that, SMAA .2 to .5, glass 0 to .7 (0 to .2 on Low), the brush lines about 0.
These times are from the round before the prototype's final form, which gives glass to stone at every fighter in view.

**Browser step (the coordinator arranges it at the combined merge).** One real web build, in a normal browser window on the
Mac's own screen. Open the same place twice, with `?quality=high` and `?quality=low`, and record the frame time of each over
30 seconds standing still and 30 seconds walking, plus one screenshot each at full size. Look at the raw pixels, 1:1 and 4x:

1. **The game starts** on both, and the console shows no shader or framebuffer error. MSAA on the HDR target is unproven in WebGL2.
2. **High: the outline of a fighter and of a rock against pale ground.** Steps are blended over a pixel or two. On Low they are hard.
3. **High: the bank of a lava or bog pool.** Only SMAA smooths it. If it is as hard as on Low, the SMAA shader was stripped from the build.
4. **Both: stand right behind a wall or rock.** You see yourself through it, with no dots and no straight edge. Then let a second
   fighter stand behind another rock at the edge of the screen: the same there.
5. **Both: walk in and out of a building.** The roof fades as glass, and no inner beams flash through it.
6. **High: sand and snow.** Soft strokes that stay on the ground while you walk; they do not slide, swim or flicker.
7. **Resize the window from small to large and back, zoom the page in and out, and drag it to another screen if there is one.** After each,
   `unityInstance.Module.devicePixelRatio` in the console is new and `canvas.width * canvas.height` is at most 3,686,400. The
   picture stays sharp and the mouse still hits what it points at.
8. **The menus:** wardrobe and guild hall draw with their own cameras in the same pipeline. They look as before or smoother.
9. **Frame time:** High stays above 60 frames a second. If it does not, first try Ultra and High at 2 samples, and tell the owner.

## Oracle files (read-only for implementers)

- `client-unity/UnityProject/Assets/Tests/Editor/WorldSharpTests.cs` (and its `.meta`)
- `client-unity/RoguehallaNet.Tests/SharpPictureTests.cs`
- `client-unity/UnityProject/Tools/canvas-ratio.test.cjs`
- `docs/backlog/packets/P-WORLD-SHARP-1.md`

Green before the work starts, because they guard against a wrong solution: `TheGroundIsTheSameWhereverThePlayerStands` (three
regions), `SolidAndGoneStoneLookAsBefore`, `WorldShotsDrawsWithThePipelinesSamples(1)` and the first test of `canvas-ratio.test.cjs`.
`SharpPictureTests.EachLevelHasItsEdgeSmoothing(Low)` is green as well, because the stub already says one sample.

The drawing tests set every shared shader value they depend on, draw only their own layer with their own camera, and give
everything back, so other tests cannot colour them. They never save the pipeline asset.

## 9. Validation commands

- Unity EditMode, `-batchmode` without `-nographics`, with `-testFilter "WorldSharpTests|WorldDepthTests|WorldDriftTests|WorldShade|WorldRock|Sculpted|ImpactTiming"`
- `dotnet test client-unity/RoguehallaNet.Tests`
- `node --test client-unity/UnityProject/Tools/canvas-ratio.test.cjs`
- `-executeMethod Roguehalla.Editor.WorldShots.Run` with `-shotQuality High` and `Low` for the pictures

## 10. Risk and suggested model tier

Sonnet: one area, engine-side C#, two shaders and one page script, with a working prototype. The risk is the browser, not the logic.

## 11. Known traps

- A render target or camera with samples does nothing while the pipeline asset asks for one; a camera with `allowMSAA` off also gets one.
- `new Material(stone)` followed by `SetFloat` was ignored by the batcher. Use `new Material(shader)`, then `CopyPropertiesFromMaterial`.
- The shared stone gets new values after it was made (`ReliefCourt.SetCourt`: `_CourtCells`, `_PracticeCourt`). The glass sheets
  need them too: `SeeThrough.Match`.
- The solid sheet leaves out every pixel that is not fully solid. Stone that opens but has no glass sheets shows a hole. So
  glass goes to stone near **every** fighter handed to `NoteActor`, not to stone near the camera.
- Roofs that are half way need glass too, also after the fighter has left.
- Drawing the depth of the glass inside the same material as the solid stone hides solid rock behind it. Keep the three queues.
- Setting the pipeline's samples in the editor makes Unity rewrite `ProjectSettings/QualitySettings.asset`. `git checkout --` it,
  and the Nunito, Coliseum art and LiberationSans assets.
- Do not scan all stone in every frame when nobody moved and no roof fades. The prototype checks each stone against each fighter
  in every tick; on a full map that is worth measuring.
- A brush line that is stronger near the player, or that starts at the camera, follows him over the ground. That was the first try.

## 12. Found, not in scope

1. **Automatic quality on fast screens** (`Scripts/Presentation/QualityModel.cs`, the constants of `AdaptiveQualityController` and
   the table `QualityTable`). It judges frame time against the screen's own refresh time. On a 120 Hz screen it steps down when
   frames pass about 10.4 ms (`DownFrameRatio` 1.25) or when main-thread work passes about 4.6 ms (`DownCpuRatio` .55), after
   2 seconds. Medium then draws at .9 and Low at .75 of the size: on a 1512 x 982 Retina screen 71 and 59 percent of the real
   pixels per side, against 79 on High. A small packet of its own; for a player on such a screen it may matter as much as this one.
2. **The pixel cap.** It leaves that Retina screen at 79 percent per side and a 3x phone at 67. Lifting it there means about
   1.6 times the pixels.
3. **A smaller book of paintings.** The 13 sheets at 1024 as JPEG with their heights take about 6 MB, against 13.6 MB for today's 512 book:
   colour 4.2 MB, heights 1.1 MB, the two raw 512 heights for sand and snow .5 MB. At the game's camera 1024 cannot be told from
   512 (mean difference 1.4 to 2.1 of 255), so this is about the download, not the look. `WorldDepthTests` reads today's format.
4. **Dots elsewhere.** `Figure.shader` (a fighter that fades, afterimages) and `Enamel.shader` (field objects) still fade with dots.
5. **Roofs of the 3D art fade to nothing** (`RegionRelief.Tick`), while the owner asked for about 20 percent (2026-11-14). That
   dial (`roof-faded`) reaches only the older 2D roofs. With glass, 20 percent would now look right. For the coordinator to decide.
6. **A one-pixel line of the rock's own foot** stays solid inside the opening. It is today's rule and much fainter than the dots were.

## Notes from previous attempts
