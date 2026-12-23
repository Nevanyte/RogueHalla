# P-ANIM-REISSUE-1: creatures animate continuously across per-tick id changes

- **Serves:** not in the plan: owner approval 2026-12-22 in chat ("continue with improvement plan on UI, animation, models,
  and general rust map Generation and coherent world models")
- **Implementer tier:** implementer-sonnet
- **Reviewer:** reviewer
- **Integration base:** `agent/claude/WORLD-1` @ `48ab78863` (not `docs/agent/INTEGRATION_BRANCH`); gate with
  `--base agent/claude/WORLD-1`
- **D-rules touched:** D1 loose proof (presentation only) · D2 n/a · D5/D6/D9 none (no game rule, no prediction)

## 1. ID and outcome
The server gives every non-player actor (creature, zombie, practice dummy, quest giver) a new observer id on every
tick (`crates/rh-sim/src/actor_refs.rs:223`). That is deliberate and does not change. When this packet lands the client
presents one continuous creature across those ids: the walk cycle does not flicker to idle between 50 ms snapshots, a
wind-up lasts its whole length, ink effects stay attached, dummies and quest givers keep their view and their animation,
a corpse does not fall a second time, and animation survives slow frames.

## 2. Dependencies
None beyond the base.

## 3. Relevant legacy paths
- `packages/client/src/render/figurePose.ts:71-79`: walking is smoothed over render time, "a stop is called about 50 ms
  after it happens"; two samples at one time do not mean a stop (`:5-6`, `:234-240`). `:88-89`: a gap over 250 ms or a
  jump over 100 units restarts the tracker.
- `packages/client/src/render/MobView.ts:139-149`, `:198-205`: one view per mob key for its whole life; a death is played
  once (`diedAt`). Legacy mob keys are stable, so legacy has no id-change problem at all.

The 3D figures are new work (WORLD-1); no legacy capture applies.

## Findings as confirmed in the code
1. Confirmed. `Presentation/Sculpture/SculptedActor.cs:231-259`: velocity is this frame's displacement over this frame's
   time, so every rendered frame without a new snapshot reads speed 0. `View/ArenaView.cs:262-267` draws NPCs from the
   newest snapshot (not interpolated). The same file is under `Presentation/`, not `View/`.
2. Confirmed for creatures without a painted weapon track. `Presentation/SpriteActorPresenter.VisibleMotion.cs:25-26`
   names a successor only while the sprite timers `WindupUntil`/`AttackUntil` run, and `.Fade.cs:89` cancels the 3D
   figure's cue otherwise. Creatures with a painted track (e.g. BloodSaint with a wand) already keep it
   (`StormInkObservedCastRenewalEditModeTests`).
3. Confirmed. `View/ArenaView.Thunderbrush.cs:196-203` forgets a stroke whose `Actor` id has no body.
4. Confirmed. Only `RegionalMob` and `Zombie` continue (`.Fade.cs:70`, `.cs:197`). A dummy or giver is released and
   re-taken from the pool every tick (`.cs:199-205`), which resets its figure's clock and cues.
5. Corpse: a figure that is culled off screen and re-taken (`.Sculpture.cs:105-113`), or is first given to a corpse,
   starts the fall again because `_deathAt = now` (`SculptedActor.cs:261-264`). `Sculpture/BrushFighter.cs:79` reads
   `part.name` (a new string) for every equipment part every frame. `Sculpture/Afterimage.cs:45-73` `Open` lets a missing
   asset throw out of every frame. `SculptedActor.cs:231-232`: a frame over 0.12 s is treated as a cut, so below about
   8 fps figures never move.

## 4. New paths
- `client-unity/UnityProject/Assets/Tests/Editor/AnimReissueEditModeTests.cs` (+ `.meta`): the oracle.
- Optional new partial files (+ `.meta`), if a file would grow past the readability limit:
  `Scripts/Presentation/SpriteActorPresenter.Successors.cs`, `Scripts/Presentation/Sculpture/SculptedActor.Pace.cs`.

## 5. Exclusive write scope
All under `client-unity/UnityProject/Assets/Scripts/`:
- `Presentation/SpriteActorPresenter.cs`
- `Presentation/SpriteActorPresenter.ActorArt.cs`
- `Presentation/SpriteActorPresenter.Fade.cs`
- `Presentation/SpriteActorPresenter.VisibleMotion.cs`
- `Presentation/SpriteActorPresenter.CombatCues.cs`
- `Presentation/SpriteActorPresenter.Sculpture.cs`
- `Presentation/Sculpture/SculptedActor.cs`
- `Presentation/Sculpture/SculptedActor.Motion.cs`
- `Presentation/Sculpture/BrushFighter.cs`
- `Presentation/Sculpture/Afterimage.cs`
- `View/ArenaView.cs`
- `View/ArenaView.Thunderbrush.cs`
- the two optional new files of section 4

Not in scope: shaders, `View/Regions`, `View/Atmosphere`, `UI`, `RoguehallaNet` (and its copy), anything under `crates/`.

## 6. Contracts and references
C-OBS: nothing may be kept or shown for a creature the viewer is no longer delivered beyond the existing fades.
`client-unity/AGENTS.md`: no game rules in Unity. `RoguehallaNet/Net/MobContinuity.cs` is the successor rule in use.

## 7. Behaviour to preserve
Existing tests stay unchanged and green. The ones that pin what this packet touches:
- `MobContinuityEditModeTests` (all): a renewed creature handle takes over the art; 2-tile limit; different look is a new
  arrival; a creature that left fades and is released; dead bodies carry over once; continuity off keeps the old pop.
- `StormInkObservedCastRenewalEditModeTests` (all five): one caster keeps its wind-up over consecutive ids; after a
  visibility gap, with two equally close lookalikes, with two departures for one arrival, or 48 units away, no arrival
  inherits it.
- `SculptedArenaTests.AimStaysIndependentOfStrafingAndAStallPreservesTheReceipt`: a Cancel ends the sword pose; a
  teleport jump is `Idle` at once.
- `SculptedCompanyTests` around line 160: a trader is `Walk` on the frame it moves and `Idle` after a jump.
- `SculptedCompanyGiverTests` (greeting, turn-in, receipt poses on one visible row); `SculptedGreetingsTests` (a gap of
  .26 s forgets a visit).
- `SculptedStride*`, `SculptedFootwork*`, `SculptedFootplantOracleTests`, `TractionEditModeTests`,
  `TurningTractionEditModeTests`, `SculptedRecovery*`: poses computed from the drawn velocity. Holding a walk must not
  move a planted or teleported figure.

No conflict with these was found by reading them; the full suite has not been run on a fix.

## 8. Acceptance checks
- `scripts/gate.sh --quick --base agent/claude/WORLD-1 --oracle packet/P-ANIM-REISSUE-1` passes.

## Oracle files (read-only for implementers)
- `client-unity/UnityProject/Assets/Tests/Editor/AnimReissueEditModeTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/AnimReissueEditModeTests.cs.meta`
- `docs/backlog/packets/P-ANIM-REISSUE-1.md`

## 9. Validation commands
- Unity batch mode, `-runTests -testPlatform EditMode -testFilter "Roguehalla.Client.Tests.AnimReissueEditModeTests"`.
- `client-unity/UnityProject/Tools/editmode.sh` (whole suite, once).

## 10. Risk and suggested model tier
Sonnet. The hard part is that the successor is decided in `Retain` (before the new ids are presented) while cues, strokes
and art are all keyed by id; one mapping from old id to new id should serve all of them.

## 11. Known traps
- A successor must stay unambiguous: two creatures of one look within half a tile must not swap wind-ups or strokes.
- `Retain` runs on every rendered frame, not once per tick; frames with no id change are the common case.
- Pooled art is popped last-in first-out: two dummies swap objects today.
- Dummies and givers are not "creatures" for the exit fade: a dummy that is really gone must not linger.
- `Time.unscaledTime` drives the sprite timers and strokes, `FadeClock` the 3D figures.
- Holding the walk must not delay the `Idle` of a teleport or a clock cut, and a figure first shown must not walk.
- EditMode freezes `Time.unscaledTime`; only `FadeClock` advances in the oracle. The walk hold and the age of a death
  must be measured on `FadeClock` (the `now` passed to the figure), not on `Art.DeadAt` or other unscaled timers.
  For the same reason `Art.LastPosition` (the renewal candidate position, `.Fade.cs:79`) stays at the spawn point in
  EditMode, so the oracle's walks stay inside two tiles. In the running game it follows the creature.
- The EditMode suite rewrites `Assets/Resources/StormInk/Props/Coliseum{Standard,Torch,WeaponRack}Art.asset`:
  `git checkout --` them before committing.

## Notes from previous attempts
