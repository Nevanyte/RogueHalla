# Scenery: fifty small pieces for the five regions

Ten pieces per region, made by scripts. Nothing here is used by the game yet.

| Region | Model | Pieces | Pictures |
|---|---|---|---|
| Frost | `models/frost.glb` | figures under snow, low rope with numbered stakes, stool with a coat, open hearth with bowls, bundles in a line, trodden line, bench with cleared seats, number board, house under snow, snow-block shelter | `sheets/frost-1.webp`, `-2`, `-3` |
| Holy | `models/holy.glb` | mats and sandals, water jars, cloths in the wind, straw sun, row of sandals, sundial, well, walking staffs, mosaic floor with a broom, marble gate | `sheets/holy-1.webp`, `-2`, `-3` |
| Plague | `models/plague.glb` | roof with a boat, bed under a root, steps with a lamp, house of posts and clay on old stone, bedside table, blankets, plank walk, front door in a broken wall, newer floor over an old one, chimney tops | `sheets/plague-1.webp`, `-2`, `-3` |
| Fire | `models/fire.glb` | handcart, meal, tally stone and bell, spades, slag heap, ramp, lanterns, bench and barrel, stone hut, forge with bellows | `sheets/fire-1.webp`, `-2`, `-3` |
| Sentenced | `models/sentenced.glb` | iron rail, wheat, headstones, coat on a stake, sheaves, cart tracks, tally sticks, plough, scale, empty barn | `sheets/sentenced-1.webp`, `-2`, `-3` |

The pictures are drawn by `sheets.py`, not by the game. The ground, the rocks and the fighter in them are stand-ins for scale. Rock is always one worn mass, never stacked blocks.

## How the buildings are made

Plain hand building from before the age of machines, a different kind in each region:

- Frost: dry stone, turf, driftwood, thick snow, small openings.
- Holy: pale marble, open to the sky, small coloured stones.
- Plague: old sunken stone; on it square posts, clay between them, wide roofs of reed or split boards.
- Fire: thick sloping walls of dark stone without mortar, plain square openings, timber props.
- Sentenced: pointed arches, buttresses and steep slate. Only here.

## Use in the game

- 1 unit = 1 tile, Y up, +Z is toward the camera. Each mesh is built round its own origin on the ground.
- In a file the ten nodes stand apart so that all can be seen at once. Take the mesh and leave the position of the node.
- Colour is in the vertices (`COLOR_0`, linear). There are no textures. Draw it unlit and from both sides.
  Light and contact shade are painted in for a sun from the north-west, so turn a piece by a few degrees at most.
- A node with `atWallsOnly` in its extras is taller than 0.62 and belongs at a wall, at a rock or in deep water. All other
  pieces are at most 0.62 high.
- `FrostTread`, `SentencedTracks` and the brushed ground under other pieces lie 0.01 to 0.03 above the floor.
- `PlagueRoof`, `PlagueGable`, `PlagueFloors` and `PlagueChimneys` stand in water. Their own origin is the water line.
- No collision mesh: the tile plan already decides where a fighter can stand.

## Build

Python 3.13 with `numpy scipy scikit-image numba pillow bpy` (Blender as a module).

```bash
python3 art/scenery/build.py
```

```bash
python3 art/scenery/sheets.py
```

- `build.py` writes the models in a few seconds, reads them back and checks each piece: 100 to 1,500 triangles, height,
  normals, names. `--check` only reads. It ends with an error if something is wrong.
- `sheets.py` draws all fifteen pictures. Give it names to draw some of them, for example `frost-1 holy-2`.
- One script per region holds its pieces. `kit/shape.py` has the shapes and brush strokes, `kit/built.py` walls, roofs and clay, `kit/colours.py` the colours,
  `kit/wild.py` trees, birds and shoes, `kit/view.py` the picture maker and `kit/glb.py` the file format.
