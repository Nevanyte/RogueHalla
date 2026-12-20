# P-SCULPTED-WIDEWEAPON-1

## ID and outcome

P-SCULPTED-WIDEWEAPON-1 serves Phase 3 item 16. Prevent the two-line dominant coefficient from drawing into the attack meter on the wide weapon bar. Preserve the full text and all gameplay hit targets.

## Dependencies

Local Grand03 anchor 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 with tree 3c05f96585ac990260e5861bce69448e10f660d3. The frozen client and Grand-Draft02 stay unchanged. This is an independent packet for the full-width inventory weapon slots.

## Relevant legacy paths

packages/client/src/ui/weaponBar.ts uses the text from packages/client/src/ui/buildModel.ts. The existing Unity formatter remains the source for both presentations.

## New paths

- docs/backlog/packets/P-SCULPTED-WIDEWEAPON-1.md
- client-unity/UnityProject/Assets/Tests/Editor/WideWeaponOracleTests.cs and matching .meta

## Exclusive write scope

The new paths and

- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.ActionBar.cs, only the icon, name and scaling offsets under CreateWeaponBar

Quests and the manager released this scope on 2026-12-20. Keep the entire CreateQuestTiles path and all slot, meter, conversion and attack code unchanged.

## Contracts and references

R-AUTH, C-OBS, C-INPUT, ADR 0008, Phase 3 item 16. This change affects presentation only. The existing Rust observations, geometry and commands remain authoritative.

## Behaviour to preserve

Keep the same buttons, public coefficients and slot hints, scaling on wide layouts, hit areas, existing swap command and attack strip. Do not infer weapon scaling from the class or skin.

## Acceptance checks

Measure actual TMP character bounds for all five weapons and both slots. Include minimum, default, large, maximum scales and returning from compact at 1280 and 1920. Keep all delivered coefficients and hints. The scaled glyphs must clear both the attack bar and the name.

## Validation commands

- Run Unity EditMode filter WideWeaponOracleTests on unmodified and proposed client sources.
- Run AbilityMotionEditModeTests, CompactCombat and ChampionPanelNumbersEditModeTests.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WIDEWEAPON-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WIDEWEAPON-1 with local PostgreSQL.

## Risk and suggested model tier

Unity client presentation and review. Check maximum text scale with filled slots and verify hit targets survive reflow.

## Known traps

The dominant Sword formula is longer than a synthetic two-term abbreviation. Changing the label text loses public information. The same hierarchy is reused on resize. Compact layout has separate visual offsets.
