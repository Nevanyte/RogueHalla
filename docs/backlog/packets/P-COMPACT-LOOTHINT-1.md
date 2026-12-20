# P-COMPACT-LOOTHINT-1

## ID and outcome

P-COMPACT-LOOTHINT-1 serves Phase 3 items 16 and 16a. At 640 × 400, the first-run move and attack reminder can draw under the chest menu. Defer its presentation while those two boxes intersect. Keep the reminder at the current size where there is room.

## Dependencies

Paired 04 at fb5ff005c44b397818abc341e3e28e4a5c9698b0, tree a488ce391378f19a21e3ca1ed6c9f295b941fb85. The 04 Bolas help capture at 640 × 400 shows the right side of the reminder covered by Move Closer. At 960 × 600 the menu and reminder both fit. Keep the separate compact quest directions packet independent.

## Relevant legacy paths

- packages/client/src/view/viewport.ts for the reference size.
- packages/client/src/ui/trainingBar.ts for movement and attack instructions.
- packages/client/src/ui/chestPanel.ts for chest options.

## New paths

- docs/backlog/packets/P-COMPACT-LOOTHINT-1.md
- client-unity/UnityProject/Assets/Tests/Editor/CompactLootHintTests.cs
- client-unity/UnityProject/Assets/Tests/Editor/CompactLootHintTests.cs.meta

## Exclusive write scope

Only the three new paths above and FitCompactFirstRunHint in client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Tutorial.cs. The new tests freeze before production changes. Retain private evidence outside the repository.

## Contracts and references

R-AUTH, C-OBS, C-INPUT, D9 and ADR 0008 apply. Read only the current owner's existing reward presentation. Keep the account and onboarding rules, text, commands, aim and receipt logic unchanged. Preserve the current server and the mirrored codec.

## Behaviour to preserve

The first-run reminder is a sticky feedback line for the initial twenty seconds of visible play. Its timer still counts while it yields space to the chest, just as it does when the upper lane is full. Clearing the chest before expiry should reveal it at once. Restoring a wide viewport should reveal it even while the menu is open. The chest, higher-priority feedback, input routing, tutorial state and spell help retain their positions and interaction.

## Acceptance checks

- Require a failed assertion on the original production file with real HUD and owner chest messages. Cover normal and 150% type, 640 × 360 and 640 × 400, 960 × 600 and a wider control. Compare bounds in one coordinate space.
- At the small sizes the reminder yields only when the card covers it, including the first approach frame and when a choice becomes available. Preserve the choice buttons and receipt. After the chest clears, allow an unexpired reminder back. Confirm it expires on schedule. Ensure no extra input is sent.
- Keep all previous hint, HUD, receipt and presentation tests unchanged. Run the existing full gate against the combined source in a reserved window. Check live Web captures independently of EditMode.

## Validation commands

- Run the pinned Unity Editor with -batchmode -nographics -noaudio -runTests -testPlatform EditMode -testFilter Roguehalla.Client.Tests.CompactLootHintTests using the private project, log and results paths.
- `git diff --check`
- `python3 -B scripts/readability_check.py` on the complete combined source
- `scripts/gate.sh` in the coordinated integration window

## Risk and suggested model tier

Low, presentation only. Use the existing client review tier. The HUD presents notifications before rebuilding the chest, so the first and last frames matter.

## Known traps

The old and revised clients put spell help in different positions. Observe the separate movement reminder at the top. A hidden reminder must not intercept clicks or consume another notice. A zero-duration test or disabled lane can appear to pass if visibility without the chest is never checked.
