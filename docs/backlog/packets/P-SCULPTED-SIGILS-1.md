# P-SCULPTED-SIGILS-1

## ID and outcome

P-SCULPTED-SIGILS-1 serves phase 3 items 16 and 16a under D10.
Give the six secondary weapon stamps distinct broad cuts at twelve
pixels. Keep a full bow shaft, an open shield centre and a knuckle edge.
Use a quieter pigment wash along the existing overhead bars.

## Dependencies

codex/sculpted-hatch at a0ca6695d. Keep MatchInkArt weapon indexing, the overhead element positions and
the active health, barrier and name priority.

## Relevant legacy paths

packages/client for the earlier secondary equipment and health readouts.
No change to delivery, selection or weapon behaviour.

## New paths

The stamp cuts, the overhead bar brush and the two Sigils test classes.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/MatchInk/strokes.png
- Scripts/Presentation/ActorOverheadInk.cs
- Tests/Editor/SculptedSigils{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

The existing public equipment selection, fill widths, colours, occlusion,
padding and sort. Keep the remaining ten atlas cells byte-identical at
pixel level. No new sprite lookups or live allocations per actor frame.

## Acceptance checks

- Demonstrate the interrupted bow shaft on the existing atlas. Check the
  centre and padding on the new atlas together with all six selectors.
- Compare bar bounds and colours. Check all five heroes across six areas
  at two scales with alternating barrier segments and weapon identities.
- Match the before and after layouts and check the pixels away from
  the changed surfaces in a single posed frame.
- Run the Rust-backed local walks through five regions.

## Validation commands

- scripts/gate.sh --quick --base a0ca6695d on the packet branch
- scripts/gate.sh --quick --base a0ca6695d --oracle packet/P-SCULPTED-SIGILS-1
- scripts/gate.sh --base a0ca6695d --oracle packet/P-SCULPTED-SIGILS-1 with local PostgreSQL

## Risk and suggested model tier

Low. The weapon atlas is shared with other tactical stamps. Unity graphics and client tier.

## Known traps

Alpha holes at overlapping paths can erase the centre. A bright, thicker
bar can also erase the split between barrier and health. Keep the current
geometry and the underlying colour selection intact.
