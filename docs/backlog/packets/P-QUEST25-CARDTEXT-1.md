# P-QUEST25-CARDTEXT-1 — Show earned augment names in the bonus panel

## 1. ID and outcome

P-QUEST25-CARDTEXT-1 serves phase 3 items 16 and 16a and the approved
augment rework. After a Marksman's Tally chest, the meter was visible while
the player's open panel said Cards: none. Present the earned names that the
owner can see and label the limits of the list.

## 2. Dependencies

P-QUEST25-BONUSES-1 at 1609e5910, following P-AUG-UI-2 and its readout strip.

## 3. Relevant legacy paths

- packages/client/src/ui/hud.ts:110–111,137,247 places the cards panel.
- packages/client/src/ui/cardsRow.ts:63 shows the compact list.
- crates/rh-sim/src/cards/native/readout.rs emits held native rows in card order.
- docs/backlog/AUGMENT_ELITE_REWORK.md and P-AUG-UI-2 govern the newer pool.

## 4. New paths

One Unity EditMode test file and its metadata. Reuse the existing client
catalog and the viewer's own delivered readout rows.

## 5. Exclusive write scope

- docs/backlog/packets/P-QUEST25-CARDTEXT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/QuestCardTextOracleTests.cs and its .meta
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Legacy.cs

## 6. Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, ADR 0008 and D1, D2, D5, D6, D9.
Unity formats only the visible state. No protocol changes.

## 7. Behaviour to preserve

Preserve the stack catalog, normal enemy totals, 80-card build drawer,
independent meter strip, effects, clicks and all gameplay. Never infer
ownership from a taken option, an arbitrary map marker or local input.

## 8. Acceptance checks

- Count a card with several owner meters once. Include zero-valued meters.
- When only readouts change, update the panel and the hover text. Clear stale
  names on replacement or removal. Retain regular stack and mob counts.
- The empty message states what the panel tracks. Some passive augments do
  not supply meters. Never claim the player has no cards on that basis.
- Check the muted Web build with all 33 available cards and repeated claims.

## 9. Validation commands

Run QuestCardTextOracleTests in Unity EditMode.
Run scripts/gate.sh --quick --base 1609e5910 on the test branch, then
scripts/gate.sh --base 1609e5910 --oracle packet/P-QUEST25-CARDTEXT-1
on the implementation.

## 10. Risk and suggested model tier

Low, Unity presentation only. Use the current development model.

## 11. Known traps

Several rows can refer to the same card. Changes in meter values alone
should not rebuild the card names. Overflow and Marked Man have no owner
meter. The chest record and the rules determine their effects.
