// What the map shows from close by: houses, churches, walls, fields, woods, hills and roads, all measured in cells of the map.
/** The same numbers every time for the same place. */
const lot = seed => { let s = (Math.imul(seed, 2654435761) ^ 0x9e3779b9) >>> 0; const next = () => { s ^= s << 13; s ^= s >>> 17; s ^= s << 5; s >>>= 0; if (!s) s = 1; return (s >>> 8) / 16777216; }; next.from = (a, b) => a + (b - a) * next(); next.of = l => l[Math.floor(next() * l.length)]; return next; };
const tone = (h, k) => '#' + [1, 3, 5].map(i => { const v = parseInt(h.slice(i, i + 2), 16); return Math.round(k > 0 ? v + (255 - v) * k : v * (1 + k)).toString(16).padStart(2, '0'); }).join('');
const SHADOW = 'rgba(13,13,38,.22)', EARTH = '#c9b184', PATH = '#d8c49a', WOOD = '#6d4a2c', PALE = '#f4ecda', STONE = '#cfc9bd', STONED = '#a59f94', SLATE = '#4f6791', BRICK = '#c4472f', GILT = '#efbf3b', DOOR = '#4a3020';
const ROOFS = ['#c4472f', '#b23c2a', '#d1603c', '#a94a35', '#8d4a3a', '#5d6c8a'], THATCH = ['#b58d47', '#a37c3b', '#c49d58', '#957237'], SIDES = ['#f4ecda', '#ecdfc4', '#f8f3e6', '#e3d2b2', '#e9c9a4'], FIELDS = ['#d9bd58', '#c8b04a', '#9fb552', '#83a548', '#b98f4e', '#e2cb74'], LEAVES = ['#3f7d44', '#4d8b49', '#356f41', '#5a9450'], ELDERLEAVES = ['#397d5c', '#438b60', '#33766a', '#4b9164'], NEEDLES = ['#2f6350', '#3a7058', '#275746'];
const poly = (g, c, ...p) => { g.fillStyle = c; g.beginPath(); g.moveTo(p[0], p[1]); for (let k = 2; k < p.length; k += 2) g.lineTo(p[k], p[k + 1]); g.closePath(); g.fill(); }, box = (g, c, x, y, w, h) => { g.fillStyle = c; g.fillRect(x, y, w, h); }, disc = (g, c, x, y, rx, ry) => { g.fillStyle = c; g.beginPath(); g.ellipse(x, y, rx, ry, 0, 0, 7); g.fill(); }, line = (g, c, w, x, y, a, b) => { g.strokeStyle = c; g.lineWidth = w; g.beginPath(); g.moveTo(x, y); g.lineTo(a, b); g.stroke(); };
/** Whether a point of the map is dry land, by the same rule by which the land is painted. */
const dry = (x, y) => { x -= 0.5; y -= 0.5; if (x < 0 || y < 0 || x >= MW - 1 || y >= MH - 1 || heightAt(x, y) < 0.012) return false; let lake = 0; around(x, y, (o, w) => { if (M.bio[o] === 2) lake += w; }); return lake < 0.32; };
const houses = pop => pop < 1 ? 0 : Math.max(2, Math.min(380, Math.floor(1.2 * Math.pow(pop, 0.52))));
/** How far a settlement reaches from its middle. */
const reachOf = pop => 0.2 + 0.155 * Math.sqrt(houses(pop));

// ---- buildings, each standing on the point given
function house(g, x, y, w, wall, roof, side, top) {
  poly(g, SHADOW, x - w * 0.5, y, x + w * 0.5, y, x + w * 0.85, y - wall * 0.7, x + w * 0.5, y - wall); box(g, side, x - w / 2, y - wall, w, wall); box(g, 'rgba(0,0,0,.1)', x + w * 0.12, y - wall, w * 0.38, wall); box(g, DOOR, x - w * 0.2, y - wall * 0.62, w * 0.16, wall * 0.62);
  poly(g, top, x - w * 0.6, y - wall, x - w * 0.42, y - wall - roof, x + w * 0.42, y - wall - roof, x + w * 0.6, y - wall); poly(g, 'rgba(255,255,255,.16)', x - w * 0.5, y - wall - roof * 0.55, x - w * 0.42, y - wall - roof, x + w * 0.42, y - wall - roof, x + w * 0.5, y - wall - roof * 0.55);
}
function tower(g, x, y, w, h, side, cap) { box(g, side, x - w / 2, y - h, w, h); box(g, 'rgba(0,0,0,.13)', x + w * 0.1, y - h, w * 0.4, h); if (cap) poly(g, cap, x - w * 0.68, y - h, x, y - h - w * 1.35, x + w * 0.68, y - h); else for (let k = 0; k < 3; k++) box(g, side, x - w * 0.6 + k * w * 0.46, y - h - w * 0.22, w * 0.28, w * 0.26); }
function church(g, x, y, s, great) {
  poly(g, SHADOW, x - 0.2 * s, y, x + 0.3 * s, y, x + 0.42 * s, y - 0.12 * s, x, y - 0.12 * s); box(g, PALE, x - 0.08 * s, y - 0.17 * s, 0.36 * s, 0.17 * s); poly(g, great ? SLATE : BRICK, x - 0.1 * s, y - 0.17 * s, x - 0.04 * s, y - 0.3 * s, x + 0.26 * s, y - 0.3 * s, x + 0.31 * s, y - 0.17 * s);
  for (let k = 0; k < 3; k++) box(g, SLATE, x + (0.02 + k * 0.09) * s, y - 0.13 * s, 0.035 * s, 0.08 * s); tower(g, x - 0.14 * s, y, 0.14 * s, 0.36 * s, PALE, SLATE); if (great) tower(g, x + 0.3 * s, y, 0.13 * s, 0.32 * s, PALE, SLATE); box(g, GILT, x - 0.15 * s, y - 0.62 * s, 0.018 * s, 0.09 * s); box(g, GILT, x - 0.17 * s, y - 0.595 * s, 0.06 * s, 0.018 * s);
}
function castle(g, x, y, s) {
  disc(g, '#8c9c62', x, y + 0.02 * s, 0.44 * s, 0.15 * s); tower(g, x - 0.27 * s, y - 0.06 * s, 0.13 * s, 0.34 * s, STONED, SLATE); tower(g, x + 0.27 * s, y - 0.06 * s, 0.13 * s, 0.34 * s, STONED, SLATE); tower(g, x, y - 0.06 * s, 0.26 * s, 0.44 * s, STONE);
  box(g, STONE, x - 0.33 * s, y - 0.17 * s, 0.66 * s, 0.19 * s); for (let k = 0; k < 7; k++) box(g, STONE, x + (-0.33 + k * 0.1) * s, y - 0.21 * s, 0.055 * s, 0.05 * s); box(g, DOOR, x - 0.045 * s, y - 0.1 * s, 0.09 * s, 0.12 * s); tower(g, x - 0.34 * s, y + 0.04 * s, 0.13 * s, 0.29 * s, STONE, BRICK); tower(g, x + 0.34 * s, y + 0.04 * s, 0.13 * s, 0.29 * s, STONE, BRICK);
  line(g, WOOD, 0.014 * s, x, y - 0.5 * s, x, y - 0.68 * s); poly(g, BRICK, x, y - 0.68 * s, x + 0.13 * s, y - 0.645 * s, x, y - 0.6 * s);
}
function windmill(g, x, y, turn) { poly(g, PALE, x - 0.07, y, x - 0.045, y - 0.2, x + 0.045, y - 0.2, x + 0.07, y); poly(g, WOOD, x - 0.06, y - 0.2, x, y - 0.28, x + 0.06, y - 0.2); for (let k = 0; k < 4; k++) { const a = turn + k * Math.PI / 2, u = x + 0.19 * Math.cos(a), v = y - 0.2 + 0.19 * Math.sin(a); line(g, PALE, 0.045, x, y - 0.2, u, v); line(g, WOOD, 0.014, x, y - 0.2, u, v); } }
function ship(g, x, y, s) { poly(g, WOOD, x - 0.13 * s, y - 0.05 * s, x + 0.14 * s, y - 0.05 * s, x + 0.08 * s, y + 0.02 * s, x - 0.08 * s, y + 0.02 * s); box(g, WOOD, x - 0.008 * s, y - 0.28 * s, 0.016 * s, 0.24 * s); poly(g, PALE, x - 0.09 * s, y - 0.26 * s, x + 0.1 * s, y - 0.26 * s, x + 0.08 * s, y - 0.09 * s, x - 0.07 * s, y - 0.09 * s); }
function tree(g, x, y, s, c, needle) {
  disc(g, SHADOW, x + 0.02 * s, y, 0.075 * s, 0.028 * s); box(g, WOOD, x - 0.012 * s, y - 0.06 * s, 0.024 * s, 0.06 * s);
  if (needle) { poly(g, c, x - 0.075 * s, y - 0.04 * s, x, y - 0.19 * s, x + 0.075 * s, y - 0.04 * s); poly(g, tone(c, 0.08), x - 0.055 * s, y - 0.12 * s, x, y - 0.25 * s, x + 0.055 * s, y - 0.12 * s); } else { disc(g, c, x, y - 0.11 * s, 0.078 * s, 0.072 * s); disc(g, tone(c, 0.14), x - 0.02 * s, y - 0.13 * s, 0.042 * s, 0.036 * s); }
}

/** A whole settlement, with as many houses as its people need. */
function drawTown(g, id, t) {
  const [cx, cy, kind, pop, bld, walls] = t, X = cx + 0.5, Y = cy + 0.5, r = lot(id + 11), is = b => (bld & b) !== 0, want = houses(pop), reach = reachOf(pop), stone = kind >= 2, land = M.bio[cy * MW + cx], TAU = Math.PI * 2, first = r.from(0, Math.PI), second = first + r.from(1.2, 1.9); g.lineCap = 'butt';
  // the fields that feed them, in strips around the houses
  const plots = land < 5 || land === 9 || land === 12 ? 0 : kind === 3 ? 16 : kind === 2 ? 14 : 5 + Math.min(9, Math.floor(pop / 60));
  for (let k = 0; k < plots; k++) {
    const a = k * 2.4 + r.from(-0.3, 0.3), far = reach + r.from(0.2, 0.42) + k / 14 * 0.35, x = X + far * Math.cos(a) * 1.15, y = Y + far * Math.sin(a) * 0.9, w = r.from(0.3, 0.48), h = r.from(0.18, 0.28), lean = r.from(-0.08, 0.08), c = r.of(FIELDS), at = (u, v) => [x + (u - 0.5) * w + (v - 0.5) * lean, y + (v - 0.5) * h + (u - 0.5) * lean];
    if (!dry(x - w / 2, y - h / 2) || !dry(x + w / 2, y - h / 2) || !dry(x - w / 2, y + h / 2) || !dry(x + w / 2, y + h / 2)) continue; g.globalAlpha = 0.9; poly(g, c, ...at(0, 0), ...at(1, 0), ...at(1, 1), ...at(0, 1)); g.globalAlpha = 1; for (let n = 1; n < 5; n++) line(g, tone(c, -0.16), 0.011, ...at(0, n / 5), ...at(1, n / 5)); line(g, '#6f8a45', 0.015, ...at(0, 1), ...at(1, 1)); line(g, '#6f8a45', 0.012, ...at(0, 0), ...at(0, 1));
  }
  // trodden earth, and the two streets that cross in the market
  const ground = []; for (let k = 0; k < 18; k++) { const a = k * TAU / 18; let d = (reach + 0.06) * r.from(0.9, 1.08); while (d > 0.1 && !dry(X + d * Math.cos(a), Y + d * Math.sin(a) * 0.86)) d -= 0.08; ground.push(X + d * Math.cos(a), Y + d * Math.sin(a) * 0.86); } g.globalAlpha = stone ? 0.95 : 0.7; poly(g, stone ? EARTH : '#b9b06f', ...ground); g.globalAlpha = 1;
  for (const a of [first, second]) for (const side of [-1, 1]) { const u = Math.cos(a) * side, v = Math.sin(a) * 0.86 * side; let d = reach; while (d > 0.1 && !dry(X + d * u, Y + d * v)) d -= 0.08; line(g, PATH, stone ? 0.09 : 0.06, X, Y, X + u * d, Y + v * d); }
  if (is(2) || stone) disc(g, PATH, X, Y, stone ? 0.22 : 0.13, stone ? 0.17 : 0.1);
  // everything that stands up is drawn from the back to the front
  const up = [], kept = [], put = (x, y, room, f) => { for (let k = 0; k < 14 && !dry(x, y); k++) { x += (X - x) * 0.25; y += (Y - y) * 0.25; } kept.push([x, y, room]); up.push([y, () => f(x, y)]); }, square = stone ? 0.3 : 0.2, grand = kind === 3 ? 1.5 : kind === 2 ? 1.2 : 0.85;
  if (is(16)) { const a = first + 0.9, s = grand * 1.15; put(X + reach * 0.62 * Math.cos(a), Y - reach * 0.5, 0.42 * s, (x, y) => castle(g, x, y, s)); }
  if (is(256)) put(X - square * 0.3, Y - square * 0.75, 0.36 * grand, (x, y) => church(g, x, y, grand * 1.25, true)); else if (is(1) || pop > 400) put(X - square * 0.4, Y - square * 0.7, 0.22 * grand, (x, y) => church(g, x, y, grand * 0.8, false));
  if (is(128)) put(X - reach * 0.85, Y + reach * 0.5, 0.28, (x, y) => { church(g, x, y, 0.8, false); house(g, x + 0.3, y + 0.05, 0.26, 0.09, 0.07, PALE, SLATE); });
  if (is(512)) put(X + reach * 0.75, Y + reach * 0.35, 0.14, (x, y) => tower(g, x, y, 0.15, 0.62, STONED, '#5a3f9a')); if (is(4096)) put(X + reach * 0.55, Y + reach * 0.62, 0.3, (x, y) => { disc(g, STONED, x, y - 0.05, 0.27, 0.17); disc(g, STONE, x, y - 0.08, 0.27, 0.17); disc(g, EARTH, x, y - 0.08, 0.19, 0.11); });
  if (is(2048) || is(2) && stone) put(X + square * 0.9, Y + 0.02, 0.16, (x, y) => house(g, x, y, 0.26, 0.14, 0.11, PALE, SLATE)); if (is(1024) || kind < 2 && pop > 150) { const turn = r(); put(X + (reach + 0.16) * Math.cos(second + 0.7), Y + (reach + 0.12) * Math.sin(second + 0.7) * 0.86, 0.12, (x, y) => windmill(g, x, y, turn)); }
  if (is(64)) put(X - (reach + 0.1), Y - 0.1, 0.18, (x, y) => { disc(g, '#8d8577', x, y, 0.2, 0.13); poly(g, '#2a2320', x - 0.06, y + 0.05, x - 0.045, y - 0.05, x + 0.045, y - 0.05, x + 0.06, y + 0.05); });
  if (is(2)) for (let k = 0; k < (stone ? 6 : 3); k++) { const a = k * 1.1 + 0.4, x = X + square * 0.45 * Math.cos(a), y = Y + square * 0.34 * Math.sin(a), c = [BRICK, GILT, SLATE][k % 3]; up.push([y, () => { box(g, WOOD, x - 0.03, y - 0.03, 0.06, 0.03); poly(g, c, x - 0.045, y - 0.03, x - 0.025, y - 0.07, x + 0.025, y - 0.07, x + 0.045, y - 0.03); }]); }
  for (let k = 1, built = 0; built < want && k < want * 2 + 30; k++) {
    const a = k * 2.399963 + r.from(-0.12, 0.12), d = 0.155 * Math.sqrt(k) + r.from(-0.03, 0.03), dx = d * Math.cos(a), dy = d * Math.sin(a) * 0.86, x = X + dx, y = Y + dy, w = r.from(0.15, 0.21), wall = stone && d < reach * 0.6 ? r.from(0.09, 0.14) : r.from(0.055, 0.08), roof = r.from(0.075, 0.11), u = r(), v = r(); if (d > reach + 0.1) break;
    if (dx * dx / (square * square) + dy * dy / (square * square * 0.6) < 0.42 || !dry(x, y) || !dry(x, y + 0.04) || kept.some(z => Math.abs(z[0] - x) < z[2] && Math.abs(z[1] - 0.08 - y) < z[2] * 0.62) || d > 0.3 && [first, second].some(z => Math.abs(dx * Math.sin(z) * 0.86 - dy * Math.cos(z)) < 0.055)) continue; built++;
    const old = THATCH[Math.floor(v * 4)], top = stone ? u < 0.86 || d < reach * 0.6 ? ROOFS[Math.floor(v * 6)] : old : u < 0.14 ? ROOFS[Math.floor(v * 4)] : old, side = SIDES[Math.floor(u * 97 % 1 * 5)]; up.push([y, () => house(g, x, y, w, wall, roof, side, top)]);
  }
  if (!stone) for (let k = 0; k < 5 + want / 4; k++) { const a = r.from(0, TAU), d = reach + r.from(-0.05, 0.3), x = X + d * Math.cos(a), y = Y + d * Math.sin(a) * 0.86, s = r.from(0.7, 1.05), c = r.of(LEAVES); if (dry(x, y)) up.push([y, () => tree(g, x, y, s, c, false)]); }
  // walls run round the town, behind it and before it
  if (walls > 0) {
    const n = 14 + Math.floor(reach * 5), high = 0.09 + walls * 0.014, ring = Array.from({ length: n }, (_, k) => [X + (reach + 0.13) * Math.cos(k * TAU / n), Y + (reach + 0.13) * Math.sin(k * TAU / n) * 0.86 + 0.05]);
    ring.forEach((p, k) => { const q = ring[(k + 1) % n], c = p[1] > Y ? STONE : STONED; if (!dry(...p) || !dry(...q)) return; up.push([Math.max(p[1], q[1]) + 0.01, () => { poly(g, c, ...p, ...q, q[0], q[1] - high, p[0], p[1] - high); poly(g, tone(c, 0.25), p[0], p[1] - high, q[0], q[1] - high, q[0], q[1] - high - 0.018, p[0], p[1] - high - 0.018); if (k % 2 === 0) tower(g, p[0], p[1] + 0.01, 0.1, high + 0.07, c, k % 4 ? null : BRICK); }]); });
  }
  up.sort((a, b) => a[0] - b[0]).forEach(u => u[1]());
  // a quay and ships, on the side where the water is
  if (is(32) || kind === 3) for (let k = 0; k < 24; k++) {
    const a = Math.PI / 2 + (k % 2 ? -1 : 1) * Math.floor(k / 2) * Math.PI / 12, u = Math.cos(a), v = Math.sin(a) * 0.86; let d = 0; while (d < reach + 1.2 && dry(X + u * d, Y + v * d)) d += 0.06; if (d >= reach + 1.2 || d < 0.05 || dry(X + u * (d + 0.4), Y + v * (d + 0.4))) continue;
    const sx = X + u * d, sy = Y + v * d; for (let n = -1; n <= (stone ? 1 : 0); n++) { const fx = sx + v * n * 0.3, fy = sy - u * n * 0.3; line(g, WOOD, 0.055, fx - u * 0.1, fy - v * 0.1, fx + u * 0.3, fy + v * 0.3); line(g, '#a9865a', 0.02, fx - u * 0.1, fy - v * 0.1, fx + u * 0.3, fy + v * 0.3); }
    for (let n = 0; n <= kind; n++) { const e = r.from(0.3, 0.75), f = r.from(-0.6, 0.6), x = sx + u * e + v * f, y = sy + v * e - u * f; if (!dry(x, y) && !dry(x - 0.15, y) && !dry(x + 0.15, y)) ship(g, x, y, 0.8 + 0.2 * kind); } break;
  }
}

/** A mountain with a ragged ridge: a lit side, a side in shade, snow above, and sometimes a lower peak at its shoulder. */
function mountain(g, x, y, s, r) {
  const n = 7, one = (x, y, w, h, rock) => {
    const top = r.from(-0.18, 0.1) * w, left = [], mid = [], right = [], side = (l, foot, low, wild) => { for (let k = 0; k <= n; k++) { const t = k / n, e = k === 0 || k === n ? 0 : 1; l.push(x + top + (foot - top) * (t * 0.75 + t * t * 0.25) + e * r.from(-wild, wild) * w, y - h + (h + low) * t + e * r.from(-wild, wild) * h * 0.4); } };
    side(left, -w, 0, 0.06); side(mid, w * r.from(-0.05, 0.25), h * 0.09, 0.1); side(right, w, 0, 0.06);
    const part = (a, b, k0, k1, c) => { const p = a.slice(k0 * 2, k1 * 2 + 2); for (let k = k1; k >= k0; k--) p.push(b[k * 2], b[k * 2 + 1]); poly(g, c, ...p); };
    part(left, right, 0, n, rock); part(left, mid, 0, n, tone(rock, 0.1)); part(mid, right, 0, n, tone(rock, -0.24)); for (const [a, b, c] of [[left, mid, 0.24], [mid, right, -0.36]]) { const k = 2 + Math.floor(r() * 3), t = r.from(0.35, 0.6), u = r.from(0.3, 0.7), px = k => a[k * 2] + (b[k * 2] - a[k * 2]) * t, py = k => a[k * 2 + 1] + (b[k * 2 + 1] - a[k * 2 + 1]) * t; poly(g, tone(rock, c), px(k), py(k), px(k + 2) - u * w * 0.12, py(k + 2), px(k + 2) + w * 0.07, py(k + 2) + h * 0.05); }
    const cap = (a, b, c) => { const p = []; for (let k = 0; k <= 2; k++) p.push(a[k * 2], a[k * 2 + 1]); const ax = a[4], ay = a[5], bx = b[4], by = b[5]; for (let k = 1; k < 5; k++) { const t = k / 5; p.push(ax + (bx - ax) * t, ay + (by - ay) * t + (k % 2 ? r.from(0.05, 0.16) : -r.from(0.02, 0.07)) * h); } for (let k = 2; k >= 0; k--) p.push(b[k * 2], b[k * 2 + 1]); poly(g, c, ...p); };
    cap(left, mid, '#fbfcfe'); cap(mid, right, '#c9d3e4');
  };
  const w = 0.66 * s, h = 0.86 * s, rock = tone('#8d857d', r() * 0.14); disc(g, 'rgba(13,13,38,.16)', x + w * 0.2, y, w * 1.12, h * 0.13); if (r() < 0.55) { const d = r() < 0.5 ? -1 : 1; one(x + d * w * r.from(0.5, 0.75), y - h * 0.02, w * r.from(0.5, 0.65), h * r.from(0.5, 0.68), rock); } one(x, y, w, h, rock);
}
/** A low hill: a soft light on its western side and a soft shade on the other, laid over the ground so that it has no hard edge. */
function hill(g, x, y, w) { for (let k = 0; k < 4; k++) { const v = w * (1 - k * 0.2); disc(g, 'rgba(48,52,28,.055)', x + w * 0.16, y - v * 0.1, v, v * 0.42); disc(g, 'rgba(255,250,205,.06)', x - w * 0.14, y - w * 0.08 - v * 0.14, v * 0.72, v * 0.32); } }
/** Woods, hills and reeds of the cells from (x0, y0) to (x1, y1), from north to south. */
function drawWild(g, x0, y0, x1, y1) {
  const kept = (x, y) => M.settled.has(Math.floor(y) * MW + Math.floor(x));
  for (let y = Math.max(0, y0); y < Math.min(MH, y1); y++) for (let x = Math.max(0, x0); x < Math.min(MW, x1); x++) {
    const id = y * MW + x, land = M.bio[id]; if (land <= 1 && M.el[id] <= 0) { if ((x * 31 + y * 17) % 9 === 0) { const w = lot(id), a = x + w(), c = y + w(); g.strokeStyle = 'rgba(255,255,255,.16)'; g.lineWidth = 0.018; g.beginPath(); g.moveTo(a - 0.14, c); g.lineTo(a, c - 0.03); g.lineTo(a + 0.14, c); g.stroke(); } continue; }
    const r = lot(id + 5), woods = land === 4 || land === 5 || land === 13, needle = land === 4 || land === 12, trees = woods ? 5 : land === 6 || land === 7 ? (r() < 0.16 ? 1 : 0) : land === 10 ? 1 : 0;
    if (land === 12 && r() < 0.1 + Math.max(0, Math.min(1, M.el[id])) * 0.12) { const a = x + r.from(0.3, 0.7), c = y + r.from(0.3, 1), s = r.from(0.7, 1.15) + Math.max(0, Math.min(1, M.el[id])) * 0.9; if (!kept(a, c)) mountain(g, a, c, s, r); continue; }
    if (land === 11 && r() < 0.3) { const a = x + r(), c = y + r(), w = r.from(0.4, 0.75); if (!kept(a, c)) hill(g, a, c, w); }
    for (let k = 0; k < trees; k++) { const a = x + r(), c = y + (k + r()) / Math.max(1, trees), s = r.from(1.15, 1.7), leaf = needle ? r.of(NEEDLES) : land === 13 ? r.of(ELDERLEAVES) : r.of(LEAVES); if (!kept(a, c) && dry(a, c)) tree(g, a, c, s, leaf, needle); }
    if (land >= 6 && land <= 8) for (let k = 0; k < 2; k++) { const a = x + r(), c = y + r(); if (dry(a, c)) line(g, 'rgba(64,102,31,.35)', 0.02, a - 0.05, c, a + 0.05, c - 0.012); }
  }
}

/** Roads as lines of points: from every village to its town, and from town to town where no water lies between. */
function layRoads(w) {
  const small = [], great = [], spot = i => [w.setts[i][0] + 0.5, w.setts[i][1] + 0.5];
  const road = (a, b, into) => {
    const p = spot(a), q = spot(b), dx = q[0] - p[0], dy = q[1] - p[1], far = Math.hypot(dx, dy); if (far < 0.5) return; const r = lot(a * 7919 + b), ux = dy / far, uy = -dx / far, bend = r.from(-0.11, 0.11) * far, sway = r.from(-0.05, 0.05) * far, n = Math.max(4, Math.floor(far / 0.6)), l = [];
    for (let k = 0; k <= n; k++) { const u = k / n, off = bend * Math.sin(u * Math.PI) + sway * Math.sin(u * Math.PI * 3); let x = p[0] + dx * u + ux * off, y = p[1] + dy * u + uy * off; if (!dry(x, y)) { if (k > 0 && k < n) return; [x, y] = k ? q : p; } l.push([x, y]); } into.push(l);
  };
  w.setts.forEach((s, i) => { if (w.towns[s[6]] !== i) road(i, w.towns[s[6]], small); }); for (const [a, b] of w.joined) road(w.towns[a], w.towns[b], great); return { small, great };
}
