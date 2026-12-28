//! The great offices of every realm, who fills them, and armies led by the player.
use crate::defs::*;
use crate::util::*;
use crate::world::*;

pub const SEATS: usize = 6;
pub const MARSHAL: usize = 0; pub const CHANCELLOR: usize = 1; pub const TREASURER: usize = 2; pub const SPYMASTER: usize = 3; pub const JUDGE: usize = 4; pub const CHAPLAIN: usize = 5;
/// The army the player leads: whose it is (255 none), where it should press, how (0 keep back, 1 besiege, 2 seek battle, 3 plunder), and a battle about to be fought: its war plus one, and where.
pub struct Lead { pub realm: usize, pub aim: u16, pub how: usize, pub fight: u32, pub place: u16 }
impl Lead { pub const fn none() -> Lead { Lead { realm: 255, aim: 0xFFFF, how: 1, fight: 0, place: 0 } } }

/// How well somebody would fill an office, from 0 to 100.
pub fn ability(i: u32, k: usize) -> f32 {
    let x = p(i); let a = |n: usize| x.attr[n] as f32;
    match k {
        MARSHAL => x.arms as f32 * 0.45 + a(BRA) * 0.25 + a(INT) * 0.3, CHANCELLOR => a(CHA) * 0.5 + a(INT) * 0.3 + x.learn as f32 * 0.2, TREASURER => a(INT) * 0.35 + a(HON) * 0.25 + x.learn as f32 * 0.2 + a(DIL) * 0.2,
        SPYMASTER => a(INT) * 0.5 + (100.0 - a(HON)) * 0.25 + a(CHA) * 0.25, JUDGE => a(HON) * 0.35 + a(INT) * 0.3 + x.learn as f32 * 0.35, _ => a(PIE) * 0.45 + x.learn as f32 * 0.25 + a(CHA) * 0.3,
    }
}
/// What an office is worth to its realm just now, from -0.5 to 1. An empty seat does harm.
pub fn worth(r: usize, k: usize) -> f32 { let i = w().council[r][k]; if i == NONE { -0.35 } else { ((ability(i, k) - 45.0) / 38.0).clamp(-0.5, 1.0) } }
/// Who leads the army of a realm: its marshal, or else its ruler.
pub fn captain(r: usize) -> u32 { let g = w(); let m = g.council[r][MARSHAL]; if m != NONE && p(m).alive() { m } else { g.rl[r].ruler } }

fn home(i: u32) -> usize { let g = w(); g.pv[g.s[p(i).sett as usize].prov as usize].realm as usize }
fn fit(i: u32, k: usize) -> bool {
    let x = p(i); let b = x.body(); if !x.alive() || b < 20.0 || b > 68.0 || x.title > 2 || x.flags & (PLAYER | JAILED | EXILE) != 0 || x.cond & BLIND != 0 { return false; }
    if k == CHAPLAIN { matches!(x.occ, PRIEST | BISHOP | MONK) } else { x.class >= GENTRY || x.class == PATRICIAN || k == MARSHAL && x.occ == KNIGHT || k != MARSHAL && matches!(x.occ, SCHOLAR | COURTIER | BANKER) && x.class > SERF }
}
fn score(i: u32, r: usize, k: usize) -> f32 {
    let g = w(); let x = p(i); let v = ability(i, k) + if x.class >= GENTRY { 9.0 } else { 0.0 } + x.title as f32 * 3.0 + if x.occ == BISHOP { 8.0 } else { 0.0 } + if x.faith == g.rl[r].faith { 6.0 } else { 0.0 } + x.rep as f32 * 0.08;
    v - if x.female() { 26.0 * (1.0 - CULTS[g.rl[r].culture as usize].women).clamp(0.0, 1.0) } else { 0.0 }
}
/// Those best suited to an office, best first.
pub fn nominees(r: usize, k: usize, n: usize) -> Vec<u32> {
    let g = w(); if r >= g.rl.len() || k >= SEATS { return vec![]; } let mut l: Vec<(i32, u32)> = g.live.iter().copied().filter(|&i| fit(i, k) && home(i) == r && !g.council[r].contains(&i)).map(|i| ((score(i, r, k) * 100.0) as i32, i)).collect();
    l.sort_by(|a, b| b.cmp(a)); l.truncate(n); l.into_iter().map(|t| t.1).collect()
}
pub fn seat(r: usize, k: usize, i: u32) {
    let g = w(); if i != NONE { for z in 0..SEATS { if g.council[r][z] == i { g.council[r][z] = NONE; } } } g.council[r][k] = i;
    if i != NONE { let x = p(i); x.flags |= PINNED; x.rep = x.rep.saturating_add(8); if x.class < PATRICIAN && x.class > SERF { x.class = GENTRY; } event(E_SEAT, 0, i, r as u32, k as u32, 0); }
}
/// Once a month: the dead and the departed leave their seats, wages are paid, and rulers other than the player fill what is empty.
pub fn month() {
    let g = w(); let n = g.rl.len(); let mut open = vec![]; if g.council.len() < MAXR { g.council.resize(MAXR, [NONE; SEATS]); }
    for r in 0..n {
        if g.rl[r].alive == 0 { g.council[r] = [NONE; SEATS]; continue; }
        for k in 0..SEATS {
            let i = g.council[r][k]; if i != NONE && (!p(i).alive() || home(i) != r || p(i).title > 2 || p(i).flags & (JAILED | EXILE) != 0 || g.rl[r].ruler == i) { g.council[r][k] = NONE; }
            let i = g.council[r][k]; if i != NONE { p(i).wealth += 45.0; g.rl[r].treasury -= 45.0 * (g.target as f32 / 1e6).min(1.0); }
            else if g.rl[r].player == 0 && g.rl[r].ruler != NONE && (g.month <= 1 || rng().chance(0.3)) { open.push((r, k, -1e9f32, NONE)); }
        }
    }
    if open.is_empty() { return; }
    for &i in &g.live {
        let x = p(i); if x.class < PATRICIAN && !matches!(x.occ, KNIGHT | SCHOLAR | COURTIER | BANKER) || x.body() < 20.0 { continue; } let r = home(i); if !open.iter().any(|o| o.0 == r) || g.council[r].contains(&i) { continue; }
        for o in open.iter_mut().filter(|o| o.0 == r) { if fit(i, o.1) { let v = score(i, r, o.1) + (hash2(i, (g.month as u32) * 7 + o.1 as u32) & 15) as f32; if v > o.2 { o.2 = v; o.3 = i; } } }
    }
    for (r, k, _, i) in open { if i != NONE && !g.council[r].contains(&i) { seat(r, k, i); } }
}

/// The battle the player has fought is over: `win` tells whether the player's side held the field, and the shares say how many fell. Returns the dead of the player's side and of the other.
pub fn settle(win: bool, mine: f32, theirs: f32, weight: f32) -> (u32, u32) {
    let g = w(); let k = g.lead.fight as usize; g.lead.fight = 0; if k == 0 || g.wars[k - 1].active == 0 { return (0, 0); } let me = g.lead.realm; let x = g.wars[k - 1]; let att = x.att as usize == me; let foe = if att { x.def } else { x.att } as usize;
    let place = g.lead.place; let (a, b) = if win { crate::annals::clash(me, foe, place, mine, theirs) } else { let (b, a) = crate::annals::clash(foe, me, place, theirs, mine); (a, b) }; let x = &mut g.wars[k - 1]; if att { x.lossa += a; x.lossd += b; } else { x.lossa += b; x.lossd += a; } x.battles += 1; x.score += if win == att { weight } else { -weight };
    g.rl[if win { foe } else { me }].exhaust += 0.05; if win { let v = &mut g.pv[g.lead.place as usize]; if v.realm as usize == foe { v.siege += 0.25; } else { v.siege = (v.siege - 0.3).max(0.0); } } (a, b)
}
