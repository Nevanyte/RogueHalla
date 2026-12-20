# P-SCULPTED-LEDGER-1

## ID and outcome

P-SCULPTED-LEDGER-1 serves phase 3 items 16 and 16a, D10.
Paint the field ledger and trading dialog. Distinguish a skipped reward from an acquired option using the existing public observation.

## Dependencies

codex/sculpted-hub at 5b0c758b6.

## Relevant legacy paths

- packages/client and packages/shared for build, trading, boon selection and skipping, plus crates/rh-sim/src/reward_chests/observer.rs and mod.rs for viewer-specific offer state
- client-unity/UnityProject/Assets/Scripts/UI/BuildDrawer.cs
- client-unity/UnityProject/Assets/Scripts/UI/TraderDialogView.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Chest.cs
- client-unity/UnityProject/Assets/Tests/Editor/BuildDrawerEditModeTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/TraderDialogViewEditModeTests.cs

## New paths

Ledger ink resources, labels, decoration, seals and edit mode coverage.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including Unity-generated metadata.

- Resources/LedgerInk
- Scripts/UI/LedgerInk*.cs, BuildDrawer.cs, TraderDialogView.cs, MatchHud.cs and MatchHud.Chest.cs
- Tests/Editor/SculptedLedger*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10.
No changes to simulation, observation, wire, input mapping or prediction.

## Behaviour to preserve

Keep confirmed build values, catalog order, selection, navigation, merchant visibility and asks, input dispatch, cost/gain math, chest focus and expiry unchanged. Only offer status and the hint may change in response to the local picker flag and an observed taken option. Other player identities stay hidden. Retain the classic fallback.

## Acceptance checks

- Inspect ledger and trader in real Unity controls at compact and full sizes with large text.
- Exercise all 80 cards and stat marks. Ensure no added decoration receives input.
- Exercise both picked and skipped chest states. Test with a hidden other player and no welcome.
- Run the WebGL build and local input walkthrough.

## Validation commands

- scripts/gate.sh --quick --base 5b0c758b6 on the packet branch
- scripts/gate.sh --quick --base 5b0c758b6 --oracle packet/P-SCULPTED-LEDGER-1
- scripts/gate.sh --base 5b0c758b6 --oracle packet/P-SCULPTED-LEDGER-1 with local Postgres

## Risk and suggested model tier

Responsive legibility, stale selections, colour and identity, hidden data and competing chest claims. Unity presentation. Unity presentation.
