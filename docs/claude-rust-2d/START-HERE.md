# RogueHalla • Rust 2D handoff for Claude

Open **Claude-Rust-2D.md** first. The PDF contains the same 16 sections with clickable source references. The initial task is small enough to review independently. The full change spans seven milestones.

## Prompt for Claude when implementation is authorized

> You are the Rust coordinator for RogueHalla. Read Claude-Rust-2D.md and the attached WALL-01 draft. Rust stays strictly 2D. Preserve the 32-unit grid, deterministic server authority, current gameplay contracts, 25/50 ms configurations and the existing fast path for maps without detail. Codex owns Unity and C#. Verify the live integration marker, accepted ADRs, protected paths and local instructions. Reconcile any changes since 28aca146 before adapting the packet.
>
> Begin with WALL-01 only. Establish the full LOW cell control, capture the failing assertion at (112,100), then implement the bounded test-only shape table and point query. Respect the repository’s packet, frozen-test, review and gate process. Do not enable generated details, change the wire, edit Unity, regenerate protected history, push or deploy. Return the red and green logs, exact scope, checks and skipped checks, deviations, unresolved questions and proposed WALL-02 contract. Use the supplied geometry examples as independently calculated expectations to test. Rust must produce the actual shared vectors.

## Files in the handoff

- **Claude-Rust-2D.md** is the standalone implementation plan. **Claude-Rust-2D.pdf** is the reading copy.
- **WALL-01.md** is the draft of the first repository packet. Its ID is proposed. It contains all 11 required headings. No packet has been created in the repository.
- **Geometry-cases.json** is a planning document in machine-readable form. Its tiny maps have a WALL boundary and are intentionally outside normal generation. Each uses absolute server coordinates. Template 7 is for experiments. No game build should load this file as an official map, protocol fixture or replay. The mathematical checks cover point queries, sweep classifications, valid detours and expected terrain states. Parser refusals, cache invalidation, deterministic route choice and simulation behavior await implementation.
- **Rust-review.csv** indexes 1,050 matched lines in 216 Rust paths on the pinned revision. The stage and question are path-based triage hints. Some lines concern unrelated tile lists and tests. Classify each relevant access as source data, conservative navigation, physical query, presentation data or unrelated. Record decisions and evidence in a working copy. Search separately for indirect aliases and copied maps. This is a review list, never a bulk edit list.
- **evidence/** contains the earlier per-map counts, static area estimates and hypothetical spawn sight changes, with a short field guide. The samples are legacy-layout inputs. Re-run generation for the current Grand layout before concluding anything about live performance or balance.

## Audit status

I checked the integration revision against GitHub and verified the plan’s pinned ranges against that tree. I used a separate convex geometry calculation to check the proposed contact cases. No Rust, Unity or network code was changed or executed as part of this handoff. No game test or benchmark result is implied.
