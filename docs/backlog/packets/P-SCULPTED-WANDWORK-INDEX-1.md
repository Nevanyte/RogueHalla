# P-SCULPTED-WANDWORK-INDEX-1

## ID and outcome

P-SCULPTED-WANDWORK-INDEX-1 serves phase 3 items 16 and 16a under D10.
Extend P-SCULPTED-WANDWORK-1 by refreshing the wardrobe's five runtime
bank digests so the existing garment checks also cover the revised motion.

## Dependencies

P-SCULPTED-WANDWORK-1 on codex/sculpted-portents at af7abb242.
The local implementation at 99b03fb3f passed all five posed wrist checks
but failed SculptedWardrobeTests.TheDyeRegionsMatchTheExactFiveChampionBanks.
Keep both original test files frozen.

## Relevant legacy paths

- packages/client/src/render/PlayerView.ts
- client-unity/UnityProject/Assets/Scripts/Presentation/Wardrobe/WardrobeCatalog.cs
- client-unity/UnityProject/Assets/Tests/Editor/SculptedWardrobeTests.cs

## New paths

None. The content registry already identifies these five banks.

## Exclusive write scope

Only the five runtimeSha256 fields of
client-unity/UnityProject/Assets/Resources/Wardrobe/Fits.json.

## Contracts and references

D1, D2, D5, D6, D9, D10, R-AUTH and C-OBS. The registry binds local wardrobe
art to the model files. Network identity and simulation stay fixed.

## Behaviour to preserve

Preserve all mask bytes, sections, dyes, palette, weapon fittings and transforms.
Only update a digest after confirming that geometry and skinning are unchanged.

## Acceptance checks

- Reproduce the wardrobe failure on the revised models with the original registry.
- Compare all five original and revised banks, section offsets, counts, mask
  digests and mask lengths before writing. Require an unchanged pre-pose stream.
- Pass the existing wardrobe and wand checks together. Rebuild and check WebGL.

## Validation commands

- scripts/gate.sh --quick --base af7abb242 --oracle packet/P-SCULPTED-WANDWORK-INDEX-1
- scripts/gate.sh --base af7abb242 --oracle packet/P-SCULPTED-WANDWORK-INDEX-1 with PostgreSQL

## Risk and suggested model tier

Client asset identity. Unity client and graphics tier.

## Known traps

The wardrobe stores the digest of the whole CH01 file, including pose keys.
The mask content remains associated with the original vertex order.
