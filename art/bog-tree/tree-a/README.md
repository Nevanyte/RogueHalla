# Bog tree, version A (the current one)

The giant tree of the Plague swamp as it stood on 2026-12-23. The owner chose it over a version with a face, then asked for
fresh designs to compare it with. It is a reference: this branch is not meant to be merged.

- `GreatTree-A.glb`: the model with vertex colours. Y up, 1 unit = 1 tile, front = +Z. Three meshes: `Warren_TreeWood` (65,493
  triangles), `Warren_TreeLeaf` (26,608; leaves and hanging moss), `Warren_TreeMarsh` (14,941; pools and drowned branches).
  TEXCOORD_0 is not a texture: it is (across, along) inside a brush dab; (0, 0) is a plain surface.
- `pictures/`: 1 whole tree, 2 front with a fighter, 3 trunk, 4 a fighter behind it, 5 all eight turns, 6 in the running game with the
  crown turned see-through.

How it is made, at the paths the game uses:

- `tools/art/relief/greattree.py` builds it (Python 3, numpy, scipy): `python3 tools/art/relief/greattree.py --check`
- `client-unity/UnityProject/Assets/Resources/Relief/GreatTree.bytes` is the game's file, `GreatTree.shader` cuts the ragged brush edges
  of the leaves. In a plain viewer each leaf is therefore a whole card, squarer than in the pictures.
- It fits `crates/rh-sim/src/mapgen/landmarks/signature/bog.txt`.

Liked: calm jade palette, soft leaves, brown trunk with small moss patches, bracket fungus, old broken crown.
Still wrong: trunk and roots almost black under the crown; the see-through crown shows overlapping ovals; the moss hangs too straight
and even; a hard vertical dark edge left of the trunk (picture 6).
