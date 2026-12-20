# P-SCULPTED-SHALLOWS-1

## ID and outcome

P-SCULPTED-SHALLOWS-1 serves phase 3 items 16 and 16a under D10.
Keep a readable water contact on the two most restrictive visual
profiles. Stamp a shallow toe and broken rim at each travel contact
with a short fade. Let bog water hold the mark a little longer.

## Dependencies

codex/sculpted-basin at 694b8195e. Keep the High pressure response, Medium ripples, dry surface strokes
and Low draw budget. Use the shipped visible pose as input.

## Relevant legacy paths

Legacy track and quality decisions. Only rendering changes.

## New paths

Use the existing surface track mesh, pool, fade clock and owner filters.
No extra texture or shader pass.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/SurfaceFx/SurfaceFx.cs
- Scripts/Presentation/SurfaceFx/SurfaceStrokeBatch.Still.cs
- Tests/Editor/SculptedShallows{OracleTests,Tests}.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

No simulation or account changes. No audio, particles or new ripples
when disabled. Respect classic, death, reveal, surface and track controls.

## Acceptance checks

- Reproduce no contact on Low and reduced motion on the old walk.
- Check a still print on bog and water, expiry, quota, URL controls
  and changes of quality at runtime.
- Compare the same six timed walks in Unity. Confirm no new rings on
  calm settings, no trace after recovery and High as a control.

## Validation commands

- scripts/gate.sh --quick --base 694b8195e on the packet branch
- scripts/gate.sh --quick --base 694b8195e --oracle packet/P-SCULPTED-SHALLOWS-1
- scripts/gate.sh --base 694b8195e --oracle packet/P-SCULPTED-SHALLOWS-1 with local PostgreSQL

## Risk and suggested model tier

Low. Quiet surface settings could lose a contact or leak a ring. Unity graphics and client tier.

## Known traps

Use the dry track budget for a non-expanding mark only when rings are
disabled. Disabling all tracks must still remove the marks.
