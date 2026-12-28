//! What lords do to the land itself: where they live, the places they found, and the soldiers they pay.
use crate::defs::*;
use crate::people::{choose_work, move_house, neighbour, reindex};
use crate::geo::mw;
use crate::world::*;

/// How many settlements there were when the world began. The first of each province stand together, `s0..s1`; later ones follow at the end of the list.
pub fn first() -> usize { w().pv.last().map(|v| v.s1 as usize).unwrap_or(0) }
/// Every settlement of a province, old and new.
pub fn places(q: usize) -> impl Iterator<Item = u16> { let g = w(); (g.pv[q].s0..g.pv[q].s1).chain((first()..g.s.len()).filter(move |&s| w().s[s].prov as usize == q).map(|s| s as u16)) }
pub fn some_place(q: usize) -> u16 { let v = &w().pv[q]; let more: Vec<u16> = places(q).skip((v.s1 - v.s0) as usize).collect(); let k = rng().below((v.s1 - v.s0) as u32 + more.len() as u32) as usize; if k < (v.s1 - v.s0) as usize { v.s0 + k as u16 } else { more[k - (v.s1 - v.s0) as usize] } }

/// A lord lives where the land is ruled from. The household comes along; a child brings its mother. The player's own move is made, and told, by the game.
pub fn seat(i: u32, s: u16) {
    if i == NONE || p(i).sett == s || p(i).flags & PLAYER != 0 { return; } let x = p(i); let m = x.mother;
    if x.body() < 15.0 && m != NONE && p(m).alive() && p(m).title == 0 && p(m).sett == x.sett && p(m).flags & PLAYER == 0 { move_house(m, s); }
    let t = x.title; x.title = 0; move_house(i, s); p(i).title = t;
}

fn apart(a: u32, b: u32) -> f32 { let (x, y) = ((a as usize % mw()) as f32 - (b as usize % mw()) as f32, (a as usize / mw()) as f32 - (b as usize / mw()) as f32); x * x + y * y }
/// The best empty spots of a province: for a castle high ground, for anything else good soil and water. Best first, never close together.
pub fn sites(q: usize, castle: bool) -> Vec<u32> {
    let g = w(); let taken: Vec<u32> = g.s.iter().filter(|z| z.prov as usize == q || g.adj[q].iter().any(|a| a.0 == z.prov)).map(|z| z.cell).collect(); let mut l: Vec<(f32, u32)> = vec![];
    for i in 0..g.geo.prov.len() { if g.geo.prov[i] as usize != q || !crate::geo::is_land(g.geo.biome[i]) { continue; } let c = i as u32; let md = taken.iter().map(|&u| apart(u, c)).fold(1e9, f32::min); if md < 3.0 { continue; }
        let b = g.geo.biome[i]; let sea = crate::geo::nb8(i).any(|j| crate::geo::is_sea(g.geo.biome[j])); let grain = (c.wrapping_mul(2654435761) >> 20) as f32 / 4096.0;
        let v = if castle { (if b == crate::geo::HILL || b == crate::geo::MOUNTAIN { 1.6 } else { 0.0 }) + g.geo.elev[i] * 1.5 + g.geo.river[i] as f32 * 0.4 } else { g.geo.fert[i].min(1.4) * 2.0 + g.geo.river[i] as f32 * 0.7 }; let v = v + if sea { 0.8 } else { 0.0 } + md.min(36.0).sqrt() * 0.15 + grain * 0.6; l.push((v, c)); }
    l.sort_by(|a, b| b.0.partial_cmp(&a.0).unwrap()); let mut out: Vec<u32> = vec![]; for (_, c) in l { if out.iter().all(|&o| apart(o, c) > 25.0) { out.push(c); if out.len() > 5 { break; } } } out
}
/// Found a settlement on an empty spot, and bring its first families from the crowded villages around. Returns its number.
pub fn found(cell: u32, kind: u8, castle: bool, lord: u32) -> u16 {
    let g = w(); let q = g.geo.prov[cell as usize] as usize; let id = g.s.len() as u16; let i = cell as usize; let r = rng(); let v = &g.pv[q]; let b = g.geo.biome[i]; let sea = crate::geo::nb8(i).any(|j| crate::geo::is_sea(g.geo.biome[j]));
    let mut x = Sett::zero(); x.cell = cell; x.lord = NONE; x.prov = q as u16; x.name = id; x.founded = g.month as i16; x.link = v.town; x.culture = v.culture; x.faith = v.faith; x.kind = kind;
    x.spec = if kind >= 2 { 0 } else if sea { 1 } else if v.endow[IRON] > 0.6 && (b == crate::geo::HILL || b == crate::geo::MOUNTAIN || b == crate::geo::ASH) { 2 } else if b == crate::geo::FOREST || b == crate::geo::TAIGA || b == crate::geo::ELDER { 3 } else if b == crate::geo::STEPPE || b == crate::geo::HILL || b == crate::geo::SCRUB { 4 } else { 0 };
    x.bld = if kind >= 2 { B_CHURCH | B_MARKET | B_MILL } else { 0 } | if castle { B_CASTLE } else { 0 } | if x.spec == 2 { B_MINE } else { 0 } | if kind >= 2 && sea { B_PORT } else { 0 }; x.walls = if kind >= 2 { 1 } else { 0 } + castle as u8 * 2; x.cap = match kind { 0 => 150.0, 1 => 360.0, _ => 1700.0 };
    // the nearest six, both ways
    let mut c: Vec<(u32, u16)> = vec![]; let mut ps = vec![q]; for a in &g.adj[q] { if !a.2 { ps.push(a.0 as usize); } } for z in ps { for j in places(z) { c.push((apart(cell, g.s[j as usize].cell) as u32, j)); } } c.sort();
    let mut n = [v.town; 6]; for k in 0..6 { if let Some(t) = c.get(k) { n[k] = t.1; } }
    for &(d, j) in c.iter().take(12) { let o = &mut g.near[j as usize]; let far = (0..6).max_by_key(|&k| apart(g.s[j as usize].cell, g.s[o[k] as usize].cell) as u32).unwrap(); if d < apart(g.s[j as usize].cell, g.s[o[far] as usize].cell) as u32 { o[far] = id; } }
    if castle { g.pv[q].fort = (g.pv[q].fort + 0.35).min(4.0); }
    g.s.push(x); g.near.push(n); g.rs.push(*g.rs.last().unwrap()); g.single_m.push(vec![]); g.single_f.push(vec![]);
    let from: Vec<u16> = c.iter().map(|t| t.1).filter(|&t| g.pv[g.s[t as usize].prov as usize].realm == g.pv[q].realm).collect(); let want = (match kind { 0 => 45.0, 1 => 110.0, _ => 380.0f32 }).min(from.iter().map(|&t| g.s[t as usize].pop).sum::<u32>() as f32 * 0.07); let mut got = 0.0; let mut go = vec![];
    for _ in 0..6000 { if got >= want || from.is_empty() { break; } let s = from[r.below(from.len() as u32) as usize]; if g.s[s as usize].pop < 90 { continue; } let h = neighbour(s); if h == NONE { continue; } let y = p(h);
        if !y.alive() || y.sett == id || y.title > 0 || y.class > TOWN || y.class == THRALL || y.flags & (PLAYER | PINNED | VOW | JAILED | LEVY) != 0 || y.body() < 17.0 || y.body() > 44.0 { continue; }
        if y.class == SERF { y.class = FREE; } move_house(h, id); go.push(h); if y.spouse != NONE && p(y.spouse).sett == id { go.push(y.spouse); got += 1.0; } got += 1.0 + y.kids.min(4) as f32 * 0.6; }
    reindex(); for h in go { if p(h).alive() { choose_work(h); } } reindex(); { let z = &mut w().s[id as usize]; for o in 0..64 { z.work[o] = z.occn[o] as f32 * 0.8; } }
    if lord != NONE { crate::politics::give_sett(id, lord); } event(E_PLACE, if lord != NONE { 2 } else { 1 }, id as u32, if lord != NONE { lord } else { w().pv[q].lord }, kind as u32, castle as u32); id
}
/// Give a village the rights of a town, or a town the rights of a city.
pub fn charter(s: u16, by: u32) { let z = &mut w().s[s as usize]; z.kind = (z.kind + 1).clamp(2, 3); z.spec = 0; z.cap = z.cap.max(if z.kind == 3 { 5200.0 } else { 1700.0 }).max(z.pop as f32 * 1.4); z.bld |= B_CHURCH | B_MARKET | B_MILL | if z.kind == 3 { B_GUILD } else { 0 }; z.walls = z.walls.max(1); event(E_PLACE, 2, s as u32, by, z.kind as u32, 2); }
/// A castle rises over a place that already stands.
pub fn castle(s: u16, by: u32) { let z = &mut w().s[s as usize]; z.bld |= B_CASTLE; z.walls = (z.walls + 1).min(5); let v = &mut w().pv[z.prov as usize]; v.fort = (v.fort + 0.35).min(4.0); event(E_PLACE, 2, s as u32, by, z.kind as u32, 3); }

/// Lords of quiet, crowded counties found a village now and then.
pub fn month() {
    let g = w(); g.retinues.retain(|t| t.who != NONE && p(t.who).alive() && t.band.men >= 0.5);
    // a count with more soldiers than the crown begins to wonder about that
    for t in g.retinues.clone() { let x = p(t.who); if x.title != 2 || x.flags & PLAYER != 0 || x.attr[AMB] < 40 { continue; } let q = x.tid as usize; let r = g.pv[q].realm as usize; if g.rl[r].capital as usize != q && g.rl[r].war == 0 && t.band.worth > g.rl[r].manpower as f32 * 0.35 && rng().chance(0.03) { crate::politics::revolt(q, t.who); } }
    if g.s.len() - first() > 160 || !rng().chance(0.022 * g.target as f32 / 1e6) { return; } let mut best = (0.95f32, NONE as usize);
    for _ in 0..6 { let q = rng().below(g.pv.len() as u32) as usize; let v = &g.pv[q]; let full = v.pop as f32 / places(q).map(|s| g.s[s as usize].cap).sum::<f32>().max(1.0); if v.ration > 0.97 && v.dev < 0.1 && v.occup == 255 && v.lord != NONE && p(v.lord).flags & PLAYER == 0 && full > best.0 { best = (full, q); } }
    if best.1 != NONE as usize { if let Some(&c) = sites(best.1, false).first() { found(c, 1, false, NONE); } }
}

// ---- soldiers for pay
/// Hired soldiers fight beside the levies: how many there are and what they are worth in the field.
#[derive(Clone, Copy)] pub struct Band { pub men: f32, pub worth: f32 }
impl Band { pub const NONE: Band = Band { men: 0.0, worth: 0.0 }; fn thin(&mut self, share: f32) -> u32 { let n = rng().round(self.men * share); if self.men > 0.0 { let k = 1.0 - n as f32 / self.men; self.men *= k; self.worth *= k; } n } }
/// Soldiers who follow one person: `realm` is whose side they fight on, 255 for that of the land where their master lives, 254 for nobody's.
#[derive(Clone, Copy)] pub struct Retinue { pub who: u32, pub realm: usize, pub band: Band }
fn side(t: &Retinue) -> usize { let g = w(); if t.realm != 255 { t.realm } else { g.pv[g.s[p(t.who).sett as usize].prov as usize].realm as usize } }
pub fn retinue(i: u32) -> Option<&'static mut Retinue> { w().retinues.iter_mut().find(|t| t.who == i) }
pub fn follow(i: u32, realm: usize, men: f32, worth: f32) { w().retinues.retain(|t| t.who != i); if men >= 0.5 { w().retinues.push(Retinue { who: i, realm, band: Band { men, worth } }); } }
/// The companies a realm has hired for itself, and those that lords and others bring along.
pub fn hired(r: usize) -> f32 { let g = w(); g.bands[r].worth + g.retinues.iter().filter(|t| side(t) == r).map(|t| t.band.worth).sum::<f32>() }
pub fn hired_men(r: usize) -> f32 { let g = w(); g.bands[r].men + g.retinues.iter().filter(|t| side(t) == r).map(|t| t.band.men).sum::<f32>() }
pub fn thin(r: usize, share: f32) -> u32 { let g = w(); let mut n = g.bands[r].thin(share); for t in &mut g.retinues { if side(t) == r { n += t.band.thin(share); } } n }
/// A ruler at war with money to spare buys soldiers, and sends them home when it is over.
pub fn bands_month(r: usize) {
    let g = w(); let x = &mut g.rl[r]; let b = &mut g.bands[r]; if x.alive == 0 || x.war == 0 || x.player == 1 || x.treasury < 0.0 { *b = Band::NONE; return; }
    x.treasury -= b.men * 34.0; if x.treasury > x.pop as f32 * 1.2 + 9000.0 && b.men < x.pop as f32 * 0.004 && rng().chance(0.25) { let n = (x.pop as f32 * 0.0015).max(5.0).round(); x.treasury -= n * 70.0; b.men += n; b.worth += n * 1.7; }
}
