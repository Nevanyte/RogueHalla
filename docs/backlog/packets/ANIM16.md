# ANIM16 — Show the fall before the result

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, animation and feedback at small sizes.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 with ANIM06 through ANIM15.
- **D-rules** D1 retains the existing parity fixtures. D2 inapplicable. D5, D6, D9 and D10 unchanged.

## 1. ID and outcome

At 640 × 400 the death notice covers the champion's fall. On both Rebirth Egg routes it also crosses the hatching shell. Restore the legacy half-second fade when the HUD sees a player go down. On a short viewport, use a stable free space below the fight. Leave visibility, readability, the results deadline and the server's status unchanged.

## 2. Dependencies

P-UI-PLATES-OPAQUE-1, P-UNITY-HUD-TEXTSCALE-1, the existing authoritative life and result displays, compact feedback in ANIM15 and the existing UI clock.

## 3. Relevant legacy paths

`packages/client/src/style.css:371–390` places the red line at the centre and fades it in over 500 ms with CSS ease-out. `packages/client/src/ui/hud.ts:164–176` hides it during practice and at results. `docs/rework/LEGACY_LAYOUT.md` section 9 records the old placement. Keep the full-height position. Record the compact presentation proposal in the deviation ledger.

## 4. New paths

`FallReadabilityOracleTests.cs` and metadata under the Unity editor tests. One optional `MatchHud.Fall.cs` partial and metadata under the UI directory.

## 5. Exclusive write scope

The packet owns this brief and the test and metadata. The implementation owns the new UI partial, `MatchHud.Legacy.cs`, `MatchHud.cs` and `MatchHud.Receipts.cs` within `client-unity/UnityProject/Assets/Scripts/UI`, plus one proposed presentation row in `docs/DEVIATIONS.md`. No other file or test changes.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-INPUT, C-PARITY, ADRs 0008 and 0024. Do not infer an egg's owner or predict a return. No changes to actors, camera, player coordinates, controls, clocks of the simulation, server, library, wire, map scale or rewards.

## 7. Behaviour to preserve

Use the existing label, marks and contrasting plate. Keep world and results visibility rules. Never take input. Quiet mode and a first observation that is already dead must be readable immediately. Discard a fade on recovery, rebind or a new timeline. Never move the plate to follow a passing message.

## 8. Acceptance tests

- Freeze a failing test on the complete HUD, including a delivered death and return. Exercise quiet and animated modes, repeated status reports, a quiet socket, reconnect, text and minimap choices, competing feedback and resize.
- Preserve horizontal and vertical centring on full-height stages. On the measured short stages keep clear of the middle combat rectangle, minimap, journal button and fading feedback. Do not move a control. Keep the settled background and allow a centred fallback for unsupported dimensions.
- Verify both real public hatch recordings on the new Web player. Compare the game canvas at 640 × 400 on Low, include browser checks for each launcher mode and repeat the compatibility routes.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/FallReadabilityOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'FallReadabilityOracleTests;HudLegacyLayoutEditModeTests;SculptedGuidanceTests;CompactFeedbackOracleTests;HudTextScaleEditModeTests' --output /tmp/rh-anim16.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base agent/codex/ANIM15 --oracle packet/ANIM16`
- `scripts/gate.sh --base agent/codex/ANIM15 --oracle packet/ANIM16` with isolated PostgreSQL.

## 10. Risk and suggested model tier

Presentation only. A map at 200% can occupy most of the lower right. Unscaled time must progress without another incoming message. Preserve minimum readable text and verify real map bounds.

## 11. Known traps

The results card can arrive after the final snapshot. Practice, spectating and death have distinct presentations. The death notice can precede recovery with no results card. A previously dead observation at rejoin cannot establish the start of a new fall.
