# Scenery: forty small pieces for the five regions

Eight pieces per region, made by scripts. Nothing here is used by the game yet.

| Region | Model | Pieces | Pictures |
|---|---|---|---|
| Frost | `models/frost.glb` | figures under snow, low rope with numbered stakes, stool with a coat, stove with bowls, bundles in a line, trodden line, bench with cleared seats, number board | `sheets/frost-1.webp`, `sheets/frost-2.webp` |
| Holy | `models/holy.glb` | mats and sandals, water jars, cloths in the wind, straw sun, row of sandals, noon line, well, walking staffs | `sheets/holy-1.webp`, `sheets/holy-2.webp` |
| Plague | `models/plague.glb` | roof with a boat, bed under a root, steps with a lamp, gable, bedside table, blankets, plank walk, front door | `sheets/plague-1.webp`, `sheets/plague-2.webp` |
| Fire | `models/fire.glb` | handcart, meal, tally stone and bell, shovels, slag heap, ramp, lamps, bench and barrel | `sheets/fire-1.webp`, `sheets/fire-2.webp` |
| Sentenced | `models/sentenced.glb` | iron rail, wheat, headstones, coat on a stake, sheaves, cart tracks, tally sticks, plough | `sheets/sentenced-1.webp`, `sheets/sentenced-2.webp` |

The pictures are drawn by `sheets.py`, not by the game. The ground, the rocks and the fighter in them are stand-ins for scale.

## Use in the game

- 1 unit = 1 tile, Y up, +Z is toward the camera. Each mesh is built round its own origin on the ground.
- In a file the eight nodes stand apart so that all can be seen at once. Take the mesh and leave the position of the node.
- Colour is in the vertices (`COLOR_0`, linear). There are no textures. Draw it unlit and from both sides.
  Light and contact shade are painted in for a sun from the north-west, so turn a piece by a few degrees at most.
- A node with `atWallsOnly` in its extras is taller than 0.62 and belongs at a wall, at a rock or in deep water. All other
  pieces are at most 0.62 high.
- `FrostTread`, `SentencedTracks` and the brushed ground under other pieces lie 0.01 to 0.03 above the floor.
- `PlagueRoof` and `PlagueGable` stand in water. Their own origin is the water line.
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
- `sheets.py` draws all ten pictures. Give it names to draw some of them, for example `frost-1 holy-2`.
- One script per region holds its pieces. `kit/shape.py` has the shapes and brush strokes, `kit/colours.py` the colours,
  `kit/wild.py` trees, birds and shoes, `kit/view.py` the picture maker and `kit/glb.py` the file format.
