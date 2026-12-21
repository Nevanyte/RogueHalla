# ANIM08 — Let the spell shapes unfold

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, visual spell and quest animation.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 plus ANIM06 and ANIM07.
- **D-rules** D1 protects existing comparisons, D2 is inapplicable. D5 and D6 are unchanged. D9 and D10 keep timing local to the mesh, with the server's observation governing every visible cue.

## 1. ID and outcome

ANIM08 plays the authored reveal for a newly seen standing mark, lets a timed mechanism wind down, and connects the tornado poses at the public landing cue. Keep active barrier rails readable. Never project a missing shot, hit, cast, arrival or removal.

## 2. Dependencies

The RH01/CH01 presentation stack, the existing 701-row Forms page and the public AreaView. Field projection in crates/rh-policy/src/delivery/collections/field_projection.rs lines 34–75 sends an expiration for a turret and ward, a landing time for tornado and no timing for seed. None of these carries an observed start. A Warden's Cage wall has both times.

## 3. Relevant legacy paths

- `packages/client/src/render/PlayerView.ts:25,108` keeps marks cosmetic. The new quest spell rows have no legacy body to port.

## 4. New paths

Within `client-unity/UnityProject/Assets` the new spell timing partial and EditMode test below, including metadata.

## 5. Exclusive write scope

- Under Scripts/Presentation/Fieldwork, FieldObjects.Spells.cs, FieldObjects.Magic.cs, FieldObjects.cs and the new FieldObjects.SpellTiming.cs.
- Packet branch owns this brief and the tests below. All old tests and all resources stay fixed.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-TICK, C-PARITY, C-INPUT, ADR 0008 and 0024. No ability clocks, sound, client prediction, sight changes, gameplay changes, protocol or shader changes.

## 7. Behaviour to preserve

SculptedAdornmentTests pins public positions, Falcon-only aiming, renderer counts, the shared pose sheet, hatch motion and the resting row in reduced motion. SculptedFieldStateTests pins fallback treatment, anonymity and retirement. The visual age of a mark starts when displayed, independently of any cast. Never keep a mesh on screen for a missing row.

## 8. Acceptance checks

- Turret, ward and seed move once into their existing loops. Only the timed marks can wind down. Two marks with the same expiration remain independent through draw order changes. Clear missing, reduced and changed-room state.
- On the received landing of a tornado, the final flight pose and first held pose coincide. In-flight projectiles keep their original flight and aim.
- Cage rails visibly rise and relax at the public edges. Do not reach a flattened key while the wall is delivered. Keep opacity, tile, footprint, reduced poses and the shader fallback.
- Run the extra EditMode pass on a graphics device. Inspect slow transitions and a Web player.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/SpellTimingOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'SpellTimingOracleTests;SculptedAdornmentTests;SculptedFieldStateTests' --output /tmp/rh-anim08.xml -- -buildTarget WebGL -noaudio` (Metal).
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM08`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM08` with isolated Postgres.

## 10. Risk and suggested model tier

Unity implementation with independent review. The main risk is suggesting an event that was never observed. Test absence, frame reordering and late arrivals.

## 11. Known traps

The shader samples the row centre, with interpolation in one track only. Adjacent tracks have unrelated transforms. A shared endpoint connects the final flight row and first held row of a tornado. The early opening and final closing keys of a rail are too flat to show a solid wall.
