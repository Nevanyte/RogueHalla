# P-ART-3D-CONCEPTS • Archive the 3D art studies

## 1. ID and outcome

P-ART-3D-CONCEPTS preserves the five characters, seven environments, source art, design decisions and production plan on the owner-requested `art/3d-concepts` branch. This is a reference archive for the visual remake.

## 2. Dependencies

The art study used `feature/unity-rework` at `28aca146` for the presentation contract. Reading the archive needs no match, database or client build.

## 3. Relevant legacy paths

See `client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs` for the earlier projection and `crates/rh-sim/src/mapgen/landmarks/signature/` for the existing landmark plans. Both remain unchanged.

## 4. New paths

[Library and model index](../../../art/3d-concepts/README.md) and [art decisions](../../../art/3d-concepts/Design/README.md).

## 5. Exclusive write scope

`art/3d-concepts/**` and this packet document.

## 6. Contracts and references

The original twelve model studies and their recorded checksums supply the reference. The platform notes describe future work. The archive defines no new map, public observation, protocol or balance rule.

## 7. Behaviour to preserve

Leave Rust authoritative on one 2D plane. Keep the current client and its shipped assets untouched. The new files live outside the Unity import tree.

## 8. Acceptance checks

The baseline has no `art/3d-concepts/Index.csv`. Require five character and seven environment entries, twelve editable Blender scenes, twelve canonical GLB exports and seven environment FBXs. Verify every listed checksum and the scope of the Git diff. Inspect the color and grayscale comparison sheets.

## 9. Validation commands

From the repository root, use `git diff --name-only 28aca146 HEAD`, then `cd art/3d-concepts` and `shasum -a 256 -c SHA256SUMS`. The local viewer instructions are in the two source READMEs.

## 10. Risk and suggested model tier

Low gameplay risk. Direct review of the artwork and file integrity is sufficient for this archive. A later gameplay import needs its own implementation, profiling and acceptance checks.

## 11. Known traps

The source viewers include additional copies of their local exports. Count the twelve canonical GLBs in `GLB/`. The hero studies are posed references. The historical concept framing, geometry examples and performance targets are independent of any production approval.
