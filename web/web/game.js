// The life being lived: what happens to one person, month by month, inside the simulated world.
let G = null;
const rnd = () => Math.random();
const pick = a => a[Math.floor(rnd() * a.length)];
const chance = p => rnd() < p;
const ri = (a, b) => a + Math.floor(rnd() * (b - a + 1));
const lim = (v, a = 0, b = 100) => Math.max(a, Math.min(b, v));
const alive = i => i !== NONE && i != null && i < X.len(0) && has(P(i), F.ALIVE);
const nameOf = i => { if (i === NONE || i == null || i >= X.len(0)) return $t('someone unknown'); const p = P(i); return (G && G.names[i]) || given(p.name, p.culture, has(p, F.FEMALE)); };
const fullName = i => { if (i === NONE || i == null) return $t('nobody'); const n = `${nameOf(i)} ${surname(P(i).surname)}`; return SPEECH.on ? n.replace(' of ', ' z ') : n; };
const about = (i, f) => SPEECH.of(has(P(i), F.FEMALE), f);
const titled = i => { const p = P(i), f = has(p, F.FEMALE); if (p.title === 3 && p.tid < X.len(3)) { const g = R(p.tid).gov; return `${[f ? $t('Queen') : $t('King'), f ? $t('Queen') : $t('King'), f ? $t('Dogaressa') : $t('Doge'), f ? $t('High Matriarch') : $t('High Patriarch'), f ? $t('High Chieftain') : $t('High Chief'), f ? $t('Empress') : $t('Emperor')][g]} ${fullName(i)}`; } if (p.title === 2) return `${f ? $t('Countess') : $t('Count')} ${fullName(i)}`; if (p.title === 1) return `${f ? $t('Lady') : $t('Lord')} ${fullName(i)}`; if (p.occ === 25) return `${$t('Sir')} ${fullName(i)}`; return fullName(i); };
const holds = p => p.title === 3 ? realmName(p.tid) : p.title === 2 ? $t`the county of ${VNAME[p.tid]}` : p.title === 1 ? SNAME[p.tid] : '';
const pro = i => has(P(i), F.FEMALE) ? { s: 'she', o: 'her', p: 'her', S: $t('She') } : { s: 'he', o: 'him', p: 'his', S: $t('He') };
const placeOf = p => S(p.sett);
const provOf = p => V(S(p.sett).prov);
const realmOf = p => provOf(p).realm;

const ROUTINES = {
  work: [$t('Work hard'), $t('Earn more and sharpen your trade, at the cost of strain.')], steady: [$t('Live steadily'), $t('An even life: some work, some rest.')], study: [$t('Study'), $t('Improve learning and intellect.')],
  arms: [$t('Train at arms'), $t('Build strength, courage and skill in arms.')], people: [$t('Keep company'), $t('Warm your friendships and your name in the community.')], pray: [$t('Pray and serve'), $t('Deepen piety and earn the goodwill of the faithful.')],
  family: [$t('Care for family'), $t('Strengthen the household and raise your children well.')], revel: [$t('Make merry'), $t('Cheer yourself, spend freely, risk your name.')], rest: [$t('Rest'), $t('Mend body and mind.')], scheme: [$t('Scheme'), $t('Gather secrets and leverage.')],
};
const LIVING = [[$t('Frugal'), 0.72, -1.2], [$t('Plain'), 1, 0], [$t('Comfortable'), 1.9, 1.2], [$t('Lavish'), 5, 2.4]];

function newLife(i, from, given) {
  const p = P(i); X.set_player(i);
  const line = from ? from.dynasty : []; const f = has(p, F.FEMALE);
  G = { id: i, start: month(), log: [], rel: {}, routine: bodyAge(p) < 14 ? 'steady' : 'steady', living: 1, strain: 10, secrets: 0, acts: 2, pending: null, dead: null, names: from ? from.names : {}, dynasty: line, generation: (from ? from.generation : 0) + 1, goods: Array(12).fill(0), assets: [], loans: [], flags: {}, preg: null, seen: {}, kinAlive: [], deeds: [], spells: 0, crime: 0, favour: 0, visited: [p.sett], wealthLog: [], tax: 1, lastEv: X.len(17), war: 0, auto: 0, house: from ? from.house : surname(p.surname), curse: 0, ambition: null, done: from ? from.done : {}, owner: NONE, natural: NONE, thralls: from ? from.thralls || [] : [], secret: [], hidden: {}, works: from ? from.works || [] : [], host: from ? from.host || {} : {}, hostHome: from ? !!from.hostHome : false, seat: NONE };
  if (from) { G.items = { ...(from.items || {}) }; G.assets = from.assets || []; G.favour = (from.favour || 0) / 2; }
  if (p.preg > 0) { G.preg = { m: p.preg, fa: p.spouse }; p.preg = 0; }
  if (given) G.names[i] = given;
  snapshotKin(); G.occ = p.occ;
  const s = S(p.sett), par = [p.mother, p.father].filter(x => x !== NONE);
  say(from ? $t`You take up the life of ${fullName(i)}, ${ageOf(p)} years old, of the ${ordinal(G.generation)} generation of your line.` : $t`You are ${titled(i)}, ${ageOf(p) < 1 ? $t('a newborn') : ageOf(p) + $t(' years old')}, ${an(OCC[p.occ])} of ${SNAME[p.sett]} in the ${realmName(realmOf(p))}.`, 'big');
  if (par.length && par.some(alive)) say($t`Your ${par.filter(alive).map(x => $t`${has(P(x), F.FEMALE) ? 'mother' : 'father'} ${nameOf(x)}, ${an(OCC[P(x).occ])}`).join($t(' and your '))}, ${par.filter(alive).length > 1 ? 'are' : 'is'} still living.`);
  takeSeat(); pushHost(); chooseAmbition(); if (p.class === 0 && owner() !== NONE) say($t`You are the property of ${fullName(G.owner)}.`, 'bad'); return G;
}
const ordinal = n => n + (n % 100 > 10 && n % 100 < 14 ? 'th' : ['th', 'st', 'nd', 'rd'][n % 10] || 'th');
const an = s => (/^[aeiou]/i.test(s) ? 'an ' : 'a ') + s;
const say = (t, tone = '') => { G.log.push({ m: month(), t, tone }); if (G.log.length > 900) G.log.splice(0, 200); return t; };
const me = () => P(G.id);
/** The purse of a married woman is the household's. */
const purse = () => { const p = me(); return has(p, F.FEMALE) && p.spouse !== NONE && alive(p.spouse) && !has(P(p.spouse), F.FEMALE) && P(p.spouse).wealth > p.wealth ? P(p.spouse) : p; };
const money = () => { const p = me(), q = purse(); return q.i === p.i ? p.wealth : p.wealth + q.wealth; };
const gain = v => { const q = purse(); if (v >= 0) { q.wealth += v; return; } let d = -v; const p = me(); const a = Math.min(d, p.wealth); p.wealth -= a; d -= a; if (d > 0 && q.i !== p.i) q.wealth = Math.max(0, q.wealth - d); };
const scale = () => Math.max(20, provOf(me()).wage);
const mood = v => { const p = me(); p.mood = lim(p.mood + v); };
const heal = v => { const p = me(); p.health = lim(p.health + v, 1); if (p.health <= 1 && v < 0) die(23); };
const strain = v => { G.strain = lim(G.strain + v); };
const fame = v => { const p = me(); p.rep = lim(p.rep + v, -100, 100); };
const attr = (k, v) => { const a = me().attr; if (v === undefined) return a.get(k); a.set(k, lim(a.get(k) + v, 1)); };
const relOf = i => { let r = G.rel[i]; if (!r) { r = G.rel[i] = { v: lim(X.affinity(i, G.id) + (X.kin(i, G.id) ? 25 : 0) + (P(i).spouse === G.id ? 30 : 0), -80, 90), since: month(), tag: '' }; } return r; };
const rel = (i, v, tag) => { if (i === NONE || i == null) return; const r = relOf(i); r.v = lim(r.v + v, -100, 100); if (tag !== undefined) r.tag = tag; };
const learn = (what, v) => { const p = me(); p[what] = lim(p[what] + v); };
/** A test of an attribute, 0..1 chance; difficulty 50 is a fair task. */
const odds = (val, diff = 50) => lim(1 / (1 + Math.exp((diff - val) / 11)), 0.03, 0.97);
const tryIt = (val, diff) => chance(odds(val, diff));
const local = (test, n = 60) => { const s = me().sett; for (let k = 0; k < n; k++) { const i = X.neighbour(s); if (i !== NONE && i !== G.id && alive(i) && (!test || test(P(i), i))) return i; } return NONE; };
const grown = q => bodyAge(q) > 16;
const travel = (to, silent) => { const p = me(); X.move_to(G.id, to); if (!G.visited.includes(to)) G.visited.push(to); if (!silent) say($t`You move to ${SNAME[to]}, ${an(KIND[S(to).kind])} in ${VNAME[S(to).prov]}.`); G.goodsAt = 0; };
const job = o => { const p = me(); if (p.occ !== o) { p.occ = o; p.skill = Math.max(8, Math.round(p.skill * 0.35)); } G.occ = o; };

function snapshotKin() { const p = me(); const l = new Set([p.mother, p.father, p.spouse, p.friend, p.lover, ...kids(G.id), ...sibs(G.id)]); for (const [i, r] of Object.entries(G.rel)) if (Math.abs(r.v) > 45 || r.tag) l.add(+i); G.kinAlive = [...l].filter(i => i !== NONE && alive(i) && i !== G.id); }
const kinWord = i => { const p = me(), q = P(i), f = has(q, F.FEMALE); if (i === p.mother) return 'mother'; if (i === p.father) return 'father'; if (i === p.spouse || G.exSpouse === i) return f ? 'wife' : 'husband'; if (q.mother === G.id || q.father === G.id) return f ? 'daughter' : 'son'; if ((q.mother !== NONE && q.mother === p.mother) || (q.father !== NONE && q.father === p.father)) return f ? 'sister' : 'brother'; const r = G.rel[i]; if (p.lover === i) return 'beloved'; if (r && r.tag) return r.tag; if (r && r.v > 45) return 'friend'; if (r && r.v < -40) return 'enemy'; for (const g of kids(G.id)) if (q.mother === g || q.father === g) return f ? 'granddaughter' : 'grandson'; return 'acquaintance'; };

const incomeOf = () => {
  const p = me(), v = provOf(p), b = bodyAge(p); if (b < 9 || has(p, F.JAILED)) return { work: 0, land: 0, rent: 0, biz: 0 };
  let eff = (0.55 + p.skill * 0.006 + p.attr.get(11) * 0.003) * (0.5 + Math.min(60, p.health) / 120); if (b < 14) eff *= 0.25; if (p.ill) eff *= 0.2; if (p.cond & 3) eff *= 0.7;
  eff *= G.routine === 'work' ? 1.3 : ['study', 'pray', 'rest', 'revel', 'scheme'].includes(G.routine) ? 0.7 : 1; if (has(p, F.LEVY) && ![24, 25].includes(p.occ)) eff = 0.35;
  const cls = [0.3, 0.72, 1, 1, 1, 1, 1, 1][p.class]; const o = b < 14 && p.occ === 0 ? 23 : p.occ;
  let rent = 0; const share = [0.6, 1, 1.5][G.tax];
  if (p.title === 1) rent = S(p.tid).pop * 1.1 * share; else if (p.title === 2) rent = V(p.tid).pop * 0.32 * share; else if (p.title === 3) rent = R(p.tid).pop * 0.09;
  let biz = 0; for (const a of G.assets) { const q = V(S(a.s).prov); biz += a.price * (ASSETS[a.k].yield / 12) * lim(q.wage / 26, 0.4, 1.8) * (a.run ?? 1); }
  biz += G.thralls.filter(alive).length * v.wage * 0.3; if (!p.title && iLead()) rent = followers(p.faith) * 0.012;
  return { work: (p.title && rent ? 0 : v.inc.get(o)) * eff * cls * RPAY[p.title ? 0 : rank()], land: p.land * 0.0035 * Math.min(1.2, v.weather), rent, biz };
};
const costOf = () => {
  const p = me(), v = provOf(p), b = bodyAge(p); if (b < 14 && [p.mother, p.father].some(alive)) return 0;
  const minors = kids(G.id).filter(i => alive(i) && bodyAge(P(i)) < 14).length, wife = p.spouse !== NONE && !has(p, F.FEMALE); if (has(p, F.FEMALE) && p.spouse !== NONE && alive(p.spouse)) return v.foodcost * 0.3 * LIVING[G.living][1];
  const rank = p.title === 3 ? 14 : p.title === 2 ? 7 : p.class >= 6 ? 4 : p.class === 4 ? 2.4 : p.class === 0 ? 0.1 : 1; const base = v.foodcost * 0.74 * ({ 28: 0.4, 22: 0.65, 24: 0.65, 56: 0.65 }[p.occ] || 1) * (1 + (wife ? 0.5 : 0) + Math.min(5, minors) * 0.18) * LIVING[G.living][1] * rank;
  return base * (1 + (G.items?.home || 0) * 0.05) + (G.items?.horse ? v.foodcost * 0.35 * G.items.horse : 0);
};
const ASSETS = { shop: { n: 'workshop', cost: 26, yield: 0.17 }, inn: { n: 'inn', cost: 60, yield: 0.16 }, mill: { n: 'mill', cost: 90, yield: 0.15 }, ship: { n: $t('trading ship'), cost: 150, yield: 0.24, risk: 0.006, port: 1 }, house: { n: $t('town house to let'), cost: 45, yield: 0.1 }, flock: { n: $t('flock of sheep'), cost: 18, yield: 0.19, risk: 0.004 }, bank: { n: $t('counting house'), cost: 700, yield: 0.2, town: 3 } };

/** People the reader has chosen to follow, with the latest news of each. */
let FOL = { l: [], log: [] };
const folSnap = i => { const p = P(i); return { a: alive(i), t: p.title, s: p.sett, w: p.spouse, o: p.occ, k: p.kids }; };
function tickWorld() {
  const moved = X.tick(); fresh(); namePlaces(); if (moved && SET.styles) SET.styles = Object.fromEntries(Object.entries(SET.styles).map(([i, v]) => [X.remap(+i), v]).filter(x => x[0] !== NONE)); if (moved) FOL.l = FOL.l.map(f => ({ ...f, id: X.remap(f.id) })).filter(f => f.id !== NONE);
  for (const f of FOL.l) { if (f.end) continue; const n = folSnap(f.id), o = f.o, p = P(f.id), nm = fullName(f.id), put = t => FOL.log.push({ m: month(), t }); if (moved) o.w = n.w;
    if (!n.a) { put($t`${nm} ${diedOf(p.cause)}, aged ${ageOf(p)}.`); f.end = 1; continue; } if (n.t > o.t) put($t`${titled(f.id)} now holds ${holds(p)}.`); else if (n.t < o.t) put($t`${nm} has lost a title.`); if (n.w !== o.w && n.w !== NONE) put($t`${nm} has married ${fullName(n.w)}.`); if (n.s !== o.s) put($t`${nm} has moved to ${SNAME[n.s]}.`); if (n.k > o.k) put($t`${nm} has a new child.`); if (n.o !== o.o && n.o !== 54) put($t`${nm} is now ${an(OCC[n.o])}.`); f.o = n; }
  if (FOL.log.length > 300) FOL.log.splice(0, 100); return moved;
}
const nameClans = () => { for (const k in CLANS) delete CLANS[k]; Object.assign(CLANS, SET.clans || {}); SURL = null; };
/** A life saved by an earlier version lacks what has been thought of since. */
const ripen = g => { g.owner ??= NONE; g.natural ??= NONE; g.thralls ??= []; g.secret ??= []; g.hidden ??= {}; g.works ??= []; g.host ??= {}; g.seat ??= NONE; if (g.career) { g.career.p ??= 0; if (g.career.r === 3 && ['arms', 'church'].includes(g.career.k)) g.career.r = 4; } };
const nameFaiths = () => { for (const [k, n] of Object.entries(SET.faiths || {})) FAITH[k] = [n, 'preacher']; };
/** One month. Returns when the world and the player's own affairs have moved on. */
function step() {
  if (G.dead || G.pending) return; const before = G.kinAlive, oldKids = new Set(kids(G.id)); const p0 = me(), wasTitle = p0.title, wasTid = p0.tid, realm0 = realmOf(p0);
  orders(); pushVotes(); pushHost(); if (tickWorld()) remapGame(); fresh(); G.hostLost = (G.hostLost || 0) + hostBack();
  const p = me(); G.acts = 2;
  // --- news of those close to you
  for (const i of before) { const j = i; if (!alive(j)) { const q = P(j); const w = kinWord(j); if (q.death >= month() - 1) { const heavy = ['mother', 'father', 'wife', 'husband', 'son', 'daughter', 'beloved'].includes(w); if (w === 'enemy') { say($t`Your enemy ${fullName(j)} ${diedOf(q.cause)}.`, 'good'); mood(6); } else { say($t`Your ${w} ${nameOf(j)} ${diedOf(q.cause)}, aged ${ageOf(q)}.`, 'bad'); mood(heavy ? -22 : -9); strain(heavy ? 14 : 5); } } } }
  if (p.spouse !== NONE && !alive(p.spouse)) { p.spouse = NONE; setf(p, F.WIDOWED); }
  for (const i of kids(G.id)) if (!oldKids.has(i) && alive(i)) { setf(P(i), F.PINNED); say($t`${has(p, F.FEMALE) ? $t('You have borne') : (alive(p.spouse) ? nameOf(P(i).mother) + $t(' has borne you') : $t('You have'))} a ${has(P(i), F.FEMALE) ? 'daughter' : 'son'}, ${nameOf(i)}.`, 'good'); mood(14); G.newborn = i; if (!has(p, F.FEMALE) && P(i).mother !== p.spouse) G.natural = i; }
  for (const i of G.kinAlive) if (alive(i)) { const q = P(i); if (q.sett !== p.sett && G.seen['s' + i] !== undefined && G.seen['s' + i] === p.sett && ['son', 'daughter', 'brother', 'sister'].includes(kinWord(i))) say($t`Your ${kinWord(i)} ${nameOf(i)} has left for ${SNAME[q.sett]}.`); G.seen['s' + i] = q.sett; if (q.spouse !== NONE && !G.seen['w' + i] && ['son', 'daughter', 'brother', 'sister'].includes(kinWord(i))) { if (G.seen['k' + i]) say($t`Your ${kinWord(i)} ${nameOf(i)} has married ${fullName(q.spouse)}.`, 'good'); G.seen['w' + i] = 1; } G.seen['k' + i] = 1; }
  if (p.title > wasTitle) { say($t`You are now ${titled(G.id)}, holding ${holds(p)}.`, 'big'); fame(15); } else if (p.title < wasTitle) say($t`You no longer hold ${wasTitle === 3 ? VNAME[R(wasTid).name] : wasTitle === 2 ? VNAME[wasTid] : SNAME[wasTid]}.`, 'bad');
  if (realmOf(p) !== realm0 && p.title < 3) say($t`${VNAME[S(p.sett).prov]} now answers to the ${realmName(realmOf(p))}.`, 'bad');
  takeSeat(); hiddenBirths(); news(); body(p); if (G.dead) return; livelihood(p); routine(p); careerMonth(p); bondageMonth(p); if (G.dead) return; social(p); children(p);
  if (G.dead) return; worksMonth(); hostMonth(); darkMonth(p); if (G.dead) return; councilMonth(); snapshotKin(); if (month() % 12 === 0) { const w = Math.round(money() + p.land), b = G.wealthLog.length ? G.wealthLog[G.wealthLog.length - 1][1] : null; G.wealthLog.push([yearOf(month()), w]); if (b != null && bodyAge(p) >= 14) say($t`${yearOf(month()) - 1} is over. You are worth ${coin(w)}${Math.abs(w - b) < 5 ? $t(', much as before') : $t`, ${coin(Math.abs(w - b))} ${w > b ? 'more' : 'less'} than a year ago`}.`, 'news'); }
  if (!G.pending) G.pending = voteScene(); if (!G.pending) G.pending = fightNow(); if (!G.pending) drawEvent(); checkAmbition();
}
function remapGame() {
  const m = i => i == null || i === NONE ? NONE : X.remap(i); G.id = m(G.id); const r = {}; for (const [i, v] of Object.entries(G.rel)) { const j = m(+i); if (j !== NONE) r[j] = v; } G.rel = r; if (G.vote) { const v = G.vote; v.back = m(v.back); v.sway = Object.fromEntries(Object.entries(v.sway).map(([i, x]) => [m(+i), x]).filter(x => x[0] !== NONE)); for (const k of Object.keys(v.seats)) if ((v.seats[k] = m(v.seats[k])) === NONE) delete v.seats[k]; } const n = {}; for (const [i, v] of Object.entries(G.names)) { const j = m(+i); if (j !== NONE) n[j] = v; } G.names = n; G.kinAlive = G.kinAlive.map(m).filter(i => i !== NONE); for (const k of Object.keys(G.seen)) if (/^[a-z]\d+$/.test(k)) delete G.seen[k]; for (const d of G.dynasty) d.id = m(d.id); if (G.preg) G.preg.fa = m(G.preg.fa); for (const l of G.loans) l.to = m(l.to); if (G.newborn != null) G.newborn = NONE; G.owner = m(G.owner); G.natural = m(G.natural); G.thralls = G.thralls.map(m).filter(i => i !== NONE); G.secret = G.secret.map(m).filter(i => i !== NONE); G.hidden = Object.fromEntries(Object.entries(G.hidden).map(([i, v]) => [m(+i), v]).filter(x => x[0] !== NONE)); if (G.pupil) G.pupil = m(G.pupil) === NONE ? 0 : m(G.pupil); if (G.story && G.story.d.who != null) { G.story.d.who = m(G.story.d.who); if (G.story.d.who === NONE) G.story = null; }
}
function news() {
  const n = X.len(17), p = me(), rl = realmOf(p), pv = S(p.sett).prov; for (let k = Math.max(G.lastEv, n - 8000); k < n; k++) { const e = EVT(k % 8192); const t = evText(e); if (!t) continue;
    const mine = (e.kind === 2 || e.kind === 3) && (e.a === rl || e.b === rl) || e.kind === 6 && e.b === rl || e.kind === 5 && (e.a === pv) || e.kind === 9 && e.a === p.sett || e.kind === 10 && e.a === pv || e.kind === 11 && (e.a === p.sett || S(e.a).prov === pv) || e.kind === 21 || e.kind === 8 && (e.a === rl || e.b === rl) || e.kind === 7 && (e.b === rl || e.a === rl) || e.kind === 17 && e.a === p.sett || e.kind === 15 && S(e.c).prov === pv || e.kind === 23 && e.a === p.sett || e.kind === 16 && e.a === rl || e.kind === 12 && S(e.c).prov === pv || e.kind === 29 && e.b === p.faith || e.kind === 30 && e.a === p.faith || e.kind === 31 && e.b === rl && e.a !== G.id || e.kind === 32 && V(S(e.a).prov).realm === rl && e.b !== G.id || e.kind === 33 && S(e.a).prov === pv || e.kind === 34;
    if (mine) say(t, 'news'); } G.lastEv = n; warNews();
}
const MORT = a => a < 1 ? 0.10 : a < 5 ? 0.02 : a < 15 ? 0.004 : 0.0042 + 0.00085 * Math.exp((a - 20) * 0.086);
/** What stands between you and hunger: your own purse, and your parents' while you are a child. */
const larder = () => { const p = me(); let w = money(); if (bodyAge(p) < 15) for (const i of [p.mother, p.father]) if (alive(i) && P(i).sett === p.sett) w += P(i).wealth; return w; };
function body(p) {
  const b = bodyAge(p), s = S(p.sett), v = provOf(p), con = p.attr.get(1); const wounded = (p.cond & 0x5f) ? 6 : 0;
  const goal = 64 + (con - 50) * 0.45 - Math.max(0, b - 45) * 0.75 - wounded - G.strain * 0.14 + (p.class >= 4 ? 5 : 0) + LIVING[G.living][2] * 2 + (G.items?.home || 0) * 2 + (G.routine === 'rest' ? 9 : 0) - (v.ration < 0.95 && larder() < 400 ? 14 : 0);
  p.health = lim(p.health + (goal - p.health) * 0.12 + (rnd() - 0.5) * 2, 1);
  if (!p.ill) { if (s.anyrisk) for (let d = 1; d < 8; d++) { const k = s.risk.get(d); if (k > 0 && !(p.immune >> d & 1) && chance(k * (G.flags.shut ? 0.35 : 1))) { p.ill = d; p.illm = 1; say($t`You have fallen ill with ${ILL[d]}.`, 'bad'); G.pending = sickEvent(d); return; } }
    if (BIO(p) === 10 && chance(0.02)) { p.ill = 8; p.illm = 3; say($t('The marsh ague has you shaking.'), 'bad'); } }
  else { const base = [0, 0.44, 0.15, 0.03, 0.08, 0.15, 0.01, 0.36, 0.02, 0.10, 0.07][p.ill], care = G.care || 0; G.care = 0; if (chance(base * (1.45 - p.health / 110) * (1 - care))) return die(p.ill);
    if (p.ill < 8) p.immune |= 1 << p.ill; p.illm = Math.max(0, p.illm - 1); if (!p.illm) { say($t`You recover from ${ILL[p.ill]}.`, 'good'); if (p.ill === 2 && chance(0.5)) { p.cond |= 128; say($t('The pox has left its scars.')); } p.ill = 0; } heal(-7); if (G.dead) return; }
  if (p.cond & 16 && chance(0.014)) return die(21); if (p.cond & 8 && chance(0.006)) return die(22);
  if (b > 25 && chance(0.00012 * (s.kind >= 2 ? 2 : 1))) { p.cond |= 16; say($t('A cough settles in your chest and does not leave. The healers call it consumption.'), 'bad'); }
  const y = MORT(b) / 12 * (p.health < 25 ? 2.2 + (25 - p.health) * 0.3 : Math.max(0.4, 2.2 - p.health * 0.022)); if (chance(y)) return die(b > 60 ? 11 : b < 1 ? 12 : chance(0.2) ? 18 : 23);
  if (v.ration < 0.8 && larder() < v.foodcost * 2 && chance((0.8 - v.ration) * 0.05)) return die(14);
  if (p.title === 0 && v.occup !== 255 && s.dev > 0.9 && chance(0.02)) return die(16);
  // carrying a child
  if (has(p, F.FEMALE)) { if (G.preg) { G.preg.m++; if (G.preg.m === 4) say($t('You feel the child quicken.'), 'good'); if (G.preg.m > 9) { const fa = G.preg.fa; G.preg = null; p.lastb = month(); if (chance(0.03)) { say($t('The child was stillborn.'), 'bad'); mood(-25); } else { const c = X.birth(G.id, fa != null && fa !== NONE && fa < X.len(0) ? fa : NONE); setf(P(c), F.PINNED); G.newborn = c; if (fa !== NONE && fa !== p.spouse && alive(p.spouse)) G.natural = c; say($t`After a long labour you bear a ${has(P(c), F.FEMALE) ? 'daughter' : 'son'}, ${nameOf(c)}.`, 'good'); mood(14); } const g = P(G.id); if (chance(g.health < 40 ? 0.03 : 0.011)) return die(13); heal(-12); } }
    else if (b > 16 && b < 46 && !(p.cond & 32) && month() - p.lastb > 11 && !has(p, F.VOW)) { const f = p.spouse !== NONE && P(p.spouse).sett === p.sett ? p.spouse : p.lover !== NONE && !has(P(p.lover), F.FEMALE) ? p.lover : NONE; const wish = G.flags.nochild ? 0.15 : 1; if (f !== NONE && P(f).folk === p.folk && chance((f === p.spouse ? 0.06 : 0.02) * wish * (b < 30 ? 1 : b < 38 ? 0.7 : 0.2))) { G.preg = { m: 1, fa: f }; say(f === p.spouse ? $t('You are with child.') : $t`You are with child, and ${nameOf(f)} is the father.`, 'good'); } } }
}
const BIO = p => { const c = S(p.sett).cell; return U8[X.ptr(7) + c]; };
function livelihood(p) {
  const inc = incomeOf(), v = provOf(p), tax = (inc.work + inc.land + inc.biz) * (p.title ? 0 : v.tax + 0.05), cost = costOf(), net = inc.work + inc.land + inc.rent + inc.biz - tax - cost; G.last = { ...inc, tax, cost, net };
  if (net >= 0) gain(net); else { if (money() + net < 0) { gain(-money()); const b = bodyAge(p); if (b >= 14) { G.broke = (G.broke || 0) + 1; if (p.health > 24) heal(-1.5); mood(-3); if (G.broke === 3) say($t('The larder is empty and nobody will give you credit.'), 'bad'); } } else { gain(net); G.broke = 0; } }
  for (const a of G.assets.slice()) { const k = ASSETS[a.k]; if (k.risk && chance(k.risk)) { G.assets.splice(G.assets.indexOf(a), 1); say(a.k === 'ship' ? $t('Your ship was lost at sea with all her cargo.') : $t('A murrain has carried off your flock.'), 'bad'); mood(-10); } }
  for (const l of G.loans.slice()) if (month() >= l.due) { G.loans.splice(G.loans.indexOf(l), 1); if (l.owe) { if (money() >= l.sum) { gain(-l.sum); say($t`You repay your debt of ${coin(l.sum)}.`); } else { say($t('You cannot repay your debt. The creditors seize what they can.'), 'bad'); gain(-money()); G.assets.pop(); fame(-12); if (p.class <= 3 && chance(0.4)) { setf(p, F.JAILED); G.jail = 6; say($t('You are thrown into the debtors\u2019 gaol.'), 'bad'); } } } else if (alive(l.to) && chance(0.86)) { gain(l.sum); say($t`${fullName(l.to)} repays you ${coin(l.sum)}.`, 'good'); } else say($t('A loan you made will never be repaid.'), 'bad'); }
  if (G.jail) { G.jail--; if (G.jail <= 0) { setf(p, F.JAILED, false); say($t('You walk free from gaol.'), 'good'); } else { heal(-1.5); mood(-3); } }
  if (p.title && G.tax === 2) { const q = p.title === 1 ? S(p.tid).prov : p.title === 2 ? p.tid : NONE; if (q !== NONE) V(q).unrest += 0.004; if (chance(0.05)) fame(-1); } else if (p.title && G.tax === 0 && chance(0.1)) fame(1);
}
function routine(p) {
  const r = G.routine, b = bodyAge(p), up = (k, c) => { if (chance(c * (b < 20 ? 2 : b > 50 ? 0.4 : 1)) && attr(k) < 96) attr(k, 1); };
  strain({ work: 2.2, steady: -1.5, study: 0.3, arms: 0.6, people: -1.6, pray: -2, family: -1.4, revel: -3.2, rest: -5, scheme: 1.2 }[r] - (LIVING[G.living][2]) * 0.4); mood({ work: -0.8, steady: 0.1, study: 0, arms: 0.1, people: 0.9, pray: 0.4, family: 0.9, revel: 1.6, rest: 0.6, scheme: -0.2 }[r] + LIVING[G.living][2] * 0.3 - (G.strain > 70 ? 1.5 : 0));
  p.mood = lim(p.mood + (52 - p.mood) * 0.02); if (b > 9 && chance(0.09 * (r === 'work' ? 2 : 1) * (1.1 - p.skill / 100)) && p.occ && p.occ !== 54) learn('skill', 1);
  if (r === 'study') { if (chance((0.34 + (G.items?.books || 0) * 0.12) * attr(3) / 50)) learn('learn', 1); up(3, 0.03); if (p.learn > 14 && !has(p, F.LITERATE)) { setf(p, F.LITERATE); say($t('The letters on the page have begun to speak to you. You can read.'), 'good'); } } else if (r === 'arms') { if (chance(0.34)) learn('arms', 1); up(0, 0.05); up(1, 0.03); up(5, 0.03); if (chance(0.01)) { heal(-8); say($t('You take a hard knock at practice.')); } } else if (r === 'people') { up(4, 0.04); const f = Object.keys(G.rel).filter(i => alive(+i) && P(+i).sett === p.sett); if (f.length) rel(+pick(f), 3); if (chance(0.12)) fame(1); if (chance(0.25)) meet(); } else if (r === 'pray') { up(6, 0.08); if (chance(0.1)) fame(1); } else if (r === 'family') { up(9, 0.03); for (const i of [p.spouse, ...kids(G.id), p.mother, p.father]) if (alive(i)) { rel(i, 1.2); const q = P(i); if (bodyAge(q) < 16 && chance(0.12)) { q.learn = lim(q.learn + 1); q.health = lim(q.health + 1); } } } else if (r === 'revel') { gain(-Math.min(money() * 0.05, scale() * 0.6)); if (chance(0.06)) fame(-2); if (chance(0.2)) meet(); if (chance(0.03)) heal(-5); } else if (r === 'scheme') { if (chance(0.16 * attr(3) / 50)) { G.secrets++; const i = local(q => q.class >= 3 && grown(q)); say(i !== NONE ? $t`You learn something ${fullName(i)} would pay to keep quiet.` : $t('You learn a secret worth keeping.')); if (i !== NONE) rel(i, 0, $t('has a secret')); } up(8, 0); if (chance(0.04)) fame(-2); }
  if (b < 14 && chance(0.05)) learn('learn', p.class >= 4 ? 2 : p.class === 3 ? 1 : chance(0.3) ? 1 : 0);
  if (b >= 50 && chance(0.012)) attr(pick([0, 2]), -1); if (p.cond & 1 && r === 'arms' && chance(0.2)) learn('arms', -1);
}
const meet = () => { const i = local(q => Math.abs(bodyAge(q) - bodyAge(me())) < 14 && (bodyAge(me()) < 15) === (bodyAge(q) < 15)); if (i !== NONE && !G.rel[i]) relOf(i); return i; };
function social(p) {
  for (const [i, r] of Object.entries(G.rel)) { const id = +i; if (!alive(id)) { if (month() - P(id).death > 24 && !X.kin(id, G.id)) delete G.rel[i]; continue; } const base = X.kin(id, G.id) ? 25 : P(id).spouse === G.id ? 20 : 0; r.v += (base - r.v) * (P(id).sett === p.sett ? 0.004 : 0.012); if (P(id).sett !== p.sett && Math.abs(r.v) < 8 && !base && !r.tag) delete G.rel[i]; }
  if (Object.keys(G.rel).length < 6 && bodyAge(p) > 5 && chance(0.4)) meet(); if (bodyAge(p) >= 12) { for (const i of [p.mother, p.father, p.spouse, p.lover, ...kids(G.id), ...sibs(G.id)]) if (alive(i)) relOf(i); }
  if (p.spouse !== NONE) { const r = relOf(p.spouse); if (r.v < -20) mood(-0.8); else if (r.v > 40) mood(0.5); }
}
function children(p) {
  if (G.newborn != null && G.newborn !== NONE && !G.pending) { const c = G.newborn; G.newborn = NONE; if (alive(c)) G.pending = { title: $t('A child is born'), text: $t`Your ${has(P(c), F.FEMALE) ? 'daughter' : 'son'} is healthy and loud. The midwife waits for a name.`, name: c, opts: [{ t: $t`Call the child ${nameOf(c)}` }, { t: $t('Give a name of your own'), ask: true }] }; return; }
  if (G.pending) return; if (G.natural !== NONE) { const c = G.natural; G.natural = NONE; if (alive(c)) { G.pending = naturalChild(c); return; } } const seat = seatEmpty(); if (seat) { G.pending = seat; return; }
  for (const c of kids(G.id)) if (alive(c)) { const q = P(c), a = Math.floor(bodyAge(q)); if (a === 14 && !G.seen['j' + c] && (month() - q.birth) % 12 < 2) { G.seen['j' + c] = 1; G.pending = childTrade(c); return; } }
}
function die(cause) { if (G.dead) return true; const p = me(); G.dead = { cause, age: ageOf(p), when: month() }; const hs = heirsOf(G.id); const w = p.wealth, l = p.land; X.kill(G.id, cause); setf(P(G.id), F.PINNED); G.pending = null;
  say($t`${fullName(G.id)} ${diedOf(cause)}, aged ${G.dead.age}.`, 'big'); G.dynasty.push({ id: G.id, name: fullName(G.id), birth: P(G.id).birth, death: month(), cause: CAUSE[cause], how: $t(diedOf(cause)), occ: $t(OCC[G.occ] || OCC[P(G.id).occ]), place: SNAME[P(G.id).sett], wealth: Math.round(w + l), kids: P(G.id).kids, title: G.topTitle || '', deeds: G.deeds.slice(0, 14) }); G.heirs = hs.filter(alive); return true; }
function heirsOf(i) { const c = kids(i).filter(alive); if (c.length) return c; const g = kids(i).flatMap(k => kids(k)).filter(alive); if (g.length) return g; const s = sibs(i).filter(alive); const n = sibs(i).flatMap(k => kids(k)).filter(alive); return [...n, ...s]; }
const deed = t => { G.deeds.push(`${yearOf(month())}: ${t}`); };

const AMBITIONS = { rich: [$t('Amass a fortune of 200 crowns'), p => p.wealth + p.land >= 20000], big: [$t('Raise five living children'), () => kids(G.id).filter(alive).length >= 5], lord: [$t('Hold a lordship'), p => p.title >= 1], crown: [$t('Wear a crown'), p => p.title === 3], sage: [$t('Become one of the learned (learning 80)'), p => p.learn >= 80], blade: [$t('Master the art of arms (arms 85)'), p => p.arms >= 85], saint: [$t('Be known as holy (piety 90, renown 40)'), p => p.attr.get(6) >= 90 && p.rep >= 40], world: [$t('See ten towns and cities'), () => G.visited.length >= 10], old: [$t('Live to seventy'), p => bodyAge(p) >= 70], love: [$t('Marry someone who truly loves you'), p => alive(p.spouse) && relOf(p.spouse).v >= 80], master: [$t('Master your trade (skill 90)'), p => p.skill >= 90], free: [$t('Win your freedom'), p => p.class >= 2 && G.flags.bornunfree] };
function chooseAmbition() { if (me().class < 2) G.flags.bornunfree = 1; }
function checkAmbition() { const p = me(); if (p.title) G.topTitle = $t`${['', $t('Lord'), $t('Count'), $t('Ruler')][p.title]} of ${p.title === 3 ? VNAME[R(p.tid).name] : p.title === 2 ? VNAME[p.tid] : SNAME[p.tid]}`; if (!G.ambition) return; const a = AMBITIONS[G.ambition]; if (a[1](p)) { say($t`Your life's ambition is fulfilled: ${a[0].toLowerCase()}.`, 'big'); deed($t`fulfilled an ambition: ${a[0].toLowerCase()}`); fame(10); mood(35); G.done[G.ambition] = (G.done[G.ambition] || 0) + 1; G.ambition = null; } }

function evText(e) {
  const n = i => i === NONE || i >= X.len(0) ? $t('an unnamed claimant') : titled(i), sv = i => SNAME[i], pv = i => VNAME[i], rn = i => 'the ' + realmName(i);
  switch (e.kind) {
    case 2: return e.c === 3 ? $t`War: ${rn(e.a)} marches against the rebels of ${realmShort(e.b)}.` : $t`War: ${rn(e.a)} attacks ${rn(e.b)} over ${WARCAUSE[e.c]}${e.d < 60000 ? $t`, aiming for ${pv(e.d)}` : ''}.`;
    case 3: return $t`Peace between ${rn(e.a)} and ${rn(e.b)}${e.c ? $t`. ${realmShort(e.a)} gains ${e.c} ${e.c > 1 ? 'provinces' : 'province'}` : $t(', with nothing gained')}. ${e.d.toLocaleString('en')} soldiers are dead.`;
    case 4: return $t`${realmShort(e.a)} beats ${realmShort(e.b)} in battle in ${pv(e.c)}. ${e.d} fall.`; case 5: return $t`${pv(e.a)} falls to the armies of ${realmShort(e.b)}.`;
    case 6: return $t`${n(e.a)} comes to power in ${rn(e.b)}${e.d ? '' : $t(' after a disputed succession')}.`; case 7: return $t`${pv(e.a < X.len(3) ? R(e.a).name : 0)} rises against ${rn(e.b)} and declares itself free.`; case 8: return $t`${cap(rn(e.a))} is no more. ${realmShort(e.b)} has swallowed it.`;
    case 9: return $t`${cap(ILL[e.b])} rages in ${sv(e.a)}: ${e.c} are sick.`; case 10: return $t`Famine in ${pv(e.a)}. There is food for ${e.b} in every hundred.`; case 11: return SPEECH.on ? (e.b === 4 ? $t`Dire wolves haunt ${sv(e.a)}.` : $t`${sv(e.a)}: a ${BEAST[e.b]}|beast`) : `A ${BEAST[e.b]} ${e.b === 4 || e.b === 5 ? 'haunts' : $t('has been seen near')} ${sv(e.a)}.`.replace('A dire wolves haunts', 'Dire wolves haunt'); case 12: return $t`${n(e.a)} has rid ${sv(e.c)} of its ${BEAST[e.b]}.`;
    case 13: return $t`${n(e.a)} weds ${n(e.b)}.`; case 14: return $t`${cap(rn(e.a))} and ${rn(e.b)} swear an alliance.`; case 15: return $t`A new teaching, ${FAITH[e.a][0]}, spreads from ${sv(e.c)}, breaking with ${FAITH[e.b][0]}.`; case 16: return $t`${cap(rn(e.a))} adopts ${FAITH[e.b][0]}.`; case 17: return $t`Witch trials in ${sv(e.a)}: ${e.b} put to death.`;
    case 32: return e.d === 2 ? (e.c > 2 ? $t`${sv(e.a)} is made a city.` : $t`${sv(e.a)} is given the rights of a town.`) : e.d === 3 ? $t`A castle rises over ${sv(e.a)}.` : e.d === 1 ? $t`A new castle, ${sv(e.a)}, is built in ${pv(S(e.a).prov)}.` : e.c >= 2 ? $t`A new town, ${sv(e.a)}, is founded in ${pv(S(e.a).prov)}.` : $t`A new village, ${sv(e.a)}, is founded in ${pv(S(e.a).prov)}.`;
    case 33: return e.c === 1 ? $t`A cult of ${COVEN[e.b][0]} is dug out of its cellar in ${sv(e.a)}. ${e.d} people burn.` : $t`${sv(e.a)}: the hour of ${COVEN[e.b][0]} has come. ${COVEN[e.b][3]}`;
    case 34: return $t('Sailors speak of a pestilence greater than any before it. They speak of it from far off, and nobody lets them come closer.');
    case 35: return e.a === 20 ? (e.b === NONE ? '' : $t`${n(e.b)} has been seen walking about, who was buried.`) : ACTS[e.a] ? $t(ACTS[e.a][2]) + ' ' + (e.c === 3 ? $t('It is the same in every land.') : e.c === 2 ? $t`All of ${realmShort(V(S(e.b).prov).realm)} speaks of it.` : e.c === 1 ? $t`It happened in ${pv(S(e.b).prov)}.` : $t`It happened at ${sv(e.b)}.`) : '';
    case 31: return $t`${n(e.a)} becomes ${SEAT[e.c].n} of ${realmShort(e.b)}.`;
    case 18: return $t`${sv(e.a)} raises ${an(BUILD[Math.log2(e.b)])}.`; case 19: return $t`${n(e.a)} becomes lord of ${pv(e.b)}.`; case 20: return e.c >= 2 ? $t`${n(e.a)}${e.c === 3 && e.d < X.len(3) ? $t`, ruler of ${realmShort(e.d)},` : ''} ${diedOf(e.b)}.` : ''; case 21: return $t('A far mountain has burst. Ash dims the sun, and the summers will be cold.'); case 22: return $t`${n(e.a)} has been murdered by ${n(e.b)}.`; case 23: return $t`${sv(e.a)} is sacked by the soldiers of ${realmShort(e.b)}.`; case 24: return e.a !== NONE ? $t`${n(e.a)} is raised to the gentry.` : ''; case 25: return $t`The crowns of ${realmShort(e.a)} and ${realmShort(e.b)} are joined under ${n(e.c)}.`; case 28: return $t`The rain has not stopped since spring around ${pv(e.a)}. The old people remember what that means.`; case 27: return $t`The seat of ${rn(e.a)} moves to ${pv(e.b)}.`; case 29: return $t`${n(e.a)} is chosen to lead ${FAITH[e.b][0]}.`; case 30: return SPEECH.on ? $t`${FAITH[e.a][0]}: ${$t(REFORMS[e.b][2])}|reform` : `${cap(FAITH[e.a][0])}: ${REFORMS[e.b][2]}`; default: return '';
  }
}
