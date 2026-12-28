//! What comes in the dark: secret cults and what they call up, and the hand of a god, when the player lends one.
use crate::defs::*;
use crate::estate::{places, some_place};
use crate::people::{kill, neighbour, seed_ill};
use crate::world::*;

/// Gods nobody prays to aloud: 0 the Pale Mother (sickness), 1 the Red King (blood and strife), 2 the Hollow Night (the dead), 3 the Golden Worm (greed).
#[derive(Clone, Copy)] pub struct Coven { pub s: u16, pub god: u8, pub power: f32, pub heat: f32, pub since: i32, pub lead: u32 }
/// The hour that every cult works towards comes when its power reaches this.
pub const FULL: f32 = 100.0;
pub const RISEN: u8 = 6; pub const VAMPIRE: u8 = 7;

fn land(k: usize) -> usize { let g = w(); g.s[g.covens[k].s as usize].prov as usize }
pub fn members(k: usize) -> Vec<u32> { let q = land(k); let mut l = vec![]; for s in places(q) { for i in folk(s) { if p(i).flags & CULT != 0 { l.push(i); } } } l }
fn folk(s: u16) -> Vec<u32> { let g = w(); (g.rs[s as usize]..g.rs[s as usize + 1]).map(|k| g.res[k as usize]).filter(|&i| p(i).alive() && p(i).sett == s).collect() }
fn open_to(i: u32) -> bool { let x = p(i); x.alive() && x.flags & (CULT | PLAYER | JAILED) == 0 && x.body() >= 16.0 && x.body() < 70.0 }
pub fn found(s: u16, god: u8, lead: u32) -> usize {
    let g = w(); let mut l = lead; if l == NONE { let mut best = -1.0; for _ in 0..40 { let i = neighbour(s); if i != NONE && open_to(i) && p(i).title == 0 { let x = p(i); let v = x.attr[AMB] as f32 + x.attr[INT] as f32 + x.attr[CHA] as f32 - x.attr[PIE] as f32 - x.attr[HON] as f32 * 0.5 + if x.flags & GIFTED != 0 { 40.0 } else { 0.0 }; if v > best { best = v; l = i; } } } }
    if l != NONE { p(l).flags |= CULT; } g.covens.push(Coven { s, god, power: 6.0, heat: 0.0, since: g.month, lead: l }); g.covens.len() - 1
}
pub fn hunt(k: usize) -> u32 {
    let g = w(); let c = g.covens.remove(k); let q = g.s[c.s as usize].prov as usize; let mut n = 0; for s in places(q) { for i in folk(s) { let x = p(i); if x.flags & CULT == 0 { continue; } x.flags &= !CULT; if x.flags & PLAYER == 0 && (i == c.lead || rng().chance(0.45)) { kill(i, C_WITCH); n += 1; } } }
    event(E_CULT, 2, c.s as u32, c.god as u32, 1, n); n
}
/// The hour itself. The god takes its due from the whole province and beyond.
pub fn hour(k: usize) {
    let g = w(); let c = g.covens[k]; let q = land(k); let r = rng(); event(E_CULT, 3, c.s as u32, c.god as u32, 2, 0);
    match c.god {
        0 => for s in places(q).collect::<Vec<_>>() { infect(s, GREY, 0.06); },
        1 => { g.pv[q].unrest = 1.0; for _ in 0..12 { let v = neighbour(some_place(q)); if v != NONE && p(v).flags & PLAYER == 0 { kill(v, C_RITE); } } if g.rl[g.pv[q].realm as usize].capital as usize != q { let l = if c.lead != NONE && p(c.lead).flags & PLAYER == 0 { c.lead } else { g.pv[q].lord }; if l != NONE && p(l).title < 3 && p(l).flags & PLAYER == 0 { crate::politics::revolt(q, l); } } }
        2 => { let mut left = 4; for s in places(q).collect::<Vec<_>>() { if left > 0 && r.chance(0.5) && call(s, RISEN) { left -= 1; } } }
        _ => { let l = c.lead; let v = &g.pv[q]; g.rl[v.realm as usize].treasury *= 0.6; if l != NONE && p(l).alive() { p(l).wealth += 60000.0; if p(l).title < 2 && p(l).flags & PLAYER == 0 && v.lord != NONE && p(v.lord).title == 2 && p(v.lord).flags & PLAYER == 0 { let o = v.lord; kill(o, C_RITE); crate::politics::give_prov(q as u16, l); } } }
    }
    if let Some(c) = g.covens.get_mut(k) { c.power = 35.0; c.heat = (c.heat + 55.0).min(100.0); }
}
/// Something with teeth comes to a place. False if it has trouble enough already.
pub fn call(s: u16, kind: u8) -> bool { let g = w(); let z = &mut g.s[s as usize]; if z.menace != 0 { return false; } z.menace = kind; g.beasts.push((s, kind, 0)); event(E_BEAST, if kind == 1 { 3 } else { 1 }, s as u32, kind as u32, 0, 0); true }
pub fn infect(s: u16, d: u8, share: f32) -> u32 { let g = w(); let mut n = 0; for i in folk(s) { let x = p(i); if x.ill == 0 && x.flags & PLAYER == 0 && (d == PLAGUE || d == GREY || x.immune >> d & 1 == 0) && rng().chance(share) { x.ill = d; x.illm = 1; n += 1; } } g.s[s as usize].inf[d as usize] += n; n }

pub fn month() {
    let g = w(); let r = rng();
    if g.covens.len() < 9 && r.chance(0.02 * (g.target as f32 / 1e6).clamp(0.3, 1.0)) { let mut best = (-1.0f32, 0usize); for _ in 0..3 { let q = r.below(g.pv.len() as u32) as usize; let v = &g.pv[q]; if g.covens.iter().any(|c| g.s[c.s as usize].prov as usize == q) { continue; } let m = v.unrest + (1.0 - v.ration) * 2.0 + v.dev + g.s[v.town as usize].anyrisk as f32 * 0.2 + r.f() * 0.4; if m > best.0 { best = (m, q); } } if best.0 >= 0.0 { let s = if r.chance(0.5) { g.pv[best.1].town } else { some_place(best.1) }; found(s, r.below(4) as u8, NONE); } }
    let mut k = 0; while k < g.covens.len() {
        let c = g.covens[k]; let q = land(k); let mut dead = c.lead == NONE || !p(c.lead).alive(); let own = !dead && p(c.lead).flags & PLAYER != 0;
        if dead { let l = members(k); if let Some(&i) = l.iter().filter(|&&i| p(i).body() > 17.0 && p(i).flags & PLAYER == 0).max_by_key(|&&i| p(i).attr[AMB] as u32 + p(i).attr[CHA] as u32) { g.covens[k].lead = i; dead = false; } } if dead { g.covens.remove(k); continue; }
        // the word is passed on, to those who hope for little from anybody else
        let mut got = 0; for _ in 0..3 + (c.power * 0.06) as u32 { let i = neighbour(if r.chance(0.5) { c.s } else { some_place(q) }); if i == NONE || !open_to(i) { continue; } let x = p(i); let pull = (100.0 - x.attr[PIE] as f32) * 0.004 + (55.0 - (x.mood as f32).min(55.0)) * 0.004 + g.pv[q].unrest * 0.15 + (1.0 - g.pv[q].ration) * 0.4; if r.chance(pull * 0.5) { x.flags |= CULT; got += 1; } }
        let blood = !own && r.chance(0.02 + c.power * 0.0008); if blood { let v = neighbour(c.s); if v != NONE && p(v).flags & (PLAYER | CULT) == 0 && p(v).title == 0 { kill(v, C_RITE); } }
        { let c = &mut g.covens[k]; c.power += got as f32 * 0.12 + 0.12 + if blood { 2.5 } else { 0.0 }; c.heat = (c.heat + 0.12 + c.power * 0.003 + if blood { 5.0 } else { 0.0 } - 0.25).clamp(0.0, 100.0); }
        if r.chance(c.power * 0.0006) { match c.god { 0 => for _ in 0..5 { seed_ill(some_place(q), if r.chance(0.3) { GREY } else { TYPHUS }); }, 1 => { g.pv[q].unrest = (g.pv[q].unrest + 0.12).min(1.0); for _ in 0..2 { let v = neighbour(some_place(q)); if v != NONE && p(v).flags & (PLAYER | CULT) == 0 { kill(v, C_MURDER); } } } 2 => { call(some_place(q), if r.chance(0.3) { VAMPIRE } else { RISEN }); } _ => { let x = &mut g.rl[g.pv[q].realm as usize]; x.treasury -= 1500.0; x.stability -= 0.02; if c.lead != NONE { p(c.lead).wealth += 1500.0; } } } }
        if g.covens[k].power >= FULL && !own { hour(k); }
        let hate = creed(g.pv[q].faith as usize).witch; if r.chance(g.covens[k].heat * 0.0007 * (0.4 + hate)) { if own { g.covens[k].heat = 100.0; } else { hunt(k); continue; } } k += 1;
    }
}

// ---- the hand of a god
/// Which settlements an act touches. Scope: 0 one place, 1 its province, 2 its realm, 3 the whole world.
fn touched(scope: u32, s: usize) -> Vec<u16> { let g = w(); let q = g.s[s].prov; let r = g.pv[q as usize].realm; (0..g.s.len()).filter(|&t| match scope { 0 => t == s, 1 => g.s[t].prov == q, 2 => g.pv[g.s[t].prov as usize].realm == r, _ => true }).map(|t| t as u16).collect() }
/// Do something to the world that nobody in it could. `s` is a settlement, `force` runs from 1 to 3, `x` is what the act needs besides. Returns how many people it reached at once.
pub fn act(kind: u32, scope: u32, s: usize, force: u32, x: u32) -> u32 {
    let g = w(); let r = rng(); let f = force.clamp(1, 3) as usize - 1; let l = touched(scope, s); let mut lands: Vec<usize> = l.iter().map(|&t| g.s[t as usize].prov as usize).collect(); lands.sort(); lands.dedup(); let mut n = 0;
    match kind {
        1 => { let d = x.clamp(1, 7) as u8; for &t in &l { n += infect(t, d, [0.02, 0.07, 0.2][f]); } if d == PLAGUE { g.plague_until = g.plague_until.max(g.month + [12, 30, 60][f]); g.plague_force = [0.36, 0.55, 0.85][f]; } }
        2 => for &q in &lands { let v = &mut g.pv[q]; v.stock[GRAIN] *= [0.4, 0.15, 0.0][f]; v.weather = [0.6, 0.45, 0.3][f]; n += v.pop; },
        3 => for &q in &lands { let v = &mut g.pv[q]; v.stock[GRAIN] += v.pop as f32 * [2.0, 5.0, 9.0][f]; v.weather = 1.35; v.unrest *= 0.6; n += v.pop; },
        4 => for &t in &l { for i in folk(t) { if p(i).flags & PLAYER == 0 { if r.chance([0.01, 0.06, 0.3][f]) { kill(i, C_WRATH); n += 1; } else { p(i).wealth *= [0.9, 0.6, 0.3][f]; } } } let z = &mut g.s[t as usize]; z.dev = 1.0; z.walls = z.walls.saturating_sub(f as u8 + 1); for b in 0..13 { if r.chance([0.08, 0.3, 0.7][f]) { z.bld &= !(1 << b); } } },
        5 => { let mut left = [1, 3, 8][f]; for &t in &l { if left > 0 && (l.len() < 4 || r.chance(left as f32 * 2.0 / l.len() as f32)) && call(t, x.clamp(1, 7) as u8) { left -= 1; n += 1; } } }
        6 => { for &t in &l { for i in folk(t) { if p(i).ill != 0 { p(i).ill = 0; p(i).illm = 0; n += 1; } p(i).health = p(i).health.max(60); if f == 2 { p(i).cond &= !(LEPER | CONSUMPTIVE | BLIND | LAME); } } g.s[t as usize].inf = [0; 8]; g.s[t as usize].bld &= !B_SHUT; } if scope == 3 { g.plague_until = g.month - 1; } }
        7 => for &q in &lands { g.pv[q].unrest = [0.4, 0.7, 1.0][f]; if n < [1, 2, 4][f] && g.rl[g.pv[q].realm as usize].capital as usize != q { let h = if g.pv[q].lord != NONE && p(g.pv[q].lord).title == 2 && p(g.pv[q].lord).flags & PLAYER == 0 { g.pv[q].lord } else { neighbour(g.pv[q].town) }; if h != NONE && p(h).flags & PLAYER == 0 && p(h).body() > 17.0 && p(h).title < 3 && crate::politics::revolt(q, h).is_some() { n += 1; } } },
        8 => { for &q in &lands { g.pv[q].unrest = 0.0; n += g.pv[q].pop; } for &t in &l { g.s[t as usize].unrest = 0.0; for i in folk(t) { p(i).mood = p(i).mood.saturating_add(20).min(100); } } }
        9 => { let me = g.pv[g.s[s].prov as usize].realm as usize; for k in 0..g.wars.len() { let c = g.wars[k]; if c.active == 1 && (scope == 3 || c.att as usize == me || c.def as usize == me) { g.wars[k].score = 0.0; crate::politics::peace(k); n += 1; } } }
        10 => { let me = g.pv[g.s[s].prov as usize].realm as usize; if (x as usize) < g.rl.len() && g.rl[x as usize].alive == 1 && x as usize != me { let goal = (0..g.pv.len()).find(|&q| g.pv[q].realm as u32 == x && g.adj[q].iter().any(|a| g.pv[a.0 as usize].realm as usize == me)).unwrap_or(g.rl[x as usize].capital as usize); let a = g.wars.iter().filter(|c| c.active == 1).count(); crate::politics::declare(me, x as usize, 2, goal as u16); n = (g.wars.iter().filter(|c| c.active == 1).count() > a) as u32; } }
        11 => { g.cool = [0.15, 0.25, 0.4][f]; for v in &mut g.pv { v.weather = (v.weather - g.cool).max(0.25); } n = g.live.len() as u32; event(E_VOLCANO, 2, (g.cool * 100.0) as u32, 0, 0, 0); }
        12 => for &t in &l { for i in folk(t) { if p(i).flags & PLAYER == 0 && r.chance([0.25, 0.6, 1.0][f]) && x < 12 { p(i).faith = x as u8; n += 1; } } g.s[t as usize].faith = x.min(11) as u8; },
        13 => for &t in &l { for i in folk(t) { if p(i).body() > 14.0 { p(i).wealth += [200.0, 1000.0, 5000.0][f]; n += 1; } } },
        14 => for &t in &l { for i in folk(t) { let y = p(i); if y.female() && y.preg == 0 && y.spouse != NONE && y.body() > 17.0 && y.body() < 44.0 && y.flags & (PLAYER | VOW) == 0 && y.cond & BARREN == 0 && r.chance([0.25, 0.5, 0.9][f]) { y.preg = 1; n += 1; } } },
        15 => { if g.covens.len() < 12 && !g.covens.iter().any(|c| g.s[c.s as usize].prov == g.s[s].prov) { let k = found(s as u16, x.min(3) as u8, NONE); g.covens[k].power = [10.0, 45.0, 85.0][f]; for i in folk(s as u16) { if open_to(i) && r.chance([0.02, 0.06, 0.15][f]) { p(i).flags |= CULT; n += 1; } } } }
        16 => { let mut k = 0; while k < g.covens.len() { if l.contains(&g.covens[k].s) { hunt(k); n += 1; } else { k += 1; } } for &t in &l { if g.s[t as usize].menace != 0 { g.s[t as usize].menace = 0; n += 1; } } }
        _ => {}
    }
    if kind != 11 { event(E_ACT, 2, kind, s as u32, scope, x); } crate::people::reindex(); n
}
/// Call somebody back from the grave, as they were, a little paler. False if they are too long gone.
pub fn wake(i: u32) -> bool { let g = w(); let x = p(i); if x.alive() { return false; } x.flags |= ALIVE; x.flags &= !(LEVY | JAILED | WANTED); x.death = i16::MAX; x.cause = 0; x.ill = 0; x.illm = 0; x.army = 0; x.preg = 0; x.title = 0; x.tid = 0xFFFF; x.spouse = NONE; x.health = 60; x.mood = 40; x.cond &= !(LEPER | CONSUMPTIVE); if x.body() > 60.0 { x.birth = (g.month - ((18.0 + 32.0 / AGEING[x.folk as usize]) * 12.0) as i32) as i16; } if !g.live.contains(&i) { g.live.push(i); } crate::people::choose_work(i); crate::people::reindex(); event(E_ACT, 2, 20, i, 0, 0); true }
