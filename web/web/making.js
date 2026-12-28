// A person of the player's own making, given a place, a family and a past.
const DRAFT = { ordinary: 50, least: 10, most: 95, spare: 90 };
/** The callings open to each rank of society. */
const CALLINGS = [[44, 22], [1, 2, 4, 3, 5, 10, 13, 22, 23], [1, 2, 6, 3, 4, 5, 7, 9, 10, 13, 23, 24, 21, 33, 35, 36, 37, 55, 38], [11, 10, 8, 9, 17, 14, 13, 12, 16, 18, 19, 20, 21, 24, 26, 22, 31, 30, 32, 53, 33, 34, 36, 45, 46, 37, 48], [18, 47, 30, 32, 45, 51], [27, 28, 29], [25, 42, 39, 30, 24, 48], [42, 25, 30]];
const skinOf = culture => { const l = query({ culture: [culture], sort: 0, max: 1 }).ids; return l.length ? P(l[0]).looks >> 6 & 7 : 2; };
/** A person drawn by chance, still to be changed. */
function drawDraft() {
  const here = [...new Set(Array.from({ length: X.len(1) }, (_, s) => S(s)).filter(s => s.pop > 0).map(s => s.culture))], d = { given: '', family: '', female: chance(0.5), parents: true, age: ri(16, 32), culture: pick(here), cls: pick([1, 2, 2, 3, 3, 3, 4, 5, 6, 6, 7]), faith: -1, title: 0, realm: -1, kind: -1, traits: [ri(0, TRAIT.length - 1)], attr: Array(12).fill(DRAFT.ordinary), look: Array.from({ length: 5 }, () => ri(0, 7)), style: ri(1, 10) | ri(1, 9) << 4 };
  d.occ = pick(CALLINGS[d.cls]); d.look[2] = skinOf(d.culture); const left = () => DRAFT.spare + 12 * DRAFT.ordinary - d.attr.reduce((a, b) => a + b);
  for (let k = 0; k < 12; k++) { const a = ri(0, 11), b = ri(0, 11), n = ri(1, 3) * 5; d.attr[a] = Math.min(80, d.attr[a] + n); d.attr[b] = Math.max(25, d.attr[b] - n); } while (left() >= 5) d.attr[ri(0, 11)] += 5; return d;
}
/** Bring the drafted person into the world, and return their number. */
function makePerson(d) {
  const at = X.io(); fresh(); const b = new Int32Array(MEM.buffer, at, 40); b.fill(0); b.set([d.culture, d.cls, d.female ? 1 : 0, d.age, d.occ, d.faith, d.age < 14 ? 0 : d.title, d.realm, d.kind, d.parents ? 1 : 0, d.look.reduce((a, v, k) => a | v << k * 3, 0), d.traits.reduce((a, t) => a | 1 << t, 0), ...d.attr]);
  const i = X.make(); fresh(); const own = d.family.trim().slice(0, 24); if (own) { SET.clans = SET.clans || {}; let k = 52900; while (SET.clans[k]) k++; if (k < 53000) { SET.clans[k] = own; CLANS[k] = own; SURL = null; P(i).surname = k; } } if (d.style) SET.styles = { ...(SET.styles || {}), [i]: d.style }; return i;
}
