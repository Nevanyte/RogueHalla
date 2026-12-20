# P-SCULPTED-AXEHEADER-1

## ID and outcome

Phase 3 item 16. Document how the moving hero’s axe recovery is presented. The existing C# readability check must pass on the unchanged implementation. Implementer tier is implementer-sonnet. Reviewer is reviewer.

## Dependencies

Start at the local combined source `ff6e6d8f7946bcfe6366e87101e7f468aead25fa`. The matched Web input is tree `af85310790a7ea6a6e97c39c12a63dea99ed1182`. Preserve the original P-SCULPTED-AXERETURN-1 study and its evidence.

## Relevant legacy paths

`packages/client/src/main.ts:2` imports Phaser for the legacy client. There is no gameplay port in this documentation change.

## New paths

- `docs/backlog/packets/P-SCULPTED-AXEHEADER-1.md`

## Exclusive write scope

- This packet brief.
- Only the line 7 comment in `client-unity/UnityProject/Assets/Scripts/Presentation/Sculpture/HeroAxeReturn.cs`, immediately before the partial SculptedActor declaration.

## Contracts and references

`docs/agent/READABILITY.md:19,51` requires an XML summary before the first type. The existing oracle is `scripts/readability_check.py` with its existing allowlist. Both remain read-only. R-AUTH, C-OBS and ADR 0008 remain unchanged.

## Behaviour to preserve

Leave every other source byte unchanged, including the pose, root, hit timing, cues and facing basis. The change adds no scene, asset, metadata, executable behaviour or wire format. D1 and D2 are inapplicable. D5, D6 and D9 are unchanged.

## Acceptance checks

1. Reproduce the single missing-summary failure with the repository checker on the original tree and the packet branch.
2. Replace that comment with a one-line XML summary. Require a successful result from the same unmodified checker.
3. Verify exactly one replaced line, identical bytes on both sides of that line, the same reader and allowlist, and no additional tracked paths. Demonstrate forward and reverse application on both original roots.

## Validation commands

- `python3 -B scripts/readability_check.py`
- `git diff --check packet/P-SCULPTED-AXEHEADER-1 HEAD`
- `scripts/gate.sh --base b4595dd703e88aa71759c15185f0132b59d07f54 --keep-going` in the separately coordinated joint run.

## Risk and suggested model tier

Low. Use implementer-sonnet with independent review. The unchanged content of every other line is the acceptance boundary.

## Known traps

An ordinary line comment is invisible to the checker. A summary on a member below the class is too late. Do not change tests, allowlists, the gate, art, generated evidence or a previously signed packet.
