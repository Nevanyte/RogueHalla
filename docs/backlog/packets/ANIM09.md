# ANIM09 — Keep repeated commands steady

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, client animation readability on a small display.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 plus ANIM06 to ANIM08.
- **D-rules** D1 existing comparisons remain, D2 inapplicable, D5 and D6 untouched, D9 and D10 keep the cue cosmetic.

## 1. ID and outcome

ANIM09 gives sent commands immediate, legible feedback without repeated movement of counters or click areas. Keep the first response small and reserve separate readiness and acceptance cues for changes in delivered state.

## 2. Dependencies

P-UI-INPUT-CUES-1 and the current action row. Use the existing theme border, MatchHud input dispatch and one HudPulses scale writer. Preserve the 150 ms window and distinct reduced-motion setting.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts:25,108` keeps visible input separate from the range and attack outcome. The current UI was introduced in P-UI-INPUT-CUES-1. No legacy mechanic changes here.

## 4. New paths

Inside `client-unity/UnityProject/Assets`, MatchHud.PressEdge.cs and a new EditMode test with their Unity metadata.

## 5. Exclusive write scope

- Under Scripts/UI, MatchHud.Pulses.cs, MatchHud.PressEdge.cs and UiMotion.cs.
- This brief and new test on the packet branch. No changes to the pinned tests or to C# net, action readiness, input or authority.

## 6. Contracts and references

R-AUTH, R-VIS, C-INPUT, C-OBS, C-PARITY, ADR 0008 and 0024. Local sent feedback never indicates acceptance, effects or charges. No new sprites or shader paths.

## 7. Behaviour to preserve

AbilityMotionEditModeTests and UiMotionEditModeTests require an initial centred response, one scale writer, no stacked growth, exact restoration after a layout move, distinct ready and accepted cues and a static reduced setting. AbilityFeedbackEditModeTests and AimFeedbackEditModeTests preserve empty/unavailable actions, refusal text and aim. Keep those tests unchanged.

## 8. Acceptance checks

- First pulse scales up by at most 3 percent. Repeated input on the same tile refreshes a clear-centred edge, leaves quantity labels steady and never restarts the original transform clock.
- Click-through and layout remain intact. Repeated input reuses the same edge per control. Unbind, late layout and an unknown swap index are safe.
- Reduced motion gives a temporary steady edge without a scale pulse. Exercise normal and reduced input.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/SteadyHudOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'SteadyHudOracleTests;AbilityMotionEditModeTests;AbilityFeedbackEditModeTests;UiMotionEditModeTests;AimFeedbackEditModeTests' --output /tmp/rh-anim09.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base cfda8ae7adf8 --oracle packet/ANIM09`
- `scripts/gate.sh --base cfda8ae7adf8 --oracle packet/ANIM09` with isolated Postgres.

## 10. Risk and suggested model tier

Unity implementation with independent review. Keep the frame distinct from a changed readiness state. Confirm legibility at 640 × 400.

## 11. Known traps

A toggle without a supplied slot can light both slots. A copied border must neither consume pointer input nor displace a button. An unrelated later layout can replace a button's anchored position.
