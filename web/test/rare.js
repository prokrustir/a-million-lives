// Builds the exact situation each very rare event needs, then takes every choice several times. Usage: node test/rare.js [seed] [pop]
const fs = require('fs'), path = require('path'), dir = path.join(__dirname, '..'); const src = ['names', 'engine', 'game', 'actions', 'events', 'careers', 'more', 'bonds', 'making', 'town', 'ages', 'bio', 'own', 'views', 'court', 'votes', 'estate', 'dark'].map(f => fs.readFileSync(`${dir}/web/${f}.js`, 'utf8')).join('\n'); const [seed, pop] = [+(process.argv[2] || 3), +(process.argv[3] || 120000)];
const body = `return (async () => {
  await boot(fs.readFileSync(dir + '/target/wasm32-unknown-unknown/release/realm.wasm')); SET.seed = seed; X.init(seed, pop, 0.46, 768, 24, 31); nameWorld(); for (let k = 0; k < 30; k++) X.tick(); fresh();
  const errs = {}, evs = {}, acts = {}, pas = {}, realm = {}, T0 = Date.now(); const bad = t => /undefined|NaN|\\[object|Infinity/.test(String(t));
  const g = (w, f) => { try { const r = f(); if (typeof r === 'string' && bad(r)) errs[w + ' TEXT ' + r.slice(0, 110)] = 1; if (G && !G.dead) { const p = me(); if (![p.wealth, p.land, p.health, p.mood, p.rep, G.strain].every(Number.isFinite)) { errs[w + ' NUMBERS ' + [p.wealth, p.land, p.health, p.mood, p.rep, G.strain]] = 1; p.wealth = 100; p.land = 0; G.strain = 0; } if (p.wealth < 0 || p.land < 0) errs[w + ' NEGATIVE ' + p.wealth + ' ' + p.land] = 1; } return r; } catch (e) { errs[w + ': ' + e.message + ' ' + (e.stack.split('\\n')[1] || '').trim().slice(0, 90)] = 1; } };
  const find = q => pick(query({ max: 60, ...q }).ids.filter(alive)), ALL = Array.from({ length: X.len(3) }, (_, k) => k).filter(k => R(k).alive && R(k).provs);
  const man = { sex: 0, ageMin: 20, ageMax: 45, cls: [2, 3], title: 0 }, city = p => { for (let k = 0; k < X.len(1); k++) if (S(k).kind >= 2) { p.sett = k; return; } };
  const war = () => ALL.find(k => R(k).war > 0n) ?? (X.declare(ALL[0], ALL[1], 0, R(ALL[1]).capital), ALL[0]);
  const RARE = {
    'x-discharge': [man, p => { const k = ALL.find(j => !(R(j).war > 0n)); p.sett = V(R(k).capital).town; X.enlist(G.id, k); }],
    'x-camp': [man, p => { const k = war(); p.sett = V(R(k).capital).town; X.enlist(G.id, k); }], 'x-prisoner': [man, p => { const k = war(); p.sett = V(R(k).capital).town; X.enlist(G.id, k); G.war = 3; }],
    'ca-siege': [man, p => { const k = war(); p.sett = V(R(k).capital).town; X.enlist(G.id, k); job(24); G.career = { k: 'arms', r: 2, at: -99 }; }],
    wanted: [man, p => { city(p); setf(p, F.WANTED); }],
    pupil: [{ ageMin: 35, ageMax: 60 }, () => { G.pupil = find({ ageMin: 19, ageMax: 21 }); }],
    'p-dwarf2': [{ folk: 1, ageMin: 25, ageMax: 80 }, () => job(10)],
    'h-regent': [{ sex: 1, married: 1, living: 1, ageMin: 24, ageMax: 40, title: 0 }, () => { const c = kids(G.id).find(k => alive(k) && bodyAge(P(k)) < 14); if (c != null) X.crown(ALL[ALL.length - 1], c); }],
    'tc-stranger': [{ ...man, sex: undefined }, p => { city(p); S(p.sett).inf.set(1, 5); G.council = { s: p.sett, rank: 2, since: month() - 5, chest: 9000, liked: 50 }; }],
  }; const got = {};
  for (const [id, [q, put]] of Object.entries(RARE)) { const e = EV.find(x => x.id === id); got[id] = new Set(); let why = 'no subject'; for (let z = 0; z < 60; z++) { const i = find(q); if (i == null) continue; g('newLife', () => { newLife(i); put(me()); }); if (!(g('w ' + id, () => e.w()) > 0)) { why = 'weight 0'; continue; } const v = g('make ' + id, () => e.make()); if (!v) { why = 'nothing made'; continue; } const k = z % v.opts.length; got[id].add(k); got[id].of = v.opts.length; if (bad(v.title + v.text + v.opts.map(x => x.t).join())) errs['text ' + id] = 1; G.pending = v; g('answer ' + id + k, () => answer(k, 'T')); if (!G.dead && !G.pending) g('step ' + id, () => step()); } if (!got[id].size) errs['not reached ' + id + ': ' + why] = 1; }
  console.log(Object.entries(got).map(([k, s]) => (s.size < s.of ? 'ONLY ' : '') + k + ' ' + s.size + '/' + (s.of || '?')).join(', '), 'ERRORS', errs); if (Object.keys(errs).length) process.exitCode = 1;
})()`;
new Function('fs', 'dir', 'seed', 'pop', src + '\n' + body)(fs, dir, seed, pop);
