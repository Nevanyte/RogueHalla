# Church and temple pieces

These scripts model the inside of the Sentenced church and its counterparts in the Holy hall, and put them into
`client-unity/UnityProject/Assets/Resources/Relief/Relief.bytes`. The story behind each piece is `docs/LORE.md`, section 6.

```
python3 tools/art/relief/build.py            # build, check, write
python3 tools/art/relief/build.py --check    # build, check, compare with the file in the tree
```

Needs Python 3 with numpy and scipy. The result is the same every time.

The starting library is always read from git (`BASE` in `build.py`), because the walls, the healing light, the nave and
the piers are cut from the shipped pieces. Pieces that are not named below keep their bytes. If another branch changes the
library first, move `BASE` to that commit and build again.

| File | Makes |
|---|---|
| `signs.py` | The twelve signs as strokes, once. A church sign is the temple's sign turned half round, cut in violet; a temple sign is a gold ridge. |
| `church.py` | `Gallows/` Nave (paving), Dial, LongShadow, DoorSigns, Accounts (seven piers), InteriorTree (the white tree and the ember), LastRecord. |
| `walls.py` | `Gallows/` Vestry (the church walls up to knee height) and SideFront, SideRear, SideEast, SideWest above that, with niches and vault ribs. WidowsWalk without the two crowns that grew through the walls. |
| `temple.py` | `Sanctum/` NoonRing, ShortShadow, LastShadow, DoorSign, Light, Nave, and the eight nave piers with their marks. |
| `sculpt.py` | Shapes and colours shared by the above. |
| `library.py` | Reads and writes the library, one piece at a time. |
| `check.py` | Runs on every build, see below. |

What `check.py` proves on every build:

- Every piece that is not named above keeps its bytes.
- Nothing above .12 tile stands over a walkable tile. Above head height (1.8) a canopy may overhang by .1, the lintel of a
  door may cross its opening from 4 up, and the bare crown of the tree may pass over the floor from 2.7 up.
- From all four turns of the building, no tree or pier covers the plate under the church's largest sign.
- Every church sign is the temple's sign turned half round, read back from the packed meshes.

On a Mac, numpy may print "encountered in matmul" warnings here. They come from Apple's maths library; the results are exact.

Agreements with the game:

- A brush tag from .51 to .76 is steady light (`Stone.shader`): the paint shines by itself, more with the tag. Only the church uses it.
- The `Gallows/Side*` piece between the camera and the room fades with the roof (`RegionRelief.HidesRoom`). `LastRecord`
  goes with the rear wall.
- A name with `/Interior` in it casts no sun shadow (`ReliefShade.cs`). The white tree is Osric, who has none.
