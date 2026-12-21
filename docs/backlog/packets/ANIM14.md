# ANIM14 — Keep action labels steady on the first hotkey

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, legible command feedback on a small screen.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 with ANIM06 through ANIM13.
- **D-rules** D1 retains existing parity. D2 inapplicable. D5, D6, D9 and D10 unchanged. A local input source affects the button's appearance only.

## 1. ID and outcome

ANIM14 keeps the first keyboard press as legible as later presses. In the Web study at 640 × 400, 315 pixels inside the potion label and 49 inside the swap label still changed by more than 40 grey levels on their first response. Give each direct gameplay shortcut the existing 150 ms steady border. Keep the small first pulse for pointer and unclassified commands.

## 2. Dependencies

P-UI-INPUT-CUES-1, P-UI-ABILITY-FEEDBACK-2 and ANIM09. Session.CueSent receives the same local command instances that InputSender accepted, even across a split flush. The pointer, keyboard and other sources can all use a single flush.

## 3. Relevant legacy paths

`packages/client/src/render/PlayerView.ts` separates local effects from game outcomes. The port added the action bar and its immediate sent indicator. Preserve its keyboard bindings and server decisions.

## 4. New paths

One Unity editor test file and its metadata. Reuse existing input routing fixtures.

## 5. Exclusive write scope

Within `client-unity`, only `RoguehallaNet/Net/InputSender.cs` for read-only identities of pending local commands, its generated mirror via `sync-net.sh` and under `UnityProject/Assets/Scripts` the files `Net/MatchClient.cs`, `UI/MatchHud.Pulses.cs` and `UI/MatchHud.PressEdge.cs`. The packet branch owns this brief and the new test and metadata. Keep every prior test intact.

## 6. Contracts and references

R-AUTH, R-VIS, C-INPUT, C-OBS, C-PARITY, ADRs 0008 and 0024. No new command fields, codec changes, prediction, movement, validation, timing, targeting or acceptance. Never guess a source from a button's state, a slot number or the keyboard state at flush.

## 7. Behaviour to preserve

Collect the identities of commands actually enqueued by the direct R, Space, Shift, Q, E and F handlers. A blocked or invalid input sends no new signal. A held aim that is confirmed with a mouse remains a pointer action. Preserve the press response for unclassified callers. Preserve independent readiness, refusal, acceptance and cast animation, the reduced setting and the ability to send several commands together.

## 8. Acceptance checks

- Use Unity's input system and an actual session. Test first hotkeys, all three cast slots, pickup, potion, both swap buttons, edge visibility, scale throughout 150 ms and the original first response with no key.
- Preserve a pointer or unclassified cue already in the queue, including split batches and overlapping commands. Emitted data and ordering must remain intact. No extra allocation per key or per frame for ordinary use.
- Validate at 640 × 400 and run the compatibility and quest checks with the same Rust executable.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/HotkeyMotionOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'HotkeyMotionOracleTests;AbilityMotionEditModeTests;AbilityFeedbackEditModeTests;UiInputRoutingEditModeTests;SteadyHudOracleTests' --output /tmp/rh-anim14.xml -- -buildTarget WebGL -noaudio -nographics`
- `bash client-unity/sync-net.sh --check` and `dotnet test client-unity/RoguehallaNet.Tests`
- `scripts/gate.sh --quick --base agent/codex/ANIM13 --oracle packet/ANIM14`
- `scripts/gate.sh --base agent/codex/ANIM13 --oracle packet/ANIM14` with isolated Postgres.

## 10. Risk and suggested model tier

C# presentation and the engine-free queue. Keep the added queue interface read-only and the wire type unchanged. Review batching and input ordering independently.

## 11. Known traps

A mouse placement or an ordinary button click can already be in the queue when the key is read. An input claim at queue time must never itself show feedback. A toggle targets both slots. Clearing a command or binding a different session must leave no identity that matches a later command.
