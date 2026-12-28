// What there is to tell about a person: the small true things about them (web/details.txt), and the story of their years.
const hash32 = x => { x = Math.imul(x ^ x >>> 16, 0x45d9f3b); x = Math.imul(x ^ x >>> 16, 0x45d9f3b); return (x ^ x >>> 16) >>> 0; };
const seedOf = s => { let h = 2166136261; for (const c of s) h = Math.imul(h ^ c.charCodeAt(0), 16777619); return h >>> 0; };
const DETAIL = {};
{
  let l; for (const raw of DETAILS.split('\n')) {
    const t = raw.trim(); if (!t || t[0] === '#') continue; if (t[0] === '[') { DETAIL[t.slice(1, -1)] = l = []; continue; }
    const bar = t.indexOf('|'), who = t.slice(0, bar), k = who.search(/[+=]/), plain = (k < 0 ? who : who.slice(0, k)).split(' ').filter(Boolean); if (k >= 0) plain.push(who.slice(k).trim()); // a trade or trait may have a space in it and comes last
    l.push({ fits: plain, text: t.slice(bar + 1), seed: seedOf(t) });
  }
}
/** The words that fit a person now. */
function marksOf(i) {
  const p = P(i), s = S(p.sett), b = bodyAge(p), w = new Set(), add = (n, on) => { if (on) w.add(n); }, wage = Math.max(20, V(s.prov).wage); let worth = p.wealth + p.land;
  if (b < 14) for (const j of [p.father, p.mother]) if (alive(j)) { worth = P(j).wealth + P(j).land; break; }
  w.add(has(p, F.FEMALE) ? 'f' : 'm'); w.add(b < 12 ? 'child' : b < 22 ? 'youth' : b < 58 ? 'grown' : 'old'); if (b >= 14) { w.add(p.spouse !== NONE ? 'married' : has(p, F.WIDOWED) ? 'widowed' : 'single'); w.add(kids(i).some(alive) ? 'parent' : 'childless'); add('little', kids(i).some(c => alive(c) && bodyAge(P(c)) < 11 && P(c).sett === p.sett)); }
  add('fathered', alive(p.father) && P(p.father).sett === p.sett);
  const c = CLASS[p.class].toLowerCase(), low = c === 'thrall' || c === 'serf'; w.add(c === 'nobility' || c === 'gentry' || c === 'patrician' || worth > wage * 60 ? 'rich' : worth < wage * 5 || low && worth < wage * 12 ? 'poor' : 'middling');
  w.add(s.kind === 3 ? 'city' : s.kind === 2 ? 'town' : 'village'); const land = BIOME[U8[X.ptr(7) + s.cell]] || '';
  add('coast', s.spec === 1 || s.spec === 5 || s.bld & 32); add('hills', /hill|mountain/.test(land)); add('woods', /forest|wood/.test(land) || s.spec === 3); add('dry', /dry|desert/.test(land)); add('cold', /ice|northern/.test(land)); add('marsh', land === 'marsh');
  add('bound', low); add('free', c === 'freeholder'); add('burgher', c === 'townsfolk' || c === 'patrician'); add('clergy', c === 'clergy'); add('noble', c === 'gentry' || c === 'nobility'); w.add(FOLK[p.folk].toLowerCase()); add('reads', has(p, F.LITERATE)); add('gift', has(p, F.GIFTED)); add('jailed', has(p, F.JAILED));
  add('sick', p.ill); add('lame', p.cond & 4); add('blind', p.cond & 2); add('scarred', p.cond & 128); for (const t of traitsOf(p)) w.add('+' + t); w.add('=' + OCC[p.occ]); return w;
}
const selfOf = p => hash32(Math.imul(p.birth, 7919) + Math.imul(p.name, 104729) + p.looks * 31 + p.home | 0), WHO = i => has(P(i), F.FEMALE) ? { s: 'she', o: 'her', p: 'her', S: $t('She') } : { s: 'he', o: 'him', p: 'his', S: $t('He') };
/** Everyone draws a number for every line that fits and the lowest wins, so a line changes only when a life does. Lines that ask for more are likelier. */
function detail(list, who, marks, i, plain) {
  let best = null, low = Infinity; for (const d of DETAIL[list] || []) {
    let weight = 1, fits = true; for (const w of d.fits) { const not = w[0] === '-'; if (marks.has(not ? w.slice(1) : w) === not) { fits = false; break; } weight += w[0] === '=' ? 14 : w[0] === '+' ? 5 : w === 'jailed' ? 6 : w === 'child' ? 3.5 : /^(dwarf|elf|orc|halfling|clergy|noble)$/.test(w) ? 4 : 1.2; }
    if (!fits) continue; const score = -Math.log((hash32(who ^ d.seed) + 1) / 4294967298) / weight; if (score < low) { low = score; best = d; }
  }
  if (plain) return best ? best.text : ''; const q = WHO(i); return best ? about(i, () => $t(best.text)).replace(/\{(\w)\}/g, (_, k) => k === 'N' ? nameOf(i) : k === 'P' ? cap(q.p) : q[k]) : '';
}
function portraitOf(i) { const p = P(i); if (!has(p, F.ALIVE) || bodyAge(p) < 3) return []; const m = marksOf(i), who = selfOf(p); return [['home', 'day', 'table'], ['mark', 'habit', 'others'], ['keepsake', 'belief'], ['fear', 'hope']].map(l => l.map(k => detail(k, who, m, i)).filter(Boolean).join(' ')).filter(Boolean); }
const diesOf = c => SPEECH.on ? diedOf(c) : diedOf(c).replace(/^\w+/, w => ({ died: 'dies', fell: 'falls', was: 'is', drowned: 'drowns' }[w] || w));
const NTH = ['', 'first', 'second', 'third', 'fourth', 'fifth', 'sixth', 'seventh', 'eighth', 'ninth', 'tenth'], MANY = ['thralls', 'serfs', $t('free farmers'), 'townsfolk', $t('great families of the town'), 'clergy', 'gentry', 'nobility'];
/** What a person has lived through, in order: birth, children, and whatever stayed in their memory. */
const storyOf = i => about(i, () => lived(i));
function lived(i) {
  const p = P(i), n = nameOf(i), q = WHO(i), who = selfOf(p), Q = cap(q.p), l = [], f = has(p, F.FEMALE), a = o => { const t = OCC[o]; return (/^[aeiou]/.test(t) ? 'an ' : 'a ') + t; }, say = (...w) => w[hash32(who + l.length * 7) % w.length], add = (m, t) => { if (t) l.push({ m, o: l.length, t }); };
  const kin = p.mother === NONE ? 1 : sibs(i).filter(s => P(s).mother === p.mother && P(s).birth < p.birth).length + 1, from = [p.father, p.mother].filter(j => j !== NONE && j < X.len(0)).map(j => nameOf(j) + (/^(child|homemaker|retired)$/.test(OCC[P(j).occ]) ? '' : SPEECH.on ? $t`, ${a(P(j).occ)}` : `, ${a(P(j).occ)},`)).join(SPEECH.on ? ' i ' : ' and ').replace(/,$/, '');
  add(p.birth, $t`${n} is born in ${SNAME[p.home]}${from ? $t`, the ${NTH[kin] || kin + 'th'} child of ${from}` : ''}.`);
  for (const c of kids(i)) if (P(c).birth > p.birth) { const g = has(P(c), F.FEMALE); add(P(c).birth, say($t`${Q} ${g ? 'daughter' : 'son'} ${nameOf(c)} is born.`, $t`${nameOf(c)} is born, a ${g ? 'girl' : 'boy'}.`)); }
  const mem = p.mem ? p.mem.all().filter(Boolean) : [], lastWed = mem.filter(m => m >>> 27 === 3).pop(); // worlds saved by older versions have no memories
  for (const m of mem) {
    const d = m & 16383, at = m >>> 14 & 8191, town = SNAME[d] || $t('another place'), young = Math.max(0, Math.floor((at - p.birth) / 12)), c = d & 63, mate = f ? 'husband' : 'wife', o = OCC[d];
    const text = { 1: () => say($t`${q.S} moves to ${town}.`, $t`${q.S} leaves for ${town} with what ${q.s} can carry.`, $t`${q.S} settles in ${town}.`),
      2: () => o === 'retired' ? $t`${q.S} puts down ${q.p} tools and lets others do the work.` : o === 'adventurer' ? $t`${q.S} takes the road in search of something larger.` : o === 'beggar' ? $t`There is no work, and ${q.s} begins to beg.` : o === 'outlaw' ? $t`${q.S} takes to the woods with a price on ${q.p} head.` : o === 'thief' ? $t`${q.S} finds that stealing pays better than asking.` : say($t`${q.S} becomes ${a(d)}.`, $t`${q.S} takes up work as ${a(d)}.`),
      3: () => m === lastWed && p.spouse !== NONE ? say($t`${q.S} marries ${fullName(p.spouse)}, who is ${d}.`, $t`${q.S} weds ${fullName(p.spouse)}, aged ${d}.`) : $t`${q.S} marries. The other half of the pair is ${d}.`,
      4: () => say($t`${q.S} is widowed: ${q.p} ${mate} ${diesOf(d)}.`, $t`${Q} ${mate} ${diesOf(d)}, and the house is quiet.`), 5: () => { const age = d >> 6 & 127; return $t`${q.S} loses a ${d >> 13 & 1 ? 'daughter' : 'son'}${age ? $t` of ${age}` : $t(' in the cradle')}, who ${diesOf(c)}.`; },
      6: () => ILL[d] === 'smallpox' ? $t`${q.S} catches smallpox, and lives.` : say($t`${q.S} comes through ${ILL[d]} alive.`, $t`${cap(ILL[d])} takes ${q.o}, and lets ${q.o} go again.`), 7: () => d === 1 ? $t`${q.S} falls in love with someone ${q.s} is not married to.` : say($t`${q.S} falls in love.`, $t`${q.S} is in love, and everybody can see it.`),
      8: () => d === 1 ? $t`${q.S} is left, and does not eat for a week.` : $t`${q.S} breaks off a love affair, and is not proud of how.`, 9: () => say($t`${q.S} finds a true friend in ${town}.`, $t`In ${town} ${q.s} makes the friend of ${q.p} life.`), 10: () => say($t`${q.S} makes an enemy in ${town}.`, $t`A quarrel in ${town} never quite heals.`),
      11: () => d >> 4 <= 1 ? $t`${q.S} is unfree no longer.` : (d & 15) >= 6 ? $t`${q.S} is raised to the ${MANY[d & 15]}.` : $t`${q.S} comes up in the world, and is counted among the ${MANY[d & 15]}.`, 12: () => (d & 15) <= 1 ? $t`Ruined, ${q.s} gives up ${q.p} freedom for bread.` : $t`${q.S} comes down in the world, to the ${MANY[d & 15]}.`,
      13: () => { const r = d < X.len(3) ? $t`the ${realmName(d)}` : $t('a realm long gone'); return say($t`${q.S} fights for ${r}, and comes home.`, $t`${q.S} stands in the line for ${r}, and lives.`); }, 14: () => $t`Soldiers sack ${town}. ${q.S} hides until they have gone.`, 15: () => say($t('There is no bread this year.'), $t`${q.S} goes hungry, with everyone around ${q.o}.`),
      16: () => SPEECH.on ? `${f ? 'Jej' : 'Jego'} ${d >> 6 & 1 ? 'matka' : 'ojciec'} ${SPEECH.of(d >> 6 & 1, () => $t(diedOf(c)))}.${young < 14 ? $t` ${q.S} is ${young}.` : ''}` : `${Q} ${d >> 6 & 1 ? 'mother' : 'father'} ${diesOf(c)}.${young < 14 ? $t` ${q.S} is ${young}.` : ''}`, 17: () => d === 3 ? $t`${q.S} is crowned.` : d === 2 ? $t`${q.S} becomes the holder of a county.` : $t`${q.S} is given a village to hold.`,
      18: () => d & 1 ? $t`${q.S} is maimed for life.` : d & 2 ? $t`${q.S} loses ${q.p} sight.` : d & 4 ? $t`${Q} leg is broken and heals badly. ${q.S} limps from now on.` : d & 64 ? $t`Something in ${q.p} mind gives way.` : d & 8 ? $t`White patches appear on ${q.p} skin.` : $t`${q.S} begins to cough blood.`, 19: () => say($t`${q.S} learns to read.`, $t`Letters begin to make words. ${q.S} reads everything there is.`),
      20: () => d === 5 ? $t`${q.S} puts an end to a band of robbers.` : d === 4 ? $t`${q.S} kills the wolves that nobody else would go near.` : $t`${q.S} kills a ${d === 3 ? $t('ghoul pack') : BEAST[d]}, and there are witnesses.`, 21: () => d === 1 ? $t`${q.S} kills a rival in a duel.` : $t`${q.S} kills someone, and it does not come out.`, 22: () => $t`${q.S} is an orphan now, at ${young}, and is taken in by whoever will.`,
      23: () => $t`${q.S} is caught stealing, and ${d === 1 ? $t('loses a hand for it') : $t('is flogged')}.`, 24: () => $t`${q.S} turns to ${FAITH[d][0]}.`, 25: () => say($t('A child is born dead.'), $t`${q.S} loses a child before it is born.`), 26: () => $t`${q.S} is robbed of ${coin(d * 10)}.`, 27: () => d >> 6 & 1 ? $t`The one ${q.s} loves ${diesOf(c)}.` : say($t`A close friend ${diesOf(c)}.`, $t`${q.S} buries a friend, who ${diesOf(c)}.`) }[m >>> 27];
    add(at, text && text());
  }
  if (!has(p, F.ALIVE)) l.push({ m: p.death, o: 999, t: $t`${n} ${diedOf(p.cause)}, ${ageOf(p) < 1 ? $t('before a first birthday') : $t`at ${ageOf(p)}`}.` }); return l.sort((x, y) => x.m - y.m || x.o - y.o).map(x => ({ m: x.m, d: dateOf(x.m), t: x.t }));
}
/** What a long talk brings out: one of the small true things about a person, or something they have lived through. */
function learned(i) {
  if (bodyAge(P(i)) < 5) return ''; const past = storyOf(i).slice(1); if (past.length && chance(0.35)) { const m = pick(past); return $t` ${nameOf(i)} speaks of ${m.d}. ${m.t}`; }
  const t = detail(pick(['table', 'keepsake', 'belief', 'fear', 'hope', 'habit']), selfOf(P(i)), marksOf(i), i); return t ? $t` You learn something new. ${t}` : '';
}
/** The news in an answer to a letter, if there has been any lately. */
function answered(i) { const l = storyOf(i).slice(1).filter(m => month() - m.m < 36); return l.length ? $t` The answer has news from ${l[l.length - 1].d}. ${l[l.length - 1].t}` : $t(' The answer is short, and says that all is as it was.'); }
