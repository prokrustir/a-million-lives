//! Crowns that are given by vote: who may stand, how each great lord leans, and a campaign by the player.
use crate::defs::*;
use crate::people::{affinity, kin};
use crate::util::*;
use crate::world::*;

/// The player's campaign and the last count. `back`: whom the player supports (themselves, another, or NONE). `sway`: voter, candidate, how much more they like them.
/// `realm`: the realm whose throne stands empty until next month's vote (255 none), and `dead`, who left it.
pub struct Poll { pub back: u32, pub sway: Vec<(u32, u32, f32)>, pub realm: usize, pub dead: u32, pub last: [u32; 6] }
impl Poll { pub const fn none() -> Poll { Poll { back: NONE, sway: vec![], realm: 255, dead: NONE, last: [255, NONE, 0, 0, 0, 0] } } }

pub fn elective(r: usize) -> bool { let x = &w().rl[r]; x.alive == 1 && (x.law == 2 || x.gov == 2 || x.gov == 3) }
fn realm_of(i: u32) -> usize { let g = w(); g.pv[g.s[p(i).sett as usize].prov as usize].realm as usize }
/// The player takes part when they hold a province of the realm, or live there and have chosen a side.
fn involved(r: usize) -> bool { let g = w(); let i = g.player; i != NONE && p(i).alive() && elective(r) && (holds(i, r) || g.poll.back != NONE && realm_of(i) == r) }
fn holds(i: u32, r: usize) -> bool { let x = p(i); x.title == 2 && w().pv[x.tid as usize].realm as usize == r }
fn heir_of(r: usize, dead: u32) -> u32 { let x = &w().rl[r]; if dead == NONE || x.gov == 2 || x.gov == 3 { NONE } else { crate::politics::heir(dead, x.law) } }
fn can(i: u32) -> bool { i != NONE && p(i).alive() && p(i).body() > 17.0 && p(i).title < 3 }
/// The lords who vote, one voice for each province.
pub fn electors(r: usize) -> Vec<u32> { w().pv.iter().filter(|v| v.realm as usize == r && v.lord != NONE && p(v.lord).alive() && p(v.lord).title < 3).map(|v| v.lord).collect() }
fn merit(i: u32, r: usize) -> f32 { let x = p(i); x.attr[CHA] as f32 + x.attr[AMB] as f32 * 0.5 + x.rep as f32 * 0.6 + log2ish(x.wealth + 1.0) * 3.0 + if x.faith == w().rl[r].faith { 20.0 } else { 0.0 } - if x.title < 2 { 12.0 } else { 0.0 } }
/// Those who stand when `dead` leaves the throne: the heir, the best of the lords, and the player or the one they support.
pub fn candidates(r: usize, dead: u32) -> Vec<u32> {
    let g = w(); let me = g.player; let back = g.poll.back; let here = me != NONE && p(me).alive() && realm_of(me) == r;
    let mut l: Vec<(i32, u32)> = electors(r).into_iter().filter(|&i| i != me && can(i)).map(|i| ((merit(i, r) * 100.0) as i32, i)).collect(); l.sort_by(|a, b| b.cmp(a)); l.dedup(); l.truncate(5);
    let mut c: Vec<u32> = l.into_iter().map(|t| t.1).collect(); let h = heir_of(r, dead); if can(h) && h != me && !c.contains(&h) { c.insert(0, h); }
    if me != NONE && can(me) && (h == me && back == NONE || holds(me, r) && back == NONE || here && back == me) { c.push(me); }
    if here && back != NONE && back != me && can(back) && !c.contains(&back) { c.push(back); }
    c
}
fn opinion(v: u32, c: u32, r: usize, h: u32) -> f32 {
    let g = w(); let x = p(v); merit(c, r) * 0.45 + affinity(v, c) as f32 * 0.6 + if v == c { 12.0 + x.attr[AMB] as f32 * 0.2 } else if kin(v, c) { 22.0 } else { 0.0 } + if c == h { 26.0 } else { 0.0 }
        + g.poll.sway.iter().filter(|s| s.0 == v && s.1 == c).map(|s| s.2).sum::<f32>()
}
/// How each elector leans: voter, choice, and by how much they prefer it. `noise` is the chance of the day.
fn lean(r: usize, dead: u32, c: &[u32], noise: f32) -> Vec<(u32, u32, f32)> {
    let g = w(); let h = heir_of(r, dead);
    electors(r).into_iter().map(|v| {
        if v == g.player { let b = if g.poll.back != NONE { g.poll.back } else { v }; if c.contains(&b) { return (v, b, 99.0); } }
        let mut best = (-1e9f32, NONE); let mut next = -1e9f32; for &k in c { let o = opinion(v, k, r, h) + if noise > 0.0 { rng().f() * noise } else { 0.0 }; if o > best.0 { next = best.0; best = (o, k); } else if o > next { next = o; } }
        (v, best.1, (best.0 - next).min(99.0))
    }).collect()
}
/// The state of the race for a buffer: how many stand, who they are, then voter, choice and margin.
pub fn race(r: usize) -> Vec<u32> {
    let g = w(); let dead = if g.poll.realm == r { g.poll.dead } else { g.rl[r].ruler }; let c = candidates(r, dead); let mut o = vec![c.len() as u32]; o.extend(&c); if c.is_empty() { return o; }
    for (v, k, m) in lean(r, dead, &c, 0.0) { o.extend([v, k, m as u32]); } o
}
/// The count itself. NONE when nobody stands.
pub fn vote(r: usize, dead: u32) -> u32 {
    let g = w(); let c = candidates(r, dead); if c.is_empty() { return NONE; } let l = lean(r, dead, &c, 26.0); let h = heir_of(r, dead);
    let votes = |k: u32| l.iter().filter(|x| x.1 == k).count() as u32; let best = c.iter().copied().max_by_key(|&k| (votes(k), (merit(k, r) * 10.0) as i32 + if k == h { 400 } else { 0 })).unwrap();
    if involved(r) { let b = if g.poll.back != NONE { g.poll.back } else { g.player }; g.poll.last = [r as u32, best, votes(best), votes(b), l.len() as u32, g.month as u32]; }
    best
}
/// True when the vote has to wait a month so that the player can take part.
pub fn wait(r: usize, dead: u32) -> bool {
    let g = w(); if g.poll.realm == r { g.poll.realm = 255; return false; } if g.poll.realm != 255 || !involved(r) { return false; }
    g.poll.realm = r; g.poll.dead = dead; g.rl[r].ruler = NONE; g.inherit.push(dead); true
}
