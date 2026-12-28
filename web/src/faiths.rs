//! Those who lead the faiths, and what they change.
use crate::defs::*;
use crate::people::children;
use crate::util::*;
use crate::world::*;

/// The realm ruled by the head of a faith.
fn holy_realm(f: usize) -> Option<usize> { w().rl.iter().position(|r| r.alive == 1 && r.gov == 3 && r.faith as usize == f) }
fn may_lead(i: u32, f: usize) -> bool { let x = p(i); x.alive() && x.faith as usize == f && x.body() >= 25.0 && matches!(x.occ, PRIEST | BISHOP | MONK) && (!x.female() || creed(f).women) }
/// How much weight somebody has when a new head is chosen.
pub fn weight(i: u32) -> f32 { let x = p(i); (if x.occ == BISHOP { 60.0 } else if x.occ == PRIEST { 25.0 } else { 10.0 }) + x.rep as f32 * 0.4 + x.learn as f32 * 0.35 + x.attr[PIE] as f32 * 0.3 + x.attr[CHA] as f32 * 0.2 + x.body().min(65.0) * 0.3 }
/// The likeliest to be chosen, the player left out: the best of the clergy, or in a young faith the most devout of all.
pub fn favourite(f: usize) -> u32 {
    let g = w(); let (mut best, mut lay) = ((-1e9f32, NONE), (-1e9f32, NONE));
    for &i in &g.live {
        let x = p(i); if x.faith as usize != f || !x.alive() || x.title > 0 || x.flags & (PLAYER | JAILED | EXILE) != 0 { continue; }
        if may_lead(i, f) { let v = weight(i) + (hash2(i, g.month as u32) & 15) as f32; if v > best.0 { best = (v, i); } }
        else if best.1 == NONE && x.class > SERF && x.body() >= 25.0 { let v = x.attr[PIE] as f32 + x.attr[CHA] as f32 * 0.4; if v > lay.0 { lay = (v, i); } }
    }
    if best.1 != NONE { best.1 } else { lay.1 }
}
/// Set somebody over a faith. Where the head of the faith also rules a land, that crown goes with it.
pub fn raise(f: usize, i: u32) {
    let g = w(); g.heads[f] = i; if i == NONE { return; }
    let x = p(i); x.flags |= PINNED | LITERATE; if x.class < CLERGY { x.class = CLERGY; } if x.title == 0 { x.occ = BISHOP; }
    if let Some(r) = holy_realm(f) { if g.rl[r].ruler != i { crate::politics::crown(r as u8, i); event(E_RULER, 2, i, r as u32, NONE, 1); } }
    event(E_HEAD, 1, i, f as u32, 0, 0);
}
pub fn month() {
    let g = w(); let season = g.month.rem_euclid(12);
    for f in 0..NFAITH {
        let r = holy_realm(f); let mut h = g.heads[f];
        if h != NONE && (!p(h).alive() || p(h).faith as usize != f) { h = NONE; g.heads[f] = NONE; }
        if let Some(r) = r { let k = g.rl[r].ruler; if k != NONE && k != h { h = k; g.heads[f] = k; p(k).faith = f as u8; event(E_HEAD, 1, k, f as u32, 0, 0); } }
        if h != NONE { if season == 5 && p(h).flags & PLAYER == 0 && rng().chance(0.02) { let k = rng().below(11); change(f, k, h); } continue; }
        // the clergy sit until they agree, which leaves the player a month to put themselves forward
        if g.month > 0 && !rng().chance(0.5) || g.s.iter().all(|z| z.faithn[f] == 0) { continue; }
        let h = favourite(f); if h != NONE { raise(f, h); }
    }
    if season == 7 { sons_out_of_wedlock(); }
}

// ---- what a faith can be brought to change
/// 0 clergy may wed, 1 may not, 2 women serve, 3 do not, 4 tolerance, 5 strictness, 6 alms, 7 end witch trials, 8 witchfinders, 9 holy war, 10 peace. Whether it would change anything:
pub fn open(f: usize, k: u32) -> bool {
    let c = creed(f);
    match k { 0 => c.celib, 1 => !c.celib, 2 => !c.women, 3 => c.women, 4 => c.tol < 0.9, 5 => c.tol > 0.25, 6 => c.charity < 0.95, 7 => c.witch > 0.05, 8 => c.witch < 0.5, 9 => c.zeal < 0.85, _ => c.zeal > 0.15 }
}
/// Change what a faith asks of its people. Its clergy follow at once.
pub fn change(f: usize, k: u32, by: u32) -> bool {
    if !open(f, k) { return false; }
    let c = creed(f); let g = w();
    match k {
        0 => c.celib = false, 1 => c.celib = true, 2 => c.women = true, 3 => c.women = false, 4 => c.tol = (c.tol + 0.25).min(0.95), 5 => c.tol = (c.tol - 0.25).max(0.1),
        6 => c.charity = (c.charity + 0.3).min(1.0), 7 => c.witch = 0.0, 8 => c.witch = 0.8, 9 => c.zeal = (c.zeal + 0.3).min(0.95), _ => c.zeal = (c.zeal - 0.3).max(0.05),
    }
    if k < 2 { for &i in &g.live { let x = p(i); if x.faith as usize != f || !matches!(x.occ, PRIEST | BISHOP) { continue; } if k == 0 { x.flags &= !VOW; } else if x.spouse == NONE { x.flags |= VOW; } } }
    if k == 4 || k == 5 { for r in &mut g.rl { if r.alive == 1 && r.faith as usize == f && r.player == 0 { r.tol = (c.tol * 100.0) as u8; } } }
    event(E_REFORM, 2, f as u32, k, by, 0); true
}
/// A ruler breaks with the old faith and stands at the head of a new one. Returns its number, or NONE when there is no room for another.
pub fn break_away(r: usize, i: u32) -> u32 {
    let g = w(); let par = p(i).faith; let f = crate::politics::found_faith(i); if f == NONE { return NONE; }
    let n = f as usize; let tol = creed(n).tol; *creed(n) = *creed(par as usize); creed(n).tol = tol; g.rl[r].faith = f as u8; g.heads[n] = i;
    for &k in &g.live { let x = p(k); if x.faith == par && g.pv[g.s[x.sett as usize].prov as usize].realm as usize == r && rng().chance(0.6) { x.faith = f as u8; } }
    for v in &mut g.pv { if v.realm as usize == r { v.unrest = (v.unrest + 0.15).min(1.0); } }
    f
}

// ---- children born out of wedlock
/// Give a child another father. The chains of brothers and sisters are mended on both sides.
pub fn set_father(c: u32, to: u32) {
    let x = p(c); let old = x.father; if old == to { return; }
    if old != NONE {
        let o = p(old); o.kids = o.kids.saturating_sub(1);
        if o.child == c { o.child = x.sibf; } else { let mut k = o.child; while k != NONE { if p(k).sibf == c { p(k).sibf = x.sibf; break; } k = p(k).sibf; } }
    }
    x.father = to; x.sibf = NONE; if to == NONE { return; }
    let f = p(to); f.kids = f.kids.saturating_add(1); // the youngest stands first
    if f.child == NONE || p(f.child).birth <= x.birth { x.sibf = f.child; f.child = c; return; }
    let mut at = f.child; while p(at).sibf != NONE && p(p(at).sibf).birth > x.birth { at = p(at).sibf; }
    x.sibf = p(at).sibf; p(at).sibf = c;
}
/// A lord with no lawful child left may make a natural one his heir.
fn sons_out_of_wedlock() {
    let g = w(); let mut l: Vec<u32> = g.rl.iter().filter(|r| r.alive == 1).map(|r| r.ruler).chain(g.pv.iter().map(|v| v.lord)).collect(); l.sort(); l.dedup();
    for i in l {
        if i == NONE || !p(i).alive() || p(i).flags & PLAYER != 0 || p(i).body() < 40.0 || p(i).kids == 0 { continue; }
        let c: Vec<u32> = children(i).into_iter().filter(|&c| p(c).alive()).collect(); if c.is_empty() || c.iter().any(|&c| p(c).flags & BASTARD == 0) || !rng().chance(0.2) { continue; }
        let x = p(c[0]); x.flags &= !BASTARD; x.surname = p(i).surname; if x.class < GENTRY { x.class = GENTRY; }
    }
}
