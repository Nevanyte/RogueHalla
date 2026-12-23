# P-LORE-REDESIGN-1: five small figure and ground redesigns

- **Serves:** not in the plan: owner direction 2026-12-23 (colour theme chat: "Please launch sub agents to do these redesigns")
- **Implementer tier:** implementer-sonnet, one agent per part
- **Reviewer:** reviewer
- **Integration base:** `origin/feature/world-3d` @ 100993e41 (the 3D models exist only there)
- **D-rules touched:** D10 presentation only. No gameplay, wire or Rust change.

## 1. ID and outcome
Looks only: figures separate better from their ground and carry one clear detail each.

- **A varr:** the sash becomes a thick twisted rope: rope gold `B18B4C` with twisted strands, four bigger dark tally
  marks across the chest part (they exist today but are tiny), and a frayed, split end on the hanging tail.
  Added by the owner the same day: violet leaves the body. Cloth `24282F`, highlights turquoise `0E9C9A` to `7DEAE2`,
  trim old gold. Shape, face shading and the dark hooded look stay.
- **B holy:** Acolyte, Penitent, SeraphShard, Zealot and Archon: ivory above, wine red `8A2B34` linings and hems below, one
  gold and teal `279FA4` accent each, warm grey in place of lilac. BloodSaint: only its half ring turns gold and teal.
- **C stone:** IceGolem: a large dark relief in the torso ice. MagmaBrute: an old pickaxe stuck in the shoulder rock.
  Both must read from the game camera.
- **D moss:** a woven pack on the back, as its own piece on the chest joint: rope straps and rim, four bottles, mushrooms on moss,
  a rolled map, a small lantern and a bedroll. The hero's own bank and dye mask stay the original. No rope at the neck.
- **E light:** the healing ground light in `RegionGround.shader` (terrain kind 7) gets a dark gold ring `C98A12` along
  its edge, so it stays visible on white marble. Pale gold inside, calm, never orange like lava.

## 2. Dependencies
None.

## 3. Relevant legacy paths
None: the legacy game has no 3D figures.

## 4. New paths
- `client-unity/UnityProject/Tools/lore/<part>.py`: the script that makes the edit from the base bank, so it can be rerun.
- `docs/art/lore-redesign/<part>-before-after.png` (one picture for each part, below 1 MB).

## 5. Exclusive write scope
Under `client-unity/UnityProject/Assets/Resources/`:
- A: `Sculpture/Varr.bytes`, `Wardrobe/Masks/Varr.bytes`, Varr's two digests in `Wardrobe/Fits.json`
- B: `Sculpture/{Acolyte,Penitent,SeraphShard,Zealot,Archon}.bytes`, and BloodSaint's half ring only (owner, 2026-12-23)
- C: `Sculpture/{IceGolem,MagmaBrute}.bytes`
- D: new `Sculpture/Details/MossPack.bytes` with its meta file, and two lines in
  `Scripts/Presentation/Sculpture/SculptedActor.cs` that attach it
- E: `Regions/RegionGround.shader` (classic ground) and, added by the coordinator, the healing light block
  (`if(wB.r>.001)`) of `Relief/Landscape.shader`, which draws the default 3D ground. Its teal middle stays unless the owner decides otherwise.

## 6. Contracts and references
R-AUTH, C-OBS, D9, D10. `FieldRig.cs` and `ChampionRig.cs` define the formats.

## 7. Behaviour to preserve
Skeletons, clips, sockets, weapon parts, glow bytes (attack warnings read them), figure size, hero vertex counts,
all other terrain. The existing Unity tests stay as they are.

## 8. Acceptance checks
- `python3 client-unity/UnityProject/Tools/lore_redesign_check.py <part>` passes.
- The before and after picture shows the change at large size and at game size, and nobody would call it a glitch.

## Oracle files (read-only for implementers)
- `client-unity/UnityProject/Tools/lore_redesign_check.py`
- `client-unity/UnityProject/Tools/sculpt_bank.py`

## 9. Validation commands
- The check above; `python3 client-unity/UnityProject/Tools/sculpt_bank.py render NAME OUT.png [--base REV]`
- Not possible on a machine without Unity: EditMode tests, shader compile, a look in the running game.

## 10. Risk and suggested model tier
Medium. Passing numbers can still look bad: the pictures decide.

## 11. Known traps
- Hero body vertices must not be added or removed: `ChampionRig` drops the dye mask when counts differ, and
  `SculptedWardrobeTests` pins the digests and total. Shape the rope by moving and painting existing vertices.
- Colour is per vertex, so a mark can only be as sharp as the mesh is dense there. Choose vertices by hand-checked regions.
- RH01 vertices live in bone space; use `joints()` to go to world space and back (some joints are scaled).
- Vertices at one spot are often split per face. Move all copies together or the surface tears.
- `PreparationPigment.cs` tints some parts by node name during attacks. Do not hide those parts.
