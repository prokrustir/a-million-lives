// The language of the game. Everything is written in English in the code, inside $t(...); polish.txt says the same in Polish.
// $t('text') looks up a text, and $t`text with ${gaps}` a sentence, as "text with {0}". The Polish may ask of a gap:
//   {0} as it is   {0:g} another case: g(enitive), a(ccusative), i(nstrumental); C and c for a capital or small letter; F and M to speak of a woman or a man
//   {0?m|f|n} by the gender of whoever stands in gap 0   {?m|f} by the gender of whoever is spoken of, usually the player   {0#1|2|5} by number
// A text may carry a hint after a bar, 'Large|size', where one English word needs two in Polish.
const SPEECH = (() => {
  let on = false; const said = new Map(), low = new Map(), nouns = new Map(), men = new Set(), women = new Set();
  const S = { on: false, ready: false, woman: null, player: () => false, named: () => ' ', missed: globalThis.missedText || null };
  const key = s => s.replace(/’/g, "'"), cap = s => s && s[0].toUpperCase() + s.slice(1), small = s => s && s[0].toLowerCase() + s.slice(1), upper = c => c !== c.toLowerCase();
  S.learn = words => { on = S.on = !!words; for (const m of [said, low, nouns]) m.clear(); for (const line of words.split('\n')) {
    const f = line.split('\t'); if (f.length < 2) continue; let k = f[0].replace(/\\n/g, '\n'); const to = f[1].replace(/\\n/g, '\n');
    if (k[0] === '=') { k = k.slice(1); nouns.set(k.toLowerCase(), { plain: to, of: f[2] || to, object: f[3] || to, gender: (f[4] || ' ')[0] }); if (!said.has(k)) said.set(k, to); } else said.set(k, to);
    if (!low.has(k.toLowerCase())) low.set(k.toLowerCase(), to);
  } };
  S.names = l => { for (const c of l) { c[0].forEach(n => men.add(n)); c[1].forEach(n => women.add(n)); } for (const n of [...men]) if (women.has(n)) (n.endsWith('a') ? men : women).delete(n); };
  const her = () => S.woman ?? S.player();
  const like = (p, s) => !upper(s[0]) ? p : p.startsWith('{?') ? p.replace(/^\{\?([^|}]*)\|([^}]*)\}/, (m, a, b) => `{?${cap(a)}|${cap(b)}}`) : cap(p);
  const bare = s => s.replace(/^(a|an|the) /, ''), number = /^-?\d{1,3}([,\u00a0]\d{3})*(\.\d+)?$|^-?\d+(\.\d+)?$/, money = /^(\S+) (korony|pensy)$/;
  const TITLES = ['Król', 'Królowa', 'Doża', 'Dożyna', 'Arcypatriarcha', 'Arcymatriarchini', 'Wielki', 'Wielka', 'Cesarz', 'Cesarzowa', 'Hrabia', 'Hrabina', 'Pan', 'Pani', 'Rycerz'];
  const gender = s => {
    if (!s) return ' '; const l = s.toLowerCase(); if (/^(she|her|herself|woman)$/.test(l)) return 'f'; if (/^(he|him|his|himself|man)$/.test(l)) return 'm';
    const n = nouns.get(bare(l)); if (n) return n.gender; const w = s.split(' ')[0]; if (TITLES.includes(w)) return w.endsWith('a') && !['Doża', 'Arcypatriarcha', 'Hrabia'].includes(w) || w === 'Pani' || w === 'Arcymatriarchini' ? 'f' : 'm';
    return women.has(w) ? 'f' : men.has(w) ? 'm' : S.named(s);
  };
  // "with Brokk Alefoot": z Brokkiem Alefootem
  const withThem = (s, f = gender(s) === 'f') => { let end = false; return s.split(' ').map(n => { if (end ||= ['z', 'von', 'de', 'di'].includes(n)) return n; const z = n[n.length - 1]; return n.length < 2 ? n : z === 'a' ? n.slice(0, -1) + 'ą' : f ? n : z === 'o' ? n.slice(0, -1) + ('kg'.includes(n[n.length - 2]) ? 'iem' : 'em') : 'kg'.includes(z) ? n + 'iem' : 'eiouyéëß'.includes(z) ? n : n + 'em'; }).join(' '); };
  const count = (n, w) => { n = n.replace(/[\u00a0,]/g, ''); if (n === '1') return w[0]; if (n.includes('.')) return w[1]; const v = Math.abs(parseInt(n) || 0); return v % 10 > 1 && v % 10 < 5 && !(v % 100 >= 12 && v % 100 <= 14) ? w[1] : w[2]; };
  const word = (s, how, f) => {
    if (s === '') return s; if (number.test(s)) return s.replace(/,/g, '\u00a0').replace('.', ','); if (/^\d+(st|nd|rd|th)$/.test(s)) return s.slice(0, -2) + '.'; if (s.includes('<')) return s;
    const k = key(s), l = k.toLowerCase(), b = bare(l), n = nouns.get(l) || nouns.get(b); let p;
    if (n) { p = how === 'g' ? n.of : how === 'a' ? n.object : said.get(k) ?? n.plain; if (!upper(s[0])) p = small(p); } else p = said.get(k) ?? low.get(l) ?? low.get(b);
    if (p == null) { const m = how === 'g' && money.exec(s); p = how === 'i' && gender(s) !== ' ' ? withThem(s) : m && !m[1].includes(',') ? m[1] + (m[2] === 'korony' ? ' koron' : ' pensów') : /^(the|The|a|an) ./.test(s) ? s.replace(/^\w+ /, '') : s; if (p === s && !upper(s[0]) && /[a-z]/i.test(s[0])) miss('gap: ' + s, s); }
    else { p = like(p, s); if (p.includes('{')) p = fill(p.replace(/\{\?/g, f ? '{0?' : '{1?'), ['she', 'he']); }
    return how === 'C' ? cap(p) : how === 'c' ? small(p) : p;
  };
  const fill = (p, gaps) => !p.includes('{') ? p : p.replace(/\{(\d*)(?:([:?#])([^{}]*))?\}/g, (m, n, kind, more = '', at) => {
    const k = n === '' ? -1 : +n; if (k >= gaps.length || k < 0 && !kind) return m;
    if (kind === '?') { const w = more.split('|'); let g = k < 0 ? ' ' : gender(gaps[k]); if (g === ' ') g = her() ? 'f' : 'm'; return g === 'n' && w.length > 2 ? w[2] : g === 'f' && w.length > 1 ? w[1] : w[0]; }
    if (kind === '#') return count(gaps[k], more.split('|')); const how = more[0] || ' '; let f = her();
    if (how === 'F' || how === 'M') f = how === 'F'; else for (let j = k - 1; j >= 0; j--) { const g = gender(gaps[j]); if (g === 'f' || g === 'm') { f = g === 'f'; break; } }
    const s = word(gaps[k], how, f); return at > 1 && p[at - 1] === ' ' && '.!?'.includes(p[at - 2]) && how !== 'c' && !s.startsWith('<') ? cap(s) : s;
  });
  const made = new Set(), miss = (k, s) => { if (S.missed && !made.has(s)) S.missed.add(k); return s; }, keep = s => { if (S.missed) made.add(s); return s; };
  const text = s => { if (s === '') return s; if (!on) { const b = s.indexOf('|'); return b < 0 || s.includes('<') ? s : s.slice(0, b); }
    const k = key(s); if (/<[a-z/]/.test(k)) return page(k, []); let p = said.get(k); if (p == null && (p = low.get(k.toLowerCase())) != null) p = like(p, s); if (p == null) return miss(s, s.split('|')[0]);
    return !S.ready && p.includes('{?') ? s : keep(fill(p, [])); }; // before the world is there nobody is spoken of, so such a word is left to be said later
  S.t = (s, ...v) => { if (!Array.isArray(s)) return text(String(s ?? '')); const gaps = v.map(x => String(x ?? '')); if (!on) return s.reduce((a, b, i) => a + gaps[i - 1] + b);
    const k = key(s.reduce((a, b, i) => a + `{${i - 1}}` + b)); if (/<[a-z/]/.test(k)) return page(k, gaps); const p = said.get(k) ?? miss(k + ' <' + gaps.join('|').slice(0, 200), k), t = fill(p, gaps), c = s[0] || gaps[0] || ''; return keep(c && upper(c[0]) ? cap(t) : t); };
  // a piece of a page: the tags stay, and what stands between them is said piece by piece
  const page = (k, gaps) => k.split(/(<[^>]*>)/).map(x => {
    if (x[0] === '<') return x.replace(/(aria-label|placeholder)="([^"{]+)"/g, (_, a, w) => `${a}="${text(w)}"`).replace(/\{(\d+)\}/g, (_, n) => gaps[n]);
    const m = /^(\s*)([^]*?)(\s*)$/.exec(x); if (!m[2]) return x; const mine = [], q = m[2].replace(/\s+/g, ' ').replace(/\{(\d+)\}/g, (_, n) => { mine.push(gaps[n]); return `{${mine.length - 1}}`; });
    if (!/[a-z]{2}/i.test(q.replace(/\{\d+\}/g, ''))) return m[1] + fill(q, mine) + m[3]; return m[1] + fill(said.get(key(q)) ?? miss('page: ' + q, q), mine) + m[3];
  }).join('');
  // speak of a woman or not while f runs
  S.of = (woman, f) => { const was = S.woman; S.woman = !!woman; try { return f(); } finally { S.woman = was; } };
  S.with = withThem; S.gender = gender; return S;
})();
const $t = SPEECH.t;
