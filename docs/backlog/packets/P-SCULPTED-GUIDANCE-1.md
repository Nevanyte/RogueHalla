# P-SCULPTED-GUIDANCE-1

## ID and outcome

P-SCULPTED-GUIDANCE-1 serves phase 3 items 16 and 16a under D10. Extend the ink HUD through settings, help, tutorial, practice, results, spectating and final death. Match the existing champion portraits and class colours and keep every native control accessible.

## Dependencies

codex/sculpted-handoff at ca3df5988.

## Relevant legacy paths

- packages/client/src/ui/results.ts, settingsPanel.ts, helpOverlay.ts and trainingConsole.ts
- client-unity/UnityProject/Assets/Scripts/UI/MatchHud.Settlement.cs and MatchHud.Spectate.cs
- client-unity/UnityProject/Assets/Tests/Editor/MatchSettlementEditModeTests.cs and HelpGuideViewEditModeTests.cs

## New paths

Original small hand-painted masks under GuidanceInk and OutcomeInk. Add decoration helpers in Scripts/UI and edit-mode regressions for result accuracy and interactive help.

## Exclusive write scope

Under client-unity/UnityProject/Assets, including editor-generated metadata.

- Scripts/UI/ModernSettingsView.cs, HelpGuideView.cs, TutorialView.cs, TrainingConsoleView.cs, GuidanceInk.cs
- Scripts/UI/MatchHud.Settlement.cs, MatchHud.Spectate.cs, MatchHud.Legacy.cs, MatchHud.OutcomeInk.cs and OutcomeInk.cs
- Resources/GuidanceInk and Resources/OutcomeInk including their folder metadata
- Tests/Editor/SculptedGuidance*Tests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
Keep client presentation scoped to public data and the existing owner session. Leave Rust, net library, input routing, predictions and reported results intact.

## Behaviour to preserve

The server determines victory, saved credit, rank and cause of defeat. A no-result message cannot carry an earlier victory seal or victim. Never interpret a player name as formatting. Preserve button callbacks, focus, result delay, spectator eligibility, help text, setting changes and practice commands. Existing classic and missing-art paths remain functional.

## Acceptance checks

- Demonstrate a missing result mark and missing selected help mark on the prior tree.
- Exercise all four known results, a future value, a missing report, spectator choices, repeat tab changes and non-blocking art.
- Inspect controls, text and safe areas at compact, ordinary and wide sizes. Validate native import and WebGL.

## Validation commands

- scripts/gate.sh --quick --base ca3df5988 on the packet branch
- scripts/gate.sh --quick --base ca3df5988 --oracle packet/P-SCULPTED-GUIDANCE-1
- scripts/gate.sh --base ca3df5988 --oracle packet/P-SCULPTED-GUIDANCE-1 with local PostgreSQL

## Risk and suggested model tier

A skin can intercept focus, misrepresent results or push the saved-credit retry off screen. Unity client tier.

## Known traps

The top two rows of the result texture include spectator and death symbols alongside the four outcomes. A future result must not select an unrelated mark. Treat unknown artwork as absent. Avoid stale class art and preserve fallback text.
