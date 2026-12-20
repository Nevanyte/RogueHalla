//! Mixed ground at region contacts.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Formation {
    CinderRib,
    LavaBank,
    SplitBasalt,
    TuffShelf,
    RootLedge,
    ShaleTeeth,
    StoneStep,
    Moraine,
    MarlBank,
    MarbleFin,
}
pub fn formation(_a: u8, _b: u8) -> Option<Formation> {
    None
}
pub fn weights(_regions: &[u8], _x: usize, _y: usize) -> Option<[u8; 5]> {
    None
}
