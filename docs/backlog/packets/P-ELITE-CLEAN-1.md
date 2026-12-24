# P-ELITE-CLEAN-1: a warning that is drawn anew plays in its own time

- **Serves:** owner direction 2026-12-23 (every elite with movements of its own) and 2026-12-24 (warm-ups by size, every strike earned). Not in ORDER_OF_OPERATIONS: the owner's word is the approval.
- **Implementer tier:** implementer-sonnet · **Reviewer:** reviewer · **D-rules:** D9, looks only.
- **Order:** before the first elite's file with blows of its own.

## Outcome
`PreparationTime` bends the time of the warning for ten elites, by name, with curves made for their old blows. It would do the same to a new blow, whose time is in its keys: with his curve the Gaoler's shield was fastest 150 ms before the hit and then hesitated; without it 67 ms before, and no halt.
A clip marked `clean` plays in its own time. One condition, no list of names. Old clips keep their curve until they are replaced.

## Relevant paths
- `Assets/Scripts/Presentation/Sculpture/SculptedActor.Motion.cs`, `ShowCue`: the one place that calls `PreparationTime`.
- `SculptedActor.Portents.cs`: the curves; `FanWings` already leaves a clean blow alone.
- `ChargeAccent` stays: it makes the Ash Drake's ember and the Glacial Warden's ice a little larger or smaller on top of the size the clip gives them, and moves no joint. The Archon's wings in it go through `FanWings`.

## Exclusive write scope
`SculptedActor.Motion.cs` (one condition), `SculptedActor.Portents.cs` (one comment), `CleanWarningOracleTests.cs`.

## Oracle
`CleanWarningOracleTests`: for each of the ten elites, at a quarter, half and three quarters of the warning, a clean clip shows its own key; an old one at half shows the curve's. Red before: 30 of 40.

## Validation
The class above, then `Sculpted` and `Creature`, then the whole EditMode suite with the next merge.
