# P-SCULPTED-OVERHEAD-1

## ID and outcome

P-SCULPTED-OVERHEAD-1 serves phase 3 items 16 and 16a, D10.
Replace actor, quest, pickup, death, confirmed Wish and counter guide marks with
painted cues whose scale preserves the current world and UI anchor conventions.

## Dependencies

codex/sculpted-stone at f8afe0c92. Retain the visitor sequence from Company.
Use Paper Hall for colour and tintable artwork and a 256px atlas of marks plus a 512px atlas of small silhouettes.

## Relevant legacy paths

- packages/client for PlayerView and MobView
- client-unity/RoguehallaNet/Net/Ui/Indicators.cs and StatusAnchors.cs
- client-unity/UnityProject/Assets/Scripts/Presentation/OverheadIndicators.cs
- client-unity/UnityProject/Assets/Scripts/UI/PaperHallArt.cs

## New paths

The overhead cluster may share sprites across actors. Keep full-colour
and tintable marks separate. Body rings use three different ink weights.
Avoid allocations for repeated lookups and preserve existing backers and pips.

## Exclusive write scope

Under client-unity/UnityProject/Assets including generated metadata.

- Scripts/Presentation/OverheadIndicators.cs, OverheadExtras.cs, WorldMarks.cs,
  WorldIndicators.cs, ConfirmedWishPresenter.cs, MatchInkArt.cs, SpriteActorPresenter.Overheads.cs
- Scripts/UI/WeaponCounterGuide.cs and PaperHallArt.cs
- Resources/MatchInk and its marks.png and strokes.png
- Tests/Editor/SculptedOverhead*Tests.cs
- This packet and its failing oracle at creation

## Contracts and references

R-AUTH, C-OBS, C-TICK, C-INPUT, C-PARITY, D1, D2, D5, D6, D9, D10, ADR 0026.
No server simulation, protocol or interaction changes.

## Behaviour to preserve

Time, fade and sort as before. Never infer a status, Wish or interaction.
Keep old geometry for lock, hover and ground indicators where it describes
an existing range. Preserve text, public cue suppression and map privacy.

## Acceptance checks

- Distinguish simultaneous casting, last stand and untargetable statuses using
  unique cuts of one centred, uncompressed painted page. Preserve ring order.
- Resolve all supported weapons, stats, abilities, statuses and quest glyphs
  through the new art. Verify pooling, actor removal and teardown.
- Inspect light, dark and crowded scenes with public observations in WebGL.
- Keep existing tests and the separate UI page budget intact.

## Validation commands

- scripts/gate.sh --quick --base f8afe0c92 on the packet branch
- scripts/gate.sh --quick --base f8afe0c92 --oracle packet/P-SCULPTED-OVERHEAD-1
- scripts/gate.sh --base f8afe0c92 --oracle packet/P-SCULPTED-OVERHEAD-1 with local Postgres

## Risk and suggested model tier

High. Compare the rendered clusters on screen and cover pooling.

## Known traps

UI sprites have their own pixels per unit. Normalise them for world space.
Preserve the later trader animation binding and the remote turn-in predicate.
Release shared unit views before unloading their backing pages.
The reference presenter retains canonical equipment and Wish IDs for comparison.
Bind the new weapon and spell art from the active 3D presenter, including reused actors.

## Oracle files

- client-unity/UnityProject/Assets/Tests/Editor/SculptedOverheadOracleTests.cs and its generated meta
