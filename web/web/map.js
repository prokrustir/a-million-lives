// The map: painted terrain, tinted by realm, faith or anything else, with towns and names that appear as you come closer.
let MW = 768, MH = 512; const K = 3, CLOSE = 8.5, CLOSEST = 64;
const M = { cv: document.getElementById('map'), x: 384, y: 256, z: 1, mode: 'realm', world: null, st: null, sel: null, me: null, terrain: null, tint: null, pid: null, dirty: true, key: '' };
const hue = (i, s = 62, l = 55) => `hsl(${(i * 137.508 + 20) % 360} ${s}% ${l + (i % 3) * 5}%)`;
const RC = Array.from({ length: 48 }, (_, i) => { const c = document.createElement('canvas').getContext('2d'); c.fillStyle = hue(i, 58, 50); const h = c.fillStyle; return [1, 3, 5].map(k => parseInt(h.slice(k, k + 2), 16)); });
const FAC = [[90, 130, 190], [240, 190, 60], [70, 160, 90], [150, 60, 140], [30, 150, 150], [110, 170, 230], [225, 110, 60], [110, 110, 125], [190, 40, 40], [245, 235, 210], [255, 120, 30], [190, 170, 220]];
const CUC = ['#4a7fb0', '#7a4c9a', '#c2473a', '#3f8f5c', '#2f55b8', '#d07a35', '#8a2f55', '#b8892e', '#1f9a96', '#5a87c9', '#d1532c', '#6b6f7c', '#8a6a4a', '#5fa35a', '#7a3030', '#9aa83a'].map(h => [1, 3, 5].map(k => parseInt(h.slice(k, k + 2), 16)));
const BIOC = { 2: [73, 128, 189], 3: [236, 240, 243], 4: [94, 128, 104], 5: [104, 149, 84], 6: [166, 190, 98], 7: [198, 193, 118], 8: [190, 178, 100], 9: [231, 205, 143], 10: [110, 142, 112], 11: [158, 158, 100], 12: [150, 142, 138], 13: [56, 116, 82], 14: [112, 98, 100] };
const nz = (x, y) => { let h = Math.imul(x, 374761393) + Math.imul(y, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
function paintTerrain(w) {
  MW = w.w || 768; MH = MW * 2 / 3; M.x = MW / 2; M.y = MH / 2; M.z = 0; const bio = new Uint8Array(w.biome), el = new Float32Array(w.elev), pr = new Uint16Array(w.prov), rv = new Uint8Array(w.river);
  M.rough = null; M.tint = null;
  M.bio = bio; M.el = el; M.pr = pr; const flow = new Map(), wob = q => [q % MW + 0.5 + (nz(q % MW, (q / MW | 0) + 9) - 0.5) * 0.7, (q / MW | 0) + 0.5 + (nz(q % MW + 5, q / MW | 0) - 0.5) * 0.7];
  // from the waters upstream, the lowest reach first, as the land itself was drained: so every river comes out somewhere
  const front = []; for (let y = 1; y < MH - 1; y++) for (let x = 1; x < MW - 1; x++) { const o = y * MW + x; if (rv[o] && bio[o] > 2) for (const d of [1, -1, MW, -MW, MW + 1, MW - 1, 1 - MW, -1 - MW]) if (bio[o + d] <= 2) { flow.set(o, o + d); front.push(o); break; } }
  while (front.length) { let low = 0; for (let k = 1; k < front.length; k++) if (el[front[k]] < el[front[low]]) low = k; const o = front[low]; front[low] = front[front.length - 1]; front.pop(); for (const d of [1, -1, MW, -MW, MW + 1, MW - 1, 1 - MW, -1 - MW]) { const q = o + d; if (rv[q] && bio[q] > 2 && !flow.has(q)) { flow.set(q, o); front.push(q); } } }
  // from the middle of one reach to the middle of the next, bending round the place where they meet: x, y, bend x, bend y, x, y
  const fed = new Set(flow.values()), mid = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2]; M.rivers = []; for (const [o, to] of flow) { const k = Math.min(3, rv[o]), a = wob(o), b = wob(to), m = mid(a, b); if (!fed.has(o)) M.rivers.push([...a, ...m, ...m, k]); const on = flow.get(to); M.rivers.push(on == null ? [...m, ...b, ...b, k] : [...m, ...b, ...mid(b, wob(on)), k]); }
  M.water = [1, 2, 3].map(k => { const p = new Path2D(); for (const r of M.rivers) if (r[6] === k) { p.moveTo(r[0], r[1]); p.quadraticCurveTo(r[2], r[3], r[4], r[5]); } return p; });
  M.roads = null; M.settled = new Set(); M.tiles = new Map(); M.soil = new Map(); M.byTile = null;
  // no town may lie under the smoothed sea
  for (const q of w.setts) { const o = q[1] * MW + q[0], h = heightAt(q[0], q[1]); if (h < 0.03) el[o] += (0.03 - h) / 0.75; }
  M.key = ''; startGround();
}
/** The height at a place in cells, smooth from cell to cell, by the same weights as in land.glsl. */
const softly = f => { const far = x => (((-7 / 3 * x + 12) * x - 20) * x + 32 / 3) / 6, near = x => ((7 * x - 12) * x * x + 16 / 3) / 6; return [far(1 + f), near(f), near(1 - f), far(2 - f)]; };
function heightAt(x, y) { const i = Math.floor(x), j = Math.floor(y), a = softly(x - i), b = softly(y - j); let sum = 0; for (let n = 0; n < 4; n++) { const o = Math.max(0, Math.min(MH - 1, j + n - 1)) * MW; for (let k = 0; k < 4; k++) sum += M.el[o + Math.max(0, Math.min(MW - 1, i + k - 1))] * a[k] * b[n]; } return sum; }
const thirds = f => [0.5 * (0.5 - f) ** 2, 0.75 - f * f, 0.5 * (0.5 + f) ** 2];
/** How much of each kind lies around a place: adds up the nine cells about it. */
function around(x, y, f) { const i = Math.round(x), j = Math.round(y), a = thirds(x - i), b = thirds(y - j); for (let n = 0; n < 3; n++) for (let k = 0; k < 3; k++) f(Math.max(0, Math.min(MH - 1, j + n - 1)) * MW + Math.max(0, Math.min(MW - 1, i + k - 1)), a[k] * b[n]); }
/** The province at a place of the map, or -1 at sea. */
function provinceAt(x, y) { x -= 0.5; y -= 0.5; if (x < 0 || y < 0 || x > MW - 1 || y > MH - 1 || heightAt(x, y) < 0) return -1; const sum = new Map(); around(x, y, (o, w) => { const p = M.pr[o]; if (p < 65535) sum.set(p, (sum.get(p) || 0) + w); }); let best = -1, most = 0; for (const [p, w] of sum) if (w > most) { most = w; best = p; } return best; }

// ---- the ground is worked out for each point of the screen by the graphics card, from LAND (web/land.glsl)
const CARD = { cv: null, gl: null, at: {} };
function startGround() {
  if (!CARD.cv) { CARD.cv = document.createElement('canvas'); CARD.cv.addEventListener('webglcontextlost', e => { e.preventDefault(); CARD.gl = null; M.dirty = true; }); CARD.cv.addEventListener('webglcontextrestored', () => { startGround(); M.key = ''; M.dirty = true; }); }
  const g = CARD.cv.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true }); CARD.gl = null; if (!g || g.isContextLost()) return;
  const part = (kind, text) => { const s = g.createShader(kind); g.shaderSource(s, text); g.compileShader(s); if (!g.getShaderParameter(s, g.COMPILE_STATUS)) console.error(g.getShaderInfoLog(s)); return s; }, p = g.createProgram();
  g.attachShader(p, part(g.VERTEX_SHADER, '#version 300 es\nvoid main() { gl_Position = vec4(float(gl_VertexID & 1) * 4.0 - 1.0, float(gl_VertexID >> 1) * 4.0 - 1.0, 0.0, 1.0); }'));
  g.attachShader(p, part(g.FRAGMENT_SHADER, '#version 300 es\nprecision highp float; precision highp int; precision highp sampler2D;\nuniform sampler2D cells, hues; uniform vec2 world, corner; uniform float unit, wash, tall; out vec4 ink;\n' + LAND + '\nvoid main() { ink = vec4(land(corner + vec2(gl_FragCoord.x, tall - gl_FragCoord.y) * unit, unit), 1.0); }'));
  g.linkProgram(p); if (!g.getProgramParameter(p, g.LINK_STATUS)) { console.error(g.getProgramInfoLog(p)); return; } g.useProgram(p); g.bindVertexArray(g.createVertexArray()); for (const n of ['cells', 'hues', 'world', 'corner', 'unit', 'wash', 'tall']) CARD.at[n] = g.getUniformLocation(p, n);
  const plain = n => { g.activeTexture(g.TEXTURE0 + n); g.bindTexture(g.TEXTURE_2D, g.createTexture()); for (const [k, v] of [[g.TEXTURE_MIN_FILTER, g.NEAREST], [g.TEXTURE_MAG_FILTER, g.NEAREST], [g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE], [g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE]]) g.texParameteri(g.TEXTURE_2D, k, v); };
  const d = new Float32Array(MW * MH * 4); for (let o = 0; o < MW * MH; o++) { d[o * 4] = M.el[o]; d[o * 4 + 1] = M.bio[o]; d[o * 4 + 2] = M.pr[o]; } plain(0); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA32F, MW, MH, 0, g.RGBA, g.FLOAT, d); plain(1); g.uniform1i(CARD.at.cells, 0); g.uniform1i(CARD.at.hues, 1); g.uniform2f(CARD.at.world, MW, MH); CARD.gl = g;
}
/** Draw the ground in view. */
function ground() {
  const g = CARD.gl, w = M.cv.width, h = M.cv.height; if (CARD.cv.width !== w || CARD.cv.height !== h) { CARD.cv.width = w; CARD.cv.height = h; }
  if (CARD.key !== M.key || CARD.of !== g) { CARD.key = M.key; CARD.of = g; const n = M.fills.length, d = new Uint8Array(n * 16), put = (k, v) => { d[k] = v & 255; d[k + 1] = v >> 8 & 255; d[k + 2] = v >> 16 & 255; d[k + 3] = v >>> 24; }; for (let p = 0; p < n; p++) { put(p * 4, M.fills[p]); put((n + p) * 4, M.edges[p]); put((2 * n + p) * 4, M.helds[p]); d[(3 * n + p) * 4] = M.st.realm[p]; } g.activeTexture(g.TEXTURE1); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA8, n, 4, 0, g.RGBA, g.UNSIGNED_BYTE, d); }
  const [x, y] = toW(0, 0); g.viewport(0, 0, w, h); g.uniform2f(CARD.at.corner, x, y); g.uniform1f(CARD.at.unit, 1 / (M.z * M.dpr)); g.uniform1f(CARD.at.tall, h); g.uniform1f(CARD.at.wash, M.mode === 'realm' ? 0.42 : M.mode === 'land' ? 1 : 0.75); g.drawArrays(g.TRIANGLES, 0, 3); M.cv.getContext('2d').drawImage(CARD.cv, 0, 0, M.w, M.h);
}

// ---- where the graphics card cannot help, the whole land is painted once, more coarsely
function paintRough() {
  const { el, bio, pr } = M, W = MW * K, H = MH * K, c = document.createElement('canvas'); c.width = W; c.height = H; const g = c.getContext('2d'), im = g.createImageData(W, H), d = im.data; M.pid = new Uint16Array(W * H);
  const e = (x, y) => { x = Math.max(0, Math.min(MW - 1.001, x)); y = Math.max(0, Math.min(MH - 1.001, y)); const i = x | 0, j = y | 0, a = x - i, b = y - j, o = j * MW + i; return (el[o] * (1 - a) + el[o + 1] * a) * (1 - b) + (el[o + MW] * (1 - a) + el[o + MW + 1] * a) * b; };
  for (let Y = 0; Y < H; Y++) for (let X = 0; X < W; X++) {
    const fx = (X + 0.5) / K - 0.5, fy = (Y + 0.5) / K - 0.5, n = nz(X, Y), jx = Math.max(0, Math.min(MW - 1, Math.round(fx + (nz(X >> 1, Y >> 1) - 0.5) * 0.8))), jy = Math.max(0, Math.min(MH - 1, Math.round(fy + (nz(Y >> 1, X >> 1) - 0.5) * 0.8))), o = jy * MW + jx, h = e(fx, fy), p = (Y * W + X) * 4; let b = bio[o];
    const sea = b <= 1 && h <= 0.0 || h <= 0 && b !== 2; let r, gg, bb; if (sea || b <= 1 && h <= 0.004) { const t = Math.max(0, Math.min(1, 1 + h * 3.4)); r = 26 + t * t * 58; gg = 66 + t * t * 76; bb = 138 + t * t * 58; const s = (n - 0.5) * 5; r += s; gg += s; bb += s; M.pid[Y * W + X] = 65535; if (h > -0.012) { r = 214; gg = 226; bb = 226; } }
    else { if (b <= 1) b = 6; const q = BIOC[b] || BIOC[6]; [r, gg, bb] = q; let sh = (e(fx + 0.7, fy + 0.7) - e(fx - 0.7, fy - 0.7)) * -1.9; if (b === 2) sh = 0; if (h > 0.62) { const t = Math.min(1, (h - 0.62) * 1.7); r += (240 - r) * t; gg += (240 - gg) * t; bb += (244 - bb) * t; } const s = Math.max(-0.42, Math.min(0.34, sh)) * 190 + (n - 0.5) * 11 + ((b === 5 || b === 4 || b === 13) && nz(X >> 1, Y >> 1) > 0.62 ? -20 : 0); r += s; gg += s; bb += s; M.pid[Y * W + X] = pr[o]; }
    d[p] = r; d[p + 1] = gg; d[p + 2] = bb; d[p + 3] = 255;
  }
  g.putImageData(im, 0, 0);
  M.rough = c; M.tint = document.createElement('canvas'); M.tint.width = W; M.tint.height = H; M.key = '';
}
const ramp = (t, a, b, c) => { t = Math.max(0, Math.min(1, t)); const m = (p, q, k) => p.map((v, i) => v + (q[i] - v) * k); return t < 0.5 ? m(a, b, t * 2) : m(b, c, t * 2 - 1); };
const RC0 = RC.map(c => c.slice());
/** Take the colours that rulers have chosen, and forget every drawing made in the old ones. */
function takeInks(s) { const key = JSON.stringify(s.colors || {}); if (key === M.inks) return; M.inks = key; RC0.forEach((c, i) => { const v = s.colors?.[i]; RC[i] = v == null ? c : [v >> 16 & 255, v >> 8 & 255, v & 255]; }); for (const n in ART) ART[n].made.clear(); M.key = ''; }
const MODES = { realm: ['Realms', (s, p) => RC[s.realm[p]]], land: ['Land', () => null], faith: ['Faiths', (s, p) => FAC[s.faith[p]]], cult: ['Peoples', (s, p) => CUC[s.cult[p]]], pop: ['People', (s, p) => ramp(s.pop[p] / 14000, [245, 236, 200], [226, 130, 70], [130, 20, 60])], price: ['Price of grain', (s, p) => ramp((s.price[p] - 4) / 26, [70, 150, 110], [240, 220, 120], [190, 40, 40])], unrest: ['Unrest', (s, p) => ramp(s.unrest[p] * 2, [90, 150, 190], [240, 220, 130], [200, 40, 40])], plague: ['Pestilence', (s, p) => ramp(Math.sqrt(s.plague[p]) * 2.2, [225, 225, 215], [140, 110, 150], [30, 10, 40])] };
function paintTint() {
  const s = M.st; if (!s) return; const f = MODES[M.mode][1], np = s.realm.length, col = [], key = M.mode + (M.inks || '') + (M.mode === 'realm' ? s.realm.join() + s.occup.join() : M.mode === 'land' ? s.realm.join() : s.month); if (key === M.key) return; M.key = key; M.fills = null; for (let p = 0; p < np; p++) col.push(f(s, p));
  const al = M.mode === 'land' ? 0 : M.mode === 'realm' ? 118 : 178, pk = (c, a) => (a << 24 | c[2] << 16 | c[1] << 8 | c[0]) >>> 0, fill = col.map(c => c ? pk(c, al) : 0), edge = s.realm.map(r => pk(RC[r].map(v => v * 0.42), 235)), occ = s.occup.map(o => o < 255 ? pk(RC[o], 210) : 0);
  M.fills = fill; M.edges = edge; M.helds = M.mode === 'realm' ? occ : occ.map(() => 0); if (CARD.gl) return;
  const W = MW * K, H = MH * K, g = M.tint.getContext('2d'), im = g.createImageData(W, H), d = new Uint32Array(im.data.buffer), pid = M.pid;
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, p = pid[i]; if (p === 65535) continue; const a = pid[i + 1], b = pid[i + W], c = pid[i - 1], e = pid[i - W]; let v = fill[p]; if (occ[p] && (x + y) % 9 < 4 && M.mode === 'realm') v = occ[p]; const R = s.realm[p]; if (a !== 65535 && s.realm[a] !== R || b !== 65535 && s.realm[b] !== R || c !== 65535 && s.realm[c] !== R || e !== 65535 && s.realm[e] !== R) v = edge[p]; else if (a !== p && a !== 65535 || b !== p && b !== 65535) v = 0x50201818; d[i] = v; }
  g.putImageData(im, 0, 0);
}
const fit = () => { const r = M.cv.getBoundingClientRect(), dpr = Math.min(2, devicePixelRatio || 1); if (M.cv.width !== Math.round(r.width * dpr) || M.cv.height !== Math.round(r.height * dpr)) { M.cv.width = Math.round(r.width * dpr); M.cv.height = Math.round(r.height * dpr); } M.w = r.width; M.h = r.height; M.dpr = dpr; M.dirty = true; };
const minZ = () => Math.max(M.w / MW, M.h / MH) * 0.98;
const clampView = () => { M.z = Math.max(minZ(), Math.min(CLOSEST, M.z)); const a = M.w / 2 / M.z, b = M.h / 2 / M.z; M.x = Math.max(a - 4, Math.min(MW - a + 4, M.x)); M.y = Math.max(b - 4, Math.min(MH - b + 4, M.y)); };
const toS = (x, y) => [(x - M.x) * M.z + M.w / 2, (y - M.y) * M.z + M.h / 2], toW = (x, y) => [(x - M.w / 2) / M.z + M.x, (y - M.h / 2) / M.z + M.y];
const KEEP = (g, x, y, s, kind, castle) => { // small drawn towns: roofs, a wall, towers
  const wall = '#f4efe4', roof = '#c8402c', ink = '#1b1830'; g.lineWidth = Math.max(0.7, s * 0.09); g.strokeStyle = ink; const box = (a, b, w, h, c) => { g.fillStyle = c; g.beginPath(); g.rect(x + a * s, y + b * s, w * s, h * s); g.fill(); g.stroke(); }, tri = (a, b, w, h, c) => { g.fillStyle = c; g.beginPath(); g.moveTo(x + a * s, y + b * s); g.lineTo(x + (a + w / 2) * s, y + (b - h) * s); g.lineTo(x + (a + w) * s, y + b * s); g.closePath(); g.fill(); g.stroke(); };
  if (kind === 3) { box(-1.5, -0.7, 3, 0.9, wall); box(-1.8, -1.5, 0.75, 1.7, wall); tri(-1.9, -1.5, 0.95, 0.8, '#2347a6'); box(1.05, -1.5, 0.75, 1.7, wall); tri(0.95, -1.5, 0.95, 0.8, '#2347a6'); box(-0.45, -2, 0.9, 2.2, wall); tri(-0.6, -2, 1.2, 1.1, roof); } else if (kind === 2) { box(-1.1, -0.65, 1, 0.8, wall); tri(-1.25, -0.65, 1.3, 0.7, roof); box(0.1, -1.1, 0.7, 1.25, wall); tri(0, -1.1, 0.9, 0.8, castle ? '#2347a6' : roof); } else if (castle) { box(-0.55, -1.1, 1.1, 1.2, '#d9d5cc'); box(-0.8, -1.4, 0.45, 1.5, '#d9d5cc'); box(0.35, -1.4, 0.45, 1.5, '#d9d5cc'); } else { box(-0.5, -0.5, 1, 0.6, wall); tri(-0.7, -0.5, 1.4, 0.65, kind ? roof : '#a9823f'); } };
function draw() {
  if (!M.world || !M.cv.width || !M.cv.height) return; clampView(); const g = M.cv.getContext('2d'), { z, dpr } = M; g.setTransform(dpr, 0, 0, dpr, 0, 0); g.fillStyle = '#1a428a'; g.fillRect(0, 0, M.w, M.h); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'medium';
  const [ox, oy] = toS(0, 0); if (!CARD.gl && !M.rough) paintRough(); paintTint(); if (!M.fills) return;
  if (CARD.gl) ground(); else { g.drawImage(M.rough, ox, oy, MW * z, MH * z); g.globalAlpha = M.mode === 'realm' || M.mode === 'land' ? Math.max(0.45, Math.min(1, 1.25 - z / 40)) : 1; g.drawImage(M.tint, ox, oy, MW * z, MH * z); g.globalAlpha = 1; }
  const close = z >= CLOSE; g.save(); g.translate(ox, oy); g.scale(z, z); g.strokeStyle = '#3f7fc0'; g.lineCap = 'round'; for (let k = 1; k <= 3; k++) if (z >= 1.6 || k > 1) { g.lineWidth = Math.max(0.6, Math.min(16, z * 0.1 * k + 0.25)) / z; g.stroke(M.water[k - 1]); }
  if (z > 4.5 && !close) { const r = roads(); g.lineJoin = 'round'; g.strokeStyle = 'rgba(219,199,153,.9)'; g.lineWidth = Math.max(0.075, 0.8 / z); g.stroke(r.wide); if (z > 7) { g.strokeStyle = 'rgba(212,189,140,.75)'; g.lineWidth = 0.6 / z; g.stroke(r.narrow); } } g.restore(); if (close && M.fills) near();
  const W = M.world, vis = (x, y, m = 40) => x > -m && y > -m && x < M.w + m && y < M.h + m, used = [], place = (t, x, y, w, h, force) => { const b = [x - w / 2, y - h / 2, x + w / 2, y + h / 2]; if (!force && used.some(u => b[0] < u[2] && b[2] > u[0] && b[1] < u[3] && b[3] > u[1])) return false; used.push(b); return true; };
  const label = (t, x, y, size, col, halo, weight = 700, force) => { g.font = `${weight} ${size}px "Alegreya Sans",sans-serif`; const w = g.measureText(t).width + 6; if (!place(t, x, y, w, size, force)) return; g.textAlign = 'center'; g.textBaseline = 'middle'; g.lineJoin = 'round'; g.strokeStyle = halo; g.lineWidth = 3.4; g.strokeText(t, x, y); g.fillStyle = col; g.fillText(t, x, y); };
  const caps = new Set((M.st?.caps || []).map(c => c[1]));
  W.setts.forEach((s, i) => { const k = s[2]; s.o = null; if (!shown(s, z) && !caps.has(i)) return; const [x, y] = toS(s[0] + 0.5, s[1] + 0.5); if (!vis(x, y)) return; const sz = Math.max(k === 3 ? 3.6 : 2.5, Math.min(6.4, 2.2 + Math.sqrt(s[3]) / 55)) * Math.min(3.2, 0.9 + z * 0.24); if (!close) KEEP(g, x, y, sz, k, s[4] & 16); s.o = [x, y, sz]; });
  if (M.me) { const [x, y] = toS(M.me[0] + 0.5, M.me[1] + 0.5), s = 11; g.fillStyle = '#d5341f'; g.strokeStyle = '#fff'; g.lineWidth = 2; g.beginPath(); g.moveTo(x, y - 7); g.lineTo(x - s * 0.8, y - 7 - s); g.arc(x, y - 7 - s * 1.35, s * 0.88, Math.PI * 0.85, Math.PI * 2.15); g.closePath(); g.fill(); g.stroke(); g.fillStyle = '#fff'; g.beginPath(); g.arc(x, y - 7 - s * 1.35, 3.6, 0, 7); g.fill(); used.push([x - 12, y - 34, x + 12, y]); }
  if (M.sel) { const [x, y] = toS(M.sel[0] + 0.5, M.sel[1] + 0.5); g.strokeStyle = '#fff'; g.lineWidth = 5; g.beginPath(); g.arc(x, y - 3, 15, 0, 7); g.stroke(); g.strokeStyle = '#d5341f'; g.lineWidth = 2.5; g.stroke(); }
  drawBeasts(g, vis);
  if (M.st && z < 7) { const by = new Map(); M.st.realm.forEach((r, p) => { const a = by.get(r) || [0, 0, 0]; const w = M.st.pop[p]; a[0] += W.pxy[p][0] * w; a[1] += W.pxy[p][1] * w; a[2] += w; by.set(r, a); }); const names = new Map(M.st.caps.map(c => [c[0], c[2]])); for (const [r, a] of [...by].sort((p, q) => q[1][2] - p[1][2])) { const [x, y] = toS(a[0] / a[2], a[1] / a[2]); if (vis(x, y) && names.has(r)) { const size = Math.max(13, Math.min(30, 10 + Math.sqrt(a[2]) / 26 * Math.min(2, z * 0.6))); g.font = `600 ${size}px "Grenze Gotisch",serif`; const t = names.get(r), w = g.measureText(t).width; if (!place(t, x, y, w, size)) continue; g.textAlign = 'center'; g.textBaseline = 'middle'; g.strokeStyle = 'rgba(255,255,255,.85)'; g.lineWidth = 4; g.lineJoin = 'round'; g.strokeText(t, x, y); g.fillStyle = '#17142b'; g.fillText(t, x, y); } } }
  if (z >= 7) W.pxy.forEach((c, p) => { const [x, y] = toS(c[0], c[1]); if (vis(x, y)) { g.font = `600 ${Math.min(26, 11 + z)}px "Grenze Gotisch",serif`; const t = W.vname[p], w = g.measureText(t).width; if (!place(t, x, y, w, 20)) return; g.globalAlpha = 0.72; g.textAlign = 'center'; g.fillStyle = '#17142b'; g.fillText(t, x, y); g.globalAlpha = 1; } });
  const ord = W.setts.map((s, i) => [i, s]).filter(([i, s]) => s[2] === 3 && z > 1.7 || s[2] === 2 && z > 3.2 || s[2] === 1 && z > 6 || z > 10 || caps.has(i) && z > 1.3).sort((a, b) => b[1][3] - a[1][3]); for (const [i, s] of ord) { const [x, y] = toS(s[0] + 0.5, s[1] + 0.5); if (vis(x, y)) label(W.sname[i], x, y + (close ? 13 + reachOf(s[3]) * 0.9 * z : 11), s[2] === 3 ? 14 : 13, '#17142b', 'rgba(255,255,255,.9)', s[2] === 3 ? 800 : 500); }
  drawArmies(g, vis); drawSpots(g);
}
const shown = (s, z) => s[2] === 3 || s[2] === 2 && z >= 1.9 || s[2] === 1 && z >= 3.4 || z >= 5;
const roads = () => { if (!M.roads) { const r = M.roads = layRoads(M.world), path = l => { const p = new Path2D(); for (const w of l) w.forEach((q, k) => k ? p.lineTo(q[0], q[1]) : p.moveTo(q[0], q[1])); return p; }; r.wide = path(r.great); r.narrow = path(r.small); } return M.roads; };

// ---- from close by the country is drawn square by square, each square once for each step of nearness, and kept
const SQUARE = 12, STEPS = [9, 14, 22, 34, 52, 80, 128];
/** What lies in or over each square: settlements, roads and rivers. */
function sortSquares() {
  const by = M.byTile = new Map(), W = M.world, add = (kind, v, x0, y0, x1, y1) => { for (let b = Math.floor(y0 / SQUARE); b <= Math.floor(y1 / SQUARE); b++) for (let a = Math.floor(x0 / SQUARE); a <= Math.floor(x1 / SQUARE); a++) { const k = b * 1000 + a; if (!by.has(k)) by.set(k, { towns: [], small: [], great: [], rivers: [] }); by.get(k)[kind].push(v); } };
  W.setts.forEach((s, i) => { const x = s[0] + 0.5, y = s[1] + 0.5; add('towns', i, x - 4, y - 4, x + 4, y + 4); const r = reachOf(s[3]) + 0.55; for (let b = Math.floor(y - r); b <= y + r; b++) for (let a = Math.floor(x - r); a <= x + r; a++) if ((a + 0.5 - x) ** 2 + (b + 0.5 - y) ** 2 < r * r) M.settled.add(b * MW + a); });
  const r = roads(); for (const kind of ['small', 'great']) for (const l of r[kind]) for (let k = 1; k < l.length; k++) { const v = [...l[k - 1], ...l[k]]; add(kind, v, Math.min(v[0], v[2]) - 0.1, Math.min(v[1], v[3]) - 0.1, Math.max(v[0], v[2]) + 0.1, Math.max(v[1], v[3]) + 0.1); }
  for (const v of M.rivers) add('rivers', v, Math.min(v[0], v[2], v[4]) - 0.3, Math.min(v[1], v[3], v[5]) - 0.3, Math.max(v[0], v[2], v[4]) + 0.3, Math.max(v[1], v[3], v[5]) + 0.3);
}
/** The bare ground of one square, painted finer than the whole map can be: coasts, borders and the edges of woods wander, so that no cell shows. */
function soil(px, py, grain) {
  const k = `${px},${py},${grain}`, had = M.soil.get(k); if (had && had.key === M.key) return had.c; const n = SQUARE * grain, c = document.createElement('canvas'); c.width = c.height = n; const g = c.getContext('2d'), im = g.createImageData(n, n), d = im.data, el = M.el, bio = M.bio, pr = M.pr, realm = M.st.realm, left = px * SQUARE, top = py * SQUARE, fl = Math.floor, near = M.mode === 'realm' ? 0.6 : 0.85;
  const at = (x, y) => Math.max(0, Math.min(MH - 1, Math.round(y))) * MW + Math.max(0, Math.min(MW - 1, Math.round(x))), high = (x, y) => { x = Math.max(0, Math.min(MW - 1.001, x)); y = Math.max(0, Math.min(MH - 1.001, y)); const i = x | 0, j = y | 0, a = x - i, b = y - j, o = j * MW + i; return (el[o] * (1 - a) + el[o + 1] * a) * (1 - b) + (el[o + MW] * (1 - a) + el[o + MW + 1] * a) * b; };
  const smooth = (x, y, salt) => { const i = fl(x), j = fl(y) + salt; let a = x - i, b = y - fl(y); a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); return (nz(i, j) * (1 - a) + nz(i + 1, j) * a) * (1 - b) + (nz(i, j + 1) * (1 - a) + nz(i + 1, j + 1) * a) * b - 0.5; };
  let R, G, B; const over = (v, much) => { const a = (v >>> 24) / 255 * much; R += ((v & 255) - R) * a; G += ((v >> 8 & 255) - G) * a; B += ((v >> 16 & 255) - B) * a; };
  for (let Y = 0; Y < n; Y++) for (let X = 0; X < n; X++) {
    const fx = left + (X + 0.5) / grain - 0.5, fy = top + (Y + 0.5) / grain - 0.5, speck = nz(left * grain + X, top * grain + Y), wx = fx + smooth(fx * 1.7, fy * 1.7, 0) * 0.9 + smooth(fx * 4.1, fy * 4.1, 7) * 0.35, wy = fy + smooth(fx * 1.7, fy * 1.7, 900) * 0.9 + smooth(fx * 4.1, fy * 4.1, 907) * 0.35, o = at(wx, wy), b = bio[o], h = high(fx, fy) + smooth(fx * 3.3, fy * 3.3, 40) * 0.012;
    let pool = 0; const x0 = fl(fx), y0 = fl(fy); for (let k = 0; k < 4; k++) { const ax = x0 + (k & 1), ay = y0 + (k >> 1); if (bio[at(ax, ay)] === 2) pool += (1 - Math.abs(fx - ax)) * (1 - Math.abs(fy - ay)); } const lake = pool > 0.2 && pool + smooth(fx * 2.3, fy * 2.3, 20) * 0.5 > 0.5;
    if (h <= 0.004 || lake) { const t = lake ? 0.72 : Math.max(0, Math.min(1, 1 + h * 3.4)), s = (speck - 0.5) * 4; R = 26 + t * t * 58 + s; G = 66 + t * t * 76 + s; B = 138 + t * t * 58 + s; if (!lake && h > -0.012) { let by = 0; for (let k = 0; k < 4; k++) if (el[at(x0 + (k & 1), y0 + (k >> 1))] > 0.004) by += (1 - Math.abs(fx - x0 - (k & 1))) * (1 - Math.abs(fy - y0 - (k >> 1))); const f = Math.min(1, (h + 0.012) / 0.008, by * 4) * 0.75; R += (222 - R) * f; G += (228 - G) * f; B += (222 - B) * f; } }
    else {
      let sum = 0; R = G = B = 0; const u0 = fl(wx), v0 = fl(wy); for (let k = 0; k < 4; k++) { const ax = u0 + (k & 1), ay = v0 + (k >> 1); let w = (1 - Math.abs(wx - ax)) * (1 - Math.abs(wy - ay)); w *= w; let q = bio[at(ax, ay)]; if (q <= 2) q = b <= 2 ? 6 : b; const c = BIOC[q] || BIOC[6]; R += c[0] * w; G += c[1] * w; B += c[2] * w; sum += w; } R /= sum; G /= sum; B /= sum;
      if (h > 0.62) { const t = Math.min(1, (h - 0.62) * 1.7); R += (240 - R) * t; G += (240 - G) * t; B += (244 - B) * t; } const s = Math.max(-0.42, Math.min(0.34, (high(fx + 0.7, fy + 0.7) - high(fx - 0.7, fy - 0.7)) * -1.9)) * 170 + (speck - 0.5) * 7 + smooth(fx * 6, fy * 6, 60) * 12; if (h < 0.02) { const f = (1 - (h - 0.004) / 0.016) * 0.7; R += (226 - R) * f; G += (211 - G) * f; B += (160 - B) * f; }
      let p = pr[o]; if (p >= realm.length) p = pr[at(fx, fy)]; if (p < realm.length) { over(M.helds[p] && (left * grain + X + top * grain + Y) % 14 < 6 ? M.helds[p] : M.fills[p], near); let other = false, next = false; for (let k = 0; k < 4; k++) { const q = pr[at(wx + (k === 0 ? 0.09 : k === 1 ? -0.09 : 0), wy + (k === 2 ? 0.09 : k === 3 ? -0.09 : 0))]; if (q === p || q >= realm.length) continue; if (realm[q] !== realm[p]) other = true; else next = true; } if (other) over(M.edges[p], 0.85); else if (next) over(0x50201818, 0.8); }
      R += s; G += s; B += s;
    }
    const i = (Y * n + X) * 4; d[i] = R; d[i + 1] = G; d[i + 2] = B; d[i + 3] = 255;
  }
  g.putImageData(im, 0, 0); if (M.soil.size > 420) M.soil.clear(); M.soil.set(k, { key: M.key, c }); return c;
}
const LOOKS = s => houses(s[3]) >> 2 << 16 | s[2] << 12 ^ s[4] ^ s[5] << 8;
function square(px, py, step, key) {
  const c = document.createElement('canvas'), n = SQUARE * step, g = c.getContext('2d'), has = M.byTile.get(py * 1000 + px), x = px * SQUARE, y = py * SQUARE; c.width = c.height = n; g.imageSmoothingQuality = 'high'; if (!CARD.gl) g.drawImage(soil(px, py, step < 12 ? 8 : step < 40 ? 10 : 16), 0, 0, n, n); g.setTransform(step, 0, 0, step, -x * step, -y * step); g.lineCap = g.lineJoin = 'round';
  if (has) { g.strokeStyle = '#3f7fc0'; for (let k = 1; k <= 3; k++) { g.lineWidth = 0.1 * k + 0.02; g.beginPath(); for (const r of has.rivers) if (r[6] === k) { g.moveTo(r[0], r[1]); g.quadraticCurveTo(r[2], r[3], r[4], r[5]); } g.stroke(); } for (const [l, w, ink] of [[has.small, 0.05, 'rgb(212,189,140)'], [has.great, 0.08, 'rgb(219,199,153)']]) { g.strokeStyle = ink; g.lineWidth = w; g.beginPath(); for (const r of l) { g.moveTo(r[0], r[1]); g.lineTo(r[2], r[3]); } g.stroke(); } }
  if (step >= 22) drawWild(g, x - 1, y - 1, x + SQUARE + 1, y + SQUARE + 2); if (has) for (const i of has.towns.slice().sort((a, b) => M.world.setts[a][1] - M.world.setts[b][1])) drawTown(g, i, M.world.setts[i]); return { c, key, px, py, step };
}
/** The squares in view. Those not yet drawn, or changed since, are drawn a few at a time; until then an older or coarser one stands in. */
function near() {
  if (!M.byTile) sortSquares(); const g = M.cv.getContext('2d'), [x0, y0] = toW(0, 0), [x1, y1] = toW(M.w, M.h), step = STEPS.find(s => s >= M.z * M.dpr * 0.9) || STEPS[STEPS.length - 1], until = performance.now() + 24, l = []; M.turn = (M.turn || 0) + 1;
  for (let py = Math.max(0, Math.floor(y0 / SQUARE)); py <= y1 / SQUARE && py * SQUARE < MH; py++) for (let px = Math.max(0, Math.floor(x0 / SQUARE)); px <= x1 / SQUARE && px * SQUARE < MW; px++) l.push([px, py, Math.hypot((px + 0.5) * SQUARE - M.x, (py + 0.5) * SQUARE - M.y)]); l.sort((a, b) => a[2] - b[2]);
  for (const [px, py] of l) {
    const id = `${px},${py},${step}`, has = M.byTile.get(py * 1000 + px), key = (CARD.gl ? '' : M.key) + (has ? has.towns.map(i => LOOKS(M.world.setts[i])).join() : ''); let t = M.tiles.get(id); if (!t || t.key !== key) { if (performance.now() < until) { t = square(px, py, step, key); M.tiles.set(id, t); } else M.dirty = true; }
    if (!t) for (const s of STEPS) t = M.tiles.get(`${px},${py},${s}`) || t; if (!t) continue; t.turn = M.turn; const [a, b] = toS(px * SQUARE, py * SQUARE), [c, d] = toS((px + 1) * SQUARE, (py + 1) * SQUARE), q = v => Math.round(v * M.dpr) / M.dpr; g.drawImage(t.c, q(a), q(b), q(c) - q(a), q(d) - q(b));
  }
  let sum = 0; const all = [...M.tiles].sort((a, b) => b[1].turn - a[1].turn); for (const [id, t] of all) { sum += t.c.width * t.c.height; if (sum > 6e7 && t.turn !== M.turn) M.tiles.delete(id); }
}
const loop = () => { if (M.dirty) { M.dirty = false; draw(); } requestAnimationFrame(loop); };
function mapInput(onPick) {
  const pts = new Map(); let moved = 0, pinch = 0; const c = M.cv;
  c.addEventListener('pointerdown', e => { c.setPointerCapture(e.pointerId); pts.set(e.pointerId, [e.offsetX, e.offsetY]); moved = 0; pinch = 0; });
  c.addEventListener('pointermove', e => { if (!pts.has(e.pointerId)) return; const [a, b] = pts.get(e.pointerId); pts.set(e.pointerId, [e.offsetX, e.offsetY]); if (pts.size === 1) { M.x -= (e.offsetX - a) / M.z; M.y -= (e.offsetY - b) / M.z; moved += Math.abs(e.offsetX - a) + Math.abs(e.offsetY - b); } else { const [p, q] = [...pts.values()], d = Math.hypot(p[0] - q[0], p[1] - q[1]); if (pinch) zoomAt((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, d / pinch); pinch = d; moved = 99; } M.dirty = true; });
  const up = e => { if (pts.has(e.pointerId) && moved < 7 && e.type === 'pointerup') { const [wx, wy] = toW(e.offsetX, e.offsetY); let best = null, bd = Math.max(16, M.z >= CLOSE ? M.z * 0.6 : 0); M.world?.setts.forEach((s, i) => { if (!s.o) return; const [x, y] = toS(s[0] + 0.5, s[1] + 0.5), d = Math.hypot(x - e.offsetX, y - 4 - e.offsetY); if (d < bd) { bd = d; best = i; } }); const p = M.el ? provinceAt(wx, wy) : -1; onPick(best, p < 0 ? null : p); } pts.delete(e.pointerId); pinch = 0; };
  c.addEventListener('pointerup', up); c.addEventListener('pointercancel', up); c.addEventListener('wheel', e => { e.preventDefault(); zoomAt(e.offsetX, e.offsetY, Math.exp(-e.deltaY * 0.0016)); }, { passive: false }); new ResizeObserver(fit).observe(c); loop();
}
const zoomAt = (x, y, f) => { const [a, b] = toW(x, y); M.z = Math.max(minZ(), Math.min(CLOSEST, M.z * f)); M.x = a - (x - M.w / 2) / M.z; M.y = b - (y - M.h / 2) / M.z; M.dirty = true; };
const flyTo = (x, y, z) => { if (z) M.z = Math.max(M.z, z); M.x = x; M.y = y; M.dirty = true; };
