# P-WORLD-FAITH-1

## ID and outcome

P-WORLD-FAITH-1 serves phase 3 item 16 under D10 (owner direction 2026-12-22: redesign the inside of the church in the
Sentenced region as a gothic, runic place, and make its faith and the desert temple's read as rivals, a yin and a yang).
The owner approved the story in [docs/LORE.md](../../LORE.md) the same day. Section 6 of that file is the piece list.

A player who walks into the church sees a place with a purpose: a sunken dial of violet signs under the camp, a long black
shadow running to the door, chained stone ledgers on the piers, and one white tree with a gold ember. A player who knows the
temple recognises the same signs there, upside down and in gold.

## Dependencies

P-WORLD-LIGHT-1 (the sun, the scenery shadow and the picture tool).

## Relevant legacy paths

None. Presentation only; the floor plans stay those of `signature/church.txt` and `signature/hall.txt`.

## Exclusive write scope

- docs/LORE.md, this brief
- tools/art/relief/ (new: the scripts that make the pieces and put them into the library)
- Within client-unity/UnityProject/Assets: Resources/Relief/{Relief.bytes,Stone.shader,SculptedLight.hlsl},
  Scripts/View/Regions/Relief/{RegionRelief,ReliefShade,ReliefGlowSites,ReliefAmbience.Specs}.cs,
  Scripts/View/Atmosphere/AccentLights.cs, Editor/Look/WorldShots.cs, Tests/Editor/WorldFaithTests.cs and the existing
  church, hall and landmark tests that pin the old pieces
- client-unity/THIRD_PARTY_ASSETS.md (a line for the origin of the pieces)

## Contracts and references

R-AUTH, D9, D10, C-OBS. docs/VISUAL_DIRECTION.md, docs/art/STORM_INK_LIGHT_AND_MOTION.md, docs/unity/DIALS.md.

## Behaviour to preserve

- Collision, doors, camps and the healing light stay exactly as the server has them. Nothing taller than a kerb stands on a
  tile a fighter can stand on, and nothing on a wall or pier reaches more than .1 tile over such a tile below head height.
- Both doorways stay open to the eye. The camp's ground stays readable: floor lines are dimmer than any fighter, health bar
  or spell marker.
- The healing light in the temple keeps its rim and its brightness.
- The roof and the tower still fade when someone is inside or behind them.
- Reduced Motion: glow may be steady, never pulse. Low quality still shows every sign.

## Acceptance checks

- The church group holds the dial, the long shadow, the white tree, the ledgers and the door signs; the temple group holds
  the noon ring, the short shadow, the last shadow and the pier marks.
- No vertex of a new piece above .12 tile stands over a floor tile of the plan (checked against the pattern files).
- Every sign in the church is the temple's sign turned half round.
- The library still loads within its size limit, and every other piece is byte for byte the same.
- Every changed shader compiles for the web within its sampler limit.
- Pictures of the church and temple before and after, from eight turns.

## Validation commands

- scripts/gate.sh --quick --base agent/claude/WORLD-1 --oracle packet/P-WORLD-FAITH-1

## Risk and suggested model tier

Readability of a camp fight on a decorated floor. Models by a modelling agent (Opus), integration by the coordinator,
reviewer-opus.
