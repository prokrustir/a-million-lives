//! Lives: work, illness, friendship, love, marriage, birth, crime, moving house and death, person by person, month by month.
use crate::defs::*;
use crate::geo::*;
use crate::util::*;
use crate::world::*;

/// Rebuild the lists that depend on where people live.
pub fn reindex() {
    let g = w(); let ns = g.s.len();
    for x in &mut g.s { x.pop = 0; x.occn = [0; 64]; x.faithn = [0; 12]; }
    for v in &mut g.single_m { v.clear(); } for v in &mut g.single_f { v.clear(); }
    g.nobles_m.clear();
    let mut k = 0; let mut at: Vec<u16> = Vec::with_capacity(g.live.len());
    for j in 0..g.live.len() {
        let i = g.live[j]; let x = p(i); if !x.alive() { continue; } g.live[k] = i; k += 1; at.push(x.sett);
        let st = &mut g.s[x.sett as usize]; st.pop += 1; st.occn[x.occ as usize] += 1; st.faithn[x.faith as usize] += 1;
        if x.spouse == NONE && x.flags & (VOW | JAILED | PLAYER) == 0 { let b = x.body(); if b >= 15.5 { if x.female() { if b < 46.0 { g.single_f[x.sett as usize].push(i); } } else if b < 66.0 && b >= 17.0 { g.single_m[x.sett as usize].push(i); if x.class >= GENTRY && x.class != CLERGY { g.nobles_m.push(i); } } } }
    }
    g.live.truncate(k);
    g.rs.clear(); g.rs.resize(ns + 1, 0);
    let mut t = 0; for i in 0..ns { g.rs[i] = t; t += g.s[i].pop; } g.rs[ns] = t;
    g.res.resize(t as usize, 0);
    let mut pos = g.rs.clone();
    for (j, &s) in at.iter().enumerate() { let q = &mut pos[s as usize]; g.res[*q as usize] = g.live[j]; *q += 1; }
    for q in &mut g.pv { q.pop = 0; } for r in &mut g.rl { r.pop = 0; r.provs = 0; }
    for x in &mut g.s { g.pv[x.prov as usize].pop += x.pop; if x.pop > 20 { let mut b = x.faith as usize; for f in 0..12 { if x.faithn[f] > x.faithn[b] { b = f; } } x.faith = b as u8; } }
    for q in &g.pv { let r = &mut g.rl[q.realm as usize]; r.pop += q.pop; r.provs += 1; }
}
/// a random inhabitant, or NONE
#[inline] pub fn neighbour(s: u16) -> u32 { let g = w(); let (a, b) = (g.rs[s as usize], g.rs[s as usize + 1]); if a == b { NONE } else { let i = g.res[(a + rng().below(b - a)) as usize]; if p(i).alive() { i } else { NONE } } }
pub fn kin(a: u32, b: u32) -> bool {
    let (x, y) = (p(a), p(b));
    (x.mother != NONE && x.mother == y.mother) || (x.father != NONE && x.father == y.father) || x.mother == b || x.father == b || y.mother == a || y.father == a
        || [x.mother, x.father].iter().any(|&m| m != NONE && [y.mother, y.father].iter().any(|&n| n != NONE && (p(m).mother != NONE && p(m).mother == p(n).mother || p(m).father != NONE && p(m).father == p(n).father || p(m).mother == n || p(m).father == n || p(n).mother == m || p(n).father == m)))
}
/// How well two people get on by nature, about -60..60
pub fn affinity(a: u32, b: u32) -> i32 {
    let (x, y) = (p(a), p(b)); let mut v = 6i32;
    for k in [PIE, HON, KIN, AMB, INT] { v += 5 - ((x.attr[k] as i32 - y.attr[k] as i32).abs() / 5).min(12); }
    v += (y.attr[CHA] as i32 - 50) / 4 + (y.attr[KIN] as i32 - 50) / 5 - (y.attr[TEM] as i32 - 50) / 6 + y.rep as i32 / 6;
    v += if x.faith == y.faith { 3 } else { -(((1.0 - creed(x.faith as usize).tol) * 24.0) as i32) };
    if x.folk != y.folk { v -= 8; } else if x.culture != y.culture { v -= 3; }
    v - (x.class as i32 - y.class as i32).abs() * 3 + (x.traits & y.traits).count_ones() as i32 * 5 - (x.traits & ((y.traits >> 1 & 0x55555555) | (y.traits << 1 & 0xAAAAAAAA))).count_ones() as i32 * 7
}
/// Something a person will remember. The faintest old memory makes room when all six are taken.
pub fn note(i: u32, kind: u32, detail: u32) {
    if w().month < 1 { return; } let x = p(i); let e = kind << 27 | (w().month.max(0) as u32 & 8191) << 14 | detail & 16383;
    if let Some(k) = x.mem.iter().position(|&m| m == 0) { x.mem[k] = e; return; }
    let mut at = 0; for k in 1..6 { if M_WEIGHT[(x.mem[k] >> 27) as usize] < M_WEIGHT[(x.mem[at] >> 27) as usize] { at = k; } }
    if M_WEIGHT[kind as usize] < M_WEIGHT[(x.mem[at] >> 27) as usize] { return; }
    for k in at..5 { x.mem[k] = x.mem[k + 1]; } x.mem[5] = e;
}
pub fn wed(a: u32, b: u32) {
    let g = w(); let (h, f) = if p(a).female() { (b, a) } else { (a, b) };
    p(h).spouse = f; p(f).spouse = h; p(h).flags &= !WIDOWED; p(f).flags &= !WIDOWED; g.cur.weds += 1; let aged = |i: u32| p(i).age().clamp(0, 999) as u32; note(h, M_WED, aged(f)); note(f, M_WED, aged(h));
    for i in [h, f] { let x = p(i); x.mood = (x.mood + 15).min(100); if x.lover != NONE { let l = x.lover; if l != h && l != f { x.lover = NONE; if p(l).lover == i { p(l).lover = NONE; note(l, M_HEART, 1); p(l).mood = p(l).mood.saturating_sub(25); if rng().chance(0.3) { p(l).rival = if i == h { f } else { h }; } } } } }
    p(h).lover = NONE; p(f).lover = NONE;
    // the lower partner takes the household's standing, dowry goes to the household
    let (hc, fc) = (p(h).class, p(f).class); if hc != CLERGY && fc != CLERGY { if fc != hc { if hc > fc { p(f).class = hc; } else if hc >= FREE || fc <= FREE { p(f).class = hc.max(if fc >= GENTRY { TOWN } else { hc }); } else { p(f).class = hc; } } }
    let dowry = p(f).father; if dowry != NONE && p(dowry).alive() { let d = p(dowry).wealth * 0.08; p(dowry).wealth -= d; p(h).wealth += d; }
    p(h).wealth += p(f).wealth; p(f).wealth = 0.0;
    if p(h).sett != p(f).sett { if p(f).title > p(h).title || p(f).flags & PLAYER != 0 && p(h).title == 0 { move_house(h, p(f).sett); } else { move_house(f, p(h).sett); } }
    if p(h).class >= NOBLE && p(f).class >= NOBLE && p(h).title >= 2 { event(E_WED, 1, h, f, 0, 0); }
}
/// Move a person and the household that depends on them.
pub fn move_house(i: u32, s: u16) {
    let x = p(i); if x.title > 0 && x.title < 3 && x.flags & PLAYER == 0 && x.sett != s { return; }
    let from = x.sett; if from == s { return; } x.sett = s; w().cur.moves += 1; note(i, M_MOVE, s as u32);
    if x.occ == FARMER || x.occ == FISHER || x.occ == MINER || x.occ == HERDER { if w().s[s as usize].kind >= 2 { x.occ = LABOURER; } }
    let sp = x.spouse; if sp != NONE && p(sp).sett == from && (p(sp).title == 0 || p(sp).title >= 3) && p(sp).flags & PLAYER == 0 { p(sp).sett = s; w().cur.moves += 1; note(sp, M_MOVE, s as u32); }
    let mut c = x.child; while c != NONE { let y = p(c); if y.alive() && y.sett == from && y.body() < 15.0 && y.flags & PLAYER == 0 { y.sett = s; if y.age() > 3 { note(c, M_MOVE, s as u32); } } c = if x.female() { y.sibm } else { y.sibf }; }
}
pub fn birth(mo: u32, fa: u32) -> u32 {
    let g = w(); let r = rng(); let m = *p(mo); let wedlock = m.spouse != NONE && m.spouse == fa;
    let mut x = blank(); if r.chance(0.488) { x.flags |= FEMALE; }
    let src = if fa != NONE && wedlock { *p(fa) } else { m };
    x.culture = if r.chance(0.5) { src.culture } else { m.culture }; if CULTS[x.culture as usize].folk != m.folk { x.culture = m.culture; } x.folk = CULTS[x.culture as usize].folk;
    x.faith = if r.chance(0.7) { m.faith } else { src.faith }; x.class = if src.class == CLERGY { TOWN } else { src.class }; x.surname = src.surname;
    if !wedlock { x.flags |= BASTARD; if x.class >= GENTRY { x.class = FREE; } }
    x.sett = m.sett; x.home = m.sett; x.birth = g.month as i16; x.name = r.next() as u16; x.lastb = i16::MIN / 2;
    endow(&mut x, mo, fa); x.health = (45.0 + m.health as f32 * 0.25 + r.f() * 22.0) as u8;
    let i = add(x); link_child(i, mo, fa); let mm = p(mo); mm.lastb = g.month as i16; mm.preg = 0; g.cur.births += 1;
    i
}
fn heirs(i: u32) -> Vec<u32> { let f = p(i).female(); let mut v = vec![]; let mut c = p(i).child; while c != NONE { if p(c).alive() { v.push(c); } c = if f { p(c).sibm } else { p(c).sibf }; } v.reverse(); v }
pub fn children(i: u32) -> Vec<u32> { let f = p(i).female(); let mut v = vec![]; let mut c = p(i).child; while c != NONE { v.push(c); c = if f { p(c).sibm } else { p(c).sibf }; } v.reverse(); v }
pub fn siblings(i: u32) -> Vec<u32> { let x = p(i); let mut v = vec![]; for m in [x.father, x.mother] { if m != NONE { for c in children(m) { if c != i && !v.contains(&c) { v.push(c); } } } } v }

pub fn kill(i: u32, cause: u8) {
    let g = w(); let x = p(i); if !x.alive() { return; }
    x.flags &= !ALIVE; x.death = g.month as i16; x.cause = cause; g.cur.deaths += 1; g.cur.cause[cause as usize] += 1;
    let age = x.age(); if x.age() < 14 { g.cur.kids += 1; }
    // the household grieves and inherits
    let sp = x.spouse; let hs = heirs(i);
    if sp != NONE && p(sp).alive() { let y = p(sp); y.spouse = NONE; y.flags |= WIDOWED; y.mood = y.mood.saturating_sub(30); note(sp, M_WIDOW, cause as u32); }
    for m in [x.mother, x.father] { if m != NONE && p(m).alive() { let d = if age < 2 { 8 } else { 18 }; p(m).mood = p(m).mood.saturating_sub(d); note(m, M_CHILD, cause as u32 | (age.clamp(0, 99) as u32) << 6 | (x.female() as u32) << 13); } }
    for o in [x.friend, x.lover] { if o != NONE && p(o).alive() { p(o).mood = p(o).mood.saturating_sub(12); note(o, M_GRIEF, cause as u32 | ((o == x.lover) as u32) << 6); if p(o).friend == i { p(o).friend = NONE; } if p(o).lover == i { p(o).lover = NONE; } } }
    if x.rival != NONE && p(x.rival).rival == i { p(x.rival).rival = NONE; }
    for &c in &hs { p(c).mood = p(c).mood.saturating_sub(15); if p(c).age() > 3 { note(c, M_PARENT, cause as u32 | (x.female() as u32) << 6); } if p(c).body() < 14.0 { let y = p(c); let o = if x.female() { y.father } else { y.mother }; if o == NONE || !p(o).alive() { y.flags |= ORPHAN; adopt(c); if p(c).age() > 2 { note(c, M_ORPHAN, p(c).sett as u32); } } } }
    let (mut wl, mut ld) = (x.wealth, x.land); x.wealth = 0.0; x.land = 0.0;
    if wl > 0.0 || ld > 0.0 {
        if sp != NONE && p(sp).alive() { let part = if hs.is_empty() { 1.0 } else { 0.34 }; p(sp).wealth += wl * part; wl *= 1.0 - part; if hs.is_empty() { p(sp).land += ld; ld = 0.0; } }
        if !hs.is_empty() {
            let boys: Vec<u32> = hs.iter().cloned().filter(|&c| !p(c).female() && p(c).flags & VOW == 0).collect(); let all = if boys.is_empty() { hs.clone() } else { boys };
            // landed families keep the estate together, others divide it
            let first = all[0]; if x.class >= GENTRY || x.land > 0.0 && x.class == FREE { p(first).land += ld; } else { for &c in &all { p(c).land += ld / all.len() as f32; } }
            let main = if x.class >= GENTRY { 0.6 } else { 0.0 }; p(first).wealth += wl * main; for &c in &hs { p(c).wealth += wl * (1.0 - main) / hs.len() as f32; }
        } else if sp == NONE || !p(sp).alive() { let b: Vec<u32> = siblings(i).into_iter().filter(|&c| p(c).alive()).collect(); if let Some(&c) = b.first() { p(c).wealth += wl; p(c).land += ld; } else { g.rl[g.pv[g.s[x.sett as usize].prov as usize].realm as usize].treasury += wl * 0.5; } }
    }
    if x.title > 0 { g.inherit.push(i); }
    if x.army > 0 { x.army = 0; x.flags &= !LEVY; }
    if x.title >= 2 { event(E_DEATH, if x.title == 3 { 2 } else { 0 }, i, cause as u32, x.title as u32, x.tid as u32); }
}
/// An orphan goes to an adult sibling, aunt or uncle, or else to the parish.
fn adopt(c: u32) { let x = p(c); let mut k = siblings(c); for m in [x.mother, x.father] { if m != NONE { k.extend(siblings(m)); } } if let Some(&h) = k.iter().find(|&&h| p(h).alive() && p(h).body() > 19.0) { x.sett = p(h).sett; } }

fn exp_r(lam: f32) -> f32 { 1.0 - (-lam).exp() }
//                         -   plague pox  measles flux typhus flu  grey
pub const BETA: [f32; 8] = [0., 2.7, 4.4, 8.5, 1.55, 1.7, 2.6, 1.7];
pub const CFR: [f32; 8] = [0., 0.46, 0.15, 0.03, 0.07, 0.15, 0.007, 0.38];

pub fn try_kill(i: u32, cause: u8) -> bool { if p(i).flags & PLAYER != 0 { false } else { kill(i, cause); true } }

/// One month for everyone. The player's own person is only counted here; their choices are made in the game.
pub fn month() {
    let g = w(); let mon = g.month.rem_euclid(12); let n = g.live.len();
    for st in &mut g.s { st.work = [0.0; 64]; st.inf = [0; 8]; }
    // a people that has grown rare has empty valleys of its own to fill, so more of its children are raised
    let mut rare = [(g.target as f32 / n.max(1) as f32).powf(0.3).clamp(1.0, 1.15); 5]; // empty farms after a plague mean earlier marriages and more bread
    if let (Some(a), Some(b)) = (g.years.first(), g.years.last()) { for k in 0..5 { let (s0, s1) = (a.folks[k] as f32 / a.pop.max(1) as f32, b.folks[k].max(1) as f32 / b.pop.max(1) as f32); if s0 > 0.0 { rare[k] = (s0 / s1).powf(0.6).clamp(0.85, 1.9) * rare[k]; } } }
    for q in 0..n {
        let i = g.live[q]; let x = p(i); if !x.alive() { continue; }
        let r = rng(); let st = &mut g.s[x.sett as usize]; let pv = &mut g.pv[st.prov as usize]; let body = x.body(); let me = x.flags & PLAYER != 0;
        // --- health
        let hung = pv.ration < 0.98 && r.f() > pv.ration + match x.class { NOBLE => 0.6, GENTRY | PATRICIAN | CLERGY => 0.4, TOWN => 0.12, _ => 0.05 } && !me;
        let mut h = x.health as f32; let con = x.attr[CON] as f32;
        let goal = 62.0 + (con - 50.0) * 0.45 - (body - 45.0).max(0.0) * 0.75 - (x.cond.count_ones() * 6) as f32 + if x.class >= PATRICIAN { 7.0 } else if x.class == THRALL || x.occ == BEGGAR { -9.0 } else { 0.0 } + (pv.wage / pv.foodcost.max(1.0) / 2.5 - 1.0).clamp(-0.8, 1.0) * 5.0;
        if !me { if hung { h -= 5.0 + 9.0 * (1.0 - pv.ration); } else { h += (goal - h) * 0.14; } }
        let mut dead = 0u8;
        if x.ill > 0 && x.ill <= 7 { st.inf[x.ill as usize] += 1; }
        if !me {
            // resistance to some illnesses wears off
            if x.immune & 0b1110010 != 0 { let q = r.f(); if q < 0.035 { x.immune &= !(1 << FLU); } else if q < 0.085 { x.immune &= !(1 << FLUX); } else if q < 0.105 { x.immune &= !(1 << TYPHUS); } else if q < 0.107 { x.immune &= !(1 << PLAGUE); } }
            if x.ill > 0 {
                let d = x.ill;
                if d <= 7 {
                    let di = d as usize; let vuln = if d == SMALLPOX && body < 6.0 { 1.35 } else if d == MEASLES || d == FLUX { if body < 5.0 { 2.4 } else { 0.5 } } else { 1.0 } * if body > 50.0 { 1.35 } else { 1.0 };
                    let care = if st.bld & B_HOSPITAL != 0 { 0.92 } else { 1.0 };
                    if r.chance((CFR[di] * vuln * care * (1.35 - h / 140.0)).min(0.93)) { dead = d; } else { if x.immune >> d & 1 == 0 && (d == PLAGUE || d == SMALLPOX || d == TYPHUS || d == GREY) { note(i, M_ILL, d as u32); } x.immune |= 1 << d; if d == SMALLPOX && r.chance(0.5) { x.cond |= SCARRED; if r.chance(0.04) { x.cond |= BLIND; } } }
                    h -= 12.0;
                } else if r.chance(match d { AGUE => 0.02, WOUND => 0.13, _ => 0.06 }) { dead = d; }
                if x.illm > 0 { x.illm -= 1; } if x.illm == 0 { x.ill = 0; }
            } else if st.anyrisk != 0 {
                for d in 1..8 { let k = st.risk[d]; if k > 0.0 && x.immune >> d & 1 == 0 { let kk = if d == 7 && x.flags & GIFTED != 0 { k * 2.5 } else if x.class >= PATRICIAN { k * 0.75 } else { k }; if r.chance(kk) { x.ill = d as u8; x.illm = 1; break; } } }
            }
            if x.cond & CONSUMPTIVE != 0 && r.chance(0.018) { dead = C_CONSUMP; } if x.cond & LEPER != 0 && r.chance(0.008) { dead = C_LEPER; }
            // --- ordinary mortality
            let base = g.mort[(body as usize).min(129)]; let hf = 2.45 - h * 0.022; let mul = if h < 25.0 { hf + (25.0 - h) * 0.32 } else { hf.max(0.45) };
            if dead == 0 && r.f() < base * mul { dead = if hung || h < 12.0 && pv.ration < 0.95 { C_HUNGER } else if body < 1.0 { C_INFANT } else if body > 62.0 { C_AGE } else if r.chance(0.17) && body > 5.0 { if (x.occ == SAILOR || x.occ == FISHER) && r.chance(0.6) { C_DROWN } else { C_ACCIDENT } } else { C_ILL }; }
        }
        x.health = h.clamp(1.0, 100.0) as u8;
        if dead > 0 { kill(i, dead); continue; }
        // --- work and purse
        if body < 7.0 { continue; }
        let eff = if x.ill > 0 || x.flags & (LEVY | JAILED) != 0 { 0.0 } else { (0.55 + x.skill as f32 * 0.006 + x.attr[DIL] as f32 * 0.003) * (0.5 + (x.health as f32).min(60.0) / 120.0) * if x.preg > 6 { 0.5 } else { 1.0 } * if x.cond & (MAIMED | BLIND) != 0 { 0.6 } else { 1.0 } };
        st.work[x.occ as usize] += eff;
        if body >= 14.0 && !me && (x.spouse == NONE || !x.female() || x.occ != HOMEMAKER) {
            let mut inc = pv.inc[x.occ as usize] * eff * match x.class { THRALL => 0.25, SERF => 0.72, _ => 1.0 } + x.land * 0.0035 * pv.weather.min(1.2);
            if x.title == 0 { inc += x.wealth * if x.class == PATRICIAN { 0.0025 } else { 0.0008 }; }
            let head = !x.female() || x.spouse == NONE;
            let mouths = if head { 1.0 + if x.spouse != NONE { 0.5 } else { 0.0 } + if x.lastb as i32 > g.month - 120 || x.kids > 0 && body < 48.0 { x.kids.min(5) as f32 * 0.18 } else { 0.0 } } else { 0.4 };
            let base = pv.foodcost * 0.74 * mouths * match x.occ { MONK => 0.4, SERVANT | SOLDIER | SQUIRE => 0.65, _ => 1.0 }; let tax = inc * (pv.tax + 0.05);
            let style = (x.wealth - 400.0).max(0.0) * 0.006 + (inc - tax - base).max(0.0) * 0.72;
            let purse = if head { &mut x.wealth } else { &mut p(x.spouse).wealth };
            *purse += inc - tax - base - style; if *purse < 0.0 { *purse = 0.0; if r.chance(0.06) && x.health > 22 { x.health -= 1; } if x.occ == LABOURER && r.chance(0.006) { x.occ = BEGGAR; } }
            g.rl[pv.realm as usize].income += tax * 0.2;
        }
        // --- motherhood
        if x.flags & FEMALE != 0 && !me {
            if x.preg > 0 { x.preg += 1; if x.preg > 9 {
                let fa = if x.lover != NONE && x.spouse == NONE { x.lover } else { x.spouse }; let fa = if fa != NONE && p(fa).folk == x.folk && !p(fa).female() { fa } else { NONE };
                let danger = 0.012 * if x.health < 40 { 2.0 } else { 1.0 };
                if r.chance(0.035) { x.preg = 0; x.lastb = g.month as i16; note(i, M_STILL, 0); } else { let c = birth(i, fa); if r.chance(0.012) && x.flags & PLAYER == 0 && !(fa != NONE && p(fa).flags & PLAYER != 0) { birth(i, fa); } if fa != NONE && p(fa).flags & PLAYER != 0 { p(c).flags |= PINNED; } }
                if r.chance(danger) { kill(i, C_BIRTH); continue; } else if r.chance(0.012) { x.ill = FEVER; x.illm = 2; }
            } } else if body > 15.5 && body < 47.0 && x.cond & BARREN == 0 {
                let sp = x.spouse; let gap = g.month - x.lastb as i32;
                let ok = if sp != NONE { p(sp).sett == x.sett && p(sp).body() < 72.0 && p(sp).flags & (LEVY | JAILED) == 0 } else { x.lover != NONE && !p(x.lover).female() && x.flags & VOW == 0 && r.chance(0.15) };
                if ok && gap > 11 { let y = if body < 19.0 { 0.55 } else if body < 30.0 { 1.0 } else if body < 36.0 { 0.85 } else if body < 41.0 { 0.55 } else { 0.18 };
                    if r.chance(g.kidprob * (pv.land * 0.8 / pv.pop.max(1) as f32).powf(0.62).clamp(0.82, 1.75) * y * FOLKFERT[x.folk as usize] * rare[x.folk as usize] * (0.35 + x.health as f32 / 100.0) * if hung { 0.4 } else { 1.0 } * if gap < 22 { 0.5 } else { 1.0 }) { x.preg = 1; } }
            }
        }
        if me { continue; }
        // --- company: everyone meets someone
        if body >= 14.0 { social(i, body); }
        if !p(i).alive() { continue; }
        // --- birthdays
        if (g.month - x.birth as i32) % 12 == 0 { yearly(i, body, mon); }
    }
    for i in 0..g.s.len() { contagion(i); }
}
fn contagion(i: usize) {
    let g = w(); let r = rng(); let mon = g.month.rem_euclid(12); let st = &mut g.s[i]; let pv = &g.pv[st.prov as usize]; let pop = st.pop.max(1) as f32; st.anyrisk = 0;
    if st.bld & B_CLEAN != 0 && r.chance(1.0 / 72.0) { st.bld &= !B_CLEAN; }
    for d in 1..8usize {
        let n = st.inf[d] as f32; st.risk[d] = 0.0; if n == 0.0 { if d == 1 { st.bld &= !B_SHUT; } continue; }
        // a far-sighted lord shuts the gates against the pestilence
        if d == 1 && n > 3.0 && st.lord != NONE && st.bld & B_SHUT == 0 && p(st.lord).flags & PLAYER == 0 && p(st.lord).attr[INT] > 62 && r.chance(0.14) { st.bld |= B_SHUT; st.unrest = (st.unrest + 0.05).min(1.0); }
        let shut = d == 1 && st.bld & B_SHUT != 0;
        let warm = mon >= 4 && mon <= 9; let hard = 1.0 + (1.0 - pv.ration) * 2.0 + pv.dev;
        let season = match d as u8 { PLAGUE => if warm { 1.25 } else { 0.6 }, FLUX => hard * if warm { 1.3 } else { 0.7 }, TYPHUS => hard * if warm { 0.65 } else { 1.15 }, FLU => if warm { 0.6 } else { 1.3 }, _ => 1.0 };
        let dens = match st.kind { 3 => 1.15, 2 => 1.05, _ => 0.92 } * if st.bld & B_HOSPITAL != 0 { 0.93 } else { 1.0 } * if st.bld & B_CLEAN != 0 { 0.9 } else { 1.0 } * if shut { 0.6 } else { 1.0 };
        st.risk[d] = exp_r(BETA[d] * if d == 1 { g.plague_force * if g.month > g.plague_until { 0.55 } else { 1.0 } } else { 1.0 } * season * dens * n / pop) * if d as u8 == FLUX || d as u8 == TYPHUS { 0.6 } else { 1.0 }; st.anyrisk = 1;
        // carried along the roads and the sea lanes
        let go = if shut { 0.35 } else { 1.0 } * (n * match d as u8 { PLAGUE => 0.035, FLU => 0.10, SMALLPOX | MEASLES => 0.05, GREY => 0.025, _ => 0.012 } * (1.0 + st.kind as f32 * 0.4)).min(4.0);
        for _ in 0..r.round(go) {
            let t = if r.chance(0.7) { g.near[i][r.below(6) as usize] } else { let a = &g.adj[st.prov as usize]; if a.is_empty() { continue; } let e = a[r.below(a.len() as u32) as usize]; if e.2 && pv.port == 0 { continue; } let q = &g.pv[e.0 as usize]; if r.chance(0.6) { q.town } else { crate::estate::some_place(e.0 as usize) } };
            seed_ill(t, d as u8);
        }
        if d == 1 && n as u32 > 40 && st.kind >= 2 && r.chance(0.1) { event(E_EPIDEMIC, 1, i as u32, d as u32, n as u32, 0); }
    }
}
pub fn seed_ill(s: u16, d: u8) { for _ in 0..4 { let c = neighbour(s); if c != NONE && p(c).ill == 0 && p(c).immune >> d & 1 == 0 && p(c).flags & PLAYER == 0 { p(c).ill = d; p(c).illm = 1; w().s[s as usize].inf[d as usize] += 1; return; } } }

pub fn acceptable(f: u32, m: u32) -> bool {
    let (x, y) = (p(f), p(m)); if x.folk != y.folk || !y.alive() || !x.alive() || y.spouse != NONE || x.spouse != NONE || (y.flags | x.flags) & (VOW | JAILED | PLAYER) != 0 || kin(f, m) { return false; }
    let r = rng(); let (a, b) = (x.body(), y.body());
    if b < 17.0 || b - a > 9.0 + r.f() * 16.0 || a - b > 4.0 + r.f() * 5.0 { return false; }
    let rk = |c: u8| match c { THRALL => 0, SERF => 1, FREE => 2, TOWN => 2, PATRICIAN => 4, CLERGY => 3, GENTRY => 5, _ => 6 };
    let dc = (rk(x.class) - rk(y.class)) as i32; if dc.abs() > 1 && !r.chance(0.05) { return false; }
    if x.faith != y.faith && !r.chance(creed(x.faith as usize).tol * 0.5) { return false; }
    if y.occ == BEGGAR && !r.chance(0.1) { return false; }
    // a match needs a livelihood
    if y.class <= TOWN && y.wealth < 25.0 && !r.chance(0.45) { return false; }
    affinity(f, m) + (r.f() * 50.0) as i32 > 14
}
fn social(i: u32, body: f32) {
    let g = w(); let x = p(i); let r = rng();
    // courtship: women of marrying age look over the unmarried men nearby
    if x.flags & FEMALE != 0 && x.spouse == NONE && x.flags & VOW == 0 && body < 46.0 {
        let k = &CULTS[x.culture as usize]; let ready = if k.folk == 0 { k.wed } else { 18.0 + (k.wed - 18.0) * AGEING[k.folk as usize] };
        let v = &g.pv[g.s[x.sett as usize].prov as usize]; let land = 1.15 * (v.land * 0.8 / v.pop.max(1) as f32).sqrt().clamp(0.9, 1.7) - (1.0 - v.ration) * 2.0;
        if body > ready - 3.0 && r.chance(if body > ready { 0.16 } else { 0.035 } * land * if x.flags & WIDOWED != 0 { 0.45 } else { 1.0 }) {
            for t in 0..3 {
                let s = if t < 2 { x.sett } else { g.near[x.sett as usize][r.below(6) as usize] };
                let l = if x.class >= GENTRY && x.class != CLERGY { &g.nobles_m } else { &g.single_m[s as usize] };
                if l.is_empty() { continue; } let m = l[r.below(l.len() as u32) as usize];
                if acceptable(i, m) { wed(i, m); return; }
            }
        }
    }
    if !r.chance(0.07) { return; }
    let o = if x.lover != NONE && r.chance(0.3) { x.lover } else { neighbour(x.sett) }; if o == NONE || o == i { return; }
    let y = p(o); if y.body() < 14.0 || y.flags & PLAYER != 0 { return; }
    let a = affinity(i, o) + (r.gauss() * 12.0) as i32;
    if a > 22 && x.friend == NONE { x.friend = o; note(i, M_FRIEND, x.sett as u32); x.mood = (x.mood + 6).min(100); if y.friend == NONE { y.friend = i; } }
    else if a < -26 && x.rival == NONE && x.rival != o { x.rival = o; note(i, M_ENEMY, x.sett as u32); if y.rival == NONE { y.rival = i; note(o, M_ENEMY, x.sett as u32); } if x.friend == o { x.friend = NONE; } if y.friend == i { y.friend = NONE; } }
    // love, wise or not
    if a > 16 && x.female() != y.female() && x.lover == NONE && y.lover == NONE && x.folk == y.folk && !kin(i, o) && x.spouse != o && (body - y.body()).abs() < 12.0 && body < 50.0 {
        let pr = if x.spouse == NONE && y.spouse == NONE { 0.35 } else if x.mood < 40 || x.traits >> 5 & 1 == 1 { 0.05 } else { 0.012 };
        if r.chance(pr) && (x.flags | y.flags) & VOW == 0 { x.lover = o; y.lover = i; note(i, M_LOVE, (x.spouse != NONE) as u32); note(o, M_LOVE, (y.spouse != NONE) as u32); x.mood = (x.mood + 10).min(100); }
    } else if x.lover == o && x.spouse == NONE && y.spouse == NONE && x.folk == y.folk && r.chance(0.35) && (x.flags | y.flags) & (VOW | JAILED | PLAYER) == 0 && !kin(i, o) { wed(i, o); }
    else if x.lover != NONE && r.chance(0.12) { let l = x.lover; x.lover = NONE; note(i, M_HEART, 0); if p(l).lover == i { p(l).lover = NONE; note(l, M_HEART, 1); } }
    // quarrels
    if x.rival != NONE && p(x.rival).alive() && x.attr[TEM] > 55 && r.chance(0.05) && p(x.rival).flags & PLAYER == 0 {
        let v = x.rival; if p(v).sett == x.sett { let duel = x.class >= GENTRY && p(v).class >= GENTRY; let win = x.arms as f32 + x.attr[STR] as f32 + r.f() * 80.0 > p(v).arms as f32 + p(v).attr[STR] as f32 + r.f() * 80.0;
            let (lose, by) = if win { (v, i) } else { (i, v) }; let big = p(lose).title >= 2; kill(lose, if duel { C_DUEL } else { C_MURDER }); if big { event(E_MURDER, 2, lose, by, 0, 0); }
            if !duel && r.chance(0.5) { if r.chance(0.6) { try_kill(by, C_EXEC); } else { p(by).flags |= WANTED; p(by).occ = OUTLAW; } } p(by).rival = NONE; if p(by).alive() { note(by, M_KILL, duel as u32); } }
    }
    // theft
    if (x.occ == THIEF || x.occ == OUTLAW) && r.chance(0.8) { let v = y; let take = (v.wealth * 0.08).min(300.0); v.wealth -= take; x.wealth += take; if take > 60.0 { note(o, M_THEFT, (take / 10.0) as u32); } let guard = g.s[x.sett as usize].occn[GUARD as usize] as f32 / g.s[x.sett as usize].pop.max(1) as f32;
        if r.chance(0.06 + guard * 4.0) { x.rep = x.rep.saturating_sub(20); let k = r.f(); if k < 0.3 { try_kill(i, C_EXEC); } else if k < 0.5 { x.cond |= MAIMED; x.occ = BEGGAR; note(i, M_COURT, 1); } else { x.occ = LABOURER; note(i, M_COURT, 0); } } }
}

/// What a settlement of each kind needs, as a share of its working people
fn needs(kind: u8, spec: u8, o: u8, sick: bool) -> f32 {
    let t = kind >= 2;
    match o {
        FARMER => if t { if kind == 3 { 0.10 } else { 0.24 } } else { match spec { 0 => 0.78, 1 => 0.38, 2 => 0.36, 3 => 0.42, 4 => 0.36, 5 => 0.36, _ => 0.52 } },
        HERDER => if t { 0.02 } else if spec == 4 { 0.46 } else { 0.085 }, FISHER => if spec == 1 { 0.40 } else if t { 0.02 } else { 0.002 }, WOODCUTTER => if spec == 3 { 0.32 } else if t { 0.004 } else { 0.014 },
        MINER => if spec == 2 { 0.44 } else { 0.0 }, SALTER => if spec == 5 { 0.42 } else { 0.0 }, HUNTER => if spec == 3 { 0.05 } else if t { 0.0 } else { 0.006 },
        MILLER => if t { 0.008 } else { 0.007 }, BAKER => if t { 0.030 } else { 0.0 }, BREWER => if spec == 6 { 0.26 } else if t { 0.040 } else { 0.012 }, SMITH => if t { 0.040 } else { 0.013 }, CARPENTER => if t { 0.034 } else { 0.007 }, MASON => if t { 0.024 } else { 0.001 },
        WEAVER => if t { 0.135 } else { 0.022 }, TAILOR => if t { 0.034 } else { 0.0 }, TANNER => if t { 0.022 } else { 0.002 }, POTTER => if t { 0.014 } else { 0.002 }, BUTCHER => if t { 0.020 } else { 0.0 }, MERCHANT => if kind == 3 { 0.035 } else if t { 0.026 } else { 0.0 }, PEDLAR => 0.006,
        INNKEEPER => if t { 0.014 } else { 0.003 }, SAILOR => if t { 0.025 } else if spec == 1 { 0.05 } else { 0.0 }, SERVANT => if t { 0.085 } else { 0.018 }, LABOURER => if t { 0.12 } else { 0.045 }, SOLDIER => if t { 0.022 } else { 0.001 }, GUARD => if t { 0.018 } else { 0.0015 },
        PRIEST => if t { 0.010 } else { 0.005 }, SCHOLAR => if kind == 3 { 0.004 } else if t { 0.001 } else { 0.0 }, SCRIBE => if t { 0.010 } else { 0.0 }, PHYSICIAN => if t { 0.004 } else { 0.0 }, APOTHECARY => if t { 0.004 } else { 0.0 }, MIDWIFE => 0.004, MINSTREL => if t { 0.004 } else { 0.0005 },
        JEWELLER => if kind == 3 { 0.016 } else if t { 0.007 } else { 0.0 }, ARMOURER => if kind == 3 { 0.010 } else if t { 0.005 } else { 0.0 }, BANKER => if kind == 3 { 0.002 } else { 0.0 }, STEWARD => 0.003, SHIPWRIGHT => if t { 0.008 } else { 0.0 }, GRAVEDIGGER => if sick { 0.006 } else { 0.0015 }, EXECUTIONER => if kind == 3 { 0.0003 } else { 0.0 },
        THIEF => if t { 0.006 } else { 0.001 }, BEGGAR => if t { 0.008 } else { 0.001 }, HEDGE => 0.0008, _ => 0.0,
    }
}
fn womens(o: u8) -> f32 { match o { FARMER => 0.75, HERDER => 0.5, WEAVER => 2.0, BREWER => 1.4, SERVANT => 1.8, MIDWIFE => 8.0, INNKEEPER => 0.7, TAILOR => 1.0, BAKER => 0.5, PEDLAR => 0.5, HEDGE => 2.0, BEGGAR => 1.0, FISHER => 0.25, LABOURER => 0.5, APOTHECARY => 0.5, SALTER => 0.5, MINSTREL => 0.6, THIEF => 0.4, MERCHANT => 0.2, _ => 0.03 } }
pub fn choose_work(i: u32) {
    let g = w(); let r = rng(); let x = p(i); let st = &mut g.s[x.sett as usize]; let pv = &g.pv[st.prov as usize]; let old = x.occ;
    let fem = x.female(); let k = &CULTS[x.culture as usize]; let adults = st.pop as f32 * 0.54;
    let new = if x.title == 3 { RULER } else if x.title > 0 { LORD }
        else if x.class == THRALL { if r.chance(0.55) { THRALLW } else { SERVANT } }
        else if x.flags & GIFTED != 0 && r.chance(0.6) { if creed(st.faith as usize).witch > 0.5 && x.class < TOWN { HEDGE } else { MAGE } }
        else if x.class >= GENTRY && x.class != CLERGY { let q = r.f(); if fem { if q < 0.12 && creed(x.faith as usize).celib { x.flags |= VOW; MONK } else { COURTIER } } else if q < 0.17 && x.attr[PIE] > 45 { if creed(x.faith as usize).celib { x.flags |= VOW; } if r.chance(0.25) { BISHOP } else { PRIEST } } else if q < 0.62 { if x.body() < 19.0 { SQUIRE } else { KNIGHT } } else if q < 0.7 { SCHOLAR } else { COURTIER } }
        else if x.attr[PIE] > 62 && r.chance(if st.bld & B_ABBEY != 0 { 0.10 } else { 0.022 }) { x.flags |= VOW; MONK }
        else if fem && x.spouse != NONE && r.chance((0.62 - k.women * 0.5).max(0.05)) { HOMEMAKER }
        else {
            let fo = if fem { x.mother } else { x.father }; let fo = if fo != NONE { p(fo).occ } else { 0 };
            let sick = st.anyrisk != 0; let mut wt = [0f32; NOCC]; let mut sum = 0.0; let wage = pv.wage.max(1.0);
            for o in 1..NOCC as u8 { let t = needs(st.kind, st.spec, o, sick); if t == 0.0 { continue; }
                if x.class == SERF && !matches!(o, FARMER | HERDER | FISHER | WOODCUTTER | MINER | MILLER | SMITH | WEAVER | SERVANT | LABOURER | BREWER | SALTER | CARPENTER | MIDWIFE | HEDGE) { continue; }
                let pay = (pv.inc[o as usize] / wage).clamp(0.35, 2.6); let want = t * adults * pay.powf(0.8); let want = if o == FARMER { want * (pv.price[GRAIN] / BASE[GRAIN]).clamp(0.6, 2.5).sqrt() } else { want }; let mut q = (want - st.occn[o as usize] as f32).max(0.0) + want * 0.06;
                q *= if fem { womens(o) * k.women * 1.6 } else { 1.0 }; if o == fo { q *= 3.5; }
                q *= match o { PRIEST => (x.attr[PIE] as f32 / 45.0).powi(3) * if fem && !creed(x.faith as usize).women { 0.0 } else { 1.0 }, SCHOLAR | SCRIBE | PHYSICIAN | BANKER => (x.attr[INT] as f32 / 50.0).powi(3) * if x.flags & LITERATE != 0 { 3.0 } else { 0.1 }, SOLDIER | GUARD => (x.attr[BRA] as f32 / 50.0).powi(2), THIEF => (1.6 - x.attr[HON] as f32 / 50.0).max(0.02), MERCHANT => x.attr[CHA] as f32 / 50.0, MINER | MASON | LABOURER => 0.4 + x.attr[STR] as f32 / 85.0, MINSTREL => (x.attr[CHA] as f32 / 50.0).powi(3), _ => 1.0 };
                wt[o as usize] = q; sum += q; }
            if sum <= 0.0 { LABOURER } else { let mut t = r.f() * sum; let mut o = 1; for z in 1..NOCC { t -= wt[z]; if t <= 0.0 { o = z; break; } } o as u8 }
        };
    if new != old { x.occ = new; note(i, M_WORK, new as u32); st.occn[old as usize] = st.occn[old as usize].saturating_sub(1); st.occn[new as usize] += 1; if old != CHILD && old != SQUIRE { x.skill = x.skill / 3 + 8; } else { x.skill = (8.0 + x.attr[INT] as f32 * 0.12) as u8; } if new == PRIEST || new == MONK || new == BISHOP { if x.class < GENTRY { x.class = CLERGY; } if creed(x.faith as usize).celib && x.spouse == NONE { x.flags |= VOW; } if r.chance(0.8) { x.flags |= LITERATE; } } }
}
fn yearly(i: u32, body: f32, _mon: i32) {
    let g = w(); let x = p(i); let r = rng(); let st = &g.s[x.sett as usize]; let pv = &g.pv[st.prov as usize]; let a = x.age();
    // schooling
    if a >= 7 && a < 14 { let l = match x.class { NOBLE => 7.0, GENTRY | PATRICIAN => 5.5, TOWN => 1.6, _ => 0.35 } + if st.bld & B_SCHOOL != 0 { 1.2 } else { 0.0 }; x.learn = (x.learn as f32 + l * r.f() * 1.6 * x.attr[INT] as f32 / 50.0).min(100.0) as u8; if x.learn > 14 { if x.flags & LITERATE == 0 { note(i, M_READ, 0); } x.flags |= LITERATE; } if x.class >= GENTRY && !x.female() { x.arms = (x.arms + 4 + r.below(4) as u8).min(60); } return; }
    if body < 14.0 { return; }
    if x.occ == CHILD { choose_work(i); return; }
    if x.occ == SQUIRE && body > 20.0 { x.occ = KNIGHT; note(i, M_WORK, KNIGHT as u32); x.arms = (x.arms as u32 + 8).min(90) as u8; }
    // practice makes perfect, age dulls it
    if body < 55.0 { if x.skill < 95 && r.f() * 100.0 < 95.0 - x.skill as f32 { x.skill += 1 + (x.attr[DIL] > 60) as u8; } } else if x.skill > 10 { x.skill -= 1; }
    if matches!(x.occ, SOLDIER | KNIGHT | GUARD | ADVENTURER | OUTLAW) && x.arms < 95 { x.arms += r.below(3) as u8; }
    if matches!(x.occ, SCHOLAR | PRIEST | MONK | SCRIBE | MAGE | PHYSICIAN) && x.learn < 97 { x.learn += r.below(3) as u8; }
    let was = x.cond;
    // chronic illness
    let town = st.kind >= 2; if r.chance(if town { 0.0022 } else { 0.0009 }) { x.cond |= CONSUMPTIVE; } if r.chance(0.00022) { x.cond |= LEPER; } if r.chance(0.0006) { x.cond |= match r.below(4) { 0 => BLIND, 1 => LAME, 2 => MAIMED, _ => MAD }; }
    if g.geo.biome[st.cell as usize] == MARSH && r.chance(0.25) { x.ill = AGUE; x.illm = 3; }
    if x.female() && body < 30.0 && r.chance(0.003) { x.cond |= BARREN; }
    if was != x.cond && (was ^ x.cond) & BARREN == 0 { note(i, M_HURT, (was ^ x.cond) as u32); }
    if pv.ration < 0.8 && x.class < GENTRY { note(i, M_HUNGER, 0); }
    if x.mood < 55 { x.mood += 5; } else if x.mood > 65 { x.mood -= 3; }
    if x.mood < 8 && r.chance(0.02) { kill(i, C_GRIEF); return; }
    if x.flags & JAILED != 0 && r.chance(0.5) { x.flags &= !JAILED; }
    if body > 63.0 && x.title == 0 && x.occ != RETIRED && x.class != CLERGY && r.chance(0.16) { x.occ = RETIRED; note(i, M_WORK, RETIRED as u32); }
    if x.title > 0 { return; }
    // changes of trade
    let poor = x.wealth < 30.0 && x.class <= TOWN;
    if x.occ != RETIRED && x.class != CLERGY && x.class < GENTRY && r.chance(if x.occ == BEGGAR || x.occ == OUTLAW { 0.22 } else if x.occ == HOMEMAKER && x.spouse == NONE { 0.6 } else if poor { 0.07 } else { 0.018 }) { choose_work(i); }
    if x.occ == KNIGHT && x.spouse == NONE && x.attr[BRA] > 60 && r.chance(0.02) || x.class <= TOWN && x.attr[BRA] > 78 && x.attr[AMB] > 60 && body < 30.0 && r.chance(0.02) { x.occ = ADVENTURER; note(i, M_WORK, ADVENTURER as u32); }
    // rising and falling
    let rank = |c: u8| match c { THRALL => 0, SERF => 1, CLERGY => 3, FREE => 2, TOWN => 3, PATRICIAN => 4, c => c }; let stood = x.class;
    match x.class {
        THRALL => if r.chance(0.010) { x.class = FREE; choose_work(i); },
        SERF => { let labour_short = (1.25 - pv.pop as f32 / (pv.land * 0.82)).clamp(0.05, 0.9); if r.chance(0.0045 * labour_short * 4.0 * (1.4 - g.rl[pv.realm as usize].serf as f32 / 100.0)) || x.wealth > 900.0 && r.chance(0.25) { x.wealth *= 0.6; x.class = FREE; } }
        FREE => { if town && r.chance(0.12) { x.class = TOWN; } else if x.wealth < 6.0 && g.rl[pv.realm as usize].serf > 20 && !town && r.chance(0.02) { x.class = SERF; x.land = 0.0; } else if x.wealth > 700.0 && r.chance(0.2) { let b = x.wealth * 0.4; x.wealth -= b; x.land += b; } }
        TOWN => { if x.wealth + x.land > 5500.0 && r.chance(0.12) { x.class = PATRICIAN; } else if !town && r.chance(0.2) { x.class = FREE; } }
        PATRICIAN => { if x.wealth + x.land < 1800.0 && r.chance(0.2) { x.class = TOWN; } else if x.wealth > 60000.0 && r.chance(0.02) { x.class = GENTRY; event(E_ENNOBLE, 0, i, 0, 0, 0); } else if r.chance(0.15) { let b = x.wealth * 0.25; x.wealth -= b; x.land += b; } }
        GENTRY => if x.wealth < 250.0 && x.land < 2500.0 && r.chance(0.12) { x.class = FREE; },
        _ => {}
    }
    if stood != x.class { note(i, if rank(x.class) > rank(stood) { M_RISE } else { M_FALL }, x.class as u32 | (stood as u32) << 4); }
    // moving: to market towns, away from hunger and war, or for love of the road
    if !x.female() || x.spouse == NONE {
        let bad = (1.0 - pv.ration) * 0.5 + pv.dev * 0.12 + st.unrest * 0.02 + if st.menace > 0 { 0.03 } else { 0.0 } + if st.pop as f32 > st.cap * 1.15 { 0.02 } else { 0.0 };
        let go = if x.spouse == NONE { 0.03 } else { 0.008 } * if x.class == SERF { 0.35 } else if x.class == THRALL { 0.0 } else { 1.0 } * if body > 40.0 { 0.3 } else { 1.0 } + bad * if x.class == SERF { 0.5 } else { 1.0 };
        if r.chance(go) {
            let mut best = (0.0f32, x.sett);
            for t in 0..5 { let c = if t < 2 { pv.town } else if t < 4 { g.near[x.sett as usize][r.below(6) as usize] } else { let a = &g.adj[st.prov as usize]; if a.is_empty() { continue; } let to = a[r.below(a.len() as u32) as usize].0 as usize; if r.chance(0.5) { g.pv[to].town } else { crate::estate::some_place(to) } };
                if c == x.sett { continue; } let z = &g.s[c as usize]; let q = &g.pv[z.prov as usize];
                let room = (z.cap * if z.kind >= 2 { 1.25 } else { 1.1 } / z.pop.max(8) as f32).min(4.0);
                let v = r.f() * room * room * q.ration * (1.0 - q.dev * 0.8) * if z.kind >= 2 { 1.35 } else { 1.0 } * if z.culture == x.culture { 1.0 } else { 0.5 } * if z.menace > 0 { 0.4 } else { 1.0 } * (q.wage / pv.wage.max(1.0)).clamp(0.5, 2.0);
                if v > best.0 { best = (v, c); } }
            if best.1 != x.sett && best.0 > 0.35 { if x.class == SERF { x.class = FREE; } move_house(i, best.1); if g.s[best.1 as usize].kind != st.kind || g.s[best.1 as usize].spec != st.spec { choose_work(i); } }
        }
    }
    // faith: neighbours, preachers and the law of the land all pull
    let prayed = x.faith; let tol = creed(x.faith as usize).tol; let sf = g.s[x.sett as usize].faith; let rf = g.rl[pv.realm as usize].faith; let pr = 1.0 - g.rl[pv.realm as usize].tol as f32 / 100.0;
    if x.faith != sf && r.chance(0.022 + tol * 0.02) { x.faith = sf; } else if x.faith != rf && x.class != CLERGY && r.chance((0.004 + pr * 0.02) * (1.2 - x.attr[PIE] as f32 / 90.0).max(0.05)) { x.faith = rf; }
    if prayed != x.faith { note(i, M_FAITH, x.faith as u32); }
    let c = st.culture; if x.culture != c && CULTS[c as usize].folk == x.folk && a < 30 && r.chance(0.015) { x.culture = c; }
}
/// Drop the long dead so that memory stays bounded. `remap[old] = new` lets the game follow its ids.
pub fn compact(keep_months: i32) {
    let g = w(); let n = g.p.len(); let mut keep = vec![false; n]; let before = std::mem::take(&mut g.remap);
    for i in 0..n { let x = &g.p[i]; keep[i] = x.alive() || x.flags & PINNED != 0 || g.month - (x.death as i32) < keep_months; }
    g.remap.clear(); g.remap.resize(n, NONE); let mut k = 0u32; for i in 0..n { if keep[i] { g.remap[i] = k; k += 1; } }
    // unlink dropped children from the sibling chains before anything moves
    for i in 0..n { if !keep[i] { continue; } let f = g.p[i].female(); let nx = |c: u32| if c == NONE { NONE } else if f { g.p[c as usize].sibm } else { g.p[c as usize].sibf };
        let mut c = g.p[i].child; while c != NONE && !keep[c as usize] { c = nx(c); } let mut chain = vec![]; let head = c; while c != NONE { chain.push(c); c = nx(c); while c != NONE && !keep[c as usize] { c = nx(c); } }
        g.p[i].child = head; for z in 0..chain.len() { let t = chain.get(z + 1).copied().unwrap_or(NONE); let q = &mut g.p[chain[z] as usize]; if f { q.sibm = t; } else { q.sibf = t; } } }
    let m = |v: u32, t: &Vec<u32>| if v == NONE { NONE } else { t[v as usize] };
    for i in 0..n { if keep[i] { let mut x = g.p[i]; let t = &g.remap; x.mother = m(x.mother, t); x.father = m(x.father, t); x.spouse = m(x.spouse, t); x.child = m(x.child, t); x.friend = m(x.friend, t); x.rival = m(x.rival, t); x.lover = m(x.lover, t);
        // siblings through a forgotten parent are forgotten too
        x.sibf = if x.father == NONE { NONE } else { m(x.sibf, t) }; x.sibm = if x.mother == NONE { NONE } else { m(x.sibm, t) }; g.p[t[i] as usize] = x; } }
    g.p.truncate(k as usize);
    for v in &mut g.live { *v = g.remap[*v as usize]; } for a in &mut g.armies { for v in a.iter_mut() { *v = g.remap[*v as usize]; } a.retain(|&v| v != NONE); }
    for z in &mut g.s { z.lord = m(z.lord, &g.remap); } for z in &mut g.pv { z.lord = m(z.lord, &g.remap); } for z in &mut g.rl { z.ruler = m(z.ruler, &g.remap); }
    for e in &mut g.ev { if matches!(e.kind, E_RULER | E_WED | E_DEATH | E_LORD | E_MURDER | E_ENNOBLE | E_SLAIN | E_HEAD | E_SEAT) { e.a = m(e.a, &g.remap); if matches!(e.kind, E_WED | E_MURDER) { e.b = m(e.b, &g.remap); } } else if e.kind == E_REFORM { e.c = m(e.c, &g.remap); } else if e.kind == E_PLACE || e.kind == E_ACT && e.a == 20 { e.b = m(e.b, &g.remap); } }
    g.player = m(g.player, &g.remap); for h in &mut g.heads { *h = m(*h, &g.remap); } for c in &mut g.council { for h in c { *h = m(*h, &g.remap); } }
    g.poll.last[1] = m(g.poll.last[1], &g.remap); g.poll.back = m(g.poll.back, &g.remap); for v in &mut g.inherit { *v = m(*v, &g.remap); } g.inherit.retain(|&v| v != NONE); for c in &mut g.covens { c.lead = m(c.lead, &g.remap); } crate::annals::renumber(|i| m(i, &w().remap)); for t in &mut g.retinues { t.who = m(t.who, &g.remap); }
    // several passes in one month act as one
    if !before.is_empty() { let now = std::mem::take(&mut g.remap); g.remap = before.iter().map(|&v| if v == NONE { NONE } else { now[v as usize] }).collect(); }
    reindex();
}
