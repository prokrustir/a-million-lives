//! Harvests, workshops, markets, trade routes, prices and wages.
use crate::defs::*;
use crate::util::*;
use crate::world::*;

/// which goods each trade makes, and what it uses up per unit
fn maker(g: usize) -> &'static [u8] { match g { GRAIN => &[FARMER, THRALLW], MEAT => &[HERDER, HUNTER, BUTCHER], FISH => &[FISHER], SALT => &[SALTER, MINER], TIMBER => &[WOODCUTTER], WOOL => &[HERDER], IRON => &[MINER], CLOTH => &[WEAVER, TAILOR], TOOLS => &[SMITH, CARPENTER, POTTER], ARMS => &[ARMOURER], ALE => &[BREWER], _ => &[JEWELLER, MAGE] } }
fn input(g: usize) -> &'static [(usize, f32)] { match g { CLOTH => &[(WOOL, 1.0)], TOOLS => &[(IRON, 0.5), (TIMBER, 0.5)], ARMS => &[(IRON, 2.0), (TIMBER, 0.5)], ALE => &[(GRAIN, 0.06)], LUX => &[(IRON, 0.2)], _ => &[] } }
/// how costly each good is to haul
const BULK: [f32; 12] = [1.0, 0.8, 0.7, 0.6, 1.3, 0.45, 0.6, 0.14, 0.2, 0.12, 0.9, 0.04];
fn service(o: u8) -> f32 { match o { MILLER => 1.5, BAKER => 1.15, CARPENTER => 1.25, MASON => 1.35, TAILOR => 1.1, TANNER => 1.0, POTTER => 0.95, BUTCHER => 1.35, PEDLAR => 0.8, INNKEEPER => 1.6, SAILOR => 1.1, SERVANT => 0.72, LABOURER => 0.78, SOLDIER => 1.2, KNIGHT => 3.5, GUARD => 1.1, PRIEST => 1.4, MONK => 0.9, BISHOP => 9.0, SCHOLAR => 1.7, SCRIBE => 1.6, PHYSICIAN => 2.8, MIDWIFE => 0.95, MAGE => 3.0, HEDGE => 0.7, MINSTREL => 0.75, THIEF => 0.4, BEGGAR => 0.3, STEWARD => 2.2, LORD => 9.0, RULER => 60.0, COURTIER => 2.6, HOMEMAKER => 0.45, THRALLW => 0.6, BANKER => 7.0, ADVENTURER => 1.6, GRAVEDIGGER => 0.8, EXECUTIONER => 1.5, SHIPWRIGHT => 1.6, APOTHECARY => 1.9, RETIRED => 0.35, OUTLAW => 0.4, SQUIRE => 1.0, HUNTER => 0.95, _ => 0.0 } }

pub fn months_to_harvest() -> f32 { let m = w().month.rem_euclid(12); ((7 - m).rem_euclid(12)) as f32 + 1.0 }
fn labour(q: usize) -> [f32; 64] { let g = w(); let mut l = [0f32; 64]; for s in crate::estate::places(q) { let z = &g.s[s as usize]; for o in 0..NOCC { l[o] += z.work[o]; } } l }

pub fn calibrate() {
    let g = w();
    for i in 0..g.live.len() { let i = g.live[i]; let x = p(i); if x.body() >= 13.9 { crate::people::choose_work(i); if x.occ == SQUIRE && x.body() > 20.0 { x.occ = KNIGHT; } if x.body() > 64.0 && x.title == 0 && x.class != CLERGY && rng().chance(0.45) { x.occ = RETIRED; } x.skill = (x.skill as f32 * 0.5 + (x.body() - 12.0).clamp(0.0, 38.0) * 1.2 + rng().f() * 14.0) as u8; } }
    crate::people::reindex();
    for z in &mut g.s { for o in 0..64 { z.work[o] = z.occn[o] as f32 * 0.86; } }
    let (mut need, mut made) = ([1f32; 12], [1f32; 12]);
    for q in 0..g.pv.len() { let l = labour(q); let v = &g.pv[q]; for k in 1..12 { need[k] += v.pop as f32 * NEED[k]; for &o in maker(k) { made[k] += l[o as usize] * share(o, k) * YIELD[k] * v.endow[k]; } } }
    for k in 0..12 { if k == WOOL { need[k] = need[CLOTH]; } if k == IRON { need[k] = need[TOOLS] * 0.5 + need[ARMS] * 2.0 + need[LUX] * 0.2; } }
    for k in 1..12 { g.calib[k] = need[k] * 1.12 / made[k]; }
    for v in &mut g.pv { let n = v.pop as f32; for k in 0..12 { v.cons[k] = (n * NEED[k]).max(0.1); v.stock[k] = v.cons[k] * 4.0; v.price[k] = BASE[k]; } v.stock[GRAIN] = n * 0.75 * 10.5; v.cons[WOOL] = v.cons[CLOTH]; v.cons[IRON] = v.cons[TOOLS]; v.stock[WOOL] = v.cons[WOOL] * 4.0; v.stock[IRON] = v.cons[IRON] * 4.0; v.wage = 24.0; v.foodcost = 11.0; for o in 0..64 { v.inc[o] = 24.0 * service(o as u8).max(0.9); } }
}
fn share(o: u8, k: usize) -> f32 { match (o, k) { (HUNTER, MEAT) => 0.8, (BUTCHER, MEAT) => 0.4, (HERDER, MEAT) => 0.7, (HERDER, WOOL) => 1.0, (MINER, SALT) => 0.08, (MINER, IRON) => 1.0, (TAILOR, CLOTH) => 0.3, (CARPENTER, TOOLS) => 0.25, (POTTER, TOOLS) => 0.5, (MAGE, LUX) => 0.4, (THRALLW, GRAIN) => 0.8, _ => 1.0 } }

pub fn month() {
    let g = w(); let mon = g.month.rem_euclid(12); let np = g.pv.len(); let yr = g.month.div_euclid(12);
    if mon == 2 {
        g.cool *= 0.55; let r = rng();
        if r.chance(0.012) { g.cool = r.range(0.12, 0.34); event(E_VOLCANO, 2, (g.cool * 100.0) as u32, 0, 0, 0); }
        // once in a lifetime the rain does not stop for two or three summers, over a whole region (coolm holds the centre and the years left)
        if g.coolm & 7 > 0 { g.coolm -= 1; } else if yr > 0 && r.chance(0.016) { let q = r.below(np as u32) as i32; g.coolm = q * 8 + 2 + r.below(2) as i32; event(E_RAIN, 2, q as u32, 0, 0, 0); }
        let (wet, wx, wy) = if g.coolm & 7 > 0 { let v = &g.pv[(g.coolm / 8) as usize]; (0.5, v.x, v.y) } else { (0.0, 0.0, 0.0) };
        let all = noise(g.seed ^ 500, yr as f32 * 0.61, 0.5) * 0.16;
        for q in 0..np { let v = &mut g.pv[q]; v.weather = (1.0 + all + noise(g.seed ^ 501, v.x / 130.0 + yr as f32 * 7.31, v.y / 130.0) * 0.46 + (rng().f() - 0.5) * 0.12 - g.cool - wet * (-((v.x - wx).powi(2) + (v.y - wy).powi(2)) / 28900.0).exp()).clamp(0.25, 1.4); }
    }
    let left = months_to_harvest(); let mut world_out = 0.0; let mut world_trade = 0.0;
    for q in 0..np {
        let l = labour(q); let v = &mut g.pv[q]; let n = v.pop.max(1) as f32; let dv = 1.0 - v.dev * 0.6;
        v.prod = [0.0; 12]; let farm = l[FARMER as usize] + l[THRALLW as usize] * 0.8; v.farmlab += farm;
        if mon == 7 {
            let avg = v.farmlab / 12.0; v.farmlab = 0.0; let x = avg / (v.land * 0.28);
            let y = v.land * 9.0 * 1.22 * (1.0 - (-1.7 * x).exp()) / (1.0 - (-1.7f32).exp()) * v.weather * dv;
            v.stock[GRAIN] = v.stock[GRAIN] * 0.72 + y; v.prod[GRAIN] = y; v.harvest = y;
        }
        v.stock[GRAIN] *= 0.995;
        let mut use_iron = 0.02;
        for k in 1..12 {
            let mut m = 0.0; for &o in maker(k) { m += l[o as usize] * share(o, k); }
            let mut out = m * YIELD[k] * v.endow[k].max(0.05) * g.calib[k] * if k == MEAT || k == WOOL { 0.7 + 0.3 * v.weather } else { 1.0 } * dv;
            // no point in filling a full warehouse
            out *= (v.price[k] / BASE[k] * 1.6).clamp(0.25, 1.15);
            let want = out; for &(i, per) in input(k) { out = out.min(v.stock[i] * 0.8 / per); }
            for &(i, per) in input(k) { v.stock[i] -= out * per; if i == WOOL { v.cons[i] += (want * per - v.cons[i]) * 0.2; } else if i == IRON { use_iron += want * per; } }
            v.prod[k] = out; v.stock[k] = (v.stock[k] + out) * match k { MEAT | FISH => 0.86, ALE => 0.93, _ => 0.99 }; world_out += out * v.price[k];
        }
        v.cons[IRON] += (use_iron - v.cons[IRON]) * 0.2;
        world_out += v.harvest / 12.0 * v.price[GRAIN];
        // eating
        let need = n * 0.94; let mut got = 0.0;
        for k in [FISH, MEAT] { let c = (need * NEED[k] * (BASE[k] / v.price[k]).powf(0.7) * 1.05).min(v.stock[k] * 0.7).min(need * 0.45); v.stock[k] -= c; v.cons[k] = v.cons[k] * 0.7 + c.max(need * NEED[k] * 0.5) * 0.3; got += c; }
        let want = (need - got).max(0.0); let cover = v.stock[GRAIN] / (want * left + 1.0);
        let c = want * if cover >= 1.0 { 1.0 } else { cover.powf(0.55) }; let c = c.min(v.stock[GRAIN]); v.stock[GRAIN] -= c; got += c; v.cons[GRAIN] = want;
        let ra = (got / need).min(1.0); if ra < 0.8 && v.ration >= 0.8 { event(E_FAMINE, 1, q as u32, (ra * 100.0) as u32, 0, 0); } v.ration = v.ration * 0.4 + ra * 0.6;
        let rich = (v.wage / v.foodcost.max(1.0) / 2.4).clamp(0.5, 2.2);
        for k in [SALT, TIMBER, CLOTH, TOOLS, ARMS, ALE, LUX] {
            let el = match k { LUX => 1.8, CLOTH => 0.9, ALE => 0.7, _ => 0.3 }; let c = (n * NEED[k] * rich.powf(el) * (BASE[k] / v.price[k]).powf(0.75)).min(v.stock[k] * 0.6);
            v.stock[k] -= c; let u = if k == TIMBER { 0.2 } else { 0.3 }; v.cons[k] += (c.max(n * NEED[k] * 0.3) - v.cons[k]) * u;
        }
        // prices follow the stores
        for k in 0..12 {
            let desire = if k == GRAIN { v.cons[k] * (left + 3.0) } else { v.cons[k] * 3.5 };
            let t = BASE[k] * (desire / v.stock[k].max(desire * 0.02 + 0.01)).powf(if k == GRAIN { 1.15 } else { 0.7 }).clamp(0.3, 9.0);
            v.price[k] += (t - v.price[k]) * 0.3;
        }
        v.foodcost = v.foodcost * 0.7 + 0.3 * (v.price[GRAIN] * 0.75 + v.price[MEAT] * 0.13 + v.price[FISH] * 0.12);
    }
    // trade
    for z in &mut g.pv { z.trade *= 0.75; }
    for pass in 0..3 { for e in &g.edges {
        let (a, b) = (e.a as usize, e.b as usize); let (ra, rb) = (g.pv[a].realm as usize, g.pv[b].realm as usize);
        if ra != rb && g.rl[ra].war >> rb & 1 == 1 { continue; } if e.sea && g.pv[a].port & g.pv[b].port == 0 { continue; }
        let risk = 1.0 + g.pv[a].dev + g.pv[b].dev; let base = e.dist * if e.sea { 0.0022 } else { 0.0075 } * risk;
        for k in 0..12 {
            let (pa, pb) = (g.pv[a].price[k], g.pv[b].price[k]); let (f, t, lo, hi) = if pa < pb { (a, b, pa, pb) } else { (b, a, pb, pa) };
            let cost = 1.05 + base * BULK[k] + if ra != rb { 0.05 } else { 0.0 }; if hi < lo * cost { continue; }
            let amt = ((g.pv[t].cons[k] + g.pv[f].cons[k] * 0.5) * (hi / lo / cost - 1.0).min(1.5) * 0.7).min(g.pv[f].stock[k] * 0.08);
            g.pv[f].stock[k] -= amt; g.pv[t].stock[k] += amt; let val = amt * (lo + hi) * 0.5; world_trade += val;
            g.pv[f].trade += val * 0.25; g.pv[t].trade += val * 0.25; g.rl[ra].income += val * 0.012; g.rl[rb].income += val * 0.012;
        }
    } let _ = pass; }
    // incomes
    for q in 0..np {
        let l = labour(q); let v = &mut g.pv[q]; let mut sum = 0.0; let mut cnt = 0.0;
        for k in 0..12 { for &o in maker(k) { if (k == MEAT && o != HUNTER) || (k == SALT && o == MINER) || o == THRALLW || o == TAILOR || o == CARPENTER || o == POTTER || o == BUTCHER || o == MAGE { continue; }
            // pay follows what the work fetches compared with ordinary times
            let per = 26.0 * match o { SMITH => 1.4, JEWELLER => 1.9, ARMOURER => 1.7, MINER => 1.1, HERDER => 0.95, WEAVER | WOODCUTTER => 0.9, _ => 1.0 } * if k == GRAIN { (v.harvest / 12.0 / (l[FARMER as usize] + l[THRALLW as usize] * 0.8).max(1.0) / 3.9).min(1.8) * (v.price[k] / BASE[k]).clamp(0.5, 2.6) }
                else if o == HERDER { (0.55 * v.price[MEAT] / BASE[MEAT] + 0.45 * v.price[WOOL] / BASE[WOOL]) * v.endow[k].clamp(0.5, 1.5).sqrt() }
                else { let (mut c, mut n) = (v.price[k], BASE[k]); for &(i, u) in input(k) { c -= v.price[i] * u; n -= BASE[i] * u; } (c / n).max(0.3) * v.endow[k].clamp(0.4, 1.8).sqrt() };
            let cur = &mut v.inc[o as usize]; let per = per.clamp(9.0, 110.0); *cur += (per - *cur) * if o == FARMER { 0.10 } else { 0.12 };
            sum += v.inc[o as usize] * l[o as usize]; cnt += l[o as usize];
        } }
        let avg = if cnt > 1.0 { sum / cnt } else { 22.0 }; v.wage += (avg.clamp(9.0, 90.0) - v.wage) * 0.06;
        for o in 1..NOCC as u8 { let sv = service(o); if sv > 0.0 { let i = &mut v.inc[o as usize]; *i += (v.wage * sv - *i) * 0.15; } }
        let mer = l[MERCHANT as usize].max(1.0); let i = &mut v.inc[MERCHANT as usize]; *i += ((v.wage * 1.1 + v.trade * 0.075 / mer).min(v.wage * 14.0) - *i) * 0.1;
        v.dev *= 0.965; if v.dev < 0.004 { v.dev = 0.0; }
    }
    g.cur.output += world_out; g.cur.trade += world_trade;
}
