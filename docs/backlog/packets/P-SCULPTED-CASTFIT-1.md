# P-SCULPTED-CASTFIT-1

## ID and outcome

P-SCULPTED-CASTFIT-1 serves phase 3 items 16 and 16a under D10.
Give each champion a distinct moving cast and a legible wand release from
the overhead camera. Allow a travelling archer to follow the stride with a
small shoulder turn once the released arrow has cleared the hands.
Refresh the five runtime identities in the existing wardrobe catalog.

## Dependencies

codex/sculpted-creature at b45d8eca9. Uses the existing CH01 rigs and the public cast and weapon clocks, including
the private bow anticipation and the current directional stride correction.
Supersedes the unmerged P-SCULPTED-CASTING-1 attempt. Its quick gate
found that TheDyeRegionsMatchTheExactFiveChampionBanks also checks the
full file digest, including animation bytes. Reuse the unaltered cast
oracle from that work and preserve the complete wardrobe check.

## Relevant legacy paths

packages/client for the legacy facing, actions and cast cues. The
authoritative attack and ability timings stay in rh-sim.

## New paths

BowTravelInk.cs and the test classes below.

## Exclusive write scope

Within client-unity/UnityProject/Assets including matching editor-generated metadata.

- Scripts/Presentation/Sculpture/{SculptedActor.Motion,BowTravelInk}.cs
- Resources/Sculpture/{Eldra,Varr,Moss,Torven,Solvi}.bytes
- Tests/Editor/SculptedCasting{OracleTests,BankTests,BowTests,Tests}.cs
- Resources/Wardrobe/Fits.json (runtimeSha256 fields only)

## Contracts and references

R-AUTH, C-OBS, C-INPUT, C-PARITY, D1, D2, D5, D6, D9 and D10. Accepted records govern.
All decisions stay with Rust. Keep wire identity, public observations,
command validation, gameplay outcomes and walk prediction intact.

## Behaviour to preserve

All mesh sections, existing clip names, marks, start and end times. Keep
the original projectile origin and facing, the private draw, bow release,
impact and leg samples. Stationary and reduced motion never add a turn.
The five personal gestures use their existing cues and durations.
Keep all existing bytes of the mask, geometry and per-vertex offsets.

## Acceptance checks

- Demonstrate the excessive lateral wand angle on all five original banks
  using the unchanged failing test. Check each of the three releases.
- Measure projected tip error over 64 headings at world camera tilt. Test
  lateral movement in both directions, reversal, interrupted playback,
  travel along the shot, preserved gaze and bow spacing after release.
- Pair moving shots and casts before and after in the same five regions.
  Verify the release samples and unaltered performance times. Inspect
  personal gestures, both Torven casts and all five weapon fittings.
- Exercise a local client in five regions with the authoritative server.
- Verify the five new digests against the assembled banks. Confirm the
  protected headers, meshes and 225755 wardrobe entries did not change.
  Run the exact wardrobe and cast checks together.

## Validation commands

- scripts/gate.sh --quick --base b45d8eca9 on the packet branch
- scripts/gate.sh --quick --base b45d8eca9 --oracle packet/P-SCULPTED-CASTFIT-1
- scripts/gate.sh --base b45d8eca9 --oracle packet/P-SCULPTED-CASTFIT-1 with local PostgreSQL

## Risk and suggested model tier

Medium. Occlusion at overhead angles can make a raised wand look misdirected. Unity graphics and client tier.

## Known traps

A wrist turned around the wrong pivot moves the held weapon off the hand.
A turn baked into a preparation can disturb the bow string, arrow or gaze.
The short private draw may change direction even before any public shot.
