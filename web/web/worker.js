// Runs the world away from the page. The page sends {n, f, a}; the answer comes back under the same number.
const DB = () => new Promise((res, rej) => { const r = indexedDB.open('medieval-world', 1); r.onupgradeneeded = () => r.result.createObjectStore('s'); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
const store = async (mode, f) => { const d = await DB(); return new Promise((res, rej) => { const t = d.transaction('s', mode), q = f(t.objectStore('s')); t.oncomplete = () => res(q && q.result); t.onerror = t.onabort = () => rej(t.error || new Error($t('storage is full'))); }); };
const squeeze = async (u8, dir) => new Uint8Array(await new Response(new Blob([u8]).stream().pipeThrough(dir ? new CompressionStream('gzip') : new DecompressionStream('gzip'))).arrayBuffer());
let WASM = null, SIZE = 1000000;
const pulse = extra => postMessage({ pulse: { date: dateOf(month()), people: X.len(11), ...extra } });
const breathe = () => new Promise(r => setTimeout(r, 0)); let halt = false, lastSave = Date.now();
const CALL = {
  async boot(bytes) { WASM = bytes; await boot(bytes); return VIEW.words(); },
  async create({ seed, size, years, width = 768, land = 0.46, realms = 24, folks = 31 }) { SET = { seed, size }; nameClans(); SIZE = size; G = null; FOL = { l: [], log: [] }; X.init(seed, size, land, width, realms, folks || 31); fresh(); nameWorld(); for (let k = 0; k < (years || 0) * 12; k++) { X.tick(); if (k % 6 === 0) { pulse(); await breathe(); } } fresh(); return VIEW.world(); },
  view(k, ...a) { fresh(); return VIEW[k](...a); },
  teach(n) { if (G) teach(n); return VIEW.me(); },
  learn() { newLife(beginner()); teach(1); return VIEW.me(); },
  note(k) { note(k); return VIEW.me(); },
  live(i) { newLife(i); return VIEW.me(); },
  style(v) { if (!G || G.dead) return null; SET.styles = { ...(SET.styles || {}), [G.id]: v }; return VIEW.me(); },
  make(d) { newLife(makePerson(d), null, d.given.trim().slice(0, 24)); return VIEW.me(); },
  reform(f, k) { const t = doReform(f, k); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  break() { const t = doBreakAway(); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  heir(i) { newLife(i, G); return VIEW.me(); },
  leave() { X.set_player(NONE); if (courts()) X.lead(255, 65535, 1); G = null; return true; },
  halt() { halt = true; },
  async advance(n) {
    halt = false; let k = 0; const start = G ? G.log.length : 0; const h0 = G && !G.dead ? me().health : 0;
    for (; k < n && !halt; k++) { if (G) { if (G.dead || G.pending) break; step(); } else { tickWorld(); fresh(); } pulse(k % 3 === 2 && n > 3 ? { map: VIEW.map() } : {}); await breathe(); if (G && n > 1 && G.log.slice(-6).some(l => l.m === month() && (l.tone === 'big' || l.tone === 'bad' && G.war))) { k++; break; } }
    if (G && !G.dead && Date.now() - lastSave > 360000) { lastSave = Date.now(); CALL.save().catch(() => {}); } // the copy is taken at once, squeezing goes on beside the game
    return { done: k, me: G ? VIEW.me() : null };
  },
  answer(k, t) { G.sum = null; answer(k, t); const sum = G.sum; G.sum = null; return { ...VIEW.me(), sum }; },
  act(id, arg) { const t = doAction(id, arg); return { t, me: VIEW.me() }; },
  person(id, i) { const t = doPerson(id, i); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  realm(id, x) { const t = realmAct(id, x); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  court(id, x) { const t = courtAct(id, x); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  build(d) { const t = startWork(d); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  crest(id, x) { const t = id === 'name' ? renameRealm(x) : paintRealm(+x); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  capital(s) { const t = moveCapital(s); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  host(id, k, n) { const t = hostAct(id, k, n); if (t) say(t, 'act'); return { t, me: VIEW.me() }; },
  god(d) { const t = heaven(d); fresh(); if (G && !G.dead) takeSeat(); return { t, me: G ? VIEW.me() : null }; },
  trade(g, q) { const t = buySell(g, q); return { t, me: VIEW.me() }; },
  go(s) { const t = goTo(s); say(t, 'act'); return { t, me: VIEW.me() }; },
  set(k, v) { if (G && ['routine', 'living', 'tax', 'ambition'].includes(k)) G[k] = v; return VIEW.me(); },
  rename(i, t) { G.names[i] = String(t).slice(0, 24); return VIEW.me(); },
  follow(i) { const k = FOL.l.findIndex(f => f.id === i); if (k >= 0) { FOL.l.splice(k, 1); return $t('You no longer follow them.'); } if (FOL.l.length >= 40) return $t('You already follow forty people.'); FOL.l.push({ id: i, o: folSnap(i) }); return $t`You will hear what becomes of ${fullName(i)}. Look under World, Followed.`; },
  words() { return VIEW.words(); },
  dump() { if (!SNAME.length) return null; return { mem: new Uint8Array(MEM.buffer.slice(0)), raw: true, g: JSON.stringify({ G: G && { ...G, pending: null }, FOL }), set: SET, wasm: WASM, pages: MEM.buffer.byteLength / 65536 }; }, // the whole world, to be handed to a worker that speaks another language
  async save() { if (!G && !SNAME.length) return null; const g = JSON.stringify({ G: G && { ...G, pending: null }, FOL }), head = { when: Date.now(), date: dateOf(month()), who: G ? fullName(G.id) : $t('the world, unattended'), people: X.len(11) }, pages = MEM.buffer.byteLength / 65536; const mem = await squeeze(new Uint8Array(MEM.buffer), true); head.size = mem.length; lastSave = Date.now(); await store('readwrite', s => { s.put({ mem, g, set: SET, wasm: WASM, pages }, 'world'); return s.put(head, 'head'); }); return head; },
  async saved() { try { return await store('readonly', s => s.get('head')); } catch { return null; } },
  async load(d) { d ||= await store('readonly', s => s.get('world')); if (!d) return null; await boot(d.wasm); WASM = d.wasm; const need = d.pages - MEM.buffer.byteLength / 65536; if (need > 0) MEM.grow(need); new Uint8Array(MEM.buffer).set(d.raw ? d.mem : await squeeze(d.mem, false)); fresh(); SET = d.set; nameClans(); nameWorld(); const z = JSON.parse(d.g); if (z && z.FOL) { G = z.G; FOL = z.FOL; } else { G = z; FOL = { l: [], log: [] }; } if (G) ripen(G); nameFaiths(); if (G && !G.dead) takeSeat(); return VIEW.world(); },
};
SPEECH.ready = true; SPEECH.player = () => !!G && G.id < X.len(0) && has(P(G.id), F.FEMALE); SPEECH.named = s => { if (G) for (const i in G.names) if (s.startsWith(G.names[i])) return has(P(+i), F.FEMALE) ? 'f' : 'm'; return ' '; };
onmessage = async e => { const { n, f, a } = e.data; try { postMessage({ n, r: await CALL[f](...(a || [])) }); } catch (x) { postMessage({ n, e: String(x && x.message || x) + '\n' + (x && x.stack || '') }); } };
