# P-SCULPTED-TUTOR-1

## ID and outcome

P-SCULPTED-TUTOR-1 serves phase 3 items 16 and 16a under D10.
Replace generic training selectors and the old guide ring with passive ink decoration, portraits from all thirty finished 3D opponent banks and the existing augment art. Make the welcome readable at every text scale.

## Dependencies

codex/sculpted-court at 87e219c8f. Use the unchanged public training selectors, existing guide rules, ink theme, hero-aware effect shader and paper hall card art.

## Relevant legacy paths

The training console and tutorial in packages/client/src are read-only comparators. TutorialFlow, TutorialMarkerRules and TrainingConsoleSelectors retain sole responsibility for public training state and selections.

## New paths

Five new practice UI sources, a single compact opponent portrait sheet and three test sources.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/TrainingConsoleView.cs and TutorialView.cs
- Scripts/UI/TrainingInk.cs, TrainingInkGraphic.cs, TrainingCaption.cs, TrainingPortraits.cs and TutorialBrushRing.cs
- Resources/GuidanceInk/Bestiary.png
- Tests/Editor/SculptedTutorOracleTests.cs (frozen)
- Tests/Editor/SculptedTutorControlsTests.cs and SculptedTutorPaintTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Every input target, action callback, keyboard escape, validation, list order and scroll constraints. Keep world-space marker centres and radii, the offscreen arrow and the classic and headless fallbacks. All visible control data originates in the existing view bindings.

## Acceptance checks

Exercise every training opponent and interactive augment on the bound HUD, including revisits. Verify that only original controls take input and that the projected ring stays inside its footprint. Compare ink, captions and controls in the native scene at six sizes. Check the built game in practice and all five regions with actual loopback play.

## Validation commands

- scripts/gate.sh --quick --base 87e219c8f on the packet branch
- scripts/gate.sh --quick --base 87e219c8f --oracle packet/P-SCULPTED-TUTOR-1
- scripts/gate.sh --base 87e219c8f --oracle packet/P-SCULPTED-TUTOR-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Hidden and resized layouts, rendering before and after a room change and alternate training targets must not leave stale art. Unity graphics and client tier.

## Known traps

Sprite atlases use bottom-origin UVs. Skip is an actual action and needs to stay aligned at larger text sizes. A practice selection is independent of a server-confirmed spawn. Keep the centre of the ring clear and retain the server-selected point.
