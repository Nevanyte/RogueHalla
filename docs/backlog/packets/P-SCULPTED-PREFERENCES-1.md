# P-SCULPTED-PREFERENCES-1

## ID and outcome

P-SCULPTED-PREFERENCES-1 serves phase 3 items 16 and 16a under D10.
Carry the brush and seal treatment into settings. Make map sizes and sliders usable at small widths, distinguish a switch by shape, and give the selected keyboard control a clear edge.

## Dependencies

codex/sculpted-tailor at 0994cc32c. Keep the existing modern settings panel, user preferences, replay and match footer. Use the common theme and original interface marks.

## Relevant legacy paths

The current modern settings controller, classic display choices and corresponding read-only legacy options. This changes local art and layout only.

## New paths

Passive brush marks, handle geometry, fitting helpers and two editor test files.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/ModernSettingsView.cs and SettingsInk.cs
- Tests/Editor/SculptedPreferencesOracleTests.cs (frozen) and SculptedPreferencesTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Maintain all commands, available actions, input bounds of each control at its layout position, preference keys and values, visibility, existing scrolling and confirmation. Keep the comparison path unpainted.

## Acceptance checks

Require section marks and verify keyboard focus, both switch states, fitted label sizes, stacking and restoration. Compare 0.85× to 1.5× text, home and in-match, compact and tall displays. Check the interactive browser settings in a temporary local session and compare the original path.

## Validation commands

- scripts/gate.sh --quick --base 0994cc32c on the packet branch
- scripts/gate.sh --quick --base 0994cc32c --oracle packet/P-SCULPTED-PREFERENCES-1
- scripts/gate.sh --base 0994cc32c --oracle packet/P-SCULPTED-PREFERENCES-1 with local PostgreSQL

## Risk and suggested model tier

Medium. A stale or mis-sized row can hide an option. A halo must stay outside the controlled graphic without blocking input. Unity graphics and client tier.

## Known traps

The footer stays outside the scroller. The current choice still uses the real settings controller. No new state or extra application of a toggle during view refresh.
