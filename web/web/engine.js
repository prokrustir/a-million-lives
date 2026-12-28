// Thin wrapper around the WebAssembly world: records are read and written in place.
const NONE = 0xFFFFFFFF;
let X, MEM, DV, U8, LAY = {}, SET = { seed: 1 };
const fresh = () => { if (DV.buffer !== MEM.buffer) { DV = new DataView(MEM.buffer); U8 = new Uint8Array(MEM.buffer); } return DV; };
const SZ = { u8: 1, i8: 1, u16: 2, i16: 2, u32: 4, i32: 4, f32: 4, u64: 8 };
const GET = { u8: (o) => fresh().getUint8(o), i8: (o) => fresh().getInt8(o), u16: (o) => fresh().getUint16(o, true), i16: (o) => fresh().getInt16(o, true), u32: (o) => fresh().getUint32(o, true), f32: (o) => fresh().getFloat32(o, true), u64: (o) => fresh().getBigUint64(o, true) };
const clampTo = (t, v) => t === 'u8' ? Math.max(0, Math.min(255, Math.round(v))) : t === 'i8' ? Math.max(-100, Math.min(100, Math.round(v))) : t === 'u16' ? Math.max(0, Math.min(65535, Math.round(v))) : v;
const PUT = { u8: (o, v) => fresh().setUint8(o, clampTo('u8', v)), i8: (o, v) => fresh().setInt8(o, clampTo('i8', v)), u16: (o, v) => fresh().setUint16(o, clampTo('u16', v), true), i16: (o, v) => fresh().setInt16(o, v, true), u32: (o, v) => fresh().setUint32(o, v >>> 0, true), f32: (o, v) => fresh().setFloat32(o, v, true), u64: (o, v) => fresh().setBigUint64(o, v, true) };
function rec(kind, lay) {
  const C = class { constructor(i) { this.i = i; this.o = X.ptr(kind) + i * lay.size; } };
  for (const [k, d] of Object.entries(lay)) {
    if (k === 'size') continue; const [off, t] = d; const m = t.match(/^\[(\w+);(\d+)\]$/);
    if (m) { const e = m[1], n = +m[2], s = SZ[e]; Object.defineProperty(C.prototype, k, { get() { const b = this.o + off; return { get: j => GET[e](b + j * s), set: (j, v) => PUT[e](b + j * s, v), all: () => Array.from({ length: n }, (_, j) => GET[e](b + j * s)) }; } }); }
    else Object.defineProperty(C.prototype, k, { get() { return GET[t](this.o + off); }, set(v) { PUT[t](this.o + off, v); } });
  }
  return i => new C(i);
}
let P, S, V, R, WAR, EVT, YR;
const F = { ALIVE: 1, FEMALE: 2, GIFTED: 4, LITERATE: 8, BASTARD: 16, WIDOWED: 32, LEVY: 64, PINNED: 128, PLAYER: 256, VOW: 512, JAILED: 1024, WANTED: 2048, HERO: 4096, EXILE: 8192, ORPHAN: 16384, CULT: 32768 };
const AGEING = [1, 0.62, 0.42, 1.2, 0.88];
async function boot(bytes) {
  const m = await WebAssembly.instantiate(bytes, {}); X = { ...m.instance.exports }; for (const k of ['neighbour', 'birth', 'heir', 'remap', 'revolt', 'ptr', 'search', 'io', 'layout', 'head', 'favourite', 'make', 'break_away', 'found', 'cult_found', 'annals']) { const f = X[k]; if (f) X[k] = (...a) => f(...a) >>> 0; } MEM = X.memory; DV = new DataView(MEM.buffer); U8 = new Uint8Array(MEM.buffer);
  let o = X.layout(), s = ''; fresh(); while (U8[o]) s += String.fromCharCode(U8[o++]); LAY = JSON.parse(s); fresh();
  P = rec(0, LAY.Person); S = rec(1, LAY.Sett); V = rec(2, LAY.Prov); R = rec(3, LAY.Realm); WAR = rec(4, LAY.War); EVT = rec(5, LAY.Ev); YR = rec(6, LAY.Year);
}
/** How many cells wide the map is; worlds saved by the first versions do not say, and were all alike. */
const mapW = () => X.width ? X.width() : 768;
const has = (p, f) => (p.flags & f) !== 0;
const setf = (p, f, on = true) => { p.flags = on ? p.flags | f : p.flags & ~f; };
const io = n => { const at = X.io(); return Array.from(new Uint32Array(MEM.buffer, at, n)); };
const kids = i => io(X.children(i));
const sibs = i => io(X.siblings(i));
const month = () => X.month();
const ageOf = p => Math.floor(((has(p, F.ALIVE) ? month() : p.death) - p.birth) / 12);
const bodyAge = p => { const a = ((has(p, F.ALIVE) ? month() : p.death) - p.birth) / 12; return a < 18 ? a : 18 + (a - 18) * AGEING[p.folk]; };
let SNAME = [], VNAME = [], RNAME = [];
function nameWorld() {
  const used = new Set(), cs = [], first = V(X.len(2) - 1).s1; for (let i = 0; i < first; i++) cs.push(S(i).culture); SNAME = placeNames(cs, SET.seed, used);
  const cv = []; for (let i = 0; i < X.len(2); i++) cv.push(V(i).culture); VNAME = placeNames(cv, SET.seed + 5, used).concat(SET.crowns || []); namePlaces();
}
/** The colour a ruler has given to a realm, as one number, or null. A new realm in the same place has another number of its own. */
const inkOf = r => (SET.inks && SET.inks[r] !== undefined && SET.inks[r] === R(r).color ? SET.inks[r] : null);
/** A kingdom is elective for as long as its law of succession says so. */
const govOf = x => x.gov < 2 ? (x.law === 2 ? 1 : 0) : x.gov;
const realmName = r => { const x = R(r); if (SPEECH.on) return `${$t(GOV[govOf(x)])} ${VNAME[x.name]}`; return $t`${GOV[govOf(x)]} of ${VNAME[x.name]}`; };
const realmShort = r => VNAME[R(r).name];
const YEAR0 = 1000;
const yearOf = m => YEAR0 + Math.floor(m / 12);
const MONTHS = [$t('January'), $t('February'), $t('March'), $t('April'), $t('May'), $t('June'), $t('July'), $t('August'), $t('September'), $t('October'), $t('November'), $t('December')];
const dateOf = m => `${MONTHS[((m % 12) + 12) % 12]} ${yearOf(m)}`;
const coin = v => Math.round(v) === 1 ? $t('1 penny') : v < 100 ? $t`${Math.round(v)} pence` : v < 10000 ? $t`${(v / 100).toFixed(v < 1000 ? 1 : 0)} crowns` : $t`${Math.round(v / 100).toLocaleString('en')} crowns`;
/** Search the living. */
function query(q = {}) {
  fresh(); const at = X.io(); fresh(); const b = new Int32Array(MEM.buffer, at, 6000); b.fill(0, 0, 5000); const all = -1; const mask = a => a && a.length ? a.reduce((m, k) => m | (1 << k), 0) : all;
  b[0] = q.ageMin ?? 0; b[1] = q.ageMax ?? 999; b[2] = q.sex ?? -1; b[3] = mask(q.folk); b[4] = mask(q.culture); b[5] = mask(q.cls); b[6] = mask(q.faith); b[7] = b[8] = all;
  if (q.occ && q.occ.length) { b[7] = b[8] = 0; for (const o of q.occ) b[7 + (o >> 5)] |= 1 << (o & 31); }
  b[9] = q.realm ?? -1; b[10] = q.prov ?? -1; b[11] = q.sett ?? -1; b[12] = q.wealthMin ?? 0; b[13] = q.wealthMax ?? 0; b[14] = q.flags ?? 0; b[15] = q.cond ?? 0; b[16] = q.ill ? 1 : 0; b[17] = q.title ?? 0; b[18] = q.married ?? -1; b[19] = q.kids ?? 0; b[20] = mask0(q.traits); b[21] = q.living ? 1 : 0;
  b[30] = q.sort ?? 0; b[31] = q.max ?? 60; b[33] = (Math.random() * 4096) | 0; const toks = (q.name || '').toLowerCase().replace(/\b(of|von|de|di)\b/g, '').split(/\s+/).filter(Boolean).slice(0, 2); b[32] = toks.length;
  for (let c = 0; c < 32; c++) b[40 + c] = 32; (q.attr || []).forEach((v, k) => { b[72 + k] = v || 0; });
  toks.forEach((t, j) => { const o = 100 + j * 2200; for (let c = 0; c < 16; c++) for (const f of [0, 1]) (f ? CULTURES[c].f : CULTURES[c].m).forEach((n, k) => { if (n.toLowerCase().startsWith(t)) b[o + (c * 2 + f) * 4 + (k >> 5)] |= 1 << (k & 31); }); for (let s = 0; s < 53000; s++) if (surLower(s).startsWith(t)) b[o + 128 + (s >> 5)] |= 1 << (s & 31); });
  const total = X.search(); const r = io(501); return { total, ids: r.slice(1, 1 + r[0]) };
}
const mask0 = a => a && a.length ? a.reduce((m, k) => m | (1 << k), 0) : 0;
let SURL = null; const surLower = s => { if (!SURL) { SURL = []; for (let i = 0; i < 53000; i++) SURL.push(surname(i).replace(/^(of|von|de|di) /, '').toLowerCase()); } return SURL[s]; };
