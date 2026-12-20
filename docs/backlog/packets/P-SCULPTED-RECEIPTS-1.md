# P-SCULPTED-RECEIPTS-1

## ID and outcome

P-SCULPTED-RECEIPTS-1 serves phase 3 items 16 and 16a under D10.
Mark a delivered Wish becoming ready, an open hand of cards, a confirmed
local selection and a confirmed skip with distinct brush accents. Clear
the old ability's motion as soon as its identity changes. Keep all inputs
and amounts live throughout.

## Dependencies

codex/sculpted-responses at c8bbb4b80. Use the existing Wish tile,
chest option marks and active receipt text. No new wire events.

## Relevant legacy paths

- packages/client/src/ui/chestPanel.ts and the existing Wish and HUD routes
- client-unity/RoguehallaNet/Net/Ui/AbilityFace.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud*.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/WishFxModel.cs

## New paths

Static hand-drawn marks in UiBrushAccents and dedicated presentation timing
in MatchHud.Receipts. Editor regression tests.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/MatchHud.cs, MatchHud.ActionBar.cs and MatchHud.Chest.cs
- Scripts/UI/MatchHud.Receipts.cs and UiBrushAccents.cs
- Scripts/Presentation/WishFxModel.cs
- Tests/Editor/SculptedReceiptsTests.cs and SculptedReceiptsFlowTests.cs
- Frozen Tests/Editor/SculptedReceiptsOracleTests.cs on the packet branch

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep the current wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the existing keyboard, touch, focus, hit bounds, countdown and next
chest actions. Use receipt and owner data from the current viewer. No effect
may grant a reward, estimate cooldown eligibility or delay a choice. Keep
the classic UI readable when the sculpted variant is disabled. The existing
HUD pulse owner remains the only scale writer on a tile or control.

## Acceptance checks

- The new ready, spend and receipt presence assertions must first fail on
  the unmodified parent. Keep the failing oracle intact.
- On a first delivery or changed ability, never imply a cast or new readiness.
  A spent final charge clears ready ink. Reduced motion uses still marks.
- Only the viewer's confirmed choice earns the seal. Treat a different owner,
  a missing viewer, no options, a skipped chest, closed windows and transitions
  between handles without leaving stale marks.
- Compare compact and larger native frames. Check actual labels, focus, routes,
  valid clicks, digit shortcuts and skip. Check the local WebGL release.

## Validation commands

- scripts/gate.sh --quick --base c8bbb4b80 on the packet branch
- scripts/gate.sh --quick --base c8bbb4b80 --oracle packet/P-SCULPTED-RECEIPTS-1
- scripts/gate.sh --base c8bbb4b80 --oracle packet/P-SCULPTED-RECEIPTS-1 with local PostgreSQL

## Risk and suggested model tier

Small decorations can crowd the name or the count. Keep the title, timer,
cost, key cap and state label readable. Check first pickup priority text. Unity graphics and client tier.

## Known traps

Do not infer the actual pick from input or the card's disabled style.
Keep existing catalogue identifiers, translations, fight visibility and
faction colours. Clear stale state on timeline and owner changes.
