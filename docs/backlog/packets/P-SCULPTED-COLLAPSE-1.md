# P-SCULPTED-COLLAPSE-1

## ID and outcome

P-SCULPTED-COLLAPSE-1 serves phase 3 items 16 and 16a under D10.
Preserve the shape of each elite as it falls into its existing regional
mark. Let the dragon fold its neck, the two armoured guards tumble and
the folded wings shield the Archon. Keep all ten falls in their current
presentation window.

## Dependencies

codex/sculpted-sigils at 45e1e802a. Build over the live creature reader and the prior shooting cues.
The three earlier ranged updates must be present before applying these
ten defeat-only key slices.

## Relevant legacy paths

packages/client for actor visibility and defeat presentation.
Use the current Rust death state. Keep the existing server clock, rank
and timing of the ten sculpted defeat seals.

## New paths

Ten RH01 Defeat key ranges and the two scoped test classes.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Resources/Sculpture/{AshDrake,Wyrmling,Executioner,Gaoler,RatOgre,PoxBehemoth,GlacialWarden,AvalancheTroll,BloodSaint,Archon}.bytes
- Tests/Editor/SculptedCollapse{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

The starting pose, public death flag, rig hierarchy, geometry, timing,
remaining animation channels, ink marks, ground origin, observed facing
and immediate last pose for reduced motion. No new outcome or world prop.

## Acceptance checks

- Show the rigid neck on the Ash Drake and the repaired movement with
  the same test. Check interpolation, final hold, rest and origin.
- Confirm isolation to the ten Defeat slices. Sample early contacts and
  projected bounds at eight headings. Check the three overlapping banks.
- Compare front and side frames in Unity plus the reduced-motion hold
  for all ten, including expiry and return to a clear ground plane.
- Check the five live regional approaches in WebGL.

## Validation commands

- scripts/gate.sh --quick --base 45e1e802a on the packet branch
- scripts/gate.sh --quick --base 45e1e802a --oracle packet/P-SCULPTED-COLLAPSE-1
- scripts/gate.sh --base 45e1e802a --oracle packet/P-SCULPTED-COLLAPSE-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A planted contact can slide with its parent or a changed
pose may appear only after the body disappears. Unity graphics and client tier.

## Known traps

Some previous banks already have revised preparation channels. Check
the exact source digests and retain their attack keys. The end pose can
also be shown to a viewer who arrives after the death.
