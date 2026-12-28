//! The record of battles and wars, kept so that they can be told afterwards.
use crate::defs::*;
use crate::people::kill;
use crate::politics::lose;
use crate::world::*;

/// One side of a battle: the realm, the province it was named after, its men, how many of them fell, who led them, and the best known of the fallen.
#[derive(Clone)] pub struct Side { pub realm: u32, pub name: u32, pub men: u32, pub dead: u32, pub lead: u32, pub fallen: Vec<u32> }
/// A battle, the winner first.
#[derive(Clone)] pub struct Battle { pub month: i32, pub place: u32, pub won: Side, pub lost: Side }
/// A war that is over. `win` is 0 if the attacker came out on top, 1 if the defender did, 2 if nothing was decided. `taken` are the provinces that changed hands.
#[derive(Clone)] pub struct Past { pub start: i32, pub end: i32, pub att: u32, pub def: u32, pub atn: u32, pub den: u32, pub cause: u32, pub win: u32, pub lossa: u32, pub lossd: u32, pub battles: u32, pub sieges: u32, pub gold: u32, pub taken: Vec<u32> }
/// What is remembered. `gone` counts the battles and wars too old to be kept, so that numbers stay the same.
#[derive(Default)] pub struct Annals { pub battles: Vec<Battle>, pub wars: Vec<Past>, pub gone: [usize; 2] }

fn ready(r: usize) -> (Side, Vec<u32>) {
    let g = w(); let lead = if g.lead.realm == r && g.player != NONE { g.player } else { crate::council::captain(r) };
    (Side { realm: r as u32, name: g.rl[r].name as u32, men: g.armies[r].len() as u32 + crate::estate::hired_men(r) as u32, dead: 0, lead, fallen: vec![] }, g.armies[r].iter().copied().filter(|&i| p(i).alive() && (p(i).class >= GENTRY || p(i).title > 0 || p(i).rep > 40)).collect())
}
fn mourn(s: &mut Side, known: Vec<u32>) { let mut l: Vec<u32> = known.into_iter().filter(|&i| !p(i).alive()).collect(); l.sort_by_key(|&i| -(p(i).title as i32 * 200 + p(i).rep as i32)); l.truncate(4); s.fallen = l; }
/// Two armies meet. The shares tell how many of the winners and of the losers fall. Returns the dead of both.
pub fn clash(win: usize, los: usize, place: u16, dw: f32, dl: f32) -> (u32, u32) {
    let ((mut a, ka), (mut b, kb)) = (ready(win), ready(los)); a.dead = lose(win, dw, C_BATTLE); b.dead = lose(los, dl, C_BATTLE);
    for (r, chance) in [(win, 0.006), (los, 0.02)] { let i = w().rl[r].ruler; if i != NONE && p(i).flags & PLAYER == 0 && !p(i).female() && p(i).body() < 55.0 && rng().chance(chance) { kill(i, C_BATTLE); if r == win { a.fallen.push(i); } else { b.fallen.push(i); } } }
    let (ra, rb) = (a.fallen.clone(), b.fallen.clone()); mourn(&mut a, ka); mourn(&mut b, kb); a.fallen.splice(0..0, ra); b.fallen.splice(0..0, rb);
    event(E_BATTLE, 2, win as u32, los as u32, place as u32, a.dead + b.dead); let n = (a.dead, b.dead); let l = &mut w().annals; l.battles.push(Battle { month: w().month, place: place as u32, won: a, lost: b }); if l.battles.len() > 700 { l.battles.drain(..200); l.gone[0] += 200; } n
}
pub fn over(x: Past) { let l = &mut w().annals; l.wars.push(x); if l.wars.len() > 300 { l.wars.drain(..100); l.gone[1] += 100; } }
/// People have new numbers after the long dead were dropped.
pub fn renumber(m: impl Fn(u32) -> u32) { for b in &mut w().annals.battles { for s in [&mut b.won, &mut b.lost] { s.lead = m(s.lead); for i in &mut s.fallen { *i = m(*i); } s.fallen.retain(|&i| i != NONE); } } }
