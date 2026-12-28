//! Lords, rulers, succession, war, rebellion, faith, monsters and the yearly record.
use crate::defs::*;
use crate::people::*;
use crate::util::*;
use crate::world::*;

fn set_title(i: u32, t: u8, id: u16) { let x = p(i); if t > x.title { crate::people::note(i, M_TITLE, t as u32); } if t >= x.title { x.title = t; x.tid = id; } x.occ = if x.title == 3 { RULER } else { LORD }; x.flags &= !(VOW | WANTED | EXILE | JAILED); if t >= 2 { x.flags |= PINNED; } if x.class < GENTRY || x.class == CLERGY && t == 1 { x.class = GENTRY; } if t >= 2 { x.class = NOBLE; } }
/// After losing or gaining land, work out the highest title somebody still holds.
pub fn refresh_title(i: u32) {
    if i == NONE || !p(i).alive() { return; } let g = w(); let x = p(i); x.title = 0; x.tid = 0xFFFF;
    for (k, r) in g.rl.iter().enumerate() { if r.alive == 1 && r.ruler == i { x.title = 3; x.tid = k as u16; } }
    if x.title == 0 { for (k, v) in g.pv.iter().enumerate() { if v.lord == i { x.title = 2; x.tid = k as u16; break; } } }
    if x.title == 0 { for (k, v) in g.s.iter().enumerate() { if v.lord == i { x.title = 1; x.tid = k as u16; break; } } }
    x.occ = match x.title { 3 => RULER, 0 => if x.occ == LORD || x.occ == RULER { if x.female() { COURTIER } else { KNIGHT } } else { x.occ }, _ => LORD };
}
pub fn give_sett(s: u16, i: u32) { let o = w().s[s as usize].lord; w().s[s as usize].lord = i; refresh_title(o); if i != NONE { set_title(i, 1, s); } }
/// A county comes with its chief town, and that is where its lord lives.
pub fn give_prov(q: u16, i: u32) {
    let v = &mut w().pv[q as usize]; let (o, t) = (v.lord, v.town); v.lord = i; let z = &mut w().s[t as usize]; let k = z.lord; if i != NONE || k == o { z.lord = i; }
    for h in [o, k] { if h != i { refresh_title(h); } } if i != NONE { set_title(i, 2, q); if p(i).title == 2 && p(i).tid == q { crate::estate::seat(i, t); } }
}
pub fn crown(r: u8, i: u32) {
    let g = w(); let o = g.rl[r as usize].ruler; g.rl[r as usize].ruler = i; if o != i { refresh_title(o); }
    if i != NONE { set_title(i, 3, r as u16); let c = g.pv[g.rl[r as usize].capital as usize].town; if p(i).sett != c && p(i).flags & PLAYER == 0 { let t = p(i).title; p(i).title = 0; move_house(i, c); p(i).title = t; } if p(i).wealth < 20000.0 { p(i).wealth += 20000.0; } g.rl[r as usize].player = (p(i).flags & PLAYER != 0) as u8; }
}
/// Somebody of standing to raise to a title: the best of the locals, or a new house if there is nobody.
fn candidate(s: u16, min: u8, not: u32) -> u32 {
    let g = w(); let (a, b) = (g.rs[s as usize] as usize, g.rs[s as usize + 1] as usize); let mut best = (0i32, NONE);
    for &i in &g.res[a..b] { let x = p(i); if !x.alive() || x.sett != s || i == not || x.title > 0 || x.flags & (PLAYER | JAILED) != 0 || x.body() < 19.0 || x.body() > 60.0 || x.class == THRALL { continue; }
        let sc = match x.class { NOBLE => 120, GENTRY => 90, PATRICIAN => 45, CLERGY => 5, TOWN | FREE => 15, _ => 0 } + x.attr[CHA] as i32 / 4 + x.attr[AMB] as i32 / 3 + x.arms as i32 / 4 + if x.female() { -45 } else { 0 } + if x.flags & VOW != 0 { -80 } else { 0 } + (rng().f() * 30.0) as i32;
        if x.class >= min && sc > best.0 { best = (sc, i); } }
    if best.1 != NONE { let x = p(best.1); if x.class < GENTRY { x.class = GENTRY; event(E_ENNOBLE, 0, best.1, 0, 0, 0); } if x.surname < 50000 && min > 0 { x.surname = noble_surname(x.culture); } x.wealth = x.wealth.max(2500.0); x.land = x.land.max(9000.0); }
    best.1
}
pub fn initial_titles() {
    reindex(); let g = w();
    for r in 0..g.rl.len() { let c = g.pv[g.rl[r].capital as usize].town; let i = cand0(c); if i != NONE { crown(r as u8, i); p(i).wealth = p(i).wealth.max(80000.0); p(i).land = p(i).land.max(150000.0); let f = g.rl[r].gov == 3; if f { p(i).flags |= VOW; } } }
    for q in 0..g.pv.len() { if g.rl[g.pv[q].realm as usize].capital == q as u16 { g.pv[q].lord = g.rl[g.pv[q].realm as usize].ruler; continue; } let i = cand0(g.pv[q].town); if i != NONE { give_prov(q as u16, i); p(i).wealth = p(i).wealth.max(25000.0); p(i).land = p(i).land.max(60000.0); } }
    for s in 0..g.s.len() { let q = g.s[s].prov as usize; if g.pv[q].town == s as u16 { g.s[s].lord = g.pv[q].lord; continue; } let i = cand0(s as u16); if i != NONE { give_sett(s as u16, i); } }
}
fn cand0(s: u16) -> u32 { let i = candidate(s, GENTRY, NONE); if i != NONE { i } else { candidate(s, 0, NONE) } }

fn old_enough(i: u32) -> bool { p(i).alive() && p(i).flags & (VOW | EXILE) == 0 }
/// Children in order of the law, each standing before their own line.
fn line(i: u32, law: u8, depth: u32, out: &mut Vec<u32>) {
    if depth > 3 { return; } let mut c = children(i); c.sort_by_key(|&k| p(k).birth);
    match law { 0 | 2 | 3 => c.sort_by_key(|&k| p(k).female()), 4 => c.sort_by_key(|&k| !p(k).female()), _ => {} }
    for k in c { if p(k).flags & BASTARD != 0 { continue; } if old_enough(k) { out.push(k); } line(k, law, depth + 1, out); if out.len() > 12 { return; } }
}
pub fn heir(i: u32, law: u8) -> u32 {
    let mut v = vec![]; line(i, law, 0, &mut v);
    if law == 3 { let mut a: Vec<u32> = siblings(i).into_iter().chain(v.iter().cloned()).filter(|&k| old_enough(k) && !p(k).female()).collect(); a.sort_by_key(|&k| p(k).birth); if let Some(&k) = a.first() { return k; } }
    if let Some(&k) = v.iter().find(|&&k| k != i) { return k; }
    let mut s = siblings(i); s.sort_by_key(|&k| (p(k).female(), p(k).birth)); for k in &s { if old_enough(*k) { return *k; } }
    for k in s { let mut v = vec![]; line(k, law, 1, &mut v); if let Some(&k) = v.first() { return k; } }
    for m in [p(i).father, p(i).mother] { if m != NONE { for k in siblings(m) { if old_enough(k) && p(k).body() < 60.0 { return k; } let mut v = vec![]; line(k, law, 2, &mut v); if let Some(&k) = v.first() { return k; } } } }
    NONE
}
fn succession() {
    let g = w(); if g.poll.realm != 255 && g.rl[g.poll.realm].alive == 0 { g.poll.realm = 255; } if g.inherit.is_empty() { return; } let list = std::mem::take(&mut g.inherit);
    for i in list {
        for r in 0..g.rl.len() { if g.rl[r].alive == 1 && (g.rl[r].ruler == i || g.poll.realm == r && g.poll.dead == i) {
            if crate::election::wait(r, i) { continue; }
            let law = g.rl[r].law; let mut h = if g.rl[r].gov == 3 || g.rl[r].gov == 2 { NONE } else { heir(i, law) };
            if law == 2 || h == NONE { // an election among the great lords, or a scramble
                let v = crate::election::vote(r, i); if v != NONE { h = v; } else if h == NONE { let c = g.pv[g.rl[r].capital as usize].town; h = candidate(c, 0, i); }
            }
            let smooth = h != NONE && (p(h).father == i || p(h).mother == i) && p(h).body() > 16.0;
            if h != NONE && p(h).title == 3 && p(h).tid as usize != r && g.rl[p(h).tid as usize].alive == 1 { // the heir already wears a crown: a union
                let into = p(h).tid as usize; event(E_UNION, 3, into as u32, r as u32, h, 0); for v in &mut g.pv { if v.realm as usize == r { v.realm = into as u8; v.unrest += 0.15; } } fall(r); continue;
            }
            g.rl[r].ruler = NONE; if h != NONE { crown(r as u8, h); } let x = &mut g.rl[r]; x.legit = if smooth { 0.85 } else { 0.5 }; x.stability -= if smooth { 0.05 } else { 0.25 }; for o in 0..MAXR { x.opin[o] = (x.opin[o] as f32 * 0.6) as i8; }
            event(E_RULER, 2, h, r as u32, i, smooth as u32);
        } }
        for q in 0..g.pv.len() { if g.pv[q].lord == i { let law = g.rl[g.pv[q].realm as usize].law; let r = g.pv[q].realm as usize; if g.rl[r].capital == q as u16 && g.poll.realm == r { g.pv[q].lord = NONE; continue; } if g.rl[r].capital == q as u16 && g.rl[r].ruler != NONE { g.pv[q].lord = g.rl[r].ruler; continue; } let mut h = heir(i, if law == 2 { 0 } else { law }); if h != NONE && p(h).title >= 2 && p(h).flags & PLAYER == 0 { h = NONE; } if h == NONE { h = candidate(g.pv[q].town, GENTRY, i); } if h == NONE { h = candidate(g.pv[q].town, 0, i); } g.pv[q].lord = NONE; if h != NONE { give_prov(q as u16, h); event(E_LORD, 0, h, q as u32, i, 0); } } }
        for s in 0..g.s.len() { if g.s[s].lord == i { let v = &g.pv[g.s[s].prov as usize]; if v.town == s as u16 && v.lord != NONE && p(v.lord).alive() { g.s[s].lord = v.lord; continue; } let mut h = heir(i, 0); if h != NONE && p(h).title >= 1 && p(h).flags & PLAYER == 0 { h = NONE; } if h == NONE { h = cand0(s as u16); } g.s[s].lord = NONE; if h != NONE { give_sett(s as u16, h); if p(h).flags & PLAYER == 0 && p(h).title == 1 && p(h).sett != s as u16 { p(h).title = 0; move_house(h, s as u16); p(h).title = 1; } } } }
    }
}
fn fall(r: usize) { let g = w(); g.rl[r].alive = 0; let o = g.rl[r].ruler; g.rl[r].ruler = NONE; g.rl[r].player = 0; refresh_title(o); disband(r); for x in &mut g.rl { x.war &= !(1 << r); x.ally &= !(1 << r); } g.rl[r].war = 0; for k in &mut g.wars { if k.active == 1 && (k.att as usize == r || k.def as usize == r) { k.active = 0; } } for v in &mut g.pv { if v.occup as usize == r { v.occup = 255; } } }
fn disband(r: usize) { let g = w(); for &i in &g.armies[r] { let x = p(i); x.army = 0; x.flags &= !LEVY; } g.armies[r].clear(); g.rl[r].armymen = 0; }

/// Call men to arms: professionals first, then a share of the able men of every village.
pub fn muster(r: usize, zeal: f32) {
    let g = w(); let want = (g.rl[r].pop as f32 * 0.021 * zeal) as usize; let have = g.armies[r].len(); if have >= want { return; }
    let list: Vec<(u32, u32)> = (0..g.s.len()).filter(|&s| { let q = &g.pv[g.s[s].prov as usize]; q.realm as usize == r && q.occup == 255 }).map(|s| (g.rs[s], g.rs[s + 1])).collect();
    let tot: u32 = list.iter().map(|t| t.1 - t.0).sum(); if tot == 0 { return; } let share = (want - have) as f32 / (tot as f32 * 0.2);
    for (a, b) in list { for k in a..b { let i = g.res[k as usize]; let x = p(i); if !x.alive() || x.female() || x.army > 0 || x.flags & (PLAYER | VOW | JAILED | LEVY) != 0 || x.title >= 2 || x.cond & (MAIMED | BLIND | LAME) != 0 { continue; } let bd = x.body(); if bd < 16.0 || bd > 50.0 { continue; }
        let pr = match x.occ { SOLDIER | KNIGHT => 0.75, GUARD => 0.25, SQUIRE => 0.4, _ => share * if x.class == THRALL || x.class == CLERGY { 0.0 } else { 0.8 } }; if rng().chance(pr) { x.flags |= LEVY; x.army = r as u8 + 1; g.armies[r].push(i); } } }
    g.rl[r].armymen = g.armies[r].len() as u32; g.rl[r].armyprov = g.rl[r].capital;
}
pub fn power(r: usize) -> f32 { let g = w(); let mut v = 0.0; for &i in &g.armies[r] { let x = p(i); v += 0.45 + x.arms as f32 * 0.012 + if x.occ == KNIGHT { 1.6 } else if x.occ == SOLDIER { 0.35 } else if x.occ == MAGE { 2.0 } else { 0.0 }; } v += crate::estate::hired(r); let u = if g.lead.realm == r && g.player != NONE { g.player } else { crate::council::captain(r) }; if u != NONE { v *= 0.82 + crate::council::ability(u, crate::council::MARSHAL) * 0.0036; } v * if g.rl[r].treasury < 0.0 { 0.7 } else { 1.0 } }
pub fn lose(r: usize, share: f32, cause: u8) -> u32 { let g = w(); let mut n = 0; let list = std::mem::take(&mut g.armies[r]); let mut keep = vec![]; for i in list { if !p(i).alive() { continue; } if p(i).flags & PLAYER == 0 && rng().chance(share * if p(i).class >= GENTRY { 0.6 } else { 1.0 }) { kill(i, cause); n += 1; } else { if cause == C_BATTLE { crate::people::note(i, M_BATTLE, r as u32); } if rng().chance(share * 0.35) && p(i).flags & PLAYER == 0 { let x = p(i); x.ill = WOUND; x.illm = 2; if rng().chance(0.1) { x.cond |= MAIMED; crate::people::note(i, M_HURT, MAIMED as u32); } } keep.push(i); } } g.armies[r] = keep; g.rl[r].armymen = g.armies[r].len() as u32; n + crate::estate::thin(r, share) }
/// A battle the player commanded: real soldiers fall on both sides and the war's balance moves.
pub fn command(win: usize, los: usize, lw: f32, ll: f32) -> u32 {
    let g = w(); let q = g.rl[los].armyprov; let (n1, n2) = crate::annals::clash(win, los, q, lw, ll);
    for x in &mut g.wars { if x.active == 1 { if x.att as usize == win && x.def as usize == los { x.score += 14.0; x.lossa += n1; x.lossd += n2; x.battles += 1; } else if x.def as usize == win && x.att as usize == los { x.score -= 14.0; x.lossa += n2; x.lossd += n1; x.battles += 1; } } }
    n1 + n2
}
pub fn declare(a: usize, d: usize, cause: u8, goal: u16) {
    let g = w(); if a == d || g.rl[a].war >> d & 1 == 1 { return; }
    let Some(k) = (0..g.wars.len()).find(|&k| g.wars[k].active == 0) else { return };
    g.wars[k] = War { start: g.month as i16, goal, score: 0.0, lossa: 0, lossd: 0, att: a as u8, def: d as u8, cause, active: 1, battles: 0, sieges: 0 };
    g.rl[a].war |= 1 << d; g.rl[d].war |= 1 << a; g.rl[a].ally &= !(1 << d); g.rl[d].ally &= !(1 << a); g.rl[a].opin[d] = -80; g.rl[d].opin[a] = -100;
    muster(a, 1.0); muster(d, 1.25); event(E_WAR, 3, a as u32, d as u32, cause as u32, goal as u32);
    for o in 0..g.rl.len() { if o != a && o != d && g.rl[o].alive == 1 && g.rl[d].ally >> o & 1 == 1 && g.rl[o].player == 0 && g.rl[a].war >> o & 1 == 0 && rng().chance(0.55) && g.rl[o].war == 0 { if let Some(j) = (0..g.wars.len()).find(|&k| g.wars[k].active == 0) { g.wars[j] = War { start: g.month as i16, goal: 0xFFFF, score: 0.0, lossa: 0, lossd: 0, att: o as u8, def: a as u8, cause: 5, active: 1, battles: 0, sieges: 0 }; g.rl[o].war |= 1 << a; g.rl[a].war |= 1 << o; muster(o, 0.7); event(E_WAR, 1, o as u32, a as u32, 5, 0xFFFF); } } }
}
pub fn peace(k: usize) {
    let g = w(); let x = g.wars[k]; let (a, d) = (x.att as usize, x.def as usize); g.wars[k].active = 0; g.rl[a].war &= !(1 << d); g.rl[d].war &= !(1 << a);
    let (win, los) = if x.score > 0.0 { (a, d) } else { (d, a) }; let mut taken = 0; let mut lands = vec![]; let mut gold = 0.0;
    if x.score.abs() > 25.0 {
        let max = if x.score.abs() > 85.0 { 5 } else if x.score.abs() > 55.0 { 3 } else { 1 }; let last = g.pv.iter().filter(|v| v.realm as usize == los).count();
        let mut c: Vec<usize> = (0..g.pv.len()).filter(|&q| g.pv[q].realm as usize == los && g.pv[q].occup as usize == win).collect(); c.sort_by_key(|&q| (q as u16 != x.goal, g.rl[los].capital == q as u16));
        for q in c.into_iter().take(max) { if last - taken <= 1 && x.score.abs() < 90.0 { break; } transfer(q, win); lands.push(q as u32); taken += 1; }
        let t = (g.rl[los].treasury * 0.4).max(0.0); gold = t; g.rl[los].treasury -= t; g.rl[win].treasury += t; g.rl[win].prestige += 8.0; g.rl[los].prestige -= 6.0; g.rl[los].stability -= 0.12; g.rl[los].legit -= 0.1;
    }
    for v in &mut g.pv { if v.realm as usize == los && v.occup as usize == win || v.realm as usize == win && v.occup as usize == los { v.occup = 255; v.siege = 0.0; } }
    let t = g.month as i16 + 60 + rng().below(80) as i16; g.rl[a].truce[d] = t; g.rl[d].truce[a] = t; g.rl[a].opin[d] = -45; g.rl[d].opin[a] = -50;
    crate::annals::over(crate::annals::Past { start: x.start as i32, end: g.month, att: a as u32, def: d as u32, atn: g.rl[a].name as u32, den: g.rl[d].name as u32, cause: x.cause as u32, win: if x.score.abs() <= 25.0 { 2 } else { (win == d) as u32 }, lossa: x.lossa as u32, lossd: x.lossd as u32, battles: x.battles as u32, sieges: x.sieges as u32, gold: gold as u32, taken: lands });
    event(E_PEACE, 2, win as u32, los as u32, taken as u32, (x.lossa + x.lossd) as u32);
    for r in [a, d] { if g.rl[r].war == 0 { disband(r); } }
    if !g.pv.iter().any(|v| v.realm as usize == los) { event(E_FALL, 3, los as u32, win as u32, 0, 0); fall(los); } else { fix_capital(los); }
}
fn transfer(q: usize, to: usize) {
    let g = w(); let v = &mut g.pv[q]; v.realm = to as u8; v.occup = 255; v.monthsheld = 0; v.unrest = if v.core as usize == to { 0.05 } else { 0.4 }; let l = v.lord;
    if l != NONE && (p(l).title == 3 || rng().chance(0.35) && p(l).flags & PLAYER == 0) { g.pv[q].lord = NONE; refresh_title(l); let h = candidate(g.pv[q].town, 0, l); if h != NONE { give_prov(q as u16, h); } let t = g.pv[q].town as usize; if g.s[t].lord == l || l == NONE { g.s[t].lord = h; } }
}
fn fix_capital(r: usize) { let g = w(); if g.rl[r].alive == 1 && g.pv[g.rl[r].capital as usize].realm as usize != r { if let Some(q) = (0..g.pv.len()).filter(|&q| g.pv[q].realm as usize == r).max_by_key(|&q| g.pv[q].pop) { g.rl[r].capital = q as u16; event(E_CAPITAL, 1, r as u32, q as u32, 0, 0); } } }
/// A new teaching begins with one preacher. Returns the faith's number, or NONE when the world has no room for another.
pub fn found_faith(i: u32) -> u32 {
    let g = w(); let s = p(i).sett as usize; let par = p(i).faith; let Some(f) = (9..12u8).find(|&f| g.s.iter().all(|z| z.faithn[f as usize] == 0)) else { return NONE };
    g.parent[f as usize] = par; for k in g.rs[s]..g.rs[s + 1] { let j = g.res[k as usize]; if j != i && p(j).alive() && p(j).faith == par && rng().chance(0.22) { p(j).faith = f; } } p(i).faith = f; event(E_HERESY, 2, f as u32, par as u32, s as u32, 0); f as u32
}
/// Once a year the smallest realms may bend the knee to a strong neighbour of their own people or faith.
fn fealty() {
    let g = w(); for r in 0..g.rl.len() { let x = &g.rl[r]; if x.alive == 0 || x.player == 1 || x.war != 0 || x.provs > 2 || g.month - (x.founded as i32) < 72 { continue; }
        let mut best = (0u32, 0usize); for q in 0..g.pv.len() { if g.pv[q].realm as usize != r { continue; } for &(b, _, _) in &g.adj[q] { let o = g.pv[b as usize].realm as usize; let y = &g.rl[o]; if o != r && y.alive == 1 && y.provs >= 4 && y.provs < 26 && (y.culture == x.culture || y.faith == x.faith) && y.opin[r] > -40 && y.pop > best.0 { best = (y.pop, o); } } }
        if best.0 > 0 && rng().chance(if x.provs == 1 { 0.07 } else { 0.03 }) { for q in 0..g.pv.len() { if g.pv[q].realm as usize == r { transfer(q, best.1); g.pv[q].unrest = 0.12; } } } }
}
/// A province breaks away, alone or with its neighbours.
pub fn revolt(q: usize, leader: u32) -> Option<usize> {
    let g = w(); let old = g.pv[q].realm as usize; if g.rl[old].provs < 3 { return None; } let k = (0..g.rl.len()).find(|&k| g.rl[k].alive == 0 && g.month - g.rl[k].founded as i32 > 60).or_else(|| if g.rl.len() < MAXR { g.rl.push(Realm::zero()); Some(g.rl.len() - 1) } else { None })?;
    let mut x = Realm::zero(); let c = g.pv[q].culture; x.capital = q as u16; x.name = q as u16; x.culture = c; x.faith = g.pv[q].faith; x.gov = CULTS[c as usize].gov; x.law = if x.gov == 1 { 2 } else { CULTS[c as usize].law }; x.alive = 1; x.tax = 0.08; x.stability = 0.55; x.legit = 0.5; x.founded = g.month as i16; x.serf = (CULTS[c as usize].serf * 100.0) as u8; x.tol = (creed(x.faith as usize).tol * 100.0) as u8; x.treasury = 20000.0; x.color = rng().next(); x.ruler = NONE; x.armyprov = q as u16; g.rl[k] = x;
    for o in 0..g.rl.len() { g.rl[o].opin[k] = 0; g.rl[o].truce[k] = 0; }
    let mut join = vec![q]; for &(b, _, sea) in &g.adj[q] { let v = &g.pv[b as usize]; if !sea && v.realm as usize == old && g.rl[old].capital != b && (v.unrest > 0.38 || v.culture == c && g.rl[old].culture != c) && join.len() < 5 { join.push(b as usize); } }
    for &z in &join { g.pv[z].realm = k as u8; g.pv[z].core = k as u8; g.pv[z].unrest = 0.05; g.pv[z].occup = 255; }
    if leader != NONE { crown(k as u8, leader); } g.rl[old].stability -= 0.1; g.rl[old].legit -= 0.05;
    event(E_REVOLT, 3, k as u32, old as u32, leader, join.len() as u32); declare(old, k, 3, q as u16); fix_capital(old); Some(k)
}
fn wars_month() {
    let g = w();
    for k in 0..g.wars.len() {
        if g.wars[k].active == 0 { continue; } let (a, d) = (g.wars[k].att as usize, g.wars[k].def as usize); if g.rl[a].alive == 0 || g.rl[d].alive == 0 { g.wars[k].active = 0; continue; }
        let mon = g.month.rem_euclid(12); let winter = mon >= 10 || mon <= 1; let (pa, pd) = (power(a) + 1.0, power(d) + 1.0); let ratio = pa / pd; let r = rng();
        // the stronger side presses into the other's land
        let led = g.lead.realm; let how = g.lead.how.min(3); let push = [0.65, 1.0, 1.3, 1.15][how]; let push = if led == a { push } else if led == d { 1.0 / push } else { 1.0 };
        let (atk, vic, pr) = if ratio * push * r.range(0.7, 1.4) > 0.85 { (a, d, ratio) } else { (d, a, 1.0 / ratio) };
        let front: Vec<usize> = (0..g.pv.len()).filter(|&q| g.pv[q].realm as usize == vic && g.pv[q].occup as usize != atk && g.adj[q].iter().any(|&(b, _, _)| { let v = &g.pv[b as usize]; v.realm as usize == atk || v.occup as usize == atk })).collect();
        let q = if front.is_empty() { None } else if atk == led && front.contains(&(g.lead.aim as usize)) { Some(g.lead.aim as usize) } else if g.wars[k].goal != 0xFFFF && atk == a && front.contains(&(g.wars[k].goal as usize)) { Some(g.wars[k].goal as usize) } else { front.iter().cloned().max_by(|&x, &y| (g.pv[x].siege - g.pv[x].fort).partial_cmp(&(g.pv[y].siege - g.pv[y].fort)).unwrap()) };
        g.rl[a].exhaust += 0.011; g.rl[d].exhaust += 0.009;
        let Some(q) = q else { g.wars[k].score *= 0.97; if g.month - g.wars[k].start as i32 > 20 { peace(k); } continue; };
        g.rl[atk].armyprov = q as u16; g.rl[vic].armyprov = q as u16;
        if (led == a || led == d) && g.armies[led].len() > 8 && g.armies[a + d - led].len() > 8 { if g.lead.fight == 0 && r.chance([0.05, 0.15, 0.55, 0.12][how] * if winter { 0.4 } else { 1.0 }) { g.lead.fight = k as u32 + 1; g.lead.place = q as u16; } }
        else if !winter && r.chance(0.22) && g.armies[a].len() > 20 && g.armies[d].len() > 20 {
            let home = 1.12 + g.pv[q].fort * 0.08; let (sa, sv) = (if atk == a { pa } else { pd } * r.range(0.65, 1.4), if atk == a { pd } else { pa } * home * r.range(0.65, 1.4));
            let (wn, ls) = if sa > sv { (atk, vic) } else { (vic, atk) }; let gap = (sa.max(sv) / sa.min(sv)).min(3.0);
            let (l2, l1) = crate::annals::clash(wn, ls, q as u16, 0.075 / gap + 0.015, 0.07 + 0.05 * gap); let (la, ld) = if ls == a { (l1, l2) } else { (l2, l1) };
            g.wars[k].lossa += la; g.wars[k].lossd += ld; g.wars[k].battles += 1; g.wars[k].score += if wn == a { 1.0 } else { -1.0 } * (6.0 + 5.0 * gap); g.rl[ls].exhaust += 0.05;
        }
        let v = &mut g.pv[q]; v.dev = (v.dev + 0.05).min(0.9); v.siege += (0.10 + 0.09 * pr.min(3.0)) * if winter { 0.4 } else { 1.0 } * if atk == led { [0.5, 1.4, 0.9, 0.4][how] } else if vic == led { [0.8, 1.0, 0.9, 1.1][how] } else { 1.0 }; if atk == led && how == 3 { let loot = v.pop as f32 * 0.35; g.rl[led].treasury += loot; v.dev = (v.dev + 0.12).min(0.95); } v.stock[GRAIN] *= 0.97;
        if r.chance(0.10) { let t = crate::estate::some_place(q); if g.s[t as usize].kind < 2 || r.chance(0.2) { sack(t, 0.035); } if r.chance(0.35) { seed_ill(t, if r.chance(0.6) { TYPHUS } else { FLUX }); } }
        if v.siege > 0.55 + v.fort * 0.42 + g.s[v.town as usize].walls as f32 * 0.09 { let own = v.realm as usize == vic; v.siege = 0.0; if own { v.occup = atk as u8; g.wars[k].sieges += 1; g.wars[k].score += if atk == a { 1.0 } else { -1.0 } * if g.rl[vic].capital == q as u16 { 24.0 } else { 11.0 }; event(E_SIEGE, 2, q as u32, atk as u32, vic as u32, 0); if r.chance(0.3) { let t = v.town; sack(t, 0.03); event(E_SACK, 2, t as u32, atk as u32, 0, 0); } } }
        // relief of occupied land
        for z in 0..g.pv.len() { let v = &mut g.pv[z]; if v.realm as usize == atk && v.occup as usize == vic && r.chance(0.12 * pr.min(2.0)) { v.occup = 255; g.wars[k].score += if atk == a { 7.0 } else { -7.0 }; } }
        if winter && r.chance(0.25) { let n = lose(a, 0.012, FLUX) + lose(d, 0.010, FLUX); let _ = n; }
        let s = g.wars[k].score; let age = g.month - g.wars[k].start as i32; let tired = g.rl[a].exhaust + g.rl[d].exhaust; let hold = g.rl[a].player | g.rl[d].player;
        let lost = if s > 0.0 { d } else { a }; let all = !g.pv.iter().any(|v| v.realm as usize == lost && v.occup == 255);
        if all { g.wars[k].score = s.signum() * 100.0; peace(k); } else if hold == 0 && (s.abs() > 62.0 || age > 14 && tired > 0.55 && r.chance(0.07) || age > 60) || hold == 1 && (s.abs() > 95.0 || age > 120) { peace(k); }
        else if age % 6 == 5 { muster(a, 0.7); muster(d, 0.85); }
    }
}
fn sack(s: u16, share: f32) { let g = w(); let (a, b) = (g.rs[s as usize], g.rs[s as usize + 1]); g.s[s as usize].dev = 1.0; for k in a..b { let i = g.res[k as usize]; if !p(i).alive() || p(i).sett != s || p(i).flags & PLAYER != 0 { continue; } if rng().chance(share) && p(i).title == 0 { kill(i, C_SACK); } else { p(i).wealth *= 0.75; if p(i).age() > 3 { crate::people::note(i, M_SACK, s as u32); } } } }
fn diplomacy() {
    let g = w(); let n = g.rl.len(); let mon = g.month.rem_euclid(12);
    let mut touch = vec![0u64; n.max(MAXR)]; let mut bord: Vec<(usize, usize, u16)> = vec![];
    for (q, l) in g.adj.iter().enumerate() { let a = g.pv[q].realm as usize; for &(b, d, sea) in l { let o = g.pv[b as usize].realm as usize; if a != o && (!sea || d < 70.0) { touch[a] |= 1 << o; bord.push((a, o, b)); } } }
    for r in 0..n {
        if g.rl[r].alive == 0 { continue; }
        crate::estate::bands_month(r);
        // purse of the realm
        let x = &mut g.rl[r]; let inc = x.income; x.income = 0.0; let inc = inc * (1.0 + 0.12 * crate::council::worth(r, crate::council::TREASURER)); let army = x.armymen as f32 * 28.0; let court = (500.0 + x.provs as f32 * 300.0) * g.target as f32 / 1e6 + x.pop as f32 * 0.11 + x.treasury.max(0.0) * 0.03; x.upkeep = army + court; x.treasury += inc - x.upkeep; if x.treasury < 0.0 { x.stability -= 0.006; x.treasury *= 0.97; }
        x.exhaust = (x.exhaust - if x.war == 0 { 0.02 } else { 0.0 }).max(0.0); x.stability += (0.62 + 0.06 * crate::council::worth(r, crate::council::JUDGE) + x.legit * 0.15 - (x.tax - 0.1) * 1.4 - x.stability) * 0.02; x.stability = x.stability.clamp(0.0, 1.0); x.legit = (x.legit + 0.002 + 0.0015 * crate::council::worth(r, crate::council::CHAPLAIN)).min(1.0); x.prestige *= 0.997; x.moved = inc.min(255.0) as u8;
        x.manpower = (x.pop as f32 * 0.021) as u32;
        if x.player == 1 || x.ruler == NONE { continue; } let u = *p(x.ruler);
        let rg = rng();
        if mon == 5 { x.tax += if x.treasury < 5000.0 { 0.01 } else if x.treasury > x.pop as f32 * 9.0 { -0.008 } else { 0.0 } + (u.attr[AMB] as f32 - u.attr[KIN] as f32) * 0.00006; x.tax = x.tax.clamp(0.04, 0.22); for v in &mut g.pv { if v.realm as usize == r { v.tax = g.rl[r].tax; } } }
        for o in 0..n { if o != r && g.rl[o].alive == 1 { let near = touch[r] >> o & 1 == 1; let b = if near { -8.0 } else { 0.0 } + if g.rl[o].faith == g.rl[r].faith { 16.0 } else { -26.0 * creed(g.rl[r].faith as usize).zeal } + if g.rl[o].culture == g.rl[r].culture { 6.0 } else { 0.0 } + if g.rl[r].ally >> o & 1 == 1 { 30.0 } else { 0.0 } + 10.0 * crate::council::worth(o, crate::council::CHANCELLOR); let t = g.rl[r].opin[o] as f32; let nv = t + (b - t) * 0.012 + rg.gauss() * 0.7; g.rl[r].opin[o] = rg.round(nv.clamp(-100.0, 100.0) + 128.0).wrapping_sub(128) as i32 as i8; } }
        if g.rl[r].war != 0 || g.rl[r].exhaust > 0.3 { continue; }
        let aggr = 0.0045 * (0.35 + u.attr[AMB] as f32 / 60.0) * (0.4 + u.attr[BRA] as f32 / 80.0) * if u.body() < 17.0 { 0.1 } else { 1.0 };
        if g.rl[r].treasury > 8000.0 && rg.chance(aggr) {
            let c: Vec<&(usize, usize, u16)> = bord.iter().filter(|t| t.0 == r && g.rl[t.1].alive == 1 && g.month >= g.rl[r].truce[t.1] as i32 && g.rl[r].ally >> t.1 & 1 == 0).collect(); if c.is_empty() { continue; }
            let mut best = (18.0f32, None); for t in c { let o = t.1; let v = &g.pv[t.2 as usize]; let pw = (g.rl[r].pop as f32 / g.rl[o].pop.max(1) as f32).min(3.0); let s = -(g.rl[r].opin[o] as f32) * 0.4 + pw * 16.0 + if v.culture == g.rl[r].culture { 14.0 } else { 0.0 } + if v.core as usize == r { 25.0 } else { 0.0 } + if v.faith != g.rl[r].faith { 14.0 * creed(g.rl[r].faith as usize).zeal } else { 0.0 } + if g.rl[o].war != 0 { 8.0 } else { 0.0 } + rg.f() * 22.0; if s > best.0 { best = (s, Some((o, t.2))); } }
            if let Some((o, q)) = best.1 { let v = &g.pv[q as usize]; let cause = if v.core as usize == r { 1 } else if v.faith != g.rl[r].faith && creed(g.rl[r].faith as usize).zeal > 0.45 && rg.chance(0.7) { 2 } else if v.culture == g.rl[r].culture { 4 } else { 0 }; declare(r, o, cause, q); }
        } else if rg.chance(0.006) { let o = rg.below(n as u32) as usize; if o != r && g.rl[o].alive == 1 && g.rl[o].player == 0 && g.rl[r].opin[o] > 10 && g.rl[o].opin[r] > 6 && g.rl[r].ally.count_ones() < 3 && g.rl[r].war >> o & 1 == 0 { g.rl[r].ally |= 1 << o; g.rl[o].ally |= 1 << r; event(E_ALLY, 1, r as u32, o as u32, 0, 0); } }
        else if g.rl[r].ally != 0 && rg.chance(0.004) { let o = g.rl[r].ally.trailing_zeros() as usize; g.rl[r].ally &= !(1 << o); g.rl[o].ally &= !(1 << r); }
    }
    // unrest and rebellion
    for q in 0..g.pv.len() {
        let v = &mut g.pv[q]; let r = v.realm as usize; let x = &g.rl[r]; v.monthsheld = v.monthsheld.saturating_add(1); if v.monthsheld == 255 && v.core as usize != r && rng().chance(0.004) { v.core = r as u8; }
        let t = if v.core as usize != r { 0.20 } else { 0.0 } + if v.culture != x.culture { 0.10 } else { 0.0 } + if v.faith != x.faith { 0.16 * (1.1 - x.tol as f32 / 100.0) } else { 0.0 } + (x.tax - 0.09).max(0.0) * 2.0 + (1.0 - v.ration) * 1.0 + (0.55 - x.stability).max(0.0) * 0.55 + v.dev * 0.12 + if x.ruler == NONE { 0.3 } else { 0.0 } + (x.provs as f32 - 12.0).max(0.0) * 0.007 - 0.04 * crate::council::worth(r, crate::council::SPYMASTER);
        v.unrest += (t - v.unrest) * 0.05; let u = v.unrest;
        if u > 0.33 && x.capital != q as u16 && v.occup == 255 && rng().chance((u - 0.33) * 0.055 * ((38.0 - g.rl.iter().filter(|r| r.alive == 1).count() as f32) / 12.0).clamp(0.06, 1.0)) { let l = v.lord; let l = if l != NONE && p(l).title == 2 && p(l).flags & PLAYER == 0 && (p(l).attr[AMB] > 45 || rng().chance(0.3)) { l } else { candidate(g.pv[q].town, 0, l) }; if l != NONE { revolt(q, l); } }
    }
}
fn wonders() {
    let g = w(); let r = rng(); let ns = g.s.len() as u32;
    // sickness smoulders somewhere in the wide world and comes back by ship and road
    let k = g.target as f32 / 1e6; let mut seed = |d: u8, pr: f32| for _ in 0..r.round(pr * k) { let s = if r.chance(0.7) { g.pv[r.below(g.pv.len() as u32) as usize].town } else { r.below(ns) as u16 }; for _ in 0..3 { seed_ill(s, d); } };
    let mon = g.month.rem_euclid(12); seed(SMALLPOX, 0.85); seed(MEASLES, 0.9); seed(FLU, if mon < 3 || mon > 9 { 1.3 } else { 0.2 }); seed(FLUX, if mon > 4 && mon < 10 { 2.6 } else { 0.7 }); seed(TYPHUS, 0.55); seed(GREY, 0.006);
    if g.month > g.plague_until { if r.chance(0.0016) { g.plague_until = g.month + 30 + r.below(50) as i32; g.plague_force = r.range(0.34, 0.57); if r.chance(0.3) { g.plague_force = r.range(0.6, 0.74); event(E_DOOM, 3, 0, 0, 0, 0); } } } else { let ports: Vec<u16> = g.pv.iter().filter(|v| v.port == 1).map(|v| v.town).collect(); if r.chance(0.35) { let s = ports[r.below(ports.len() as u32) as usize]; for _ in 0..4 { seed_ill(s, PLAGUE); } } }
    // beasts of the wild
    if r.chance(0.10) && g.beasts.len() < 14 { let s = r.below(ns) as u16; let z = &mut g.s[s as usize]; if z.kind < 2 && z.menace == 0 { let b = g.geo.biome[z.cell as usize]; let kind = if r.chance(0.05) { 1 } else if r.chance(if g.pv[z.prov as usize].dev > 0.2 || z.anyrisk > 0 { 0.3 } else { 0.05 }) { if r.chance(0.4) { crate::dark::VAMPIRE } else { crate::dark::RISEN } } else if b == crate::geo::ASH || b == crate::geo::MARSH { 2 + r.below(2) as u8 } else if b == crate::geo::HILL || b == crate::geo::MOUNTAIN { 2 } else if r.chance(0.3) { 5 } else { 3 + r.below(3) as u8 }; z.menace = kind; g.beasts.push((s, kind, 0)); event(E_BEAST, if kind == 1 { 3 } else { 1 }, s as u32, kind as u32, 0, 0); } }
    let mut k = 0; while k < g.beasts.len() {
        let (s, kind, age) = g.beasts[k]; g.beasts[k].2 = age + 1; let might = [0, 9, 4, 2, 3, 3, 5, 3][kind as usize]; let mut over = age > 30 && r.chance(0.08) || g.s[s as usize].menace == 0;
        for _ in 0..r.round(might as f32 * 0.5) { let v = neighbour(s); if v != NONE && p(v).flags & PLAYER == 0 && r.chance(0.5) { kill(v, C_BEAST); } }
        if kind == 1 { g.pv[g.s[s as usize].prov as usize].dev = (g.pv[g.s[s as usize].prov as usize].dev + 0.03).min(0.8); }
        for _ in 0..3 { let h = neighbour(if r.chance(0.4) { s } else { g.near[s as usize][r.below(6) as usize] }); if h == NONE || p(h).flags & PLAYER != 0 { continue; } let x = p(h); if matches!(x.occ, KNIGHT | ADVENTURER | SOLDIER | MAGE | LORD) && x.body() < 50.0 && r.chance(0.4) { let f = x.arms as f32 * 0.6 + x.attr[STR] as f32 * 0.2 + x.attr[BRA] as f32 * 0.2 + r.f() * 60.0; if f > 48.0 + might as f32 * 9.0 { x.flags |= HERO; crate::people::note(h, M_BEAST, kind as u32); x.rep = x.rep.saturating_add(30); x.wealth += 300.0 * might as f32; event(E_SLAIN, if kind == 1 { 3 } else { 1 }, h, kind as u32, s as u32, 0); over = true; break; } else if r.chance(0.5) { kill(h, C_BEAST); } } }
        if over { g.s[s as usize].menace = 0; g.beasts.swap_remove(k); } else { k += 1; }
    }
    // witch hunts
    if r.chance(0.25) { let s = r.below(ns) as u16; let z = &g.s[s as usize]; let hunt = creed(z.faith as usize).witch; if r.chance(hunt * (0.35 + (1.0 - g.pv[z.prov as usize].ration) + z.anyrisk as f32 * 0.4)) { let mut n = 0; for _ in 0..60 { let i = neighbour(s); if i != NONE && p(i).flags & PLAYER == 0 && p(i).title == 0 && (p(i).occ == HEDGE || p(i).flags & GIFTED != 0 || p(i).occ == MIDWIFE && r.chance(0.1) || p(i).female() && p(i).body() > 45.0 && r.chance(0.02)) { kill(i, C_WITCH); n += 1; } } if n > 0 { event(E_WITCH, 1, s as u32, n, 0, 0); } } }
    // building: rich, settled places add to themselves
    if r.chance(0.35) { let q = r.below(g.pv.len() as u32) as usize; let v = &g.pv[q]; let s = if r.chance(0.6) { v.town } else { crate::estate::some_place(q) }; let z = &mut g.s[s as usize]; let u = &mut g.rl[v.realm as usize]; if v.dev < 0.1 && v.ration > 0.97 && u.treasury > 15000.0 { let opt: &[(u32, u32)] = &[(B_CHURCH, 60), (B_MILL, 100), (B_MARKET, 900), (B_GUILD, 2500), (B_HOSPITAL, 2500), (B_SCHOOL, 3000), (B_CASTLE, 300), (B_ABBEY, 200), (B_CATHEDRAL, 5000), (B_ARENA, 6000), (B_TOWER, 7000)]; let c: Vec<u32> = opt.iter().filter(|t| z.bld & t.0 == 0 && z.pop >= t.1).map(|t| t.0).collect(); if !c.is_empty() { let b = c[r.below(c.len() as u32) as usize]; z.bld |= b; u.treasury -= 6000.0; if b >= B_CATHEDRAL || z.kind == 3 { event(E_BUILD, 1, s as u32, b, 0, 0); } } else if z.walls < 5 && z.kind >= 2 { z.walls += 1; u.treasury -= 5000.0; } } }
    // new teachings
    if r.chance(0.0016) { if let Some(f) = (9..12).find(|&f| !g.live.iter().take(4000).any(|&i| p(i).faith == f) && g.s.iter().all(|z| z.faithn[f as usize] == 0)) { let q = r.below(g.pv.len() as u32) as usize; let s = g.pv[q].town; let par = g.s[s as usize].faith; g.parent[f as usize] = par; let mut c = vec![s]; for _ in 0..8 { let v = &g.pv[q]; c.push(v.s0 + r.below((v.s1 - v.s0) as u32) as u16); } for s in c { let (a, b) = (g.rs[s as usize], g.rs[s as usize + 1]); for k in a..b { let i = g.res[k as usize]; if p(i).alive() && p(i).faith == par && p(i).flags & PLAYER == 0 && r.chance(0.6) { p(i).faith = f; } } } event(E_HERESY, 2, f as u32, par as u32, s as u32, 0); } }
    for v in &mut g.pv { let _ = v; }
}
fn faith_of_realms() {
    let g = w(); let r = rng();
    for q in 0..g.pv.len() { let v = &g.pv[q]; let mut n = [0u32; 12]; let mut c = [0u32; 16]; for s in crate::estate::places(q) { let z = &g.s[s as usize]; for f in 0..12 { n[f] += z.faithn[f]; } c[z.culture as usize] += z.pop; } let b = (0..12).max_by_key(|&f| n[f]).unwrap(); g.pv[q].faith = b as u8; }
    for k in 0..g.rl.len() { let x = g.rl[k]; if x.alive == 0 || x.ruler == NONE || x.player == 1 { continue; } let mut n = [0u32; 12]; for v in &g.pv { if v.realm as usize == k { n[v.faith as usize] += v.pop; } } let b = (0..12).max_by_key(|&f| n[f]).unwrap(); if b as u8 != x.faith && n[b] * 10 > x.pop * 6 && r.chance(0.12) { g.rl[k].faith = b as u8; g.rl[k].tol = (creed(b).tol * 100.0) as u8; p(x.ruler).faith = b as u8; event(E_CONVERT, 2, k as u32, b as u32, 0, 0); } }
}
pub fn month() { wonders(); wars_month(); diplomacy(); succession();
    let g = w(); for z in &mut g.s { if z.dev > 0.0 { z.dev = (z.dev - 0.03).max(0.0); } if z.lord != NONE && !p(z.lord).alive() { z.lord = NONE; } }
    for r in 0..g.rl.len() { if g.rl[r].alive == 1 { fix_capital(r); if g.poll.realm != r && (g.rl[r].ruler == NONE || !p(g.rl[r].ruler).alive()) { g.rl[r].ruler = NONE; let c = g.pv[g.rl[r].capital as usize].town; let h = candidate(c, 0, NONE); if h != NONE { crown(r as u8, h); event(E_RULER, 2, h, r as u32, NONE, 0); } } let n = g.armies[r].len(); if n > 0 { g.armies[r].retain(|&i| p(i).alive() && p(i).army as usize == r + 1); g.rl[r].armymen = g.armies[r].len() as u32; } } }
    // empty lordships find a new holder in time
    let s = rng().below(g.s.len() as u32) as usize; for s in s..(s + 40).min(g.s.len()) { if g.s[s].lord == NONE && g.s[s].pop > 25 { let q = g.s[s].prov as usize; if g.pv[q].town == s as u16 { g.s[s].lord = g.pv[q].lord; } else { let i = cand0(s as u16); if i != NONE { give_sett(s as u16, i); } } } }
    for q in 0..g.pv.len() { if g.poll.realm != 255 && g.rl[g.poll.realm].capital as usize == q { continue; } if g.pv[q].lord == NONE || !p(g.pv[q].lord).alive() { g.pv[q].lord = NONE; let i = cand0(g.pv[q].town); if i != NONE { give_prov(q as u16, i); } } }
}
pub fn year_end() {
    fealty(); for r in 0..w().rl.len() { let g = w(); if g.rl[r].alive == 1 && !g.pv.iter().any(|v| v.realm as usize == r) { let c = g.pv[g.rl[r].capital as usize].realm as u32; event(E_FALL, 3, r as u32, c, 0, 0); fall(r); } }
    faith_of_realms(); let g = w(); let mut y = g.cur; g.cur = Year::zero(); y.year = g.month.div_euclid(12) as i16; y.pop = g.live.len() as u32; y.realms = g.rl.iter().filter(|x| x.alive == 1).count() as u16; y.wars = g.wars.iter().filter(|x| x.active == 1).count() as u16; y.plague = g.s.iter().filter(|x| x.inf[1] > 0).count() as u16;
    let mut ws: Vec<f32> = vec![]; let mut lit = 0; let mut ad = 0; let mut urb = 0; for (k, &i) in g.live.iter().enumerate() { let x = p(i); y.faiths[x.faith as usize] += 1; y.classes[x.class as usize] += 1; y.folks[x.folk as usize] += 1; if g.s[x.sett as usize].kind >= 2 { urb += 1; } if x.body() >= 16.0 { ad += 1; if x.flags & LITERATE != 0 { lit += 1; } if k % 11 == 0 && (!x.female() || x.spouse == NONE) { ws.push(x.wealth + x.land); } } }
    ws.sort_by(|a, b| a.partial_cmp(b).unwrap()); let (mut c, mut t) = (0f64, 0f64); let n = ws.len().max(1) as f64; for (i, v) in ws.iter().enumerate() { c += (i as f64 + 1.0) * *v as f64; t += *v as f64; } y.gini = (2.0 * c / (n * t.max(1.0)) - (n + 1.0) / n) as f32; y.wealth = (t / n) as f32; y.urban = urb as f32 / y.pop as f32; y.lit = lit as f32 / ad.max(1) as f32;
    let n = g.pv.len() as f32; y.grain = g.pv.iter().map(|v| v.price[GRAIN]).sum::<f32>() / n; y.wage = g.pv.iter().map(|v| v.wage).sum::<f32>() / n; y.temp = -g.cool; g.years.push(y);
}
