//! Corner-only joins of ordinary walls. Stub of P-MAP-NATURAL-2: they stay open to the eye.
use crate::mapgen::repair;

/// Fill one of the two open tiles of every pair of wall tiles that meet only at a corner. No body passes such a join, so
/// no route closes; reserved tiles are never filled.
pub(in crate::mapgen) fn join_corners(
    _state: &mut repair::State,
    _input: &repair::Input<'_>,
    _nets: &repair::Nets,
    _pool5: &[u8],
) {
}
