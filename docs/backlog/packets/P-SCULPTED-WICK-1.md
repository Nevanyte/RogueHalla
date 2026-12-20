# P-SCULPTED-WICK-1

## ID and outcome

P-SCULPTED-WICK-1 serves phase 3 items 16 and 16a under D10.
Make the small pools of gold and garnet light follow the actual
placed 3D lanterns and flames on the map, including rotated or
reflected fittings and Grand arena gates.

## Dependencies

codex/sculpted-shallows at 11962196e. Use the existing 3D presentation, light field and shadow quotas.

## Relevant legacy paths

Read the legacy prop, temple, gate and light selection as references.
Keep the original 2D rendering load path.

## New paths

Add one partial class for fixture positions on relief instances
and focused EditMode tests for sockets and release.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/View/ArenaView.{Build,Relief}.cs
- Scripts/View/Atmosphere/AccentLights.cs
- Scripts/View/Regions/Relief/Relief{Library,GlowSites}.cs
- Tests/Editor/SculptedWick{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

No changes to authored gate tiles, lock state, server data or vision.
No new lights outside the existing active budget or independent textures.

## Acceptance checks

- Reproduce selection of old lamps on the relief map. Require the two
  actual flames on a Grand gateway through a repeat refresh.
- Check projected positions, owner visibility, quality, shadow and lamp
  selectors. Compare placed positions to light sources on a real map.
- Review the viewport around all four gates, the church and the shore.

## Validation commands

- scripts/gate.sh --quick --base 11962196e on the packet branch
- scripts/gate.sh --quick --base 11962196e --oracle packet/P-SCULPTED-WICK-1
- scripts/gate.sh --base 11962196e --oracle packet/P-SCULPTED-WICK-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Lamp replacement can double illuminate a path or bind old slots. Unity graphics and client tier.

## Known traps

Do the replacement only on successful relief creation. The lamp site
has a three-dimensional lift but the legacy twin uses the pitched height.
