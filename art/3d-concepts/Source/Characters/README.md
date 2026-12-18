# RogueHalla cast studies

Open Cast.png to compare all five heroes at the same scale. The GLBs are posed concepts. Find them beside the Blender files in the models archive or under site/ in the source archive. The models archive also contains the editable Blender scenes. The meshes, color gradients, markings and costumes were constructed by hand in code. The portraits and lineup use renders of those meshes.

| Hero | Faction | Triangles | Study |
| --- | --- | ---: | --- |
| Torven | Frost | 47,838 | White bun, layered beard, quilted sleeves and a frost-tipped bear mantle. A small six-spoke clasp leaves the chest clear. |
| Varr | Haunted | 27,446 | A deep hood over a downturned face. A four-mark sash hangs under a torn black cloak with one pale amethyst shoulder. Haunt reveals the two spectral hands. |
| Eldra | Fire | 44,734 | Swept hair, a short riding cape cut clear of her legs and a modeled flame. |
| Moss | Plague | 29,878 | Ivory mask, repaired beak, leaf-green rain flap and open pine-green poncho over an aubergine undercoat. Owl idle turns and tilts the hood and mask together. |
| Solvi | Holy | 47,948 | Open blessing pose, ivory curls and a four-ray halo. Lifesteal reveals the red veins in her sleeves. |

## Color study

Open **Palette.html** from the models archive or **palette.html** from the local site. Tap **Before** and **Final** to compare under identical light, then **Grayscale** to check value separation. The five swatches below each figure show the underlying paint before lighting and occlusion. Tap one to compare its original and final hex colors. On a phone, select the hero by portrait. Turn the phone sideways for the lineup. Keep both offline HTML files together for the **View in 3D** link.

The study borrows a restrained contrast of cool ink shadows and bright mineral hues from *Fog Hill of Five Elements*. The cast keeps its existing poses and silhouettes. No new outlines, impact frames or scenery are part of this pass.

| Hero | Color direction |
| --- | --- |
| Moss | Pine in the rain poncho, warmer leaf green at the shoulders and bright yellow fungi above a plum lining. |
| Varr | Indigo-black cloth around the amethyst and a faded red service sash. |
| Eldra | Vermilion silk over deep blue ink shadows, with amber tips to separate her hair from the scarf. |
| Torven | Slate fur, muted steel and blue-green reflected light under the white beard. |
| Solvi | Turquoise silk, pearly gray shade on the ivory sleeves and honey-gold ornament. |

**Comparison.png** shows both versions. **RogueHalla.gpl** contains the 25 selected swatches in GIMP palette format, five per row. **Pigments.csv** lists all the authored changes by hero, material and position in the gradient. In the source archive, edit **pigments.py** to adjust the gradients and use **build.py** to apply them. The construction code preserves original face, eye, hand and effect colors. Changes are stored in the models. The viewer uses the same lighting for both versions.

## Why these clothes

These are visual interpretations of the faction rules in [the game design document, section 8.3](https://github.com/Nevanyte/RogueHalla/blob/main/docs/GAME_DESIGN.md). They do not change the rules or introduce gameplay indicators.

* **Moss** moves freely through the Warren’s bog. Tall gaiters, gloves and a second shoulder layer seal out spray. An opening in the poncho leaves room to stride and reach the specimen belt. The scattered yellow spore pattern echoes Swarm, while the aged brass repairs and living fungi hint at Rat King and corpse growth.
* **Varr** represents Sentenced. He still wears his service sash, partially covered by mourning cloth. The four brass marks recall [Marked’s four stages](https://github.com/Nevanyte/RogueHalla/blob/main/docs/SENTENCED_REDESIGN.md). A broken ring fastens his collar and echoes Trial. He keeps his head bowed. His spectral hands appear during Haunt, an optional design study.
* **Eldra** builds [roaming charge](https://github.com/Nevanyte/RogueHalla/blob/main/docs/FIRE_ROAM.md). The lifted split cape and scarf follow one sweep of air. They leave the lower legs clear for Blaze Step. A warm edge on a dark lining repeats the return of heat in Dragonslayer’s backlash.
* **Torven** braces for contact. Living Wall of Ice slows the enemy and [Frozen Justice](https://github.com/Nevanyte/RogueHalla/blob/main/docs/BRUISER_PASSIVES.md) rewards facing elites. His sleeves overlap the gauntlets to protect him from the Rime. The bun keeps his hair clear of his eyes while the beard rests on the lowered front of the mantle.
* **Solvi** looks welcoming at rest. Her cuffs are drawn in so the heavy outer silk falls away from her palms. Veins follow the folds only during Lifesteal, a reference to Radiant and Demon Blood. The scalloped cape and high halo remain visible from the arena camera.

## Readability

Compare Cast.png, Grayscale.png and Outlines.png. Arena.png pairs reduced color and grayscale renders from 50 degrees on a neutral ground. The rain flap divides Moss’s darker layers. Eldra’s sideward sweep contrasts with Varr’s weighted, vertical hem. At the smallest scale Varr’s hood hides his face. His high shoulder and bright crystal carry the identification. Test these again against final terrain and in motion before locking in gameplay detail.

## View

Open RogueHalla.html in a browser that permits local JavaScript, or serve the prebuilt site from the extracted source folder.

```sh
python3 -m http.server 3000 --bind 127.0.0.1 --directory site
```

Open http://127.0.0.1:3000 in a WebGL 2 browser. The site uses local assets. Select a portrait, drag to orbit and pinch or scroll to zoom. Move two fingers together to pan. The canvas also accepts arrow keys, plus, minus and Home. Full body, Portrait and Arena switch between orthographic cameras. Arena is a 50-degree study. Use the bar icon for the lineup and choose Grayscale or Silhouettes to compare values and shapes. Press the active filter again to restore color. The download arrow saves the selected GLB.

The Owl idle loop starts automatically unless the browser requests reduced motion. The viewer lets you hold Haunt or Lifesteal on for inspection. The exported GLBs include short object animation clips for these effects. These are display poses without full skeletal rigs, gameplay LODs or Unity event bindings. The character names in the viewer do not change the game repository.

## Edit

The geometry is specified in centimetres in heroes.py and eldra-original/model.py. The GLBs use metres, Y up and Z forward. They carry baked ambient occlusion and painted colors in COLOR_0. Enable vertex colors and double-sided rendering in the importing material. The browser shader in main.js adds light, edge highlights and pigment variation. Unity requires its own material setup to reproduce the lighting.

## Rebuild

Use Python 3.10 or newer with NumPy, Blender 4.3.2, Node.js and npm. Work in a copy since these scripts replace exports. Run `python3 build.py` to rebuild all five characters or `python3 build.py Torven Moss` to choose specific models. The Fire construction in eldra-original/model.py includes the final raised cape. The original Fire bake and framing scripts are archived alongside it. The common build uses the root bake.py and frame.py for all five.

For viewer edits, install dependencies and bundle the JavaScript.

```sh
npm ci
./node_modules/.bin/esbuild main.js --bundle --minify --outfile=site/main.js
```

The optional capture and test scripts use Playwright for Python and Chromium at /usr/bin/chromium. With the local server running, run the following in another terminal. Build all five Blender files first if you want to repack the models archive.

```sh
python3 capture.py
python3 board.py
python3 proof.py
python3 portrait.py
python3 compare.py
python3 verify.py
python3 verify_compare.py
python3 pack.py
python3 verify.py offline
python3 verify_compare.py offline
```

If you have the previous GLBs, run `python3 check_palette.py /path/to/previous/models` from the source folder. This compares every non-color buffer byte, mesh structure and animation, and checks the range and bounds of the final colors. To render a different baseline with the server running, use `RH_BASELINE=/path/to/previous/models python3 capture.py` and rerun `python3 compare.py`. The source archive already includes the matched baseline renders. To verify saved Blender colors against the current GLBs, run `blender -b --factory-startup --python-exit-code 1 --python check_blends.py`.

The viewer includes Three.js under the MIT license in site/THREE-LICENSE.txt.
