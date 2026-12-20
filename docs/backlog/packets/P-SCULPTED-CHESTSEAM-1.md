# P-SCULPTED-CHESTSEAM-1

## ID and outcome

P-SCULPTED-CHESTSEAM-1 serves Phase 3 item 16. Keep the reward panel refresh beside the chest layout in the existing MatchHud partial. Restore the HUD file size invariant after the local results work.

## Dependencies

The local joint source at be67532c55eb278eab7d0b26e900a6952d945bc3, tree 68849dc3f9432159be2d3d5986526bf70f3587ae. The Web-only and paired Web inputs contain the same two files. The existing P-UI-HUD-SEAMS-1 size test fails on this parent with 640 entries.

## Relevant legacy paths

- packages/client/src/ui/chestPanel.ts is the original choice panel.
- The existing Unity panel already renders choices delivered by the server.

## New paths

- docs/backlog/packets/P-SCULPTED-CHESTSEAM-1.md

## Exclusive write scope

- The new packet above
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.cs
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Chest.cs

## Contracts and references

R-AUTH, C-OBS, D9 and ADR 0008. The original oracle is client-unity/UnityProject/Tools/hud-seams.test.cjs. No new source files, tests, metadata, gameplay or protocol changes.

## Behaviour to preserve

Move the entire RefreshRewards member unchanged. Preserve every declaration, comment, call site, subscription, input path, signature calculation, receipt, label, eligibility flag and control update in the existing partial class.

## Acceptance checks

Reproduce the unchanged seam test failure on the parent. Verify the removed and inserted 60 lines byte for byte and recover both original files by reversing the move. Require a unique definition and an unchanged call count. Ensure both partials meet their original limits. Run the Unity tool suite selected by the gate and the existing readability check. Full joint testing belongs to the coordinated local run.

## Validation commands

- `node --test client-unity/UnityProject/Tools/hud-seams.test.cjs`
- `python3 -B scripts/readability_check.py`
- `git diff --check`
- `scripts/gate.sh` in the separately scheduled combined gate

## Risk and suggested model tier

Local source organisation, implementer-sonnet tier. Moving a C# method between partial files requires checking imports and existing declarations.

## Known traps

The seam test splits by LF and counts a trailing empty entry. The limit is strict. Leave the test, its limit, all other members and the final newline intact.
