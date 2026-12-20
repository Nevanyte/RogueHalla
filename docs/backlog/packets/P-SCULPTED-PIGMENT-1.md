# P-SCULPTED-PIGMENT-1

## ID and outcome

P-SCULPTED-PIGMENT-1 serves phase 3 items 16 and 16a under D10.
Replace the old floating glow planes on the relief board with a thin, drifting border of regional colour. Keep the centre of the arena clear.

## Dependencies

codex/sculpted-preferences at a023da51d. Use the existing light table, unlit material, quality settings and main game camera. Preserve the original fallback display on unsupported hardware.

## Relevant legacy paths

The client presentation settings, regional haze palette and the read-only legacy atmospheric cues. No mechanics or new events.

## New paths

A small reusable mesh, camera logic and editor tests.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/View/ArenaView.cs, ArenaView.Camera.cs, ArenaView.AtmosphericInk.cs and Atmosphere/PaintedAir.cs
- Tests/Editor/SculptedPigmentOracleTests.cs (frozen) and SculptedPigmentTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Respect visibility, quality, off-screen cameras, practice sessions, the map peek, and the reduced motion preference. Keep existing region lighting, sounds and weather. No map discovery, rules, camera translation or input changes.

## Acceptance checks

Require the absence of old planes after the 3D arena starts. Check the centre, upload colours, bounds, stationary phase, camera selection, and release. Inspect five heroes on real regional terrain in Unity, then run the local browser and Rust trials.

## Validation commands

- scripts/gate.sh --quick --base a023da51d on the packet branch
- scripts/gate.sh --quick --base a023da51d --oracle packet/P-SCULPTED-PIGMENT-1
- scripts/gate.sh --base a023da51d --oracle packet/P-SCULPTED-PIGMENT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A leaked renderer can tint the wrong camera or blur a character. Unity graphics and client tier.

## Known traps

Captures must account for the capture camera filter. Include a separate test of the normal screen render callbacks. Use the linear upload path for painted colours.
