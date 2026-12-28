// Love affairs, children born out of wedlock, families that rise by marriage, bondage, and those who lead the faiths.
/** A saved world brings its own engine with it. An older one knows nothing of the heads of the faiths. */
const newer = () => !!X.head;
const creedOf = f => { if (!newer()) return { tol: TOLER[f], zeal: 0.4, witch: 0.3, charity: 0.6, celib: !!CELIBATE[f], women: !!FAITH_WOMEN[f] }; X.creed(f); const [t, z, w, c, v, g] = io(6); return { tol: t / 100, zeal: z / 100, witch: w / 100, charity: c / 100, celib: !!v, women: !!g }; };
const headOf = f => newer() ? X.head(f) : NONE, iLead = () => headOf(me().faith) === G.id;
const natural = c => has(P(c), F.BASTARD), wellborn = c => c >= 6, myBlood = i => P(i).mother === G.id || P(i).father === G.id;

/** Make a natural child lawful: it takes the player's name and rank, and may inherit. */
function legitimise(c) { const q = P(c), p = me(); setf(q, F.BASTARD, false); q.surname = p.surname; if (q.class < p.class && p.class !== 5) q.class = p.class; rel(c, 25); }
const legitCost = () => me().title === 3 || iLead() ? 0 : scale() * 15;
const legitOdds = () => { const p = me(); return p.title === 3 || iLead() ? 0.97 : odds(G.favour + p.rep * 0.4 + p.title * 12 + (p.occ === 29 ? 15 : 0) + 30, 48); };
const raiseOdds = () => { const p = me(), s = p.spouse; return odds(G.favour * 0.8 + p.rep * 0.3 + p.title * 15 + (alive(s) && wellborn(P(s).class) ? relOf(s).v * 0.3 + 12 + P(s).title * 10 : 0) + 14, 42); };
const elopeOdds = i => odds(relOf(i).v * 0.7 + attr(5) * 0.3 + 6, 48);

function bondDeeds(i, p, q, r, add) {
  if (p.lover === i && bodyAge(p) >= 16 && bodyAge(q) >= 16) {
    add('tryst', $t('Meet in secret'), p.spouse !== NONE || q.spouse !== NONE ? $t('A night together. Someone may find out') : $t('A night together. There may be a child'));
    add('verses', $t('Write them verses'), $t('Wits and charm'), odds((attr(4) + attr(3)) / 2, 44));
    if (p.spouse === NONE && q.spouse === NONE && has(p, F.FEMALE) !== has(q, F.FEMALE) && !has(p, F.VOW) && !has(q, F.VOW) && p.class >= 2) add('elope', $t('Run away and marry'), $t('Without asking anybody. Rank and family cannot stop you'), elopeOdds(i));
  }
  if (newer() && G.secret.includes(i) && !myBlood(i)) add('claim', $t('Claim them as your own'), $t('Tell the world whose child this is'));
  if (myBlood(i)) {
    if (natural(i) && q.surname !== p.surname) add('own', $t('Own them as your child'), $t('They take your name, but may not inherit a title'));
    if (natural(i)) add('legit', legitCost() > 0 ? $t`Have them made lawful (${coin(legitCost())})` : $t('Declare them lawful'), $t('Your name, your rank, and a place among your heirs'), legitOdds());
    if (!wellborn(q.class) && (wellborn(p.class) || alive(p.spouse) && wellborn(P(p.spouse).class)) && !natural(i)) add('raise', $t`Have them received among the nobility (${coin(scale() * 20)})`, $t('Your house stands surety for them, and for their children'), raiseOdds());
    if (q.class < 2 && p.class >= 2) add('buykin', $t`Buy their freedom (${coin(scale() * 12)})`, $t('Nobody of your blood should belong to anyone'));
  }
  if (has(p, F.BASTARD) && (p.father === i || p.mother === i) && (p.surname !== q.surname || wellborn(q.class) && !wellborn(p.class))) add('recognise', $t('Ask to be owned as their child'), $t('Their name, and perhaps their rank'), odds(r.v * 0.7 + p.rep * 0.3 + 10, 48));
  if (G.thralls.includes(i)) { add('manumit', $t('Set them free'), $t('Before witnesses, with a paper')); add('sellthrall', $t`Sell them (${coin(thrallPrice() * 0.7)})`, $t('To whoever comes to market')); }
}
const without = (l, i) => { const k = l.indexOf(i); if (k >= 0) l.splice(k, 1); };
const BONDS = {
  tryst: i => tryst(i),
  verses(i, n) { if (tryIt((attr(4) + attr(3)) / 2, 44)) { rel(i, 14); mood(6); if (chance(0.2)) attr(4, 1); return $t`${n} knows them by heart before the week is out.`; } rel(i, -3); return $t`${n} asks, very kindly, what the second verse is about.`; },
  elope(i, n, p, q) {
    if (!chance(elopeOdds(i))) { rel(i, -12); mood(-8); return $t`You wait at the crossroads until it is light. ${n} does not come.`; }
    for (const k of [p.mother, p.father, q.mother, q.father]) if (alive(k)) rel(k, -22); const keep = p.sett; X.wed(G.id, i); if (me().sett !== keep && P(i).sett === keep) travel(keep, true);
    rel(i, 25); mood(24); fame(-3); deed($t`ran away with ${fullName(i)} and married`); return $t`A sleepy priest marries you to ${fullName(i)}. Your families hear of it from the baker.` + marriedInto(i);
  },
  claim(i, n, p, q) {
    const man = q.father; without(G.secret, i); X.set_father(i, G.id); setf(q, F.BASTARD); q.surname = p.surname; rel(i, 10); fame(-8); strain(8); if (alive(man)) { rel(man, -80); P(man).rival = G.id; } if (alive(p.spouse)) rel(p.spouse, -35);
    deed($t`claimed ${n} as a natural child`); return $t`You say it aloud, in front of everybody. ${n} looks at you as if at a new country.`;
  },
  own(i, n, p, q) { q.surname = p.surname; if (q.class < 3 && p.class > 3) q.class = 3; rel(i, 30); if (alive(p.spouse)) rel(p.spouse, -12); attr(8, 1); deed($t`owned ${n} as a natural child`); return $t`${n} bears your name from today.`; },
  legit(i, n, p, q) {
    const can = chance(legitOdds()), c = legitCost(); if (money() < c) return $t`The clerks ask ${coin(c)} before they open the book.`; gain(-c); if (!can) { G.favour -= 2; return $t('The paper goes from desk to desk and comes back without a seal.'); }
    legitimise(i); if (alive(p.spouse) && q.mother !== p.spouse && q.father !== p.spouse) rel(p.spouse, -25); fame(3); deed($t`had ${n} made lawful`); return $t`The seal is still warm. ${n} is your lawful child now, and may inherit.`;
  },
  raise(i, n) {
    const c = scale() * 20; if (money() < c) return $t`The heralds ask ${coin(c)}.`; const can = chance(raiseOdds()); gain(-(can ? c : c * 0.3)); if (!can) { G.favour -= 2; return $t`The heralds find a miller among ${n}\u2019s forebears and close the book.`; }
    ennoble(i); rel(i, 20); fame(4); deed($t`had ${n} received among the nobility`); return $t`${n} is received among the nobility, with arms, a motto, and new shoes that pinch.`;
  },
  buykin(i, n, p, q) { if (money() < scale() * 12) return $t`The owner asks ${coin(scale() * 12)}.`; gain(-scale() * 12); q.class = 2; rel(i, 40); mood(12); deed($t`bought ${n} free`); return $t`${n} walks out through the front gate, not the back one.`; },
  recognise(i, n, p, q) {
    if (!tryIt(relOf(i).v * 0.7 + p.rep * 0.3 + 10, 48)) { rel(i, -10); mood(-10); return $t`${n} says that you must be mistaken, and does not look at you while saying it.`; }
    p.surname = q.surname; G.house = surname(p.surname); if (wellborn(q.class)) { setf(p, F.BASTARD, false); p.class = Math.max(p.class, 6); } rel(i, 15); mood(20); fame(6); deed($t`was owned as a child of ${fullName(i)}`); return $t`${n} says it before witnesses. You are of that house now.`;
  },
  manumit(i, n, p, q) { without(G.thralls, i); q.class = 2; rel(i, 45); attr(9, 2); fame(4); mood(8); deed($t`set ${n} free`); return $t`${n} reads the paper, or holds it as if reading, and then sits down on the step.`; },
  sellthrall(i, n) { without(G.thralls, i); const c = thrallPrice() * 0.7; gain(c); rel(i, -60); attr(9, -2); return $t`${n} is led away. You are given ${coin(c)}.`; },
};
/** Raise somebody and their children to the gentry. */
const ennoble = i => { P(i).class = 6; for (const c of kids(i)) if (alive(c) && P(c).class < 6) P(c).class = 6; };
const canConceive = w => bodyAge(w) > 16 && bodyAge(w) < 45 && !(w.cond & 32) && month() - w.lastb > 11;
function tryst(i) {
  const p = me(), q = P(i), n = nameOf(i), f = has(p, F.FEMALE), affair = p.spouse !== NONE || q.spouse !== NONE; rel(i, ri(8, 16)); mood(9); strain(-7); if (affair) G.crime += 0.3;
  if (f !== has(q, F.FEMALE) && p.folk === q.folk && !X.kin(i, G.id) && chance(0.14)) {
    if (f && !G.preg && canConceive(p)) { G.preg = { m: 1, fa: i }; say($t`You are with child, and ${n} is the father.`, 'good'); }
    else if (!f && !q.preg && canConceive(q)) { q.preg = 1; if (q.spouse !== NONE) G.hidden[i] = month(); say(q.spouse !== NONE ? $t`${n} is with child, and is nearly sure that it is yours.` : $t`${n} is with child, and it is yours.`, 'good'); }
  }
  if (affair && chance(0.11) && !G.pending) G.pending = foundOut(i);
  return pick([$t`${n} leaves by the window, with one shoe.`, $t`You and ${n} lie listening to the rain, and to the stairs.`, $t`The whole way home you smell of ${n}\u2019s hair.`, $t`Nobody has ever looked at you as ${n} does tonight.`]);
}
function foundOut(i) {
  const p = me(), q = P(i), n = nameOf(i), mine = p.spouse, theirs = q.spouse, angry = alive(theirs) ? theirs : mine;
  const knownTo = much => { if (alive(mine)) rel(mine, -45 * much); if (alive(theirs)) { rel(theirs, -70 * much); P(theirs).rival = G.id; } fame(-7 * much); };
  return ev($t('Somebody has told'), $t`${fullName(angry)} is standing in the doorway, and knows about you and ${n}.`,
    choice($t('Deny everything'), 'Charm', attr(4) * 0.7 + G.secrets * 3 + 10, 50, () => { knownTo(0.2); return $t('It is a good story. You almost believe it yourself.'); }, () => { knownTo(1.2); return $t('There is a glove on the table. It is yours.'); }),
    o($t('Tell the truth and end it'), () => { knownTo(0.6); if (alive(i)) P(i).lover = NONE; me().lover = NONE; rel(i, -30); mood(-10); return $t`You do not see ${n} again, except across the church.`; }),
    o($t('Say that you would do it again'), () => { knownTo(1.4); rel(i, 20); if (alive(angry) && P(angry).attr.get(10) > 55) { heal(-15); return G.dead ? '' : $t('The chair misses you. The table does not.'); } return $t('It is very quiet in the house after that. It stays quiet for a year.'); }));
}
/** Children of the player that another man takes for his own. */
function hiddenBirths() {
  for (const [k, since] of Object.entries(G.hidden)) {
    const w = +k; if (!alive(w) || month() - since > 11) { delete G.hidden[k]; continue; } const c = P(w).child; if (c === NONE || P(c).birth <= since || !alive(c)) continue;
    delete G.hidden[k]; if (myBlood(c)) continue; G.secret.push(c); setf(P(c), F.PINNED); relOf(c); say($t`${nameOf(w)} has borne a ${has(P(c), F.FEMALE) ? 'daughter' : 'son'}, ${nameOf(c)}. Only the two of you know whose child it is.`, 'good');
  }
}
/** What the player says of a child born out of wedlock. */
function naturalChild(c) {
  const p = me(), n = nameOf(c), other = has(p, F.FEMALE) ? P(c).father : P(c).mother, home = p.spouse;
  if (has(p, F.FEMALE)) return ev($t('Whose child is this?'), $t`${nameOf(home)} counts the months on one hand, and then on the other. ${n} has ${nameOf(other)}\u2019s ears.`,
    choice($t('Say that the child came early'), 'Charm', attr(4) * 0.7 + relOf(home).v * 0.3 + 12, 46, () => { const h = P(home), q = P(c); if (newer()) X.set_father(c, home); setf(q, F.BASTARD, false); q.class = Math.max(q.class, h.class === 5 ? 3 : h.class); q.surname = h.surname; G.secrets++; return $t`${nameOf(home)} takes ${n} to the window, looks for a long time, and smiles.`; }, () => { rel(home, -45); fame(-5); return $t('The midwife is asked, and the midwife cannot lie.'); }),
    o($t('Tell the truth'), () => { rel(home, -40); if (alive(other)) rel(other, 15); fame(-5); attr(8, 2); return $t('It is said, and cannot be put back. The child sleeps through it.'); }));
  return ev($t('A child of yours'), $t`${nameOf(other)} has come with ${n} in a shawl, and does not ask for anything. That is the worst of it.`,
    o($t('Own the child before witnesses'), () => BONDS.own(c, n, me(), P(c)), $t('They take your name, but may not inherit a title')),
    o($t('Send money, and say nothing'), () => { gain(-Math.min(money(), scale() * 3)); if (alive(other)) rel(other, 6); return $t('Every quarter day a boy carries a purse across the town. Everyone knows the boy.'); }),
    o($t('Say that it is not yours'), () => { if (alive(other)) rel(other, -55); rel(c, -40); attr(8, -3); fame(-3); return $t('She looks at you, and at the child, and at you. Then she goes.'); }));
}
/** What a marriage above or below one's rank brings, and children the two already had together. */
function marriedInto(i) {
  const p = me(), q = P(i), low = () => kids(G.id).some(c => alive(c) && !wellborn(P(c).class)); let said = '';
  for (const c of kids(G.id)) if (alive(c) && natural(c) && (P(c).mother === i || P(c).father === i)) { legitimise(c); said += $t` ${nameOf(c)} is born again in the eyes of the law, as your lawful child.`; }
  if (!wellborn(q.class) || wellborn(p.class) || p.class === 5) return said; p.class = 6; said += $t(' You are counted among the nobility from now on.'); if (low()) said += $t(' Your elder children are not, unless you have them received as well.'); return said;
}
const lovers = () => plain() && alive(me().lover);
evt('love-letter', () => lovers() ? 2.2 : 0, () => { const i = me().lover, n = nameOf(i); return ev($t('A letter under the door'), $t`It is from ${n}. It is four pages long, and two of them are about your hands.`, o($t('Answer the same night'), () => { rel(i, 12); mood(6); strain(-3); return $t('The candle is gone before you are done.'); }), o($t('Keep it in your shoe'), () => { rel(i, 4); mood(5); return $t('You walk differently for a month.'); }), o($t('Burn it'), () => { rel(i, -8); return $t('You know it by heart anyway. That is the trouble with letters.'); })); }, 20);
evt('love-rival', () => lovers() && me().spouse === NONE && P(me().lover).spouse === NONE ? 1.6 : 0, () => {
  const i = me().lover, n = nameOf(i), r = local((q, k) => k !== i && has(q, F.FEMALE) === isF() && q.spouse === NONE && bodyAge(q) > 16 && bodyAge(q) < 45); if (r === NONE) return null;
  return ev($t('Somebody else is asking'), $t`${fullName(r)} has been seen three times at ${n}\u2019s gate, each time with a better hat.`,
    choice($t('Dance the whole night, and dance better'), 'Charm', attr(4), 48, () => { rel(i, 18); mood(10); return $t('By midnight the hat has gone home.'); }, () => { rel(i, -10); return $t('You step on a foot. It is the wrong foot.'); }),
    choice($t('Take them behind the barn'), 'Strength', attr(0), 50, () => { rel(r, -40); rel(i, 4); return $t('The hat is never seen again.'); }, () => { heal(-10); rel(r, -20); return G.dead ? '' : $t('You explain the eye to your mother. She has heard better.'); }),
    o($t`Ask ${n} plainly`, () => { const v = relOf(i).v; rel(i, v > 45 ? 15 : -25); return v > 45 ? $t('There is a long laugh, and then there is no need for an answer.') : $t('There is a long silence, and that is the answer.'); }));
}, 30);

// ---- to belong to somebody, to stop belonging to them, and to own others
const thrallPrice = () => scale() * 18;
function findOwner() {
  const s = me().sett; let best = NONE, most = -1; for (let k = 0; k < 90; k++) { const i = X.neighbour(s); if (i === NONE || i === G.id || !alive(i)) continue; const q = P(i); if (q.class < 3 || bodyAge(q) <= 22 || has(q, F.JAILED)) continue; const v = q.class * 1000 + Math.min(900, q.wealth / 100) + rnd() * 1500; if (v > most) { most = v; best = i; } }
  return best !== NONE ? best : alive(S(s).lord) ? S(s).lord : alive(provOf(me()).lord) ? provOf(me()).lord : NONE;
}
/** Who owns the player, or NONE. Somebody of standing in the town, once chosen, stays. */
function owner() { if (me().class !== 0) return G.owner = NONE; if (alive(G.owner)) return G.owner; G.owner = findOwner(); if (G.owner !== NONE) relOf(G.owner); return G.owner; }
function newOwner(v = 0) { const old = G.owner; for (let k = 0; k < 6; k++) { G.owner = findOwner(); if (G.owner !== old) break; } if (G.owner !== NONE) rel(G.owner, v); }
/** Freedom, however it came. */
function unbind() { me().class = 2; G.owner = NONE; if (me().occ === 44) job(23); }
function enslave(how) { me().class = 0; job(44); G.flags.bornunfree = 1; G.owner = NONE; owner(); say(how, 'bad'); if (G.owner !== NONE) say($t`You are the property of ${fullName(G.owner)}.`, 'bad'); mood(-30); strain(20); fame(-10); deed($t('was made a thrall')); }
function bondageMonth(p) {
  G.thralls = G.thralls.filter(i => alive(i) && P(i).class === 0); if (p.class !== 0 || G.dead) return; const old = G.owner, now = owner(); if (now === NONE) return;
  if (old !== NONE && old !== now) say($t`${nameOf(old)} is dead. You are counted with the cattle and the chests, and pass to ${fullName(now)}.`, 'bad');
  const v = relOf(now).v; if (v < -25 && chance(0.12)) { heal(-7); mood(-4); if (!G.dead) say($t`${nameOf(now)} has you beaten over a trifle.`, 'bad'); } else if (v > 45 && chance(0.05)) { gain(scale() * 0.5); say($t`${nameOf(now)} lets you keep what you earned at the fair.`, 'good'); }
}
const askOdds = () => { const k = owner(); return k === NONE ? 0.05 : odds(relOf(k).v * 0.6 + P(k).attr.get(9) * 0.3 + me().rep * 0.15, 62); };
const risingOdds = () => { const s = me().sett; let bound = 0, all = 0; for (let k = 0; k < 60; k++) { const i = X.neighbour(s); if (i !== NONE) { all++; if (P(i).class < 2) bound++; } } return odds((attr(4) + attr(5)) / 2 + 24 * bound / Math.max(1, all) + S(s).unrest * 20, 66); };
const owned = p => ok(p) && p.class === 0 && alive(owner());
act('serveowner', 'Bondage', $t('Make yourself needed'), $t('Learn what your owner forgets, and have it ready.'), owned, () => { const k = owner(); if (tryIt((attr(11) + attr(4)) / 2, 42)) { rel(k, ri(6, 12)); return $t`${nameOf(k)} begins to say \u201cwe\u201d about the house, and means you as well.`; } rel(k, -3); return $t('The broth is cold, the boots are wet, and both are your fault.'); }, { odds: () => odds((attr(11) + attr(4)) / 2, 42) });
act('askfreedom', 'Bondage', $t('Ask for your freedom'), $t('Some owners give it, to those they have come to care for.'), p => owned(p) && month() - (G.seen.askfreedom ?? -99) > 10, () => { const k = owner(), can = chance(askOdds()); G.seen.askfreedom = month(); if (!can) { rel(k, -6); return $t`${nameOf(k)} laughs, not unkindly, and asks who would then see to the horses.`; } unbind(); rel(k, 15); mood(35); fame(4); deed($t('was given freedom')); return $t`${nameOf(k)} says it in front of the whole household. You are free, and do not know where to put your hands.`; }, { odds: () => askOdds() });
act('rising', 'Bondage', $t('Raise the unfree'), $t('Everyone who belongs to somebody, on one night. There will be no second try.'), p => ok(p) && p.class < 2 && attr(5) > 45, () => {
  const s = me().sett, lord = S(s).lord; if (chance(risingOdds())) { const l = query({ sett: s, cls: [0, 1], max: 500 }).ids.filter(i => i !== G.id); for (const i of l) { P(i).class = 2; if (G.rel[i]) rel(i, 30); } unbind(); if (alive(lord)) rel(lord, -90); S(s).unrest = 0.6; fame(25); mood(40); deed($t`led the rising at ${SNAME[s]}`); return $t`By morning ${(l.length + 1).toLocaleString('en')} people in ${SNAME[s]} belong to nobody. They stand in the road and look at it, both ways.`; }
  if (chance(0.35)) { die(19); return $t('Somebody has told. They are waiting for you with ropes.'); } setf(me(), F.JAILED); G.jail = 10; heal(-20); fame(6); return G.dead ? '' : $t('It is over before the moon is up. You are kept alive, so that others can look at you.');
}, { odds: () => risingOdds() });
act('buythrall', 'Livelihood', $t('Buy a thrall'), $t('Somebody who will work for you and has no choice. You will know their name.'), p => ok(p) && p.class >= 2 && inTown() && money() > thrallPrice() && G.thralls.length < 12, () => {
  const i = local((q, k) => q.class === 0 && bodyAge(q) > 12 && bodyAge(q) < 55 && !G.thralls.includes(k), 700); if (i === NONE) return $t('Nobody is being sold here this month.'); gain(-thrallPrice()); G.thralls.push(i); setf(P(i), F.PINNED); rel(i, -15); if (creedOf(me().faith).charity > 0.75) fame(-3); attr(9, -1);
  return $t`${fullName(i)}, ${ageOf(P(i))}, is yours. ${pro(i).S} carries a bundle and does not look up.`;
}, { cost: () => thrallPrice() });
function takenAway() { const l = io(X.adjacent(S(me().sett).prov) * 3).filter((_, k) => k % 3 === 0), to = l.length ? V(pick(l)).town : me().sett; travel(to, true); me().lover = NONE; enslave($t`You are walked for eleven days with a rope at your neck, and sold in the market of ${SNAME[to]}.`); return $t('Nobody comes after you.'); }
evt('b-slavers', () => plain() && age() < 45 && cls() > 0 && cls() <= 3 && !me().title && (provOf(me()).port || [7, 9].includes(provOf(me()).biome)) ? 0.22 : 0, () => ev($t('Slavers'), $t('There are riders between you and the village, or perhaps they are sailors. They have ropes, and they are counting.'),
  choice($t('Run for the trees'), 'Agility', attr(2) + 8, 44, () => { strain(8); return $t('You lie in a ditch until dark and hear them go by, twice.'); }, takenAway),
  choice($t('Stand and fight'), 'Arms and courage', (me().arms + attr(5)) / 2, 46, () => { heal(-10); fame(10); return G.dead ? '' : $t('You are more trouble than you would fetch. They say so, and leave.'); }, () => { heal(-14); return G.dead ? '' : takenAway(); }),
  o($t`Buy yourself off (${coin(scale() * 6)})`, () => { if (money() < scale() * 6) return takenAway(); gain(-scale() * 6); return $t('They bite the coins, and wish you a good evening.'); })), 200);
evt('b-song', () => cls() === 0 && age() > 10 ? 2.2 : 0, () => ev($t('In the sleeping loft'), $t('Forty people breathe in the dark. An old woman is telling where each of them comes from, so that somebody will know.'), o($t('Tell her your own'), () => { mood(8); strain(-6); return $t('She says it back to you twice, without a mistake.'); }), o($t('Learn all forty'), () => { learn('learn', 3); fame(5); return $t('It takes a winter. You are the one who knows, now.'); }), o($t('Ask who else has thought of leaving'), () => { G.secrets++; attr(5, 1); return $t('Nobody answers. Then a hand finds yours in the dark, and then another.'); })), 60);
evt('b-letter', () => cls() === 0 && age() > 14 && has(me(), F.LITERATE) && alive(owner()) ? 2 : 0, () => { const k = owner(); return ev($t('The account book'), $t`${nameOf(k)} has found out that you can read, and puts the book in front of you.`, o($t('Keep it honestly'), () => { rel(k, 16); learn('skill', 3); return $t('By the harvest the house cannot be run without you.'); }), o($t('Keep it nearly honestly'), () => { gain(scale() * 2.5); G.crime += 1; return $t('Every candle in the book burns a little faster than those in the house.'); }), o($t('Pretend you cannot'), () => { mood(2); return $t('You hold it upside down. It is the best acting of your life.'); })); }, 60);

// ---- the heads of the faiths, being chosen as one, and changing what a faith asks
const HEADS = [['High Hearthkeeper'], ['High Patriarch', 'High Matriarch'], ['Archdruid', 'Archdruidess'], ['Grand Hierophant'], ['Keeper of the Lantern'], ['Voice of the Sky'], ['Eldest'], ['Master of the Forge', 'Mistress of the Forge'], ['High Blood-speaker'], ['First Preacher'], ['First of the Few'], ['First Mender']];
const headName = (f, woman) => SPEECH.of(woman, () => $t(woman && HEADS[f][1] || HEADS[f][0]));
/** Each change by its number in the engine: what the player orders, what it does, and how the chronicle tells it. */
const REFORMS = [
  ['Let the clergy marry', 'Vows no longer forbid a family.', 'the clergy may marry'], ['Forbid the clergy to marry', 'Those who serve the altar belong to nobody else.', 'the clergy may no longer marry'], ['Admit women to the altar', 'Women may be priests, bishops and more.', 'women may serve at the altar'], ['Close the altar to women', 'Only men may be priests.', 'women may no longer serve at the altar'],
  ['Preach forbearance', 'Other faiths are neighbours, not enemies.', 'other faiths are to be left in peace'], ['Preach purity', 'Those outside the faith are to be shunned.', 'those of other faiths are to be shunned'], ['Open the treasury to the poor', 'A larger part of every gift goes to the hungry.', 'more of every gift goes to the poor'], ['End the witch trials', 'No one is to burn on a neighbour\u2019s word.', 'witch trials are forbidden'],
  ['Send out witchfinders', 'The gifted will live in fear.', 'witchfinders are sent out'], ['Bless the sword', 'War for the faith is holy.', 'war for the faith is holy'], ['Preach peace', 'No war is holy.', 'no war is holy'],
];
const followers = f => { let n = 0; for (let s = 0; s < X.len(1); s++) n += S(s).faithn.get(f); return n; };
const provsWhere = (t, f) => { for (let k = 0; k < X.len(2); k++) { const v = V(k); if (t(v)) f(v); } };
/** Whether the player may order changes in this faith: as its head, or as a ruler of that faith, who finds it harder. */
const mayReform = f => newer() && !!G && !G.dead && me().faith === f && (headOf(f) === G.id || me().title === 3) && !has(me(), F.JAILED);
const reformOdds = f => { const p = me(), h = headOf(f); return odds((attr(4) + attr(6)) * 0.22 + p.rep * 0.35 + (h === G.id ? 32 : alive(h) ? relOf(h).v * 0.3 + 6 : 12) + (p.title === 3 ? R(p.tid).legit * 12 : 0), 48); };
const reformWait = () => Math.max(0, (G.seen.reform ?? -99) + 12 - month());
function doReform(f, k) {
  if (!mayReform(f) || !X.reform_open(f, k)) return $t('That is not possible now.'); if (reformWait() > 0) return $t('The last change has not yet been read out in every village.'); if (G.acts < 1) return $t('You have no time left this month.'); G.acts--; const can = chance(reformOdds(f)); G.seen.reform = month();
  if (!can) { fame(-6); strain(10); const h = headOf(f); if (alive(h) && h !== G.id) rel(h, -15); return $t('The council sits for nine days, eats a great deal, and decides to decide later.'); }
  X.reform(f, k, G.id); G.lastEv++; fame(7); attr(7, 1); deed($t`changed the faith: ${$t(REFORMS[k][2])}`);
  if ([0, 2, 7].includes(k) && chance(0.25)) { provsWhere(v => v.faith === f, v => { v.unrest = Math.min(1, v.unrest + 0.05); }); return $t('It is read from every pulpit. In some places the pulpit is then broken up for firewood.'); }
  return $t('It is read from every pulpit, and by the spring nobody remembers that it was ever otherwise.');
}
/** A ruler makes a church of his own. */
function doBreakAway() {
  const p = me(); if (!newer() || p.title !== 3 || iLead()) return $t('That is not possible now.'); if (G.acts < 1) return $t('You have no time left this month.'); G.acts--; const old = headOf(p.faith), f = X.break_away(p.tid, G.id); if (f === NONE) return $t('The world is already full of new teachings. Yours is taken for one of the others.');
  G.lastEv++; const r = R(me().tid); FAITH[f] = FAITH[f] || [$t('the New Way'), 'preacher']; SET.faiths = { ...(SET.faiths || {}), [f]: FAITH[f][0] }; if (alive(old)) rel(old, -80); r.legit = Math.max(0, r.legit - 0.15); r.stability = Math.max(0, r.stability - 0.15); deed($t('broke with the old faith and founded a church of the realm'));
  G.pending = ev($t('What shall it be called?'), $t('The bishops of the realm kneel in a row. Some of them are very slow about it.'), { t: $t('Give it a name'), ask: $t('Name your faith'), f: t => { if (t) SET.faiths[f] = t; nameFaiths(); return $t`They say it back to you, all together: ${FAITH[f][0]}.`; } }, o($t`Keep the name the people use: ${FAITH[f][0]}`, () => $t('It was already theirs.')));
  return $t('You are the head of the faith in your own land from today. The abbeys are being counted.');
}
const mayLeadFaith = p => newer() && p.title === 0 && !has(p, F.JAILED) && bodyAge(p) >= 25 && [27, 28, 29].includes(p.occ) && (!has(p, F.FEMALE) || creedOf(p.faith).women) && (rank() >= 3 || p.occ === 29);
const backers = () => G.flags.backers || 0;
const chosenOdds = () => { const f = me().faith, k = X.favourite(f), mine = X.weight(G.id) + G.favour * 0.5 + backers() * 9 + rank() * 6; return lim(1 / (1 + Math.exp(((k === NONE ? 0 : X.weight(k)) - mine) / 14)), 0.03, 0.95); };
function seatEmpty() {
  const p = me(); if (!mayLeadFaith(p) || headOf(p.faith) !== NONE || month() - (G.seen.seat ?? -99) < 6) return null; G.seen.seat = month(); const f = p.faith, k = X.favourite(f), v = chosenOdds(), lost = () => { if (k !== NONE) X.raise(f, k); return k === NONE ? $t('Nobody is chosen.') : $t`The smoke is for ${fullName(k)}.`; };
  return ev($t('The seat is empty'), $t`The ${headName(f, false)} is dead. The great of ${FAITH[f][0]} are locked in until they agree. ${k === NONE ? '' : $t`Most of them speak of ${fullName(k)}.`}`,
    o($t('Let your name be spoken'), () => { if (!chance(v)) { mood(-10); return lost(); } becomeHead(f); return $t('They kneel, one after another. The floor is cold, and you find that you are thinking about the floor.'); }, $t('Rank, learning, renown and backers'), v),
    o($t('Lend your voices to the strongest'), () => { if (k !== NONE) rel(k, 40); G.favour += 8; gain(scale() * 10); return lost(); }), o($t('Stay out of it'), () => { attr(8, 1); return lost(); }));
}
function becomeHead(f) { X.raise(f, G.id); if (me().title === 3) X.set_player(G.id); G.lastEv = X.len(17); G.occ = me().occ; fame(30); mood(20); G.flags.backers = 0; say($t`You are the ${headName(f, isF())}, the head of ${FAITH[f][0]}.`, 'big'); deed($t`was chosen to lead ${FAITH[f][0]}`); }
act('backers', 'Faith', $t('Gather backers'), $t('The seat of the head of the faith will be empty one day. Suppers, letters, promises.'), p => ok(p) && mayLeadFaith(p) && !iLead() && backers() < 8, () => { gain(-Math.min(money(), scale() * 5)); if (tryIt((attr(4) + attr(7)) / 2 + me().rep * 0.1, 48)) { G.flags.backers = backers() + 1; return $t`One more who will remember your name when the doors are locked. You have ${G.flags.backers}.`; } strain(5); return $t('He eats your swan and says that he will pray about it.'); }, { cost: () => scale() * 5, odds: p => odds((attr(4) + attr(7)) / 2 + p.rep * 0.1, 48) });
const deposeOdds = () => { const h = headOf(me().faith); return h === NONE ? 0 : lim(1 / (1 + Math.exp((X.weight(h) + 22 - X.weight(G.id) - backers() * 9) / 14)), 0.03, 0.9); };
act('depose', 'Faith', $t('Call a council against the head of the faith'), $t('If the great of the faith follow you, the seat is yours. If not, you will not be forgiven.'), p => ok(p) && mayLeadFaith(p) && alive(headOf(p.faith)) && !iLead() && backers() >= 3, () => {
  const f = me().faith, old = headOf(f); if (chance(deposeOdds())) { if (P(old).title === 0) P(old).occ = 28; X.unseat(f); becomeHead(f); rel(old, -90); return $t`${nameOf(old)} reads the paper twice, takes off the ring, and asks whether there will be a pension.`; }
  G.flags.backers = 0; rel(old, -80); fame(-15); rank(); G.career.r = Math.max(0, G.career.r - 2); G.career.p = 0; if (G.career.r < 3) { me().occ = 27; G.occ = 27; } return $t('They followed you as far as the door. You are sent to a parish with more sheep than people.');
}, { odds: () => deposeOdds() });
act('synod', 'Faith', $t('Send out a letter to all the faithful'), $t('To be read aloud in every village, in your name.'), p => ok(p) && iLead(), () => { if (tryIt((attr(3) + attr(6)) / 2, 44)) { fame(6); provsWhere(v => v.faith === me().faith, v => { v.unrest = Math.max(0, v.unrest - 0.03); }); return $t('In a hundred cold churches people nudge each other at the third sentence.'); } fame(-2); return $t('It is eleven pages long. Most villages stop at the second.'); }, { odds: () => odds((attr(3) + attr(6)) / 2, 44) });
/** The faiths as the page shows them. */
const faithView = f => {
  const c = creedOf(f), h = headOf(f), all = X.len(11), mine = !!G && !G.dead && me().faith === f, l = []; for (let k = 0; k < X.len(3); k++) if (R(k).alive && R(k).faith === f) l.push({ id: k, n: realmName(k), pop: R(k).pop }); const n = followers(f);
  return { id: f, n: FAITH[f][0], count: n, share: n / Math.max(1, all) * 100, head: brief(h), title: h === NONE ? '' : headName(f, has(P(h), F.FEMALE)), known: newer(), ...c, realms: l.sort((a, b) => b.pop - a.pop).slice(0, 16), mine, may: mayReform(f), lead: h !== NONE && !!G && h === G.id, ruler: mine && me().title === 3, wait: mine ? reformWait() : 0, odds: mine && mayReform(f) ? reformOdds(f) : 0, reforms: mine && mayReform(f) ? REFORMS.map((r, k) => ({ k, n: $t(r[0]), why: $t(r[1]) })).filter(r => X.reform_open(f, r.k)) : [] };
};
