# P-SCULPTED-DROPSTACK-1 — One field model per exact quest drop point

- Serves ORDER_OF_OPERATIONS phase 3, item 16, Unity presentation and performance.
- Implementer tier is implementer-sonnet. Reviewer is reviewer.
- The integration lane is `feature/unity-rework`. The local review starts at `9d154539a01c271b21817cea610f34647d4cf96b` only.
- D1 is presentation only. D2 does not apply. D5, D6 and D9 are unchanged.

## 1. ID and outcome

P-SCULPTED-DROPSTACK-1 keeps each delivered quest spell intact while drawing one physical pickup at an exact ground position. A single kind uses the original seal. Mixed kinds at exactly the same position share the existing neutral parcel. Each visible point has one shadow and one focus ring.

## 2. Dependencies

The full local source has tree `753620979b1ec7dcf90fb9bf084bf0b23788bfab`. The companion label packet owns WorldMarks. These two changes are independent. No new art, protocol, backend, gameplay or editor dependency is required.

## 3. Relevant legacy paths

- `packages/client/src/render/QuestView.ts:85–101` keeps a quest pickup at the delivered position and retires it when absent. It checks visibility before presentation.
- `packages/client/src/ui/questModel.ts:202–211` describes the older quest reward. It supplies no rule for combining spell identities. This is a visual grouping of current observations.

## 4. New paths

- `docs/backlog/packets/P-SCULPTED-DROPSTACK-1.md`
- `client-unity/UnityProject/Assets/Tests/Editor/SculptedDropStackOracleTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/SculptedDropStackOracleTests.cs.meta`

## 5. Exclusive write scope

- `client-unity/UnityProject/Assets/Scripts/Presentation/Fieldwork/FieldObjects.Items.cs`
- `client-unity/UnityProject/Assets/Scripts/View/ArenaView.cs` only for the narrow dispatch of the quest drop collection, if required. Keep the classic path intact and the file within 800 lines. The base file has 797 lines.

The new paths above are the brief and oracle. The scope excludes labels, camera, minimap, other items, shaders, data, references, existing tests and marker rules.

## 6. Contracts and references

R-AUTH, R-OPT-2, C-OBS, ADR 0008, D9. The server owns position, spell identity, charges and pickup decisions. `crates/rh-protocol/src/state.rs:76` caps the delivered set at 256. `client-unity/RoguehallaNet/Net/Collections.cs:280–292,343–348` exposes the original double coordinates and read-only drop rows.

**Established facts.** In the existing Grand04 Lost Brother recordings on 960 × 600 Low, eight of ten inspected frames had two distinct rewards at the player’s position. At tick 6225 the point was (144, 5028.499811992897). Pairs were 21 and 22, 7 and 22, or 12 and 22. After the replacement pickup only 22 remained. The underlying model files are unchanged in the review base. The actor obscures the geometry in those frames. They prove text interference but cannot establish depth flicker.

- `ArenaView.cs:521–522,715–722` sends each entry separately. `FieldObjects.Items.cs:117–127` checks visibility and places three renderers per row.
- `FieldObjects.cs:91–135` sets the pose, paint, sorting and pool lifetime. `Resources/Fieldwork/Enamel.shader:15,58–63,81–85` uses depth writes with alpha blending. Duplicate shadows can darken twice.
- `Resources/Fieldwork/Fieldbook.bytes` SHA-256 `972fb7b0b8b5ec123b918ad7ad446db50b1a77eefb8d486ca7338549c13cbfcb` contains 240 shadow, 2,844 focus, 6,976 Seal22 and 2,664 parcel triangles including ink shells. Submitting an additional 22 adds three renderers and 10,060 triangles. These counts describe the submitted geometry before depth rejection.

## 7. Behaviour to preserve

Compare the original doubles exactly before float conversion. Never group distinct points by tile, pixel, epsilon, screen projection or reward name. Preserve the original anchor, lift, scale, orientation, tint and sorting. Draw the original fallback for a single unrecognised seal. Preserve visibility and culling before placing geometry. Rebuild the visible grouping each frame. Preserve row order and every value in the delivered collection. A change of order cannot select the displayed spell from a mixed stack. Take no action on a reward.

**Existing tests.** `SculptedFieldTests.DroppedRewardsKeepAllTwentySixIdsAndAnUnknownFallback` pins distinct seal locations, fallback and fog. `SculptedFieldTests.PropsUseTheDeliveredIdentityAtTheSameFeetEvenWhenOrderChanges` pins ordinary props, positions and reuse. `ArenaPropCueEditModeTests.WorldQuestRewardUsesDeliveredGroundPointAndClearsOnPickup` pins classic rendering and removal. No earlier test is changed.

## 8. Acceptance checks

1. Replay all three delivered pairs, both orders. Require one Shadow, Focus and QuestParcel, with the original position and appearance values. Return to the original single seal and clear the point on pickup.
2. Repeated copies of the same kind retain that kind. Mixed non-adjacent entries agree under reordering. Distinct doubles that narrow to the same floats stay separate.
3. Cover hidden, off-camera, visible again, frame reset, mixed triples, all 256 rows and 256 distinct points without retaining a stale model or omitting a visible row.
4. A warmed repeated batch must allocate no additional managed memory over the same presenter with no drops. Use existing pooled geometry. Avoid a pairwise search. Record the compared triangle counts and the test environment. No claim of WebGL frame time follows from a mesh count.
5. Preserve all existing oracles. The paired full run and visual review are separately coordinated.

## Oracle files (read-only for implementers)

- `client-unity/UnityProject/Assets/Tests/Editor/SculptedDropStackOracleTests.cs`
- `client-unity/UnityProject/Assets/Tests/Editor/SculptedDropStackOracleTests.cs.meta`

## 9. Validation commands

- `unity test "$project" --mode EditMode --filter SculptedDropStackOracleTests --editor-version 6000.0.85f2 --output "$fresh/result.xml" --timeout 840 --non-interactive --format json -- -nographics -noaudio -logFile "$fresh/editor.log"`
- `python3 scripts/readability_check.py`
- `scripts/gate.sh --quick --oracle packet/P-SCULPTED-DROPSTACK-1`
- `scripts/gate.sh --oracle packet/P-SCULPTED-DROPSTACK-1`

Use independent full source and fresh result paths for execution after release. The tiny sparse checkout is only for authorship.

## 10. Risk and suggested model tier

Medium presentation risk. Use implementer-sonnet and an independent reviewer. Grouping on a rounded coordinate would silently merge two valid pickups. Moving the visible model would suggest a different pickup point.

## 11. Known traps

The same position can contain several reward types and several copies of one type. The recipient still needs a separate action for each selectable reward. Do not infer visibility, availability or identity from the displayed parcel. Avoid temporary collections, per-frame iterator allocations, stale pooled renderers, test-specific branches and changing the full-screen overlay to conceal a model problem.
