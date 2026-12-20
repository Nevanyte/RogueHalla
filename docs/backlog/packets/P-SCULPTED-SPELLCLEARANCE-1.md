# P-SCULPTED-SPELLCLEARANCE-1

## ID and outcome

P-SCULPTED-SPELLCLEARANCE-1 serves Phase 3 item 16. Keep detailed casting hints clear of the controlled champion and visible interaction prompts on compact screens, preserving type size and the original button geometry.

## Dependencies

Grand03 tree 3c05f96585ac990260e5861bce69448e10f660d3 pinned at 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1. HudIconHint base blob 9ca21b48b4ae9b9c5a3495995ff24c7b8d50c8dd. Layout-only scope released by Quests and confirmed by the coordinating team.

## Relevant legacy paths

packages/client/src/main.ts starts the game. The source for the casting text is QuestSpellGuide.For and MatchHud.QuestSpellText. Existing HudIconHint owns the panel and interactions. Measurements come from the actual Grand03 player.

## New paths

- docs/backlog/packets/P-SCULPTED-SPELLCLEARANCE-1.md
- client-unity/UnityProject/Assets/Tests/Editor/SpellClearanceOracleTests.cs and .meta

## Exclusive write scope

The new paths and only the body of RefreshLayout in client-unity/UnityProject/Assets/Scripts/UI/HudIconHint.cs. No edits to the actors, camera, buttons, quest text, prompt implementation or any existing oracle.

## Contracts and references

R-AUTH, C-OBS and ADR 0008. Placement only. No cast decisions, action hit boxes, targeting, rewards, device sampling or world queries.

## Behaviour to preserve

A detailed hint has the same measured type, panel size, wrap and anchor unless it intersects the champion area or live prompt. Ordinary terrain and bonus hints and the classic presentation retain their anchors. Keep the minimap corner, other action and the target visible.

## Acceptance checks

Reproduce the overlap with the shipping TextMeshPro layout. Compare 19 award IDs at both action slots, normal and enlarged type, no prompt, a pickup alone and the dual prompt. Check the small and standard minimap corners and controls. Include non-spell and clear-anchor controls. Validate against the original measured panel bounds in all 114 captures.

## Validation commands

- Unity EditMode filter SpellClearanceOracleTests before and after plus the existing HUD, Wish, quest interaction and controls fixtures.
- scripts/gate.sh --quick --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SPELLCLEARANCE-1
- scripts/gate.sh --base 0c07f9796ef6928319d92c3d4e8d9b39a834d1d1 --oracle packet/P-SCULPTED-SPELLCLEARANCE-1 with private PostgreSQL.

## Risk and suggested model tier

Local Unity layout adjustment. Validate the live compact overlay and the two physical action slots.

## Known traps

Shrinking a box can lose the last line of a hint. Offsetting every hint moves terrain help or covers a control. Visible cannon and quest prompts can rise into the same space. The protected centre is a view-space margin and has no gameplay meaning.
