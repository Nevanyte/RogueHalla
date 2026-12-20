# P-SCULPTED-WEAPONSTRIP-1

## ID and outcome

P-SCULPTED-WEAPONSTRIP-1 serves Phase 3 item 16. Keep the weapon name, shape and attack readiness legible on the 640 and 960 compact action strip. Give the full delivered formula room in its existing hint. Restore the detailed slot on large screens.

## Dependencies

Local Grand03 anchor 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 with tree 3c05f96585ac990260e5861bce69448e10f660d3. The frozen client and Grand-Draft02 stay unchanged. This is an independent packet for the combat strip and detail hints.

## Relevant legacy paths

packages/client/src/ui/weaponBar.ts uses the text from packages/client/src/ui/buildModel.ts. The existing Unity formatter remains the source for both presentations.

## New paths

- docs/backlog/packets/P-SCULPTED-WEAPONSTRIP-1.md
- client-unity/UnityProject/Assets/Tests/Editor/WeaponStripOracleTests.cs and matching .meta

## Exclusive write scope

The new paths and

- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.CompactCombat.cs
- client-unity/UnityProject/Assets/Scripts/UI/CombatCompactFit.cs

The neighbouring paired interaction caption belongs to Quests. The replay callback is a separate packet.

## Contracts and references

R-AUTH, C-OBS, C-INPUT, ADR 0008, Phase 3 item 16. This change affects presentation only. The existing Rust observations, geometry and commands remain authoritative.

## Behaviour to preserve

Keep the same buttons, public coefficients and slot hints, scaling on wide layouts, hit areas, existing swap command and attack strip. Do not infer weapon scaling from the class or skin.

## Acceptance checks

Exercise Sword, Wand, Axe, Shield and Bow with the delivered coefficients, an empty slot and a large-to-compact-to-large round trip. Preserve all original text, the complete hover and focus hints and the full-size presentation.

## Validation commands

- Run Unity EditMode filter WeaponStripOracleTests on unmodified and proposed client sources.
- Run SmallWindowOracle, CompactCombat and ChampionPanelNumbersEditModeTests.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WEAPONSTRIP-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-WEAPONSTRIP-1 with local PostgreSQL.

## Risk and suggested model tier

Unity client presentation and review. Check maximum text scale with filled slots and verify hit targets survive reflow.

## Known traps

The dominant Sword formula is longer than a synthetic two-term abbreviation. Changing the label text loses public information. The same hierarchy is reused on resize.
