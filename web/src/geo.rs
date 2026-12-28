//! Lands and seas: elevation, climate, rivers, biomes, provinces and the routes between them.
use crate::util::*;
use std::cmp::Reverse;
use std::collections::BinaryHeap;
/// Width and height of the map in cells. They are set before a world is made, and always stand three to two.
static mut WIDE: usize = 768;
pub fn measure(w: usize) { unsafe { WIDE = w; } }
#[inline(always)] pub fn mw() -> usize { unsafe { WIDE } }
#[inline(always)] pub fn mh() -> usize { unsafe { WIDE * 2 / 3 } }
#[inline(always)] pub fn cells() -> usize { mw() * mh() }
pub const NOPROV: u16 = 0xFFFF;
// biomes
pub const DEEP: u8 = 0; pub const SHALLOW: u8 = 1; pub const LAKE: u8 = 2; pub const ICE: u8 = 3;
pub const TAIGA: u8 = 4; pub const FOREST: u8 = 5; pub const PLAIN: u8 = 6; pub const STEPPE: u8 = 7;
pub const SCRUB: u8 = 8; pub const DESERT: u8 = 9; pub const MARSH: u8 = 10; pub const HILL: u8 = 11;
pub const MOUNTAIN: u8 = 12; pub const ELDER: u8 = 13; pub const ASH: u8 = 14;

pub struct Geo {
    pub elev: Vec<f32>, pub biome: Vec<u8>, pub river: Vec<u8>, pub fert: Vec<f32>,
    pub temp: Vec<f32>, pub wet: Vec<f32>, pub prov: Vec<u16>,
}
pub struct Edge { pub a: u16, pub b: u16, pub dist: f32, pub sea: bool }

#[inline] pub fn is_sea(b: u8) -> bool { b <= SHALLOW }
#[inline] pub fn is_land(b: u8) -> bool { b > LAKE }
pub fn nb4(i: usize) -> impl Iterator<Item = usize> {
    let (x, y) = (i % mw(), i / mw());
    [(x > 0, i.wrapping_sub(1)), (x + 1 < mw(), i + 1), (y > 0, i.wrapping_sub(mw())), (y + 1 < mh(), i + mw())]
        .into_iter().filter(|t| t.0).map(|t| t.1)
}
pub fn nb8(i: usize) -> impl Iterator<Item = usize> {
    let (x, y) = ((i % mw()) as i32, (i / mw()) as i32);
    (0..9).filter(|k| *k != 4).filter_map(move |k| {
        let (nx, ny) = (x + k % 3 - 1, y + k / 3 - 1);
        if nx < 0 || ny < 0 || nx >= mw() as i32 || ny >= mh() as i32 { None } else { Some(ny as usize * mw() + nx as usize) }
    })
}
fn key(v: f32) -> u32 { ((v + 1000.0) * 100000.0) as u32 }

pub fn generate(seed: u32, land_share: f32) -> Geo {
    let mut r = Rng(seed as u64 * 0x9E3779B97F4A7C15 + 77);
    for _ in 0..5 { r.next(); }
    let mut elev = vec![0f32; cells()];
    // several continental cores so that there is always more than one landmass
    let cores: Vec<(f32, f32, f32, f32)> = (0..6).map(|k| {
        let ang = k as f32 * 1.047 + r.range(-0.3, 0.3);
        (0.5 + 0.30 * ang.cos() + r.range(-0.07, 0.07), 0.5 + 0.27 * ang.sin() + r.range(-0.07, 0.07), r.range(0.10, 0.24), r.range(0.10, 0.22))
    }).collect();
    let mut ridge = vec![0f32; cells()];
    for y in 0..mh() { for x in 0..mw() {
        let (u, v) = (x as f32 / mw() as f32, y as f32 / mh() as f32);
        let (px, py) = (x as f32 / 128.0, y as f32 / 128.0);
        let wx = fbm(seed ^ 1, px, py, 4) * 1.1; let wy = fbm(seed ^ 2, px + 5.0, py, 4) * 1.1;
        let base = fbm(seed ^ 3, px + wx, py + wy, 7);
        let mut c: f32 = -0.25;
        for k in &cores { let d = ((u - k.0) / k.2).powi(2) + ((v - k.1) / k.3).powi(2); c = c.max(0.42 - 0.40 * d.sqrt()); }
        let edge = (u.min(1.0 - u) * 9.0).min(v.min(1.0 - v) * 7.0).min(1.0);
        let i = y * mw() + x;
        let rd = 1.0 - (fbm(seed ^ 9, px * 1.3 + wx * 0.6, py * 1.3 + wy * 0.6, 5) * 3.2).abs();
        let band = (fbm(seed ^ 10, px * 0.6, py * 0.6, 2) * 3.0 + 0.45).clamp(0.0, 1.0);
        ridge[i] = (rd.max(0.0).powi(3) * band).min(1.0);
        elev[i] = base * 1.15 + c + (edge - 1.0) * 0.9;
    } }
    let mut sorted = elev.clone();
    sorted.sort_by(|a, b| a.partial_cmp(b).unwrap());
    let sea = sorted[((1.0 - land_share) * cells() as f32) as usize];
    for i in 0..cells() { let e = elev[i] - sea; elev[i] = if e > 0.0 { e + ridge[i] * (e * 5.0).min(1.0) * 0.9 } else { e }; }
    // open sea = water connected to the map edge or a large basin; small basins are lakes
    let mut comp = vec![0u8; cells()];
    for s in 0..cells() { if elev[s] <= 0.0 && comp[s] == 0 {
        let mut st = vec![s]; let mut cells = vec![]; comp[s] = 1;
        while let Some(i) = st.pop() { cells.push(i); for j in nb4(i) { if elev[j] <= 0.0 && comp[j] == 0 { comp[j] = 1; st.push(j); } } }
        if cells.len() < 220 { for c in cells { comp[c] = 2; } }
    } }
    // priority flood: every land cell drains to the sea
    let mut down = vec![u32::MAX; cells()]; let mut seen = vec![false; cells()]; let mut order = Vec::with_capacity(cells());
    let mut h = BinaryHeap::new();
    for i in 0..cells() { if comp[i] == 1 { seen[i] = true; if nb4(i).any(|j| comp[j] != 1) { h.push(Reverse((key(0.0), i as u32))); } } }
    while let Some(Reverse((k, i))) = h.pop() {
        order.push(i);
        for j in nb8(i as usize) { if !seen[j] { seen[j] = true; down[j] = i; h.push(Reverse((k.max(key(elev[j] + 0.02 * noise(seed ^ 20, (j % mw()) as f32 / 3.0, (j / mw()) as f32 / 3.0))) + 1, j as u32))); } }
    }
    // climate: warm south, cold north, westerly wind carries rain until mountains take it
    let mut temp = vec![0f32; cells()]; let mut wet = vec![0f32; cells()];
    for y in 0..mh() {
        let mut m = 0.8f32;
        for x in 0..mw() {
            let i = y * mw() + x; let v = y as f32 / mh() as f32;
            let (nx, ny) = (x as f32 / 90.0, y as f32 / 90.0);
            temp[i] = -4.0 + 27.0 * v + fbm(seed ^ 30, nx, ny, 3) * 7.0 - elev[i].max(0.0) * 13.0;
            if comp[i] == 1 { m += (1.0 - m) * 0.09; } else { let up = if x > 0 { (elev[i] - elev[i - 1]).max(0.0) } else { 0.0 }; m -= m * (0.0065 + up * 0.35).min(0.3); m = m.max(0.12); }
            wet[i] = (m + fbm(seed ^ 31, nx, ny, 4) * 0.65 - (v - 0.72).max(0.0) * 1.25).clamp(0.0, 1.0);
        }
    }
    for _ in 0..3 { let w2 = wet.clone(); for i in 0..cells() { let (mut s, mut n) = (w2[i] * 2.0, 2.0); for j in nb8(i) { s += w2[j]; n += 1.0; } wet[i] = s / n; } }
    let mut acc = vec![0f32; cells()];
    for i in 0..cells() { if comp[i] != 1 { acc[i] = 0.15 + wet[i]; } }
    for &i in order.iter().rev() { let d = down[i as usize]; if d != u32::MAX { acc[d as usize] += acc[i as usize]; } }
    let mut biome = vec![0u8; cells()]; let mut river = vec![0u8; cells()]; let mut fert = vec![0f32; cells()];
    for i in 0..cells() {
        let e = elev[i];
        if comp[i] == 1 { biome[i] = if e > -0.10 { SHALLOW } else { DEEP }; continue; }
        if comp[i] == 2 { biome[i] = LAKE; continue; }
        river[i] = if acc[i] > 900.0 { 3 } else if acc[i] > 300.0 { 2 } else if acc[i] > 90.0 { 1 } else { 0 };
        let (t, w) = (temp[i], wet[i]);
        let mg = fbm(seed ^ 40, (i % mw()) as f32 / 40.0, (i / mw()) as f32 / 40.0, 3);
        biome[i] = if e > 0.78 { MOUNTAIN } else if t < 0.5 { ICE }
            else if e > 0.5 { HILL }
            else if t < 5.0 { TAIGA }
            else if w > 0.70 && e < 0.09 && river[i] > 0 { MARSH }
            else if w < 0.20 { if t > 15.0 { DESERT } else { STEPPE } }
            else if w < 0.36 { if t > 15.0 { SCRUB } else { STEPPE } }
            else if t > 16.0 { if w > 0.55 { PLAIN } else { SCRUB } }
            else if w > 0.56 || mg > 0.1 { FOREST } else { PLAIN };
        if biome[i] == FOREST && mg > 0.30 { biome[i] = ELDER; }
        if (biome[i] == STEPPE || biome[i] == HILL || biome[i] == DESERT) && mg < -0.33 { biome[i] = ASH; }
        let b: f32 = match biome[i] { ICE => 0.03, TAIGA => 0.22, FOREST => 0.72, PLAIN => 1.25, STEPPE => 0.35, SCRUB => 0.75, DESERT => 0.06, MARSH => 0.45, HILL => 0.42, MOUNTAIN => 0.07, ELDER => 0.5, ASH => 0.1, _ => 0.0 };
        fert[i] = b + if river[i] > 0 && biome[i] != MOUNTAIN { 0.18 * river[i] as f32 + if biome[i] == DESERT { 0.5 } else { 0.0 } } else { 0.0 };
    }
    for i in 0..cells() { if is_land(biome[i]) && biome[i] != MOUNTAIN && nb8(i).any(|j| is_sea(biome[j])) { fert[i] += 0.16; } }
    Geo { elev, biome, river, fert, temp, wet, prov: vec![NOPROV; cells()] }
}

/// Divide the land into provinces and find the land and sea routes between them.
pub fn provinces(g: &mut Geo, want: usize, r: &mut Rng) -> (Vec<u32>, Vec<Edge>) {
    let land: Vec<u32> = (0..cells() as u32).filter(|&i| is_land(g.biome[i as usize])).collect();
    let mut seeds: Vec<u32> = vec![];
    let mut tries = 0;
    let base = (land.len() as f32 / want as f32).sqrt();
    while seeds.len() < want && tries < want * 400 {
        tries += 1;
        let c = land[r.below(land.len() as u32) as usize];
        let f = g.fert[c as usize];
        let relax = 1.0 - tries as f32 / (want as f32 * 400.0) * 0.6;
        let md = base * (1.45 - 0.62 * f.min(1.2)) * relax;
        let (x, y) = ((c as usize % mw()) as f32, (c as usize / mw()) as f32);
        if seeds.iter().all(|&s| { let (a, b) = ((s as usize % mw()) as f32, (s as usize / mw()) as f32); (a - x) * (a - x) + (b - y) * (b - y) > md * md }) { seeds.push(c); }
    }
    // order provinces roughly from the north-west so ids are spatially close
    seeds.sort_by_key(|&c| (c as usize / mw() / 48) * 10000 + c as usize % mw());
    let mut dist = vec![f32::MAX; cells()]; let mut h = BinaryHeap::new();
    for (p, &c) in seeds.iter().enumerate() { dist[c as usize] = 0.0; g.prov[c as usize] = p as u16; h.push(Reverse((0u32, c))); }
    while let Some(Reverse((k, i))) = h.pop() {
        let i = i as usize; if k > (dist[i] * 1000.0) as u32 { continue; }
        for j in nb4(i) { if is_land(g.biome[j]) || g.biome[j] == LAKE {
            let c = match g.biome[j] { MOUNTAIN => 4.0, HILL => 1.7, LAKE => 5.0, MARSH => 1.6, _ => 1.0 } + if (g.river[j] > 1) != (g.river[i] > 1) { 1.5 } else { 0.0 } + (hash(j as u32) & 255) as f32 / 400.0;
            if dist[i] + c < dist[j] { dist[j] = dist[i] + c; g.prov[j] = g.prov[i]; h.push(Reverse(((dist[j] * 1000.0) as u32, j as u32))); }
        } }
    }
    // islands without a seed join the nearest province
    for i in 0..cells() { if is_land(g.biome[i]) && g.prov[i] == NOPROV {
        let (x, y) = ((i % mw()) as f32, (i / mw()) as f32);
        let (mut b, mut bd) = (0, f32::MAX);
        for (p, &s) in seeds.iter().enumerate() { let d = ((s as usize % mw()) as f32 - x).powi(2) + ((s as usize / mw()) as f32 - y).powi(2); if d < bd { bd = d; b = p; } }
        g.prov[i] = b as u16;
    } }
    let mut m: std::collections::BTreeMap<(u16, u16, bool), (f32, u32)> = Default::default();
    let cd = |a: u16, b: u16| { let (p, q) = (seeds[a as usize] as usize, seeds[b as usize] as usize); (((p % mw()) as f32 - (q % mw()) as f32).powi(2) + ((p / mw()) as f32 - (q / mw()) as f32).powi(2)).sqrt() };
    for i in 0..cells() { let a = g.prov[i]; if a == NOPROV { continue; } for j in nb4(i) { let b = g.prov[j]; if b != NOPROV && a < b {
        let e = m.entry((a, b, false)).or_insert((cd(a, b), 0)); e.1 += 1;
        if g.biome[i] == MOUNTAIN || g.biome[j] == MOUNTAIN { e.0 += 0.8; }
    } } }
    // sea routes: spread every coast over the water, link the coasts that meet
    let mut lab = vec![NOPROV; cells()]; let mut sd = vec![u32::MAX; cells()]; let mut q = std::collections::VecDeque::new();
    for i in 0..cells() { if is_sea(g.biome[i]) { if let Some(j) = nb4(i).find(|&j| is_land(g.biome[j])) { lab[i] = g.prov[j]; sd[i] = 1; q.push_back(i); } } }
    while let Some(i) = q.pop_front() { for j in nb4(i) { if is_sea(g.biome[j]) && lab[j] == NOPROV { lab[j] = lab[i]; sd[j] = sd[i] + 1; q.push_back(j); } } }
    for i in 0..cells() { let a = lab[i]; if a == NOPROV { continue; } for j in nb4(i) { let b = lab[j]; if b != NOPROV && a < b {
        let d = (sd[i] + sd[j]) as f32; if d < 170.0 { let e = m.entry((a, b, true)).or_insert((d, 0)); if d < e.0 { e.0 = d; } e.1 += 1; }
    } } }
    let edges = m.into_iter().filter(|(k, v)| k.2 || v.1 > 1).map(|(k, v)| Edge { a: k.0, b: k.1, dist: v.0, sea: k.2 }).collect();
    (seeds, edges)
}
