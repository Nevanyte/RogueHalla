//! Rock banked against long straight walls. Stub of P-MAP-NATURAL-2: no bank is laid.
use crate::mapgen::repair;

/// Pile rock against the inside of the outer wall and the outside of the cave, nothing to three tiles deep by noise
/// along the wall. Whole pieces only, never across a passage, a camp's ground or the cave's mouth.
pub(in crate::mapgen) fn bank_walls(
    _state: &mut repair::State,
    _input: &repair::Input<'_>,
    _nets: &repair::Nets,
    _pool5: &[u8],
    _key: (u32, u32),
) {
}
