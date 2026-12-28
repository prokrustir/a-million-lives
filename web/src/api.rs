//! What JavaScript can call. Numbers go through a shared buffer; records are read straight from memory with `layout()`.
use crate::defs::*;
use crate::world::*;
const IO: usize = 65536;
static mut BUF: [i32; IO] = [0; IO];
static mut TXT: String = String::new();
fn buf() -> &'static mut [i32; IO] { unsafe { &mut BUF } }
fn put(v: &[u32]) -> u32 { let n = v.len().min(IO); for i in 0..n { buf()[i] = v[i] as i32; } n as u32 }

#[no_mangle] pub extern "C" fn io() -> *const i32 { buf().as_ptr() }
#[no_mangle] pub extern "C" fn layout() -> *const u8 { unsafe { TXT = format!("{{{},{},{},{},{},{},{}}}\0", Person::layout(), Sett::layout(), Prov::layout(), Realm::layout(), War::layout(), Ev::layout(), Year::layout()); TXT.as_ptr() } }
#[no_mangle] pub extern "C" fn init(seed: u32, target: u32, land: f32, width: u32, realms: u32, folks: u32) { unsafe { W = None; } create(seed, target, land, width, realms, folks); }
#[no_mangle] pub extern "C" fn width() -> u32 { crate::geo::mw() as u32 }
#[no_mangle] pub extern "C" fn head(f: u32) -> u32 { w().heads[f as usize] }
#[no_mangle] pub extern "C" fn favourite(f: u32) -> u32 { crate::faiths::favourite(f as usize) }
#[no_mangle] pub extern "C" fn weight(i: u32) -> f32 { crate::faiths::weight(i) }
#[no_mangle] pub extern "C" fn raise(f: u32, i: u32) { crate::faiths::raise(f as usize, i) }
#[no_mangle] pub extern "C" fn unseat(f: u32) { w().heads[f as usize] = NONE; }
#[no_mangle] pub extern "C" fn reform_open(f: u32, k: u32) -> u32 { crate::faiths::open(f as usize, k) as u32 }
#[no_mangle] pub extern "C" fn reform(f: u32, k: u32, by: u32) -> u32 { crate::faiths::change(f as usize, k, by) as u32 }
#[no_mangle] pub extern "C" fn break_away(r: u32, i: u32) -> u32 { crate::faiths::break_away(r as usize, i) }
#[no_mangle] pub extern "C" fn set_father(c: u32, to: u32) { crate::faiths::set_father(c, to) }
/// What a faith teaches: tolerance, zeal, witch hunting and charity in hundredths, then whether its clergy are celibate and women may serve.
#[no_mangle] pub extern "C" fn creed(f: u32) -> u32 { let c = *crate::defs::creed(f as usize); put(&[(c.tol * 100.0) as u32, (c.zeal * 100.0) as u32, (c.witch * 100.0) as u32, (c.charity * 100.0) as u32, c.celib as u32, c.women as u32]) }
/// Bring the person described in the buffer into the world; see `makePerson` in making.js.
#[no_mangle] pub extern "C" fn make() -> u32 { let q: Vec<i32> = buf()[..40].to_vec(); crate::making::make(&q) }
#[no_mangle] pub extern "C" fn tick() -> u32 { w().remap.clear(); crate::tick(); (!w().remap.is_empty()) as u32 }
#[no_mangle] pub extern "C" fn remap(i: u32) -> u32 { w().remap.get(i as usize).copied().unwrap_or(NONE) }
#[no_mangle] pub extern "C" fn month() -> i32 { w().month }
#[no_mangle] pub extern "C" fn ptr(k: u32) -> *const u8 { let g = w(); match k { 0 => g.p.as_ptr() as _, 1 => g.s.as_ptr() as _, 2 => g.pv.as_ptr() as _, 3 => g.rl.as_ptr() as _, 4 => g.wars.as_ptr() as _, 5 => g.ev.as_ptr() as _, 6 => g.years.as_ptr() as _, 7 => g.geo.biome.as_ptr(), 8 => g.geo.elev.as_ptr() as _, 9 => g.geo.prov.as_ptr() as _, 10 => g.geo.river.as_ptr(), 11 => g.live.as_ptr() as _, 12 => g.res.as_ptr() as _, 13 => g.rs.as_ptr() as _, 14 => g.near.as_ptr() as _, 15 => g.parent.as_ptr(), 16 => g.geo.fert.as_ptr() as _, _ => std::ptr::null() } }
#[no_mangle] pub extern "C" fn len(k: u32) -> u32 { let g = w(); (match k { 0 => g.p.len(), 1 => g.s.len(), 2 => g.pv.len(), 3 => g.rl.len(), 4 => g.wars.len(), 5 => g.ev.len(), 6 => g.years.len(), 11 => g.live.len(), 12 => g.res.len(), 17 => g.evn as usize, _ => 0 }) as u32 }
#[no_mangle] pub extern "C" fn set_player(i: u32) { let g = w(); if g.player != NONE { let x = p(g.player); x.flags &= !PLAYER; if x.title == 3 { g.rl[x.tid as usize].player = 0; } } g.player = i; if i != NONE { let x = p(i); x.flags |= PLAYER | PINNED; if x.title == 3 { g.rl[x.tid as usize].player = 1; } } }
#[no_mangle] pub extern "C" fn children(i: u32) -> u32 { put(&crate::people::children(i)) }
#[no_mangle] pub extern "C" fn siblings(i: u32) -> u32 { put(&crate::people::siblings(i)) }
#[no_mangle] pub extern "C" fn heir(i: u32, law: u32) -> u32 { crate::politics::heir(i, law as u8) }
#[no_mangle] pub extern "C" fn kill(i: u32, c: u32) { crate::people::kill(i, c as u8) }
#[no_mangle] pub extern "C" fn note(i: u32, k: u32, d: u32) { crate::people::note(i, k, d) }
#[no_mangle] pub extern "C" fn wed(a: u32, b: u32) { crate::people::wed(a, b) }
#[no_mangle] pub extern "C" fn birth(m: u32, f: u32) -> u32 { crate::people::birth(m, f) }
#[no_mangle] pub extern "C" fn move_to(i: u32, s: u32) { let x = p(i); let (t, sp) = (x.title, x.spouse); x.title = 0; let keep = x.flags; let from = x.sett; crate::people::move_house(i, s as u16); let x = p(i); x.sett = s as u16; x.title = t; x.flags = keep; if sp != NONE && p(sp).alive() && p(sp).sett == from { p(sp).sett = s as u16; } }
#[no_mangle] pub extern "C" fn affinity(a: u32, b: u32) -> i32 { crate::people::affinity(a, b) }
#[no_mangle] pub extern "C" fn kin(a: u32, b: u32) -> u32 { crate::people::kin(a, b) as u32 }
#[no_mangle] pub extern "C" fn choose_work(i: u32) { crate::people::choose_work(i) }
#[no_mangle] pub extern "C" fn give_sett(s: u32, i: u32) { crate::politics::give_sett(s as u16, i) }
#[no_mangle] pub extern "C" fn give_prov(q: u32, i: u32) { crate::politics::give_prov(q as u16, i) }
#[no_mangle] pub extern "C" fn crown(r: u32, i: u32) { crate::politics::crown(r as u8, i) }
#[no_mangle] pub extern "C" fn refresh_title(i: u32) { crate::politics::refresh_title(i) }
#[no_mangle] pub extern "C" fn found_faith(i: u32) -> u32 { crate::politics::found_faith(i) }
#[no_mangle] pub extern "C" fn command(win: u32, los: u32, lw: f32, ll: f32) -> u32 { crate::politics::command(win as usize, los as usize, lw, ll) }
#[no_mangle] pub extern "C" fn declare(a: u32, d: u32, cause: u32, goal: u32) { crate::politics::declare(a as usize, d as usize, cause as u8, goal as u16) }
#[no_mangle] pub extern "C" fn peace(k: u32) { crate::politics::peace(k as usize) }
#[no_mangle] pub extern "C" fn muster(r: u32, z: f32) { crate::politics::muster(r as usize, z) }
#[no_mangle] pub extern "C" fn revolt(q: u32, l: u32) -> u32 { crate::politics::revolt(q as usize, l).map(|k| k as u32).unwrap_or(NONE) }
#[no_mangle] pub extern "C" fn log_event(k: u32, imp: u32, a: u32, b: u32, c: u32, d: u32) { event(k as u8, imp as u8, a, b, c, d) }
#[no_mangle] pub extern "C" fn enlist(i: u32, r: u32) { let x = p(i); if x.army > 0 { let a = x.army as usize - 1; w().armies[a].retain(|&k| k != i); x.army = 0; x.flags &= !LEVY; } if r < 48 { x.army = r as u8 + 1; x.flags |= LEVY; w().armies[r as usize].push(i); w().rl[r as usize].armymen += 1; } }
#[no_mangle] pub extern "C" fn neighbour(s: u32) -> u32 { crate::people::neighbour(s as u16) }
#[no_mangle] pub extern "C" fn adjacent(q: u32) -> u32 { let g = w(); let a = &g.adj[q as usize]; for (k, e) in a.iter().enumerate() { buf()[k * 3] = e.0 as i32; buf()[k * 3 + 1] = (e.1 * 10.0) as i32; buf()[k * 3 + 2] = e.2 as i32; } a.len() as u32 }
/// The great offices of a realm: who holds each, and what each is worth to it, in hundredths.
#[no_mangle] pub extern "C" fn council(r: u32) -> u32 { let g = w(); let r = r as usize; let mut l: Vec<u32> = g.council[r].to_vec(); for k in 0..crate::council::SEATS { l.push((crate::council::worth(r, k) * 100.0) as i32 as u32); } put(&l) }
#[no_mangle] pub extern "C" fn seat(r: u32, k: u32, i: u32) { crate::council::seat(r as usize, k as usize, i) }
#[no_mangle] pub extern "C" fn ability(i: u32, k: u32) -> f32 { crate::council::ability(i, k as usize) }
#[no_mangle] pub extern "C" fn nominees(r: u32, k: u32, n: u32) -> u32 { put(&crate::council::nominees(r as usize, k as usize, n as usize)) }
/// The player leads the army of realm `r` (255 for nobody's), towards province `aim`, in the manner `how`.
#[no_mangle] pub extern "C" fn lead(r: u32, aim: u32, how: u32) { let l = &mut w().lead; l.realm = r as usize; l.aim = aim as u16; l.how = how as usize; if r == 255 { l.fight = 0; } }
/// A battle that waits for the player: its war plus one, or 0. The place is written to the buffer.
#[no_mangle] pub extern "C" fn fight() -> u32 { let l = &w().lead; put(&[l.place as u32]); if l.fight > 0 && w().wars[l.fight as usize - 1].active == 0 { return 0; } l.fight }
#[no_mangle] pub extern "C" fn settle(win: u32, mine: f32, theirs: f32, weight: f32) -> u32 { let (a, b) = crate::council::settle(win == 1, mine, theirs, weight); put(&[a, b]) }
/// Whom the player supports for the crown they live under, or NONE. Forgets what the electors were told before.
#[no_mangle] pub extern "C" fn campaign(back: u32) { let o = &mut w().poll; o.back = back; o.sway.clear(); }
#[no_mangle] pub extern "C" fn sway(voter: u32, who: u32, much: f32) { w().poll.sway.push((voter, who, much)); }
#[no_mangle] pub extern "C" fn elective(r: u32) -> u32 { crate::election::elective(r as usize) as u32 }
#[no_mangle] pub extern "C" fn race(r: u32) -> u32 { put(&crate::election::race(r as usize)) }
/// The realm whose throne waits for a vote, or 255.
#[no_mangle] pub extern "C" fn vacant() -> u32 { w().poll.realm as u32 }
/// The last vote the player took part in: realm, winner, votes for the winner, votes for the player's side, all votes, month.
#[no_mangle] pub extern "C" fn ballot() -> u32 { let l = w().poll.last; put(&l) }
/// The best empty spots of a province, as cells of the map.
#[no_mangle] pub extern "C" fn sites(q: u32, castle: u32) -> u32 { put(&crate::estate::sites(q as usize, castle == 1)) }
#[no_mangle] pub extern "C" fn found(cell: u32, kind: u32, castle: u32, lord: u32) -> u32 { crate::estate::found(cell, kind as u8, castle == 1, lord) as u32 }
#[no_mangle] pub extern "C" fn charter(s: u32, by: u32) { crate::estate::charter(s as u16, by) }
#[no_mangle] pub extern "C" fn castle(s: u32, by: u32) { crate::estate::castle(s as u16, by) }
/// The soldiers somebody keeps: the realm they serve (255 that of their master, 254 none), how many, and what they are worth.
#[no_mangle] pub extern "C" fn follow(i: u32, r: u32, men: f32, worth: f32) { crate::estate::follow(i, r as usize, men, worth) }
#[no_mangle] pub extern "C" fn followers(i: u32) -> f32 { crate::estate::retinue(i).map(|t| t.band.men).unwrap_or(0.0) }
#[no_mangle] pub extern "C" fn followers_worth(i: u32) -> f32 { crate::estate::retinue(i).map(|t| t.band.worth).unwrap_or(0.0) }
#[no_mangle] pub extern "C" fn hired_men(r: u32) -> f32 { crate::estate::hired_men(r as usize) }
/// How many battles (0) or finished wars (1) there have been, and one of them by its number; what is forgotten gives nothing.
#[no_mangle] pub extern "C" fn annals(k: u32) -> u32 { let l = &w().annals; (l.gone[k as usize & 1] + if k == 0 { l.battles.len() } else { l.wars.len() }) as u32 }
#[no_mangle] pub extern "C" fn battle(k: u32) -> u32 { let l = &w().annals; let Some(b) = (k as usize).checked_sub(l.gone[0]).and_then(|k| l.battles.get(k)) else { return 0 }; let mut o = vec![b.month as u32, b.place]; for s in [&b.won, &b.lost] { o.extend([s.realm, s.name, s.men, s.dead, s.lead, s.fallen.len() as u32]); o.extend(&s.fallen); } put(&o) }
#[no_mangle] pub extern "C" fn past_war(k: u32) -> u32 { let l = &w().annals; let Some(x) = (k as usize).checked_sub(l.gone[1]).and_then(|k| l.wars.get(k)) else { return 0 }; let mut o = vec![x.start as u32, x.end as u32, x.att, x.def, x.atn, x.den, x.cause, x.win, x.lossa, x.lossd, x.battles, x.sieges, x.gold]; o.extend(&x.taken); put(&o) }
/// Every cult: place, god, power, heat, month of its beginning, leader.
#[no_mangle] pub extern "C" fn cults() -> u32 { let l: Vec<u32> = w().covens.iter().flat_map(|c| [c.s as u32, c.god as u32, c.power as u32, c.heat as u32, c.since as u32, c.lead]).collect(); put(&l) }
#[no_mangle] pub extern "C" fn cult_people(k: u32) -> u32 { put(&crate::dark::members(k as usize)) }
#[no_mangle] pub extern "C" fn cult_found(s: u32, god: u32, lead: u32) -> u32 { crate::dark::found(s as u16, god as u8, lead) as u32 }
#[no_mangle] pub extern "C" fn cult_stir(k: u32, power: f32, heat: f32) { let c = &mut w().covens[k as usize]; c.power = (c.power + power).max(1.0); c.heat = (c.heat + heat).clamp(0.0, 100.0); }
#[no_mangle] pub extern "C" fn cult_lead(k: u32, i: u32) { w().covens[k as usize].lead = i; }
#[no_mangle] pub extern "C" fn cult_hunt(k: u32) -> u32 { crate::dark::hunt(k as usize) }
#[no_mangle] pub extern "C" fn cult_hour(k: u32) { crate::dark::hour(k as usize) }
#[no_mangle] pub extern "C" fn act_of_god(kind: u32, scope: u32, s: u32, force: u32, x: u32) -> u32 { crate::dark::act(kind, scope, s as usize, force, x) }
#[no_mangle] pub extern "C" fn wake(i: u32) -> u32 { crate::dark::wake(i) as u32 }
#[no_mangle] pub extern "C" fn power(r: u32) -> f32 { crate::politics::power(r as usize) }
/// Unmarried people near a settlement whom `i` might marry.
#[no_mangle] pub extern "C" fn matches(i: u32) -> u32 {
    let g = w(); let x = p(i); let fem = x.female(); let mut out: Vec<(i32, u32)> = vec![]; let b = x.body(); let high = x.class >= GENTRY && x.class != CLERGY;
    let mut from: Vec<u32> = vec![]; let mut near = vec![x.sett]; near.extend(g.near[x.sett as usize]); near.push(g.pv[g.s[x.sett as usize].prov as usize].town);
    for s in near { from.extend(if fem { &g.single_m[s as usize] } else { &g.single_f[s as usize] }); }
    if high { if fem { from.extend(&g.nobles_m); } else { for &k in &g.live { let y = p(k); if y.class >= GENTRY && y.class != CLERGY && y.female() && y.spouse == NONE && y.body() > 16.0 && y.body() < 45.0 { from.push(k); } } } }
    from.sort(); from.dedup();
    for k in from { let y = p(k); if !y.alive() || k == i || y.folk != x.folk || y.spouse != NONE || y.flags & (VOW | JAILED) != 0 || crate::people::kin(i, k) { continue; } let d = y.body() - b; if d.abs() > 16.0 || y.body() < 16.0 { continue; }
        let dc = (y.class as i32 - x.class as i32).abs(); if dc > 3 { continue; } out.push((crate::people::affinity(k, i) + crate::people::affinity(i, k) - (d.abs() * 1.2) as i32 - dc * 7 + y.attr[CHA] as i32 / 4 + if y.sett == x.sett { 12 } else { 0 }, k)); }
    out.sort_by(|a, b| b.cmp(a)); out.truncate(60); put(&out.iter().map(|t| t.1).collect::<Vec<_>>())
}
/// Search the living. Criteria arrive in the buffer; see `query` in engine.js. Returns the total, then ids start at 1.
#[no_mangle] pub extern "C" fn search() -> u32 {
    let g = w(); let q: Vec<i32> = buf()[..6000].to_vec(); let bit = |m: i32, v: u8| m as u32 >> v & 1 == 1;
    let (sort, max, toks) = (q[30], q[31].clamp(1, 500) as usize, q[32] as usize); let mut top: Vec<(i64, u32)> = vec![]; let mut n = 0u32; let mut r = crate::util::Rng(g.rng.0 ^ (g.month as u64 * 7919) ^ (q[33] as u64) << 20 | 1);
    let glen: Vec<u32> = (0..32).map(|k| q[40 + k].max(1) as u32).collect();
    for &i in &g.live {
        let x = p(i); if !x.alive() { continue; } let fem = x.female();
        if q[2] >= 0 && (fem as i32) != q[2] || !bit(q[3], x.folk) || !bit(q[4], x.culture) || !bit(q[5], x.class) || !bit(q[6], x.faith) { continue; }
        if q[7 + (x.occ as usize >> 5)] as u32 >> (x.occ & 31) & 1 == 0 { continue; }
        let a = x.age(); if a < q[0] || a > q[1] { continue; }
        if q[11] >= 0 && x.sett as i32 != q[11] { continue; } if q[9] >= 0 || q[10] >= 0 { let v = g.s[x.sett as usize].prov as usize; if q[10] >= 0 && v as i32 != q[10] || q[9] >= 0 && g.pv[v].realm as i32 != q[9] { continue; } }
        let wl = x.wealth + x.land; if wl < q[12] as f32 || q[13] > 0 && wl > q[13] as f32 { continue; }
        if x.flags as i32 & q[14] != q[14] || q[15] != 0 && x.cond as i32 & q[15] == 0 || q[16] == 1 && x.ill == 0 || (x.title as i32) < q[17] { continue; }
        if q[18] == 0 && x.spouse != NONE || q[18] == 1 && x.spouse == NONE || (x.kids as i32) < q[19] || x.traits as i32 & q[20] != q[20] { continue; }
        if q[21] == 1 && !(x.child != NONE && crate::people::children(i).iter().any(|&c| p(c).alive())) { continue; }
        if (0..12).any(|k| (x.attr[k] as i32) < q[72 + k]) { continue; }
        // a name token may match the given name or the family name
        let mut ok = true; for t in 0..toks { let o = 100 + t * 2200; let c = x.culture as usize * 2 + fem as usize; let nm = x.name as u32 % glen[c]; let giv = q[o + c * 4 + (nm >> 5) as usize] as u32 >> (nm & 31) & 1 == 1; let sur = q[o + 128 + (x.surname >> 5) as usize] as u32 >> (x.surname & 31) & 1 == 1; if !giv && !sur { ok = false; break; } } if !ok { continue; }
        n += 1;
        let k = match sort { 1 => a as i64, 2 => -(a as i64), 3 => wl as i64, 4 => x.title as i64 * 1000 + x.class as i64 * 100 + x.attr[CHA] as i64, 5 => x.attr.iter().take(6).map(|&v| v as i64).sum(), 6 => x.rep as i64, 7 => x.kids as i64, _ => 0 } * 4096 + (r.next() & 4095) as i64;
        if top.len() < max { top.push((k, i)); if top.len() == max { top.sort_by(|a, b| b.cmp(a)); } } else if k > top[max - 1].0 { let at = top.partition_point(|t| t.0 > k); top.insert(at, (k, i)); top.pop(); }
    }
    top.sort_by(|a, b| b.cmp(a)); for (k, t) in top.iter().enumerate() { buf()[k + 1] = t.1 as i32; } buf()[0] = top.len() as i32; n
}
