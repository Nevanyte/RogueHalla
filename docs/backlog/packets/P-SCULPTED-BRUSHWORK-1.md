# P-SCULPTED-BRUSHWORK-1

## ID and outcome

P-SCULPTED-BRUSHWORK-1 serves phase 3 items 16 and 16a under D10.
Finish the painted numbers, four notice accents, weapon advantage diagram and Frost Wall symbol in the 3D HUD. Keep all five weapon nodes in view on short displays and at enlarged text.

## Dependencies

codex/sculpted-snowink at 7e55d7b5c. Build on the action row, notice lanes, field guide, public Wish content and current keyboard actions.

## Relevant legacy paths

Read-only reference to existing public command, weapon and Wish definitions. Reuse the shipped property that distinguishes Freeze from Frost Wall.

## New paths

UI mesh classes, one small cached Wish illustration and two editor test files.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/UI/AbilityTile.cs, CombatLetterInk.cs, ToastLane.cs, FrostWallInk.cs, MatchHud.ActionBar.cs
- Scripts/UI/WeaponCounterGuide.cs, CounterGuideInk.cs, HubPaintGuide.cs and HubGuideView.cs
- Tests/Editor/SculptedBrushworkOracleTests.cs (frozen) and SculptedBrushworkTests.cs

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

Keep the countdown, sweep, recharge, costs, cast timing, messages and warning tones unchanged. Never infer an ability from the class. Preserve passive decoration, button dimensions, the command bindings, the existing non-3D fallback and the in-game tactical map. Refit only the painted Guide diagram.

## Acceptance checks

Verify first failure and all relevant editor cases. Capture all five classes, all five weapon choices and both Frost terms at normal and small resolutions. Check native label overflow, within-tile text intersections, action hit targets, arrowheads, guide scrolling and keyboard controls. Repeat the local WebGL journeys on the same server.

## Validation commands

- scripts/gate.sh --quick --base 7e55d7b5c on the packet branch
- scripts/gate.sh --quick --base 7e55d7b5c --oracle packet/P-SCULPTED-BRUSHWORK-1
- scripts/gate.sh --base 7e55d7b5c --oracle packet/P-SCULPTED-BRUSHWORK-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Compact diagrams can lose two nodes below the fold. A clock that is too wide can mask a charge count. Unity graphics and client tier.

## Known traps

Clipped custom UI graphics must own a CanvasRenderer. Avoid even invisible paint receiving pointer events. Keep the unarmed state outside the five-weapon wheel.
