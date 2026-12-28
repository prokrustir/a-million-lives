// Happenings that belong to one person, growing out of a fear, a hope or a keepsake of theirs, and general ones that can come to anyone they fit; web/scenes.txt holds them and explains its own form.
const ABILITY = ['strong', 'tough', 'quick', 'clever', 'charm', 'brave', 'pious', '', 'honest', 'kind', 'temper', 'hard'], ABILITY_NAME = ['Strength', 'Hardiness', 'Agility', 'Wits', 'Charm', 'Courage', 'Piety', '', 'Honesty', 'Kindness', 'Temper', 'Diligence'];
const OWN = [];
{
  let fits = [], key = ''; const effects = t => { const k = t.indexOf('deed '), l = (k < 0 ? t : t.slice(0, k)).split(',').map(x => x.trim()).filter(Boolean); return k < 0 ? l : [...l, t.slice(k)]; }; // a deed comes last and may have commas in it
  for (const raw of SCENES.split('\n')) {
    const line = raw.trim(); if (!line || line[0] === '#') continue;
    if (line[0] === '@') { const bar = line.indexOf('|'); fits = bar < 0 ? [] : line.slice(1, bar).split(' ').filter(Boolean); key = line.slice(Math.max(bar, 0) + 1).trim(); continue; }
    const f = line.split('|').map(x => x.trim()); if (line[0] !== '-') { OWN.push({ fits, key, title: f[0], text: f[1], answers: [], friend: line.includes('{F}') }); continue; }
    const scene = OWN[OWN.length - 1]; if (/\{F\}|friend /.test(line)) scene.friend = true; let words = f[0].slice(1).trim(), test = -1, hard = 0;
    if (f.length > 3) { const q = words.lastIndexOf('?'), w = words.slice(q + 1).trim().split(' '); test = ABILITY.indexOf(w[0]); hard = +w[1]; words = words.slice(0, q).trim(); }
    scene.answers.push({ words, test, hard, good: effects(f[1]), goodEnd: f[2], bad: f.length > 3 ? effects(f[3]) : [], badEnd: f[4] || '' });
  }
}
function affect(e, friend) {
  const what = e.slice(0, e.indexOf(' ')); if (what === 'deed') return deed(e.slice(5)); const v = +e.slice(what.length), k = ABILITY.indexOf(what);
  if (k >= 0) attr(k, v); else if (what === 'coin') gain(v * scale()); else if (what === 'friend') rel(friend, v); else if (/^(learn|arms|skill)$/.test(what)) learn(what, v); else ({ mood, health: heal, strain, fame })[what](v);
}
evt('own', () => age() < 5 ? 0 : 2.4, () => {
  const marks = marksOf(G.id), who = selfOf(me()), lines = ['fear', 'hope', 'keepsake'].map(l => detail(l, who, marks, G.id, true)).filter(Boolean);
  return playScene(pick(OWN.filter(s => lines.some(l => l.includes(s.key)) && fitsScene(s, marks))));
}, 20);
const fitsScene = (s, marks) => s.fits.every(w => w[0] === '-' ? !marks.has(w.slice(1)) : marks.has(w)) && !(month() - G.seen['own ' + s.key] < 240);
function playScene(scene) {
  if (!scene) return null;
  const young = age() < 14, kin = new Set([me().spouse, me().mother, me().father, ...sibs(G.id), ...kids(G.id)]); let friend = NONE;
  if (scene.friend && (friend = local((q, i) => !kin.has(i) && (young ? bodyAge(q) > 5 && bodyAge(q) < 15 : grown(q)))) === NONE) return null;
  const fill = t => $t(t).replaceAll('{F}', friend === NONE ? '' : fullName(friend)).replaceAll('{T}', SNAME[me().sett]), end = (es, t) => { for (const e of es) affect(e, friend); return fill(t); };
  G.seen['own ' + scene.key] = month();
  return ev(fill(scene.title), fill(scene.text), ...scene.answers.map(a => {
    const cost = a.good.filter(e => e.startsWith('coin -')).reduce((n, e) => n - e.slice(5) * scale(), 0); if (cost > money()) return null; const words = fill(a.words) + (cost ? ` (${coin(cost)})` : '');
    return a.test < 0 ? o(words, () => end(a.good, a.goodEnd)) : choice(words, ABILITY_NAME[a.test], attr(a.test), a.hard, () => end(a.good, a.goodEnd), () => { end(a.bad, ''); return G.dead ? '' : fill(a.badEnd); });
  }).filter(Boolean));
}
/** General happenings are the scenes whose key begins with a star. What the season, the realm and one's place add to the marks of a person is only of use here. */
evt('any', () => age() < 5 ? 0 : 5, () => {
  const p = me(), marks = marksOf(G.id), add = (w, on) => { if (on) marks.add(w); }; marks.add(['winter', 'winter', 'spring', 'spring', 'spring', 'summer', 'summer', 'summer', 'autumn', 'autumn', 'autumn', 'winter'][month() % 12]);
  add('war', atWar()); add('army', p.army); add('lord', p.title > 0 && p.title < 3); add('crown', p.title === 3);
  return playScene(pick(OWN.filter(s => s.key[0] === '*' && fitsScene(s, marks) && (!p.army || s.fits.includes('army')) && (age() >= 14 || s.fits.includes('child') || age() >= 12 && s.fits.includes('youth')))));
}, 4);
