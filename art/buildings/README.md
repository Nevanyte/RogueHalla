# Small buildings

Nine models for the five small buildings, made by scripts. No image generators, no downloaded models.

| Building | Region | Models | Built after |
|---|---|---|---|
| `guardhouse/` | Sentenced | `nave.glb`, `tower.glb` | the region's gothic church |
| `forge/` | Fire | `smithy.glb`, `furnace.glb` | stone smithies and charcoal furnaces of the 1600s |
| `burrow/` | Plague | `reed.glb`, `gallery.glb` | marsh houses with reed roofs; post-and-clay houses on wet ground |
| `watchtower/` | Frost | `keep.glb`, `logs.glb` | border tower houses; log towers of Siberian forts; turf walls |
| `shrine/` | Holy | `court.glb` | the region's great marble temple |

Gothic shapes belong to Sentenced only. Fire, Plague and Frost follow real buildings from before about 1750; only ways of
building were borrowed, no sacred forms, patterns or symbols.

## Each `.glb`

- Three meshes: `Walls` (up to 2.2 high), `Roof` (everything above, so it can fade) and `Floor`.
- 1 unit = 1 tile, Y up, origin in the middle of the floor plan, turned like the plan in the map generator.
- Colour is in the vertices (`COLOR_0`); three materials: `Grain`, `Wash`, `Brush`. Empties named `Lamp…` mark lights.
- About 6,000 to 12,600 triangles.

## Commands

Needs Python 3 with `numpy`, `scipy`, `numba` and `Pillow`.

```bash
python3 art/buildings/shrine/court.py      # build one model
python3 art/buildings/check.py             # do all walls stand on their floor plan, in all eight turns?
python3 art/buildings/sheets.py shrine     # draw the picture sheet (needs the branch origin/feature/world-3d for "Today")
```

## Files

- `kit/clay.py` reads the floor plan and holds the modelling tools; `kit/bits.py` floors, lanterns, snow; `kit/gothic.py`
  cut stone, roofs and ink strokes for everyone, plus the pointed shapes of Sentenced; `kit/plain.py` plain heavy forms.
- `kit/view.py`, `kit/sheet.py` draw the pictures from the game's camera angle.
- `basalt.py`, `swamp.py`, `frost.py`, `marble.py`: what the buildings of one region share.
