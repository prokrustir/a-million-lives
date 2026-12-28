#![allow(static_mut_refs, clippy::all)]
pub mod util; pub mod defs; pub mod geo; pub mod world; pub mod people; pub mod econ; pub mod politics; pub mod faiths; pub mod council; pub mod estate; pub mod dark; pub mod annals; pub mod election; pub mod making; pub mod api;
use crate::defs::*; use crate::world::*;
/// Advance the whole world by one month.
pub fn tick() {
    let g = w(); g.month += 1; g.remap.clear();
    crate::econ::month(); crate::people::month(); crate::politics::month(); crate::faiths::month(); crate::council::month(); crate::estate::month(); crate::dark::month(); crate::people::reindex();
    if g.month.rem_euclid(12) == 11 { crate::politics::year_end(); }
    if g.poll.realm == 255 && g.p.len() > (g.target as f32 * 2.45) as usize { let mut k = 40 * 12; loop { crate::people::compact(k); if g.p.len() < (g.target as f32 * 2.1) as usize || k == 0 { break; } k = k * 2 / 3; if k < 24 { k = 0; } } }
}
