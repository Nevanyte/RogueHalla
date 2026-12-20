# P-SCULPTED-HATCH-1

## ID and outcome

P-SCULPTED-HATCH-1 serves phase 3 items 16 and 16a under D10.
Give the Rebirth Egg an articulated, painted shell that opens only when
the received row says Hatching. Expose a golden heart inside five rigid
pieces while keeping the click target and the existing focus ring.

## Dependencies

codex/sculpted-residue at b422fa814. Uses the delivered pickup key, public Hatching flag, field mesh book and
the existing pool of two surfaces for this presentation.

## Relevant legacy paths

packages/client for the prior collection and visibility conventions.
The authoritative egg and its delivery are in rh-sim item_view and
quests/board/special/egg.

## New paths

HatchInk.cs, the two scoped test classes and the changed egg record in RHF2.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Fieldwork/{FieldBook,FieldObjects,FieldObjects.Items,HatchInk}.cs
- Resources/Fieldwork/{Fieldbook.bytes,Enamel.shader}
- Tests/Editor/SculptedHatch{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

The same prop identity, floor position, focus ring, server state and UI
target. No resurrection or break event from a timer or an absent row.
Only the existing Hatching flag can cross the fog. Keep all non-egg
records and the shared field shader on their original path.

## Acceptance checks

- Show the missing hinge on the original visible egg, then rerun the
  same failing test. Check handle changes, pooling, initial hatching,
  retirement and a calm setting switched on and off.
- Compare the field records and sample all moving plates and the contour.
  Check the matched Blender and GLB export in their own coordinate frames.
- Compare planted, opening, holding, reset and absent samples on five
  maps in native Unity at two scales, plus still reduced motion.
- Run local browser routes in five regions against the Rust server.

## Validation commands

- scripts/gate.sh --quick --base b422fa814 on the packet branch
- scripts/gate.sh --quick --base b422fa814 --oracle packet/P-SCULPTED-HATCH-1
- scripts/gate.sh --base b422fa814 --oracle packet/P-SCULPTED-HATCH-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A pooled opening parameter can appear on the next mesh. Unity graphics and client tier.

## Known traps

An egg may already be hatching the first time it is visible. Its prior
position is unknown. Use a separate history key from chests. The animation
does not give the remaining time before resurrection.
