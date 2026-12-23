//! Region borders that wander. Stub of P-MAP-NATURAL-2: the borders stay as the partition left them.
use crate::mapgen::{attempt::AttemptState, coliseum::FixedLayout, zones::ZoneContext};

/// Swap border tiles between neighbouring regions along a smooth noise contour, in the partition and the territories.
/// Keeps the ring road, the camps' halos, the reserved sites and their fans, each region in one piece and every limit of
/// the partition (`ZoneDefinition`); leaves the old borders when no contour holds them.
pub(in crate::mapgen) fn contour_borders(
    _state: &mut AttemptState,
    _fixed: &FixedLayout,
    _zones: &ZoneContext<'_>,
    _key: (u32, u32),
) {
}
