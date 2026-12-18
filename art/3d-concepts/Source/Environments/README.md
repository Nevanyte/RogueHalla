# RogueHalla • Environment studies

Seven hand-built 3D concepts for a fixed, angled game camera. The five regional signatures give a player their bearings. The Coliseum and the reward chest communicate two important changes of state. This is an art priority list. The game has no official ranking of these seven assets.

Start with **RogueHalla-Field-Guide.pdf**. Each page pairs a model with its hero, the 50° view and a plan or alternate pose. **Readability.jpg** places the five heroes at a common scale, in color and grayscale. The three large sheets in the models archive frame each diorama individually.

The model names, guilds, rituals and tales are proposals for RogueHalla. Geometry, costumes in the scale views, ornament, colors, shader functions and diagrams were built by hand in code. There are no image-generated assets, borrowed game meshes or traced animation frames.

## Seven decisions

| Region or role | File stem · title | Whole scene | What to look for |
|---|---|---:|---|
| The Warren · Plague | Warren · Lantern Willow | 33,560 triangles | Three causeways, lanterns and yellow bracket fungi. The ferrymen are gone, but their crossings still glow. |
| The Scorch · Fire | Scorch · Three Mouths | 24,549 | A stepped basalt cone, three lava mouths and warning bells. Ash gathers in their lee. |
| The Gallows · Sentenced | Gallows · The Last Appeal | 38,088 | A church and two burial plots. The belfry echoes Varr’s broken clasp. The memorial and headstones share four marks. |
| The Rime · Frost | Rime · The White Vault | 29,274 | One entrance through blue rock. The wardens wore smooth the lowest spoke of the same sign Torven carries. |
| The Sanctum · Holy | Sanctum · The Borrowed Sun | 37,030 | A central aisle, 32 piers and a rear sanctuary. Solvi’s halo echoes the sunwheel. Look for the direction of the light in the story. |
| Central arena | Coliseum · The Last Hour | 28,994 | Four pairs of sliding gates under hourglass seals. The survivors enter when patience expires. A death opens the way out. |
| Any region | Coffer · The Third Share | 8,828 | A common chest with five enamel seals and three choice slots. The removable landscape accounts for 3,228 triangles. |

Counts include all the visible and optional landscape pieces. Each mobile study loads a single environment. The scale button adds one posed hero. Each model uses a shared paint material, with geometry grouped by purpose. All geometry is triangulated. The counts describe art studies and do not predict frame time in a match.

## Using the files

**GLB.** Open the seven files under GLB in a glTF 2.0 viewer. Vertex color, AO, ramps, small ornament and two rigid animation clips are stored in the models. A standard glTF viewer adds its own lighting. The gallery adds grain, movement, particles, and camera-dependent highlights. The hero references are separate from the environment exports.

**Blender.** Open an editable Blender file using Blender 4.3.2 or a compatible later version. Flat vertex-color display and an orthographic camera are set up. The active color attribute is Color. The animation scenes run at 30 fps. The coffer opens on its last frame for inspection. Scrub from frame 0 to see its closed pose.

**Unity.** Copy the Models and Materials directories from Unity together under a new Assets subfolder in a test project. Keep the material metadata alongside the assets. Target project settings are Unity 6000.0.85f2 and URP 17.0.4. Assign EnvironmentWash to the mesh renderers and CofferWash to the small chest scene. The shared paper texture carries four data channels. Import it with sRGB off, Repeat wrapping, mipmaps, and the original alpha. The shader is two-sided and unlit. The directional shadows are already painted. Set Wash strength and Wind and glints to zero to inspect the base colors. Keep the FBX UV convention enabled when using the supplied FBX.

For the two animated FBX files, import animation as Generic and preserve the child transforms. Use one-shot playback. Unity can rename a baked take on import. Door, lid and card names are stable. Check the end poses before wiring any events. The supplied URP material is a companion implementation. It has not been compiled or play-tested in Unity.

## Placement and parts

One authored ground unit represents one tile. In the GLB, Y is height, +X points right and +Z points toward the local entrance. Align the local front with the orientation of each generated feature. Check the resulting front after FBX axis conversion. The central arena spans 18 tiles before its road. Use that as a scale check. The existing Unity view also uses a squashed parent-local coordinate convention. A 3D camera adapter is needed before attaching these studies to that view.

The cut edges, lake, stone paths and small plants serve the presentations. Preserve the simulation’s tile decisions for movement, line of sight, damage, healing and spawns. Use the server’s results for interactive states. These models supply visual geometry only.

| Asset | Art controls |
|---|---|
| Warren | Hide CoverCanopy to look through the leaves. Keep Heartwood, Knees and the three dry routes visible. |
| Scorch | ThreeRivers is an example of the downstream channels and pools. The 22 × 22 cone supplies the outlets. The map generator owns the bends. |
| Gallows | Hide CoverRoof and CoverTower together. LastRecord is the optional inner memorial. |
| Rime | Hide CoverPeaks. Keep Mouth, BlueVault and GlacialFloor. TheMere is a detachable shoreline sample. |
| Sanctum | Hide CoverDome above the shrine. Light marks the 3 × 3 healing floor. |
| Coliseum | Play Seal over 1.00 second for Door0A through Door3B. Reverse for opening. ContestPillars shows the first of eight layouts. |
| Coffer | Play Offer over 1.46 seconds. Lid and Card1 through Card3 are separate. Hide Meadow and Ground for a 5,600-triangle standalone chest. Card faces illustrate the reveal. |

## Source and gallery

The source archive contains the complete static site, including the previous cast GLBs used for scale. Run `python -m http.server 8080 --directory site` from the extracted directory. Open `http://localhost:8080/`. No build step is required to view it. The separate portable HTML embeds all models and stills. Open it in a browser capable of running local scripts.

- Pick a thumbnail or press 1–7. Select **Model**, **Arena**, or the named hero. Select the current camera again to reset its framing.
- Drag to orbit. Pinch or scroll to zoom. Use two fingers, Shift-drag, or right-drag to pan. With the canvas focused, arrow keys orbit, plus and minus zoom and Home resets.
- Use the half-filled circle to inspect grayscale. Pause freezes motion and suppresses transient particles. Reduced motion starts paused. With WebGL 2 unavailable, the site switches to rendered stills.
- **Field notes** pairs each proposed tale with a description of the actual map or reward. **Get GLB** downloads the environment alone.
- Palette.gpl contains five base pigments per model before lighting. The separate variations and color ramps are in the individual geometry files.

### Rebuild the source

Work in a copy. The build replaces its own exports. The tested toolchain is Python 3.12, Blender 4.3.2, Node 24, npm and Chromium. Install the Python dependencies from requirements.txt and run `npm ci`. Chromium defaults to /usr/bin/chromium. Set CHROMIUM if it lives elsewhere. Keep the five cast models, the supplied SVGs and the text patterns in place.

Run `bash rebuild.sh` to recreate the models, native files, gallery, plates and archives. For an individual mesh, run its lowercase Python script first, then `blender -b --factory-startup -t 3 --python-exit-code 1 --python pigment.py -- Warren` and `blender -b --factory-startup -t 3 --python-exit-code 1 --python export.py -- Warren`, substituting the appropriate file stem. Rebuild the gallery catalog with `python plans.py` and `npm run build`. Run `python render.py Warren` to refresh the model’s images.

The offline QA command is `python verify.py offline` after creating the portable HTML with `python pack.py --html`. To check the served site, use `GALLERY_URL=http://127.0.0.1:8080/ python verify.py`. The source archive includes the Three.js MIT license. Checksums.sha256 records every file in each archive except the checksum list itself.

