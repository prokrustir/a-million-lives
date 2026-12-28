//! A person of the player's own making, given a place, a family and a past.
use crate::defs::*;
use crate::people::children;
use crate::politics::*;
use crate::world::*;

/// `q`: people, rank, sex (1 for women), age, calling, faith, title, realm, kind of place, whether the parents live, looks, traits, then the twelve abilities. -1 stands for "any".
pub fn make(q: &[i32]) -> u32 {
    let g = w(); let (cul, cls, fem, age, occ) = (q[0] as usize, q[1] as u8, q[2] == 1, q[3] as f32, q[4] as u8); let (title, realm, kind) = (q[6] as u8, q[7], q[8]); let folk = CULTS[cul].folk; let slow = AGEING[folk as usize];
    let birth = g.month - ((if age < 18.0 { age } else { 18.0 + (age - 18.0) / slow }) * 12.0) as i32 - rng().below(12) as i32;
    // a couple whose child this could be: of the same people and rank, and of an age for it
    let mut best = (f32::MIN, NONE); let flat = |c: u8| if c == CLERGY { TOWN } else { c }; let want = flat(cls);
    if q[9] == 1 { for &i in &g.live {
        let x = p(i); if !x.alive() || !x.female() || x.culture as usize != cul || x.spouse == NONE || x.kids > 9 || x.flags & PLAYER != 0 || !p(x.spouse).alive() || p(x.spouse).folk != folk || x.title > 0 && title == 0 { continue; }
        let then = (birth - x.birth as i32) as f32 / 12.0; let body = if then < 18.0 { then } else { 18.0 + (then - 18.0) * slow }; if body < 17.0 || body > 43.0 { continue; }
        let z = &g.s[x.sett as usize]; if realm >= 0 && g.pv[z.prov as usize].realm as i32 != realm { continue; }
        let kin = flat(x.class); if (kin >= GENTRY) != (want >= GENTRY) || (kin == THRALL) != (want == THRALL) { continue; }
        let fit = -((kin as i32 - want as i32).abs() as f32) * 10.0 + if kind < 0 || z.kind as i32 == kind { 6.0 } else { 0.0 } + rng().f() * 4.0;
        if fit <= best.0 || children(i).iter().any(|&c| (p(c).birth as i32 - birth).abs() < 10) { continue; } best = (fit, i);
    } }
    let mother = best.1; let father = if mother != NONE { p(mother).spouse } else { NONE };
    let s = if mother != NONE { p(mother).sett } else {
        let may: Vec<usize> = (0..g.s.len()).filter(|&z| g.s[z].pop > 0 && (realm < 0 || g.pv[g.s[z].prov as usize].realm as i32 == realm) && (kind < 0 || g.s[z].kind as i32 == kind)).collect(); let own: Vec<usize> = may.iter().copied().filter(|&z| g.s[z].culture as usize == cul).collect();
        let l = if own.is_empty() { may } else { own }; if l.is_empty() { 0 } else { l[rng().below(l.len() as u32) as usize] as u16 }
    };
    let mut n = blank(); if fem { n.flags |= FEMALE; } n.culture = cul as u8; n.folk = folk; n.class = cls; n.sett = s; n.home = s; n.birth = birth as i16; n.name = rng().below(65536) as u16;
    n.faith = if q[5] >= 0 { q[5] as u8 } else if mother != NONE { p(mother).faith } else { g.s[s as usize].faith }; n.surname = if father != NONE { p(father).surname } else if cls >= GENTRY { noble_surname(cul as u8) } else { low_surname(cul as u8, s) };
    endow(&mut n, mother, father); n.looks = q[10] as u16 & 0x7fff; n.traits = q[11] as u32; for k in 0..12 { n.attr[k] = q[12 + k].clamp(1, 100) as u8; }
    n.health = 85; n.mood = 62; n.immune |= 1 << SMALLPOX | 1 << MEASLES;
    let grown = age >= 14.0; let years = (age - 14.0).max(0.0); n.occ = if grown { occ } else { CHILD }; let (money, land) = wealth0(cls, rng()); if grown { n.wealth = money; n.land = land; }
    n.skill = if grown { (10.0 + years * 2.2 + n.attr[DIL] as f32 * 0.1).min(70.0) as u8 } else { 0 };
    n.arms = if matches!(occ, SOLDIER | KNIGHT | GUARD | ADVENTURER | OUTLAW) { (35.0 + (years * 2.0).min(30.0)) as u8 } else if cls >= GENTRY && !fem { 30 } else { 12 };
    n.learn = if cls >= PATRICIAN || matches!(occ, SCHOLAR | SCRIBE | PHYSICIAN | MAGE | APOTHECARY) { 35 + n.attr[INT] / 5 } else { 8 };
    if n.learn > 14 { n.flags |= LITERATE; } if matches!(occ, MAGE | HEDGE) { n.flags |= GIFTED; } if grown && cls == CLERGY && creed(n.faith as usize).celib { n.flags |= VOW; } if occ == OUTLAW { n.flags |= WANTED; }
    let i = add(n); if mother != NONE { link_child(i, mother, father); slot(mother); slot(father); }
    if title > 0 && grown {
        let v = g.s[s as usize].prov as usize; let town = g.pv[v].town;
        if title == 1 { let z = crate::estate::places(v).filter(|&z| z != town).max_by_key(|&z| if z == s { u32::MAX } else { g.s[z as usize].pop as u32 }).unwrap_or(town); give_sett(z, i); p(i).sett = z; }
        else if title == 2 { give_prov(v as u16, i); p(i).sett = town; }
        else { let r = if realm >= 0 { realm as usize } else { g.pv[v].realm as usize }; crown(r as u8, i); p(i).sett = g.pv[g.rl[r].capital as usize].town; }
        p(i).wealth = p(i).wealth.max(25000.0);
    }
    crate::people::reindex(); i
}
/// A new child is linked first, as the youngest. An older one belongs further along the chain.
fn slot(who: u32) {
    let mut l = children(who); l.sort_by_key(|&c| std::cmp::Reverse(p(c).birth)); let f = p(who).female(); p(who).child = l[0];
    for k in 0..l.len() { let next = l.get(k + 1).copied().unwrap_or(NONE); if f { p(l[k]).sibm = next; } else { p(l[k]).sibf = next; } }
}
