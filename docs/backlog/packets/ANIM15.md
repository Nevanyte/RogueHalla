# ANIM15 — Keep feedback clear of the swing on short screens

- **Serves** ORDER_OF_OPERATIONS Phase 3 items 16 and 16a, readable combat and feedback during movement.
- **Implementer tier** implementer-sonnet. **Reviewer** reviewer.
- **Integration base** private Grand05 with ANIM06 through ANIM14.
- **D-rules** D1 retains parity. D2 inapplicable. D5, D6, D9 and D10 unchanged.

## 1. ID and outcome

At 640 × 400 the avatar's ground contact projects near y=233 in a settled view. A real coalesced potion refusal began at y=234 in both Chrome and WebKit, covering a swing. On short stages where a feedback line would obstruct combat, use available space above the action.

## 2. Dependencies

P-UI-TOAST-LANES-1, the compact first-run and loot fits, ANIM14 and the existing presenter ordering.

## 3. Relevant legacy paths

`packages/client/src/view/viewport.ts` defines the short-screen threshold and the clamped scale. Preserve these dimensions and all controls. The port owns the compact presentation.

## 4. New paths

One Unity editor test file and its metadata. No assets or player settings.

## 5. Exclusive write scope

Under `client-unity/UnityProject/Assets/Scripts/UI` only `MatchHud.Tutorial.cs`, `MatchHud.Notices.cs` and `ToastLane.cs` as needed. The packet branch owns this brief and the new test and metadata. All existing tests stay intact.

## 6. Contracts and references

R-AUTH, R-VIS, C-OBS, C-INPUT, C-PARITY and ADRs 0008 and 0024. Draw the same notices and preserve the model's order, lifetime, tone, coalescing and opacity. Never use input to manufacture a reply. No server, library, camera or gameplay changes.

## 7. Behaviour to preserve

Keep all controls in place. Respect event notices, reminder visibility and reward panels. Keep normal-size layout. Avoid moving an expiring reminder into the avatar. Never discard, hide, shrink or make a transient interactive to free room. When upper space is occupied, retain readable fallback placement.

## 8. Acceptance checks

- Use real HUD frames, encoded server notices, repeated and distinct refusals. Check encounter, first-run expiry and resize, normal and reduced motion, standard and larger text, an occupied upper lane, chest delivery and removal, and the larger layout.
- Verify the actual player view in both supported local browser engines at 640 × 400, on the same Rust executable. Check movement, attack, swap and potion, including the first sent edge.
- Recheck the full compatibility routes after the player build.

## Oracle files (read-only for implementers)

`client-unity/UnityProject/Assets/Tests/Editor/CompactFeedbackOracleTests.cs` and its metadata.

## 9. Validation commands

- `unity test client-unity/UnityProject --mode EditMode --filter 'CompactFeedbackOracleTests;CompactLootHintTests;ToastLanesEditModeTests;FirstRunHintEditModeTests;QuestScenesMotionTests;HotkeyMotionOracleTests' --output /tmp/rh-anim15.xml -- -buildTarget WebGL -noaudio -nographics`
- `scripts/gate.sh --quick --base agent/codex/ANIM14 --oracle packet/ANIM15`
- `scripts/gate.sh --base agent/codex/ANIM14 --oracle packet/ANIM15` with isolated Postgres.

## 10. Risk and suggested model tier

C# presentation. The map can shift the feedback parent before tutorial layout. Reuse pooled rectangles and avoid per-frame allocations.

## 11. Known traps

The sticky line may outlive the active reminder flag during its fade. A surviving transient may have a fractional slot. Leaving notices can still occupy the upper area. Chest visibility refreshes later in the same frame. Do not infer the camera's ground line from the screen midpoint.
