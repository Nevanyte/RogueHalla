# Bog tree: designs for the Plague swamp

Three candidates for the giant tree in the middle of the Plague swamp, plus two sketches that were tried and set aside.
**Final choice: `court/open/open.glb`** (Court 5, Open crown), also as `court/open/open.fbx`. The rest is kept for reference.
Nothing here is used by the game yet. `three.webp` shows the three side by side from the game camera.

| Tree | Idea | Borrowed from | Triangles |
|---|---|---|---|
| `split/` The Split King | A trunk torn open to the sky: two leaning halves, a dead heart and a hollow in the middle | bald cypress, water tupelo | 44,709 |
| `lean/` The Leaning Giant | A giant that fell halfway and caught itself on its roots and props; leaves trail like a willow | crack willow, leaning cypress | 46,834 |
| `banyan/` The Banyan Court | Thick limbs that walk away from a trunk of fused columns, each on its own pillar root | banyan, strangler fig | 56,519 |
| `ideas/cypress/`, `ideas/mangrove/` | Sketches four and five; `ideas/five-ideas.webp` shows all five | bald cypress, red mangrove | about 38,000 |

## The Banyan Court, again

The Banyan Court was chosen; `court/` holds four leaning variations of it, grown by `court/grow.py`. `court/court.webp` shows
them beside the original. The open crown was chosen as the final tree and has the full set of pictures.

| Tree | Lean | What differs | Triangles |
|---|---|---|---|
| `court/open/` Open crown | left, 21 degrees | leaf pads with sky between them, long moss, limbs in full view | 56,142 |
| `court/gentle/` Gentle lean | left and back, 19 degrees | the original with a settled trunk | 55,925 |
| `court/deep/` Deep lean | right, 25 degrees | half fallen, struts under the lean, a root pulled tight behind it | 53,492 |
| `court/twisted/` Twisted | right, 18 degrees | columns wound round the trunk like a wrung rope | 57,195 |

Their roots wander on purpose: `stray()` in `grow.py` bends, swells and shifts every root and limb in uneven steps, limbs
split and join again, and each pillar is several roots wound round each other.

Each folder holds the script, the `.glb` and its pictures: game camera, trunk and roots, see-through crown, eight turns.

## Use in the game

- 1 unit = 1 tile, Y up, the origin is the middle of the 29 x 29 plan, +Z is the front (the bottom edge of `bog.txt`).
- `Wood` and `Leaves` are separate meshes. Hanging moss belongs to `Leaves`, bracket fungus and hanging roots to `Wood`.
- Colour is painted into the vertices (`COLOR_0`, linear) and multiplied by a texture. Draw both materials unlit.
  `Bark` is opaque. `Brush` is cut out at alpha 0.5 and drawn from both sides. Two 512 px textures per tree.
- For the see-through crown draw `Leaves` in two passes: depth only first, then colour at 20 to 30% where the depth is
  equal. Only the nearest leaf is seen, so the crown becomes one soft veil. The pictures are drawn that way.
- Wood does not fade. Limbs and props can still cover a fighter, most of all on the banyan and its variations: a fighter is
  behind wood on about a quarter of the floor tiles (`check.py` prints the share).
- No collision mesh: the tile plan already decides where a fighter can stand.

### The FBX

`court/open/open.fbx` is the same tree for tools that do not read glTF, Unity without an extra package among them. Keep
`open-bark.png` and `open-brush.png` in the same folder: the file points to them and holds no pictures itself.

- One root, `BogTree_CourtOpen`, with `Wood` (materials `Bark`, `Brush`) and `Leaves` (`Brush`) below it.
- One unit is a metre in the file, so Unity should bring it in at scale 1.
- The vertex colours are linear, as in the `.glb`. The materials in the file are only names with a texture: the unlit
  look, the cut-out at 0.5, both sides and the see-through crown need the game's own shader.
- Unity flips X when it reads an FBX, so that the tree looks the same and is not mirrored. The front stays +Z. If the
  camera looks along +Z, turn the tree half round.
- Checked by reading it back with two importers in Blender. Not tried in Unity yet.

## Build

Python 3.13 with `numpy scipy scikit-image numba pillow bpy` (Blender as a module, used to thin the meshes).

```bash
python3 art/bog-tree/split/split.py
```

```bash
python3 art/bog-tree/check.py
```

```bash
python3 art/bog-tree/pictures.py
```

```bash
python3 art/bog-tree/to_fbx.py
```

- A tree script writes the `.glb` next to itself in about ten seconds. With the same package versions two builds are
  identical, byte for byte. Built with bpy 5.3.1, numpy 2.5.5, scipy 1.18.1, scikit-image 0.26.0, numba 0.68.1.
- `check.py` reads the finished files and tests them against the tile plan: wood below head height only on `T` and `r`
  tiles, wood on every one of those tiles, leaves above 6 tiles, moss, triangles, and how much trunk each turn shows.
- `pictures.py` draws all pictures from the finished files with its own small renderer. Ground and fighter are stand-ins.
- `to_fbx.py` writes the `.fbx` and its two textures from the finished `.glb`, reads the file back and compares every corner.
- `kit/wood.py` grows and meshes wood, `kit/paint.py` paints it and makes leaves and moss, `kit/look.py` is the renderer.

Everything is drawn by these scripts: no downloaded models or textures, no image generators.
