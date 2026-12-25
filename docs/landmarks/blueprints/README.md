# Landmark blueprints (approved)

The fixed layout of each zone's landmark, one character per tile, the front (the side facing the coliseum) at the
bottom. Each file's first lines are its legend. The owner approved these on 2026-11-13 (MIGRATION, "Owner decision
2026-11-13: the five blueprints"); they are the source the landmark packets pin against (ADR 0028 rule G9: a landmark
is a fixed blueprint, placed in one of eight orientations inside its reserved site).

| Landmark | File | Box | Packet that builds it |
|---|---|---|---|
| Frost cave (the ice hall) | `cave.txt` (new plan of 2026-12-24: the wall opens at the corners and in five notches, 30 tiles of open snow; 5 x 5 tiles beside it stay bare for a marker) | 29 x 29 | P-MAP-ICEHALL-1 (first: P-MAPGEN-SIG-SCALE-1) |
| Sentenced church with its graveyard and churchyard | `church.txt` (new plan of 2026-12-24: no fences round the graves, two blocks of 3 x 3 low bench tiles in the nave, 7 x 7 tiles east of it stay bare for a marker; otherwise the redraw of 2026-11-13 with the churchyard: building 23 x 14 with three-tile front door on row 16 and rear door on row 3; graveyard rows 17-27; a fence round both with the 5-wide main gate on row 28 and eleven 3-wide gates; door line to main gate line 12 rows) | 29 x 29 | P-MAP-FAITH-2 (first: P-MAPGEN-SIG-SCALE-2) |
| Plague bog tree | `bog.txt` | 29 x 29 | P-MAPGEN-SIG-SCALE-3 |
| Fire volcano | `volcano.txt` (new plan of 2026-12-23: a smaller lake, spurs and gullies at the foot, a yard for a mine front beside it) | 22 x 22 | P-MAP-LAVA-3 (first: P-MAPGEN-SIG-SCALE-4) |
| Holy hall | `hall.txt` (new plan of 2026-12-24: 12 of the 32 piers stay; two Holy camps on the nave at rows 15 and 27 from the back) | 37 x 37 | P-MAP-FAITH-2 (first: P-MAPGEN-SIG-HOLY-1) |

Placement: a reserved site is 34 tiles a side with a 2-tile apron, so its inner rect is 30. The Sentenced and Frost
elite camp stands 7 tiles inside the inner rect's far side and one tile off its centre line across (34 is even), so
the 29-wide boxes are placed relative to the camp's tile (`E` in the grid), not centred on the site. The volcano's
three stream outlets are the marked tiles on its front row; the streams themselves lie outside the box and are drawn
per map.

The church's features (agreed with the land-generation session, whose lanes read them): the `Church` feature covers
the building with its benches (LOW tiles), with exactly three open tiles in one run on each of its front and rear wall
lines; the graveyard plots and the churchyard fence are `Graveyard` features (fence tiles are LOW); the anchor's footprint is the whole
29 x 29 box and its entrance the main gate's five tiles on the front row.

What the drawings need from the code (found while they were checked; each is in its packet's brief): graveyard fences
are LOW tiles, which the certifier's graveyard row and the landmark intact check must accept; the church's anchor
footprint is the blueprint box, not the bounding box of its written tiles; plain floor, doors, mouths and causeways
stay unwritten tiles.

The hall was redrawn at 37 from the approved 39 draft on the owner's size decision: the pier rhythm of the 39 draft
does not divide 37, so the nave is 7 wide (it was 9) and there were 32 piers (38); the owner was shown the redrawn
grid the same day. Since the plan of 2026-12-24 twelve of them stand. Changing a grid is an owner decision. The checker that proved each grid against the generator's rules (enclosure,
openings, camp halo, reachability, wall pieces, ice rule, symmetry) and the owner-facing write-up were produced in
the coordinator's session and are not checked in; each packet's oracle re-proves the rules on generated maps.
