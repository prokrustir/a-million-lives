// What a lord does with land and money: the seat they live in, the places they found, and the soldiers they pay.
/** Worlds saved before all this carry an engine that cannot found places, keep hired soldiers, or hear a god. */
const mighty = () => !!X.act_of_god;
const firstPlaces = () => V(X.len(2) - 1).s1;
/** Every settlement of a province, those of the beginning and those founded since. */
const placesOf = v => { const q = V(v), l = Array.from({ length: q.s1 - q.s0 }, (_, k) => q.s0 + k); for (let s = firstPlaces(); s < X.len(1); s++) if (S(s).prov === v) l.push(s); return l; };
const menOf = r => R(r).armymen + (mighty() ? Math.round(X.hired_men(r)) : 0);

/** The town a county or a crown is ruled from. */
const seatOf = p => (p.title === 3 ? V(R(p.tid).capital).town : p.title === 2 ? V(p.tid).town : NONE);
/** Somebody who comes into a county or a crown goes to live in its chief town, and holds that town too. */
function takeSeat() {
  if (!G || G.dead) return; const p = me(), s = seatOf(p); if (s === NONE) { G.seat = NONE; return; } if (p.title === 2 && S(s).lord !== G.id && (S(s).lord === NONE || P(S(s).lord).title < 3)) X.give_sett(s, G.id);
  if (G.seat === s || has(p, F.JAILED)) return; G.seat = s; if (p.sett === s) return; const from = p.sett; travel(s, true); G.council = null;
  say(p.title === 3 ? $t`You move from ${SNAME[from]} to ${SNAME[s]}, because a realm is ruled from its capital.` : $t`You move from ${SNAME[from]} to ${SNAME[s]}, the chief town of your county. Its castle is yours now, and so are its draughts.`, 'big');
}

// ---- moving the capital
const MOVE_COST = 260, MOVE_REST = 60;
const moveCost = () => MOVE_COST * scale();
/** Towns and cities a ruler could rule from: in their own realm, not held by an enemy, the largest first. */
const newCapitals = () => { const p = me(), l = []; if (p.title !== 3) return l; const now = seatOf(p); for (let s = 0; s < X.len(1); s++) { const z = S(s), v = V(z.prov); if (s !== now && (z.kind > 1 || v.town === s) && z.pop > 0 && v.realm === p.tid && v.occup > 250) l.push(s); } return l.sort((a, b) => S(b).pop - S(a).pop); };
VIEW.capital = () => {
  if (!G || G.dead || me().title !== 3) return null; const now = seatOf(me()), row = s => ({ s, n: SNAME[s], pop: S(s).pop, kind: KIND[S(s).kind], v: VNAME[S(s).prov] }), wait = (G.moved ?? -999) + MOVE_REST - month();
  return { now: row(now), l: newCapitals().slice(0, 30).map(row), cost: coin(moveCost()), can: canPay(moveCost()), wait: Math.max(0, wait) };
};
/** Rule from another town. The count of the new capital makes room for the crown and gets the old one in exchange. */
function moveCapital(s) {
  if (!G || G.dead || G.pending || !newCapitals().includes(s)) return $t('That is no longer possible.'); if ((G.moved ?? -999) + MOVE_REST > month()) return $t('The court has only just unpacked. It will not move again so soon.'); if (G.acts < 1) return $t('You have no time left this month.'); if (!payFor(moveCost())) return $t`It would cost ${coin(moveCost())}.`;
  G.acts--; G.moved = month(); const r = R(me().tid), old = r.capital, v = S(s).prov, count = V(v).lord;
  V(v).town = s; r.capital = v; X.give_prov(v, G.id); X.give_sett(s, G.id);
  if (old !== v) { const heir = count !== NONE && count !== G.id && alive(count) ? count : NONE; X.give_prov(old, heir); if (heir !== NONE) rel(heir, -8); V(old).unrest = Math.min(1, V(old).unrest + 0.25); V(v).unrest = Math.max(0, V(v).unrest - 0.25); }
  r.stability = Math.max(0, r.stability - 0.06); fresh(); fame(6); deed($t`moved the capital to ${SNAME[s]}`); say($t`Forty carts, two bishops and the throne set out for ${SNAME[s]}. From today it is the capital of your realm.`, 'big'); X.log_event(27, 1, me().tid, v, 0, 0); G.lastEv++; takeSeat(); return '';
}

// ---- the name and the colour of a realm
const REALMINKS = [0xc2312b, 0xe0662f, 0xf0a030, 0xf2d04a, 0xa8b83a, 0x4f9a3c, 0x1f7a5c, 0x2aa7a0, 0x58b4e0, 0x2f6fd0, 0x2a3f9a, 0x6a4bc0, 0xa04cc0, 0xd0488f, 0x8a2a4a, 0x8a5a34, 0x6f7680, 0x2b2b33];
VIEW.crest = () => { if (!G || G.dead || me().title !== 3) return null; const r = me().tid; return { r, n: realmShort(r), full: realmName(r), ink: inkOf(r), inks: REALMINKS }; };
/** A name goes to the end of the list of names, so that old battles and wars keep the name the realm had then. */
function renameRealm(t) {
  if (!G || G.dead || me().title !== 3) return $t('That is not possible now.'); t = String(t || '').replace(/[<>{}|]/g, '').replace(/\s+/g, ' ').trim().slice(0, 24); const k = me().tid; if (t.length < 2) return $t('A realm needs a longer name than that.'); if (t === realmShort(k)) return $t('That is its name already.');
  for (let r = 0; r < X.len(3); r++) if (alive2(r) && r !== k && realmShort(r).toLowerCase() === t.toLowerCase()) return $t('Another realm already has that name.');
  const old = realmShort(k); (SET.crowns ||= []).push(t); VNAME.push(t); R(k).name = VNAME.length - 1; deed($t`gave the realm a new name: ${t}`); return $t`From today ${old} is called ${t}. The heralds shout it, and the mapmakers send you their bills.`;
}
function paintRealm(c) { if (!G || G.dead || me().title !== 3 || !REALMINKS.includes(c)) return $t('That is not possible now.'); const k = me().tid; (SET.inks ||= {})[k] = c; R(k).color = c; return $t('New banners go up on every tower. The dyers have never been so happy.'); }

// ---- new places
/** What can be founded or raised: name, what it does, cost in monthly wages, months of work, and whether it stands on empty land. */
const WORKS = {
  village: [$t('Found a village'), $t('Families from crowded villages clear the land and build. It pays you dues for ever.'), 70, 5, 1], town: [$t('Found a town'), $t('Streets, a market and a wall, laid out with string on an empty field.'), 420, 16, 1], keep: [$t('Build a castle in the wild'), $t('A stronghold on high ground. The whole province becomes harder to take.'), 300, 18, 1],
  charter: [$t('Grant a town charter'), $t('A large village gets a market, a wall and the right to call itself a town.'), 180, 5, 0], city: [$t('Raise a town to a city'), $t('Guilds, a great market, and people who say that they are from the city.'), 650, 14, 0], castle: [$t('Build a castle there'), $t('Towers over a place that already stands.'), 240, 14, 0],
};
const fitsWork = (k, z) => (k === 'charter' ? z.kind < 2 && z.pop >= 350 : k === 'city' ? z.kind === 2 && z.pop >= 2200 : k === 'castle' ? !(z.bld & 16) : false);
const mayWork = v => { const p = me(); return !G.dead && mighty() && V(v).occup > 250 && (p.title === 3 ? V(v).realm === p.tid : p.title === 2 && v === p.tid); };
const workCost = k => WORKS[k][2] * scale();
/** Who pays: the treasury of a ruler, if it can, or else the purse. */
const payFor = c => { const p = me(), r = p.title === 3 ? R(p.tid) : null; if (r && r.treasury > c) { r.treasury -= c; return true; } if (money() < c) return false; gain(-c); return true; };
const canPay = c => money() >= c || me().title === 3 && R(me().tid).treasury > c;
const between = (cell, s) => { const W = mapW(), y = S(s).cell; return Math.hypot(cell % W - y % W, Math.floor(cell / W) - Math.floor(y / W)); };
/** An empty spot in words: what the land is, what lies beside it, and who the neighbours are. */
function spotOf(cell, v) {
  const W = mapW(), land = U8[X.ptr(7) + cell], river = U8[X.ptr(10) + cell], sea = [1, -1, W, -W].some(d => U8[X.ptr(7) + cell + d] < 2); let n = NONE, far = 1e9; for (const s of placesOf(v)) { const d = between(cell, s); if (d < far) { far = d; n = s; } }
  return { cell, x: cell % W, y: Math.floor(cell / W), land: BIOME[land], by: sea ? $t('by the water') : river ? $t('by a river') : '', near: n === NONE ? '' : SNAME[n], far: Math.max(1, Math.round(far)) };
}
VIEW.works = v => {
  if (!G || G.dead) return null; const p = me(); if (!mighty()) return { old: true }; if (p.title < 2) return { none: true }; const lands = []; for (let q = 0; q < X.len(2); q++) if (mayWork(q)) lands.push([q, VNAME[q]]); if (v == null || !mayWork(v)) v = p.title === 2 ? p.tid : R(p.tid).capital; if (!mayWork(v)) return { none: true, lands };
  const spots = c => Array.from(io(X.sites(v, c))).slice(0, 5).map(x => spotOf(x, v)), taken = new Set(G.works.map(w => w.cell).filter(c => c != null)), l = placesOf(v).map(s => [s, S(s)]);
  return { v, n: VNAME[v], lands, kinds: Object.entries(WORKS).map(([k, w]) => ({ k, n: w[0], why: w[1], cost: coin(workCost(k)), can: canPay(workCost(k)), months: w[3], wild: !!w[4] })), sites: spots(0).filter(s => !taken.has(s.cell)), heights: spots(1).filter(s => !taken.has(s.cell)), here: Object.fromEntries(['charter', 'city', 'castle'].map(k => [k, l.filter(([s, z]) => fitsWork(k, z) && !G.works.some(w => w.s === s)).sort((a, b) => b[1].pop - a[1].pop).slice(0, 8).map(([s, z]) => ({ s, n: SNAME[s], pop: z.pop, kind: KIND[z.kind] }))])), now: G.works.map(w => ({ t: workName(w), left: Math.max(1, w.done - month()) })) };
};
const workName = w => $t`${WORKS[w.k][0]}: ${w.s != null ? SNAME[w.s] : w.name || VNAME[w.v]}`;
function startWork({ k, v, cell, s, name }) {
  const w = WORKS[k]; if (!w || !mayWork(v)) return $t('You have no right to build there.'); if (G.acts < 1) return $t('You have no time left this month.'); if (G.works.length >= 6) return $t('Your masons are already at work in six places. Let them finish something first.');
  if (w[4] ? !Array.from(io(X.sites(v, k === 'keep' ? 1 : 0))).includes(cell) : !(S(s).prov === v && fitsWork(k, S(s)))) return $t('That is no longer possible.'); if (!payFor(workCost(k))) return $t`It would cost ${coin(workCost(k))}.`;
  G.acts--; name = String(name || '').trim().slice(0, 24); G.works.push({ k, v, cell: w[4] ? cell : null, s: w[4] ? null : s, name, done: month() + w[3] }); fame(3);
  return w[4] ? $t`You ride out with a priest, a surveyor and a bundle of stakes. The work will take ${w[3]} months.` : $t`The masons of ${SNAME[s]} spit on their hands. The work will take ${w[3]} months.`;
}
/** Give the new settlement the name its founder chose, or one that sounds like its people. */
function namePlaces() {
  SET.places ||= {}; for (let s = SNAME.length; s < X.len(1); s++) SNAME[s] = SET.places[s] ||= placeNames([S(s).culture], SET.seed + s * 977, new Set(SNAME))[0];
}
function worksMonth() {
  for (const w of G.works.slice()) {
    if (V(w.v).occup < 250 && chance(0.4)) { w.done++; continue; } if (month() < w.done) { if (chance(0.03)) { w.done += 2; say(pick([$t`The masons at ${w.s != null ? SNAME[w.s] : VNAME[w.v]} have found a spring where the wall should go. It will take two months more.`, $t`Somebody has been stealing the timber in ${VNAME[w.v]}. The work is two months behind.`])); } continue; }
    G.works.splice(G.works.indexOf(w), 1); if (w.s != null) { if (w.k === 'castle') X.castle(w.s, G.id); else X.charter(w.s, G.id); fresh(); G.lastEv = X.len(17); fame(8); const n = SNAME[w.s], t = w.k === 'castle' ? $t`built a castle at ${n}` : w.k === 'city' ? $t`made ${n} a city` : $t`made ${n} a town`; deed(t); say(w.k === 'castle' ? $t`The castle of ${n} is finished. A flag goes up, and somebody at once complains about the shade.` : w.k === 'city' ? $t`${n} is a city from today. The bells ring until the ringers fall over.` : $t`You read the charter aloud in ${n}. The market opens the same afternoon, just in case you change your mind.`, 'big'); continue; }
    const near = placesOf(w.v).some(s => between(w.cell, s) < 1.5); if (near) { gain(workCost(w.k) * 0.5); say($t`Somebody else has settled on the spot you chose in ${VNAME[w.v]}. Half of the money comes back.`); continue; }
    const s = X.found(w.cell, w.k === 'town' ? 2 : w.k === 'keep' ? 0 : 1, w.k === 'keep' ? 1 : 0, G.id); fresh(); if (w.name) (SET.places ||= {})[s] = w.name; namePlaces(); G.lastEv = X.len(17); G.newPlace = 1; fame(w.k === 'town' ? 14 : 9); const n = SNAME[s];
    deed(w.k === 'town' ? $t`founded the town of ${n}` : w.k === 'keep' ? $t`built the castle of ${n}` : $t`founded the village of ${n}`); say(w.k === 'keep' ? $t`The castle of ${n} stands. ${S(s).pop} people live under its walls, and the crows have already chosen a tower.` : w.k === 'town' ? $t`${n} has a gate, a market and ${S(s).pop} people. The first child born there is named after you, and the second after the ox.` : $t`Smoke rises over ${n} for the first time. ${S(s).pop} people have come, with goats, grandmothers and one bell.`, 'big');
  }
}

// ---- soldiers for pay
/** Kinds of paid soldiers: name, what they are good at, what one costs to hire and to keep for a month, in monthly wages, and what one is worth in the field. */
const TROOPS = {
  foot: [$t('Spearmen'), $t('A wall that walks. They stop riders.'), 3, 0.7, 1.3], bow: [$t('Archers'), $t('They wear down shields from far away.'), 4, 0.8, 1.5], cross: [$t('Crossbowmen'), $t('Slower than archers, and nobody\u2019s armour likes them.'), 6, 1, 2],
  light: [$t('Light riders'), $t('Quick, cheap for riders, and gone before you count them.'), 9, 1.5, 2.4], heavy: [$t('Armoured riders'), $t('Every one of them costs as much as a farm.'), 22, 2.8, 4.8], siege: [$t('Siege engineers'), $t('They bring down walls, and talk of nothing else.'), 14, 1.6, 0.9],
  risen: [$t('The risen'), $t('They ask for no pay. They ask for nothing.'), 0, 0, 1.6],
};
const hostMen = () => Object.values(G.host).reduce((a, n) => a + n, 0), hostWorth = () => Object.entries(G.host).reduce((a, [k, n]) => a + n * TROOPS[k][4], 0), hostPay = () => Object.entries(G.host).reduce((a, [k, n]) => a + n * TROOPS[k][3], 0) * scale();
const hostRoom = () => { const p = me(); return p.title === 3 ? 100 + Math.round(R(p.tid).pop * 0.03) : p.title === 2 ? 60 + Math.round(V(p.tid).pop * 0.05) : p.title === 1 ? 40 : 0; };
/** Where the soldiers stand: with the army of the realm, or at home round their master. */
const pushHost = () => { if (!mighty() || G.dead) return; const n = hostMen(), was = X.followers(G.id); if (n || was) X.follow(G.id, G.hostHome && me().title < 3 ? 254 : 255, n, hostWorth()); };
/** After a month or a battle: those who fell are gone from every company alike. Returns how many. */
function hostBack() {
  if (!mighty()) return 0; const n = hostMen(); if (!n) return 0; const left = Math.round(X.followers(G.id)); if (left >= n) return 0; let gone = n - left; const lost = gone;
  while (gone-- > 0) { let r = rnd() * hostMen(); for (const k in G.host) if ((r -= G.host[k]) <= 0) { G.host[k]--; if (!G.host[k]) delete G.host[k]; break; } } return lost;
}
VIEW.troops = () => {
  if (!G || G.dead) return null; if (!mighty()) return { old: true }; const p = me(); if (!p.title && !hostMen()) return { none: true };
  return { l: Object.entries(TROOPS).filter(([k]) => k !== 'risen' || G.host.risen).map(([k, t]) => ({ k, n: t[0], why: t[1], cost: t[2] ? coin(t[2] * scale()) : '', costN: t[2] * scale(), pay: t[3] ? coin(t[3] * scale()) : '', have: G.host[k] || 0 })), men: hostMen(), room: hostRoom(), pay: coin(hostPay()), purse: coin(money()), chest: p.title === 3 ? coin(Math.max(0, R(p.tid).treasury)) : '', rules: p.title === 3, home: !!G.hostHome, realm: realmShort(realmOf(p)), war: R(realmOf(p)).war > 0n, worth: Math.round(hostWorth()), army: Math.round(X.power(realmOf(p))) };
};
function hostAct(id, k, n) {
  if (!mighty() || G.dead) return $t('That is not possible now.'); const p = me(); n = Math.max(1, Math.floor(n || 1));
  if (id === 'hire') { const t = TROOPS[k]; if (!t || !t[2] || !p.title) return $t('Nobody comes.'); const room = hostRoom() - hostMen(); if (room < 1) return $t('You cannot feed and house any more soldiers than this.'); const c = t[2] * scale(); n = Math.min(n, room, Math.max(Math.floor(money() / c), p.title === 3 ? Math.floor(R(p.tid).treasury / c) : 0)); if (n < 1) return $t`One of them asks ${coin(c)} before he takes off his hat.`; payFor(n * c); G.host[k] = (G.host[k] || 0) + n; pushHost(); return $t`${n} men sign with a cross and a thumb. ${t[0]}: ${G.host[k]} in your pay.`; }
  if (id === 'dismiss') { const h = G.host[k] || 0; if (!h) return ''; n = Math.min(n, h); G.host[k] -= n; if (!G.host[k]) delete G.host[k]; pushHost(); if (k === 'risen') return $t('They lie down where they stand. It is very quiet afterwards.'); if (n > 20) V(S(p.sett).prov).unrest += 0.02; return $t`${n} men take their last pay and look for another war.`; }
  if (id === 'post') { G.hostHome = k === 'home'; pushHost(); return G.hostHome ? $t('Your soldiers stay round you, polish things, and eat.') : $t`Your soldiers march with the army of ${realmShort(realmOf(p))} whenever it is at war.`; } return '';
}
function hostMonth() {
  if (!hostMen()) return; const p = me(), r = realmOf(p), lost = G.hostLost || 0; G.hostLost = 0; if (lost) say($t`Soldiers in your pay who have fallen: ${lost}.`, 'bad'); if (!hostMen()) return; const c = hostPay();
  if (!payFor(c)) { gain(-money()); let n = 0; for (const k of Object.keys(G.host)) if (k !== 'risen') { const go = Math.ceil(G.host[k] * 0.4); n += go; G.host[k] -= go; if (!G.host[k]) delete G.host[k]; } if (n) { V(S(p.sett).prov).unrest = Math.min(1, V(S(p.sett).prov).unrest + 0.05); fame(-3); say($t`There is no money for the soldiers. ${n} of them leave, and take what they can carry.`, 'bad'); } }
  const l = leads(), sieges = G.host.siege || 0; if (sieges && l !== NONE && R(l).war > 0n && !G.hostHome) { const v = V(R(l).armyprov); if (R(l).war >> BigInt(v.realm) & 1n) v.siege += Math.min(0.12, sieges * 0.004); }
  if (chance(0.02) && hostMen() > 30 && !(R(r).war > 0n)) { V(S(p.sett).prov).unrest = Math.min(1, V(S(p.sett).prov).unrest + 0.03); say(pick([$t('Your soldiers have nobody to fight, so they fight the bakers.'), $t('Three of your soldiers have been found asleep in the abbot\u2019s bed. The abbot was in it.'), $t('Your soldiers win everything there is to win at dice, and the town would like it back.')])); }
}
/** How much hired companies add to an order in battle: riders, a wall of shields, arrows. */
const hostHelp = k => { const h = G.host, n = [(h.light || 0) * 2.4 + (h.heavy || 0) * 4.8, (h.foot || 0) * 1.3 + (h.risen || 0) * 1.6, (h.bow || 0) * 1.5 + (h.cross || 0) * 2][k] || 0; return G.hostHome && me().title < 3 ? 0 : Math.min(15, n * 0.12); };
const strongHand = () => Math.min(35, hostWorth() * 0.22);
act('hostbeast', 'Arms', p => $t`Send your soldiers after the ${BEAST[beastNear(p).menace]}`, $t('That is what they are paid for.'), p => ok(p) && hostMen() >= 10 && beastNear(p), () => { const z = beastNear(me()), k = z.menace; const good = chance(hostOdds(k)), share = good ? 0.05 : 0.2; let n = 0; for (const t of Object.keys(G.host)) { const d = Math.round(G.host[t] * share * rnd() * 2); n += Math.min(d, G.host[t]); G.host[t] = Math.max(0, G.host[t] - d); if (!G.host[t]) delete G.host[t]; } pushHost(); if (!good) return $t`They come back without it, and without ${n} of their friends.`; z.menace = 0; fame(10); X.log_event(12, 1, G.id, k, z.i, 0); G.lastEv++; return $t`It is done, with ropes, nets and a good deal of shouting. ${n} men did not come back. ${SNAME[z.i]} sends you a cheese the size of a wheel.`; }, { odds: p => hostOdds(beastNear(p).menace) });
const hostOdds = k => lim(1 - Math.exp(-hostWorth() / [1, 260, 90, 50, 40, 45, 110, 60][k]), 0.05, 0.97);
act('quell', 'Lordship', $t('Send your soldiers through the villages'), $t('It quiets people. It does not make them like you.'), p => ok(p) && p.title > 0 && hostMen() >= 15, () => { const p = me(), v = p.title === 2 ? p.tid : S(p.sett).prov; V(v).unrest = Math.max(0, V(v).unrest - Math.min(0.35, 0.06 + hostWorth() * 0.002)); fame(-4); attr(9, -1); return $t`They ride slowly through every village of ${VNAME[v]}, and look at people. Nobody says anything for a month.`; });

// ---- battles and wars, told afterwards
const annals = () => !!X.past_war;
const sideOf = b => { const [realm, name, men, dead, lead, n] = b, l = lead >>> 0; return [{ realm, n: VNAME[name], men, dead, lead: l === NONE ? null : brief(l), fallen: b.slice(6, 6 + n).map(i => brief(i >>> 0)).filter(Boolean) }, b.slice(6 + n)]; };
/** One battle by its number: when, where, and both sides, the winner first. */
function battleOf(k) { const n = X.battle(k); if (!n) return null; const b = Array.from(io(n)), [won, rest] = sideOf(b.slice(2)), [lost] = sideOf(rest); return { k, m: b[0], when: dateOf(b[0]), place: b[1], at: VNAME[b[1]], land: V(b[1]).biome, won, lost }; }
function warOf(k) { const n = X.past_war(k); if (!n) return null; const [start, end, att, def, atn, den, cause, win, lossa, lossd, battles, sieges, gold, ...taken] = io(n); return { k, start, end, att, def, a: VNAME[atn], d: VNAME[den], cause: WARCAUSE[cause], win, lossa, lossd, battles, sieges, gold: gold > 99 ? coin(gold) : '', taken: taken.map(q => [q, VNAME[q]]), from: dateOf(start), to: dateOf(end), months: Math.max(1, end - start) }; }
const battlesOf = (a, d, from, to) => { const l = [], n = X.annals(0); for (let k = n - 1; k >= 0 && l.length < 60; k--) { const c = X.battle(k); if (!c) break; const m = io(1)[0]; if (m < from) break; if (m > to) continue; const b = battleOf(k), s = [b.won.realm, b.lost.realm]; if (s.includes(a) && s.includes(d)) l.push(b); } return l.reverse(); };
VIEW.battle = k => (annals() ? battleOf(k) : null);
VIEW.war = k => { const w = annals() && warOf(k); return w ? { ...w, fights: battlesOf(w.att, w.def, w.start, w.end) } : null; };
VIEW.pastwars = () => { if (!annals()) return []; const l = [], n = X.annals(1); for (let k = n - 1; k >= 0 && l.length < 40; k--) { const w = warOf(k); if (!w) break; l.push(w); } return l; };
/** Whether the player has a stake in what an army does: as its ruler, a lord, an officer or a soldier. */
const atStake = () => me().title > 0 || me().army > 0 || leads() !== NONE || courts() && myOffice() >= 0;
/** Tell the player of battles their realm has fought and wars it has ended. */
function warNews() {
  if (!annals()) return; const r = realmOf(me()), nb = X.annals(0), nw = X.annals(1); G.told ||= [nb, nw]; const put = (t, tone, key, k) => { say(t, tone); G.log[G.log.length - 1][key] = k; };
  for (let k = Math.max(G.told[0], nb - 40); k < nb; k++) { const b = battleOf(k); if (!b || b.won.realm !== r && b.lost.realm !== r) continue; const good = b.won.realm === r, [us, them] = good ? [b.won, b.lost] : [b.lost, b.won]; put(good ? $t`Battle in ${b.at}: ${us.n} beats ${them.n}. Fallen: ${num0(us.dead)} of ours, ${num0(them.dead)} of theirs.` : $t`Battle in ${b.at}: ${us.n} is beaten by ${them.n}. Fallen: ${num0(us.dead)} of ours, ${num0(them.dead)} of theirs.`, good ? 'good' : 'bad', 'b', k); }
  for (let k = Math.max(G.told[1], nw - 20); k < nw; k++) { const w = warOf(k); if (!w || w.att !== r && w.def !== r) continue; const att = w.att === r, good = w.win === (att ? 0 : 1), t = w.win === 2 ? $t`The war between ${w.a} and ${w.d} is over, and nobody has won it.` : good ? $t`The war between ${w.a} and ${w.d} is over. We have won.` : $t`The war between ${w.a} and ${w.d} is over. We have lost.`; put(t, 'big', 'w', k); if (atStake() && !G.pending && !G.dead) G.pending = { ...ev($t('The war is over'), t, o($t('So be it'), () => '')), id: 'war-over', past: k }; }
  G.told = [nb, nw];
}
const num0 = v => { const t = v.toLocaleString('en'); return SPEECH.on ? t.replace(/,/g, '\u00a0') : t; };
