//! The world state and its creation: provinces, realms, settlements and every inhabitant.
use crate::defs::*;
use crate::geo::*;
use crate::util::*;

pub struct World {
    pub seed: u32, pub month: i32, pub rng: Rng, pub geo: Geo, pub edges: Vec<Edge>,
    pub adj: Vec<Vec<(u16, f32, bool)>>,
    pub s: Vec<Sett>, pub pv: Vec<Prov>, pub rl: Vec<Realm>, pub wars: Vec<War>, pub ev: Vec<Ev>, pub evn: u32,
    pub p: Vec<Person>, pub live: Vec<u32>, pub res: Vec<u32>, pub rs: Vec<u32>,
    pub single_m: Vec<Vec<u32>>, pub single_f: Vec<Vec<u32>>, pub armies: Vec<Vec<u32>>, pub nobles_m: Vec<u32>,
    pub years: Vec<Year>, pub cur: Year, pub mort: Vec<f32>, pub player: u32, pub cool: f32, pub coolm: i32,
    pub calib: [f32; 12], pub parent: [u8; NFAITH], pub target: u32, pub kidprob: f32, pub beasts: Vec<(u16, u8, i32)>,
    pub remap: Vec<u32>, pub near: Vec<[u16; 6]>, pub plague_until: i32, pub plague_force: f32, pub inherit: Vec<u32>, pub heads: [u32; NFAITH], pub council: Vec<[u32; crate::council::SEATS]>, pub lead: crate::council::Lead, pub poll: crate::election::Poll,
    pub bands: Vec<crate::estate::Band>, pub retinues: Vec<crate::estate::Retinue>, pub covens: Vec<crate::dark::Coven>, pub annals: crate::annals::Annals,
}
pub static mut W: Option<Box<World>> = None;
#[allow(static_mut_refs)]
#[inline(always)]
pub fn w() -> &'static mut World { unsafe { W.as_mut().unwrap_unchecked() } }
#[inline(always)]
pub fn p(i: u32) -> &'static mut Person { unsafe { let v = &mut w().p; debug_assert!((i as usize) < v.len()); &mut *v.as_mut_ptr().add(i as usize) } }
#[inline(always)]
pub fn rng() -> &'static mut Rng { &mut w().rng }

impl Person {
    #[inline(always)] pub fn alive(&self) -> bool { self.flags & ALIVE != 0 }
    #[inline(always)] pub fn female(&self) -> bool { self.flags & FEMALE != 0 }
    #[inline(always)] pub fn age(&self) -> i32 { (w().month - self.birth as i32) / 12 }
    /// age in the years of a human body
    #[inline(always)] pub fn body(&self) -> f32 { let a = (w().month - self.birth as i32) as f32 / 12.0; if a < 18.0 { a } else { 18.0 + (a - 18.0) * AGEING[self.folk as usize] } }
}
pub fn event(kind: u8, imp: u8, a: u32, b: u32, c: u32, d: u32) {
    let g = w(); let e = Ev { month: g.month as i16, kind, imp, a, b, c, d };
    if g.ev.len() < 8192 { g.ev.push(e) } else { let i = g.evn as usize % 8192; g.ev[i] = e }
    g.evn += 1;
}
pub fn log2ish(x: f32) -> f32 { x.max(1e-6).log2() }

/// `width` of the map in cells, `realms` to begin with, and `folks`, one bit for each of the five that shall live there.
pub fn create(seed: u32, target: u32, land: f32, width: u32, realms: u32, folks: u32) {
    measure(width as usize); let folks = if folks & 31 == 0 { 31 } else { folks }; let humans = folks & 1 == 1; for f in 0..NFAITH { *creed(f) = FIRST_CREEDS[f]; }
    let mut r = Rng((seed as u64 + 1).wrapping_mul(0x9E3779B97F4A7C15)); for _ in 0..8 { r.next(); }
    let mut geo = generate(seed, land);
    let nprov = (184.0 * (width as f32 / 768.0).powf(1.6) * (land / 0.46).sqrt()) as usize;
    let (seeds, edges) = provinces(&mut geo, nprov, &mut r);
    let np = seeds.len();
    let mut adj: Vec<Vec<(u16, f32, bool)>> = vec![vec![]; np];
    for e in &edges { adj[e.a as usize].push((e.b, e.dist, e.sea)); adj[e.b as usize].push((e.a, e.dist, e.sea)); }
    let mut pv = vec![Prov::zero(); np];
    let mut cells: Vec<Vec<u32>> = vec![vec![]; np];
    for i in 0..geo.prov.len() { let q = geo.prov[i]; if q != NOPROV { cells[q as usize].push(i as u32); } }
    let mut tot = 0.0;
    for q in 0..np {
        let v = &mut pv[q]; v.name = q as u16; v.lord = NONE; v.occup = 255; v.tax = 0.1; v.ration = 1.0; v.weather = 1.0;
        let mut cnt = [0u32; 16]; let (mut sx, mut sy) = (0.0, 0.0);
        for &c in &cells[q] { let c = c as usize; v.land += geo.fert[c]; cnt[geo.biome[c] as usize] += 1; sx += (c % mw()) as f32; sy += (c / mw()) as f32; }
        let n = cells[q].len().max(1) as f32; v.x = sx / n; v.y = sy / n;
        v.biome = (0..16).max_by_key(|&b| cnt[b]).unwrap() as u8;
        let sh = |b: u8| cnt[b as usize] as f32 / n;
        let coast = cells[q].iter().filter(|&&c| nb4(c as usize).any(|j| is_sea(geo.biome[j]))).count() as f32 / n;
        let e = &mut v.endow;
        *e = [1.0; 12];
        e[MEAT] = 0.6 + sh(STEPPE) * 1.6 + sh(HILL) * 0.9 + sh(PLAIN) * 0.3 + sh(SCRUB) * 0.2;
        e[WOOL] = e[MEAT];
        e[FISH] = 0.35 + (coast * 7.0).min(1.3);
        e[SALT] = 0.15 + (coast * 5.0).min(0.9) + sh(DESERT) * 1.2 + if r.chance(0.12) { 1.2 } else { 0.0 };
        e[TIMBER] = 0.25 + sh(FOREST) + sh(TAIGA) * 1.2 + sh(ELDER) * 0.9 + sh(HILL) * 0.4;
        e[IRON] = 0.12 + sh(MOUNTAIN) * 2.0 + sh(HILL) * 1.3 + sh(ASH) * 1.4 + if r.chance(0.15) { 0.8 } else { 0.0 };
        e[LUX] = 0.6 + sh(DESERT) * 1.2 + sh(ELDER) * 2.0 + sh(MOUNTAIN) * 1.2 + if r.chance(0.1) { 0.9 } else { 0.0 };
        e[ALE] = 0.7 + sh(SCRUB) * 0.8 + sh(PLAIN) * 0.4;
        v.port = (coast > 0.012) as u8;
        v.fort = 0.6 + sh(MOUNTAIN) * 1.5 + sh(HILL) * 0.6 + r.f() * 0.5;
        tot += v.land;
    }
    for v in &mut pv { v.land *= target as f32 * 1.22 / tot; }
    // cultures: each takes the free region that suits it best, then they spread overland
    let suit = |c: usize, q: usize| -> f32 {
        let k = &CULTS[c]; let v = &pv[q]; let i = seeds[q] as usize;
        let warm = v.y / mh() as f32; let dry = 1.0 - geo.wet[i];
        2.0 - (warm - k.warm).abs() * 5.0 - (dry - k.dry).abs() * 1.6 + if v.biome == k.like { 1.3 } else { 0.0 } + v.endow[IRON] * if k.folk == 1 { 0.9 } else { 0.0 } + if c == 0 || c == 5 { v.port as f32 * 0.5 } else { 0.0 }
    };
    let mut cul = vec![255u8; np]; let mut cost = vec![f32::MAX; np];
    let mut order: Vec<usize> = (0..16).filter(|&c| folks >> CULTS[c].folk & 1 == 1).collect(); order.sort_by_key(|&c| CULTS[c].folk == 0); // non-human homelands first
    let mut heap: Vec<(f32, usize, u8)> = vec![]; let mut taken: Vec<usize> = vec![];
    for &c in &order {
        let best = (0..np).filter(|q| !taken.contains(q)).max_by(|&a, &b| {
            let sp = |q: usize| taken.iter().map(|&t| ((pv[t].x - pv[q].x).powi(2) + (pv[t].y - pv[q].y).powi(2)).sqrt()).fold(200.0, f32::min) / 200.0 * 2.2;
            (suit(c, a) + sp(a)).partial_cmp(&(suit(c, b) + sp(b))).unwrap()
        }).unwrap();
        taken.push(best); heap.push((0.0, best, c as u8)); cost[best] = 0.0; cul[best] = c as u8;
    }
    let mut cn = [0usize; 16];
    while !heap.is_empty() {
        let k = (0..heap.len()).min_by(|&a, &b| heap[a].0.partial_cmp(&heap[b].0).unwrap()).unwrap();
        let (d, q, c) = heap.swap_remove(k); if d > cost[q] || cul[q] != c { continue; }
        cn[c as usize] += 1; let folk = CULTS[c as usize].folk;
        let cap = if folk == 0 { np } else { (if folk == 3 { 10 } else { 7 }) * np / 184 + 1 };
        if humans && cn[c as usize] >= cap { continue; } // without humans the other folks fill the whole land
        for &(b, dist, sea) in &adj[q] {
            let b = b as usize; let step = dist * if sea { 2.4 } else { 1.0 } * (2.6 - suit(c as usize, b)).max(0.35) * if folk > 0 && humans { 1.5 } else { 1.0 };
            if d + step < cost[b] { cost[b] = d + step; cul[b] = c; heap.push((d + step, b, c)); }
        }
    }
    for q in 0..np { let c = if cul[q] == 255 { let d = |o: usize| (pv[o].x - pv[q].x).powi(2) + (pv[o].y - pv[q].y).powi(2); cul[(0..np).filter(|&o| cul[o] != 255).min_by(|&a, &b| d(a).partial_cmp(&d(b)).unwrap()).unwrap()] } else { cul[q] }; pv[q].culture = c; pv[q].faith = CULTS[c as usize].faith; }
    // realms grow inside a culture first
    let nr = (realms as usize).clamp(2, np.min(MAXR - 8)); let mut own = vec![255u8; np]; let mut rl: Vec<Realm> = vec![];
    let mut caps: Vec<usize> = vec![];
    let mut byc: Vec<Vec<usize>> = vec![vec![]; 16]; for q in 0..np { byc[pv[q].culture as usize].push(q); }
    let mut quota = [0usize; 16];
    let mut most: Vec<usize> = (0..16).filter(|&c| !byc[c].is_empty()).collect(); most.sort_by_key(|&c| std::cmp::Reverse(byc[c].len())); for &c in most.iter().take(nr) { quota[c] = 1; } // a people without a realm of its own lives under its neighbours
    while quota.iter().sum::<usize>() < nr { let c = (0..16).filter(|&c| quota[c] < byc[c].len()).max_by(|&a, &b| (byc[a].len() as f32 / quota[a].max(1) as f32).partial_cmp(&(byc[b].len() as f32 / quota[b].max(1) as f32)).unwrap()).unwrap(); quota[c] += 1; }
    for c in 0..16 { for _ in 0..quota[c] {
        let b = *byc[c].iter().filter(|q| !caps.contains(q)).max_by(|&&a, &&b| { let f = |q: usize| pv[q].land * 0.001 + caps.iter().map(|&t| ((pv[t].x - pv[q].x).powi(2) + (pv[t].y - pv[q].y).powi(2)).sqrt()).fold(120.0, f32::min) / 14.0; f(a).partial_cmp(&f(b)).unwrap() }).unwrap();
        caps.push(b); own[b] = rl.len() as u8;
        let k = &CULTS[c]; let mut x = Realm::zero();
        x.ruler = NONE; x.capital = b as u16; x.name = b as u16; x.culture = c as u8; x.faith = k.faith; x.gov = k.gov; x.law = if k.gov == 1 { 2 } else { k.law }; x.alive = 1; x.tax = 0.1; x.stability = 0.6; x.legit = 0.7; x.founded = -(r.below(3000) as i16) - 60; x.serf = (k.serf * 100.0) as u8; x.tol = (creed(k.faith as usize).tol * 100.0) as u8; x.treasury = 60000.0;
        x.color = r.next();
        rl.push(x);
    } }
    if let Some(h) = (0..rl.len()).filter(|&i| rl[i].faith == 1).min_by_key(|&i| byc[rl[i].culture as usize].len()) { rl[h].gov = 3; rl[h].law = 2; }
    let push: Vec<f32> = (0..rl.len()).map(|_| r.range(0.6, 1.7)).collect(); let mut size = vec![1.0f32; rl.len()];
    loop {
        let mut best = (f32::MAX, 0, 0);
        for q in 0..np { if own[q] != 255 { for &(b, d, sea) in &adj[q] { let b = b as usize; if own[b] == 255 {
            let o = own[q] as usize; let cc = pv[caps[o]];
            let s = size[o] / push[o] * 12.0 + ((cc.x - pv[b].x).powi(2) + (cc.y - pv[b].y).powi(2)).sqrt() * 0.7 + d * if sea { 0.9 } else { 0.3 } + if pv[b].culture != rl[o].culture { 90.0 } else { 0.0 };
            if s < best.0 { best = (s, b, o); }
        } } } }
        if best.0 == f32::MAX { break; }
        own[best.1] = best.2 as u8; size[best.2] += 1.0;
    }
    for q in 0..np { if own[q] == 255 { let b = (0..rl.len()).min_by(|&a, &b| { let d = |o: usize| (pv[caps[o]].x - pv[q].x).powi(2) + (pv[caps[o]].y - pv[q].y).powi(2); d(a).partial_cmp(&d(b)).unwrap() }).unwrap(); own[q] = b as u8; } pv[q].realm = own[q]; pv[q].core = own[q]; }

    // settlements
    let mut s: Vec<Sett> = vec![]; let mut plan: Vec<u32> = vec![];
    let mut rank: Vec<usize> = (0..np).collect();
    let pull = |q: usize| pv[q].land * (1.0 + pv[q].port as f32 * 0.5) * if caps.contains(&q) { 2.6 } else { 1.0 };
    rank.sort_by(|&a, &b| pull(b).partial_cmp(&pull(a)).unwrap());
    for q in 0..np {
        pv[q].s0 = s.len() as u16;
        let ppl = pv[q].land / 1.22; let rk = rank.iter().position(|&x| x == q).unwrap() as f32;
        let cit = (16500.0 * (target as f32 / 1e6) / (rk + 2.0).powf(0.62)).min(ppl * 0.5).max(180.0);
        let mut left = ppl - cit; let mut sizes = vec![cit];
        if left > 3000.0 { let t = (left * r.range(0.05, 0.12)).clamp(500.0, 2600.0); sizes.push(t); left -= t; }
        while left > 60.0 { let v = (130.0 + 330.0 * r.f() * r.f() + r.f() * 190.0).min(left); sizes.push(v); left -= v; }
        let mut used: Vec<u32> = vec![];
        for (k, &z) in sizes.iter().enumerate() {
            let mut best = (-1e9f32, cells[q][0]);
            for _ in 0..if k == 0 { 90 } else { 14 } {
                let c = cells[q][r.below(cells[q].len() as u32) as usize]; let i = c as usize;
                let near = nb8(i).any(|j| is_sea(geo.biome[j]));
                let md = used.iter().map(|&u| { let (dx, dy) = ((u as usize % mw()) as f32 - (i % mw()) as f32, (u as usize / mw()) as f32 - (i / mw()) as f32); dx * dx + dy * dy }).fold(1e9, f32::min);
                if md < 2.0 { continue; }
                let sc = geo.fert[i].min(1.4) * 2.0 + geo.river[i] as f32 * if k < 2 { 0.9 } else { 0.2 } + if near { if k < 2 { 1.6 } else { 0.3 } } else { 0.0 } + md.min(if k == 1 { 900.0 } else { 16.0 }).sqrt() * 0.2 + r.f();
                if sc > best.0 { best = (sc, c); }
            }
            let i = best.1 as usize; used.push(best.1);
            let mut x = Sett::zero(); x.cell = best.1; x.lord = NONE; x.prov = q as u16; x.name = s.len() as u16; x.founded = -(r.below(9000) as i16) - 240; x.link = pv[q].s0;
            x.kind = if z > 4200.0 { 3 } else if z > 1100.0 { 2 } else if z > 260.0 { 1 } else { 0 };
            if k == 0 && x.kind < 2 && z > 450.0 { x.kind = 2; }
            x.culture = pv[q].culture; x.faith = pv[q].faith;
            let coast = nb8(i).any(|j| is_sea(geo.biome[j]));
            let e = &pv[q].endow; let b = geo.biome[i];
            // 0 farming 1 fishing 2 mining 3 forest 4 pasture 5 salt 6 vineyard
            x.spec = if k < 2 { 0 } else if coast && r.chance(0.42) { if e[SALT] > 0.7 && r.chance(0.16) { 5 } else { 1 } } else if e[IRON] > 0.6 && (b == HILL || b == MOUNTAIN || b == ASH || r.chance(0.1)) && r.chance(0.4) { 2 } else if (b == FOREST || b == TAIGA || b == ELDER) && r.chance(0.24) { 3 } else if (b == STEPPE || b == HILL || b == SCRUB) && r.chance(0.45) { 4 } else if e[ALE] > 1.1 && r.chance(0.09) { 6 } else { 0 };
            x.bld = if z > 150.0 { B_CHURCH } else { 0 } | if x.kind >= 2 { B_MARKET | B_MILL } else if r.chance(0.4) { B_MILL } else { 0 } | if x.kind == 3 { B_GUILD | B_HOSPITAL | B_CATHEDRAL } else { 0 } | if k == 0 && coast { B_PORT } else { 0 } | if x.spec == 2 { B_MINE } else { 0 } | if k == 0 { B_CASTLE } else if r.chance(0.09) { B_CASTLE } else { 0 } | if r.chance(0.05) { B_ABBEY } else { 0 };
            if x.kind == 3 && r.chance(0.4) || (k == 0 && caps.contains(&q)) { x.bld |= B_SCHOOL; }
            if x.kind == 3 && r.chance(0.3) { x.bld |= B_ARENA; }
            if CULTS[x.culture as usize].folk == 2 || (x.kind == 3 && r.chance(0.12)) { if x.kind >= 2 { x.bld |= B_TOWER; } }
            x.walls = match x.kind { 3 => 3, 2 => 1 + r.below(2) as u8, _ => (x.bld & B_CASTLE != 0) as u8 };
            x.cap = z * 1.22; plan.push(z as u32); s.push(x);
        }
        pv[q].s1 = s.len() as u16; pv[q].town = pv[q].s0;
    }
    let ns = s.len();
    // the six nearest settlements, used for courtship, gossip, migration and contagion
    let mut near = vec![[0u16; 6]; ns];
    for i in 0..ns { let q = s[i].prov as usize; let mut c: Vec<(u32, u16)> = vec![];
        let mut ps = vec![q]; for a in &adj[q] { if !a.2 { ps.push(a.0 as usize); } }
        for z in ps { for j in pv[z].s0..pv[z].s1 { if j as usize != i { let (a, b) = (s[i].cell as usize, s[j as usize].cell as usize); let (dx, dy) = ((a % mw()) as i32 - (b % mw()) as i32, (a / mw()) as i32 - (b / mw()) as i32); c.push(((dx * dx + dy * dy) as u32, j)); } } }
        c.sort(); for k in 0..6 { near[i][k] = c.get(k).map(|t| t.1).unwrap_or(pv[q].s0); }
    }
    let cap = (target as f32 * 2.7) as usize;
    let g = World { seed, month: 0, rng: r, geo, edges, adj, s, pv, rl, wars: vec![War::zero(); 32], ev: Vec::with_capacity(8192), evn: 0,
        p: Vec::with_capacity(cap), live: Vec::with_capacity(target as usize * 2), res: vec![], rs: vec![0; ns + 1], single_m: vec![vec![]; ns], single_f: vec![vec![]; ns],
        armies: vec![vec![]; MAXR], nobles_m: vec![], years: vec![], cur: Year::zero(), mort: vec![], player: NONE, cool: 0.0, coolm: 0, calib: [1.0; 12], parent: [0; NFAITH], target, kidprob: 0.059, beasts: vec![], remap: vec![], near, plague_until: 0, plague_force: 1.0, inherit: vec![], heads: [NONE; NFAITH], council: vec![[NONE; crate::council::SEATS]; MAXR], lead: crate::council::Lead::none(), poll: crate::election::Poll::none(), bands: vec![crate::estate::Band::NONE; MAXR], retinues: vec![], covens: vec![], annals: Default::default() };
    unsafe { W = Some(Box::new(g)); }
    let g = w();
    // yearly chance of death from ordinary causes, by year of bodily age, turned into a monthly chance
    for a in 0..130 { let x = a as f32; let y = match a { 0 => 0.155, 1 => 0.055, 2 => 0.03, 3 | 4 => 0.016, 5..=9 => 0.006, 10..=14 => 0.004, _ => 0.0042 + 0.00085 * ((x - 20.0) * 0.086).exp() }; g.mort.push(1.0 - (1.0 - y.min(0.97)).powf(1.0 / 12.0)); }
    for i in 0..ns { populate(i as u16, plan[i]); }
    crate::politics::initial_titles();
    crate::people::reindex();
    crate::council::month();
    crate::econ::calibrate();
}

pub fn blank() -> Person {
    let mut x = Person::zero(); x.mother = NONE; x.father = NONE; x.spouse = NONE; x.child = NONE; x.sibf = NONE; x.sibm = NONE; x.friend = NONE; x.rival = NONE; x.lover = NONE; x.tid = 0xFFFF; x.death = i16::MAX; x.lastb = i16::MIN / 2; x.health = 75; x.mood = 55; x.flags = ALIVE; x
}
pub fn add(x: Person) -> u32 { let g = w(); g.p.push(x); let i = g.p.len() as u32 - 1; g.live.push(i); i }
pub fn link_child(c: u32, mo: u32, fa: u32) {
    p(c).mother = mo; p(c).father = fa;
    if mo != NONE { p(c).sibm = p(mo).child; p(mo).child = c; p(mo).kids = p(mo).kids.saturating_add(1); }
    if fa != NONE { p(c).sibf = p(fa).child; p(fa).child = c; p(fa).kids = p(fa).kids.saturating_add(1); }
}
/// attributes, looks and temperament: from the parents where they are known, otherwise from folk averages
pub fn endow(x: &mut Person, mo: u32, fa: u32) {
    let r = rng(); let fo = FOLKATTR[x.folk as usize];
    for k in 0..12 {
        let pop = 50.0 + fo[k] as f32;
        let mid = match (mo != NONE, fa != NONE) { (true, true) => (p(mo).attr[k] as f32 + p(fa).attr[k] as f32) * 0.5, (true, false) => (p(mo).attr[k] as f32 + pop) * 0.5, (false, true) => (p(fa).attr[k] as f32 + pop) * 0.5, _ => pop };
        let (h, sd) = if mo == NONE && fa == NONE { (1.0, 16.0) } else if k < 4 { (0.62, 12.5) } else { (0.45, 14.0) };
        let mut v = pop + (mid - pop) * h + r.gauss() * sd;
        if k == STR && x.flags & FEMALE != 0 { v -= 7.0; } else if k == STR { v += 5.0; }
        x.attr[k] = v.clamp(1.0, 100.0) as u8;
    }
    // looks: 3 bits each of hair, eyes, skin, build, height, face
    let mut l = 0u16;
    for k in 0..5 { let sh = k * 3; let from = r.below(10); let v = if from < 4 && mo != NONE { p(mo).looks >> sh & 7 } else if from < 8 && fa != NONE { p(fa).looks >> sh & 7 } else {
        let c = x.culture as u32; match k { 0 => { let w = CULTS[c as usize].warm; let top = if w > 0.6 { 2.2 } else if w > 0.4 { 5.0 } else { 7.99 }; let u = r.f(); ((u * u * 0.6 + u * 0.4) * top) as u16 }, 1 => (r.below(5) + c % 3) as u16 & 7, 2 => ((CULTS[c as usize].warm * 6.0 + r.f() * 1.8) as u16).min(7), _ => ((r.gauss() * 1.4 + 3.5).clamp(0.0, 7.0)) as u16 } }; l |= v << sh; }
    x.looks = l;
    // two to four marks of character out of 32, leaning towards the attributes
    let a = &x.attr; let mut t = 0u32; let n = 2 + r.below(3);
    let hi = |k: usize| a[k] as i32 - 50;
    // pairs (n, n+1) are opposites
    let w8: [i32; 32] = [hi(BRA), -hi(BRA), hi(KIN), -hi(KIN), hi(HON), -hi(HON), hi(DIL), -hi(DIL), hi(TEM), -hi(TEM), hi(AMB), -hi(AMB), hi(PIE), -hi(PIE), hi(CHA), -hi(CHA), hi(INT), -hi(INT), 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
    for _ in 0..n { for _ in 0..8 { let k = r.below(32); let q = w8[k as usize]; if t >> (k ^ 1) & 1 == 0 && (k >= 18 && r.chance(0.35) || r.f() * 45.0 < q as f32) { t |= 1 << k; break; } } }
    x.traits = t;
    let gp = if mo != NONE && p(mo).flags & GIFTED != 0 || fa != NONE && p(fa).flags & GIFTED != 0 { 0.16 } else { 0.0012 } * if x.folk == 2 { 3.0 } else { 1.0 };
    if r.chance(gp) { x.flags |= GIFTED; }
}
pub fn low_surname(c: u8, s: u16) -> u16 { let r = rng(); let h = hash2(s as u32, r.below(26)); ((c as u32 * 3000) + h % 3000) as u16 }
pub fn noble_surname(c: u8) -> u16 { 50000 + c as u16 * 180 + rng().below(180) as u16 }

pub fn wealth0(class: u8, r: &mut Rng) -> (f32, f32) {
    let l = (r.gauss() * 0.75).exp();
    match class { THRALL => (5.0 * l, 0.0), SERF => (110.0 * l, 0.0), FREE => (240.0 * l, 420.0 * l), TOWN => (420.0 * l, 160.0 * l), PATRICIAN => (9000.0 * l, 9000.0 * l), CLERGY => (260.0 * l, 0.0), GENTRY => (4200.0 * l, 14000.0 * l), _ => (26000.0 * l, 90000.0 * l) }
}
/// Fill a settlement with families, oldest first, so that younger couples have living parents and siblings.
fn populate(si: u16, n: u32) {
    let r = rng(); let st = w().s[si as usize]; let c = st.culture; let k = &CULTS[c as usize]; let folk = k.folk as usize; let g = w();
    let foreign = |r: &mut Rng| -> u8 { let q = &g.adj[st.prov as usize]; if q.is_empty() { c } else { g.pv[q[r.below(q.len() as u32) as usize].0 as usize].culture } };
    let hh = (n as f32 / 3.8).max(3.0) as u32;
    let town = st.kind >= 2;
    let mut elders: Vec<u32> = vec![]; // wives; the husband is behind .spouse
    let slow = 1.0 / AGEING[folk];
    for h in 0..hh {
        let q = (h as f32 + r.f()) / hh as f32;
        // body age of the head, 78 down to 19, more of the young
        let ba = 19.0 + 59.0 * (1.0 - q).powf(1.75);
        let real = |b: f32| if b < 18.0 { b } else { 18.0 + (b - 18.0) * slow };
        let ha = real(ba); let wa = real((ba - 1.0 - r.f() * 6.0).max(17.0));
        let mix = if r.chance(if town { 0.12 } else { 0.02 }) { foreign(r) } else { c };
        let cls = if h > hh / 12 && h % 61 == 0 || (st.bld & B_CASTLE != 0 && h == hh / 8) { GENTRY } else if town {
            let x = r.f(); if x < 0.012 && st.kind == 3 { NOBLE } else if x < 0.045 { PATRICIAN } else if x < 0.9 { TOWN } else if x < 0.93 { THRALL } else { FREE }
        } else { let x = r.f(); if x < k.serf { SERF } else if x < 0.97 || k.serf < 0.03 { FREE } else { THRALL } };
        let mk = |age: f32, fem: bool, cls: u8, r: &mut Rng| -> u32 {
            let mut pm = NONE; 
            if !elders.is_empty() && age < 58.0 * slow { for _ in 0..5 { let e = elders[r.below(elders.len() as u32) as usize]; let me = p(e); let d = (0 - me.birth as i32) as f32 / 12.0 - age; let bd = if d < 18.0 { d } else { 18.0 + (d - 18.0) / slow }; if bd > 17.0 && bd < 43.0 && me.culture == mix && me.kids < 9 && (me.class as i32 - cls as i32).abs() <= 1 && !crate::people::children(e).iter().any(|&o| (p(o).birth as f32 + age * 12.0 + 6.0).abs() < 17.0) { pm = e; break; } } }
            let pf = if pm != NONE { p(pm).spouse } else { NONE };
            let mut x = blank(); if fem { x.flags |= FEMALE; }
            x.culture = mix; x.folk = CULTS[mix as usize].folk; x.faith = CULTS[mix as usize].faith; x.class = if pm != NONE && p(pm).class != CLERGY { p(pm).class } else { cls };
            x.sett = si; x.home = si; x.birth = -((age * 12.0) as i16) - r.below(12) as i16; x.name = r.next() as u16;
            x.surname = if pf != NONE { p(pf).surname } else if x.class >= GENTRY { noble_surname(mix) } else { low_surname(mix, si) };
            let (a, b) = wealth0(x.class, r); x.wealth = a * if fem { 0.15 } else { 1.0 }; x.land = if fem { 0.0 } else { b };
            endow(&mut x, pm, pf); x.skill = (r.f() * 30.0 + 40.0f32.min((age - 14.0).max(0.0) * 2.0)) as u8; x.learn = if x.class >= PATRICIAN { 25 + r.below(35) as u8 } else { r.below(12) as u8 };
            if r.chance(match x.class { THRALL | SERF => 0.01, FREE => 0.04, TOWN => 0.2, _ => 0.75 }) { x.flags |= LITERATE; }
            x.arms = if fem { r.below(10) as u8 } else if x.class >= GENTRY { 40 + r.below(40) as u8 } else { 5 + r.below(25) as u8 };
            for (d, pr) in [(SMALLPOX, 0.93f32), (MEASLES, 0.95)] { if r.chance(pr * (age / 12.0).min(1.0)) { x.immune |= 1 << d; } }
            let i = add(x); if pm != NONE || pf != NONE { link_child(i, pm, pf); } i
        };
        let f = mk(wa, true, cls, r); let m = if r.chance(((ba - 40.0) * 0.009).clamp(0.02, 0.4)) { NONE } else { mk(ha, false, p(f).class, r) };
        if m != NONE && p(m).father != NONE && p(m).father == p(f).father { p(f).flags |= WIDOWED; } else if m != NONE { p(f).spouse = m; p(m).spouse = f; } else { p(f).flags |= WIDOWED; }
        // children still at home
        let hus = p(f).spouse; let ba = p(f).body(); let mut y = 18.5;
        while y < ba.min(43.0) {
            y += 0.9 + r.f() * 2.6;
            let cb = (ba - y) * if ba - y > 18.0 { slow } else { 1.0 }; if cb < 0.0 { break; }
            let mut surv = if cb < 1.0 { 0.9 } else if cb < 5.0 { 0.74 } else if cb < 15.0 { 0.66 } else { 0.6 }; surv *= if y > 36.0 { 0.55 } else { 1.0 };
            if cb > 16.0 { surv *= (1.0 - (cb - 16.0) / 7.0).max(0.0); }
            if !r.chance(surv) { continue; }
            let mut x = blank(); if r.chance(0.49) { x.flags |= FEMALE; }
            x.culture = p(f).culture; x.folk = p(f).folk; x.faith = p(f).faith; x.class = p(f).class; x.sett = si; x.home = si; x.birth = -((cb * 12.0) as i16) - r.below(6) as i16; x.name = r.next() as u16;
            x.surname = if hus != NONE { p(hus).surname } else { p(f).surname };
            endow(&mut x, f, hus); if x.class >= PATRICIAN && cb > 8.0 { x.flags |= LITERATE; }
            for (d, pr) in [(SMALLPOX, 0.93f32), (MEASLES, 0.95)] { if r.chance(pr * (cb / 12.0).min(1.0)) { x.immune |= 1 << d; } }
            let i = add(x); link_child(i, f, hus);
        }
        if p(f).body() > 34.0 { elders.push(f); }
    }
}
