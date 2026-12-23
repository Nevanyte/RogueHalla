//! Pools shaped by the ground. Stub of P-MAP-NATURAL-2: the stylers' pools stay as they were laid.
use super::Lie;
use crate::mapgen::repair;

/// The tiles no shape may take: the landmark boxes, the protected ground and the spawns' five-tile pads.
#[allow(dead_code)] // read by the pools once they are written
pub(in crate::mapgen) struct Kept<'a> {
    pub boxes: &'a [u8],
    pub protect: &'a [u8],
    pub pool5: &'a [u8],
}

/// Lay each bog pool again as one to three thin crescents along the contour round the great stump, dry strings between
/// them, and redraw each frozen pond's shore as one smooth water line. A pool keeps its feature and about its area; the
/// shore that faces the cave's mouth stays.
pub(in crate::mapgen) fn shape_pools(
    _state: &mut repair::State,
    _lies: &[Lie],
    _kept: &Kept<'_>,
    _key: (u32, u32),
) {
}
