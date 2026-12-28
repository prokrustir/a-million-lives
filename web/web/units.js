// Armies and beasts on the map, from the drawings in units.txt.
const ART = {}; for (const part of UNITS.split('\n@').slice(1)) { const [head, body] = part.split('\n'), [n, w, h] = head.split(' '); ART[n] = { w: +w, h: +h, body, made: new Map() }; }
/** One drawing in the colours of a realm (or in its own, for -1), ready to be put on the map; null until the browser has it. */
function drawing(name, realm, size) {
  const a = ART[name], big = Math.min(512, 2 ** Math.ceil(Math.log2(Math.max(24, size)))), key = realm * 4096 + big; let im = a.made.get(key);
  if (!im) {
    const c = realm < 0 ? [90, 90, 90] : RC[realm], mix = (v, k) => `rgb(${c.map(x => Math.round(x + (v - x) * k)).join()})`; im = new Image(); im.onload = () => { im.ready = true; M.dirty = true; };
    im.src = 'data:image/svg+xml,' + encodeURIComponent(`<svg xmlns="http://www.w3.org/2000/svg" width="${big * a.w / a.h}" height="${big}" viewBox="0 0 ${a.w} ${a.h}" fill="none">${a.body.replaceAll('{e}', ART['emblem' + (Math.max(0, realm) * 5 + 3) % 8].body).replaceAll('{a}', mix(20, 0.08)).replaceAll('{d}', mix(20, 0.45)).replaceAll('{l}', mix(255, 0.5))}</svg>`);
    a.made.set(key, im); if (a.made.size > 160) a.made.delete(a.made.keys().next().value);
  }
  return im.ready ? im : null;
}
/** Put a drawing with the middle of its foot at (x, y), `h` points high, turned round if `back`. */
function stand(g, name, realm, x, y, h, back) { const im = drawing(name, realm, h * M.dpr), w = h * ART[name].w / ART[name].h; if (!im) return; if (back) { g.save(); g.translate(x, y); g.scale(-1, 1); g.drawImage(im, -w / 2, -h, w, h); g.restore(); } else g.drawImage(im, x - w / 2, y - h, w, h); }
/** Where each of a host's people stands about its banner: [drawing, across, down], in heights of a soldier, from the back row to the front. */
function ranks(men) {
  const n = men < 60 ? 3 : men < 150 ? 5 : men < 400 ? 8 : men < 900 ? 12 : 16, riders = men < 60 ? 0 : men < 150 ? 1 : men < 400 ? 2 : 3, l = [], wide = n > 8 ? 4 : 3;
  for (let k = 0; k < n; k++) { const row = Math.floor(k / wide), at = k % wide; l.push([row ? 'foot' : 'archer', (at - (wide - 1) / 2) * 0.62 + (row % 2 ? 0.2 : -0.1), row * 0.34 - 0.2]); } const rows = Math.ceil(n / wide);
  for (let k = 0; k < riders; k++) l.push(['rider', wide * 0.31 + 0.62 + (k === 1 ? 0.42 : 0), k * 0.4 - 0.15 + (rows > 3 ? 0.2 : 0)]); return l.sort((a, b) => a[2] - b[2]);
}
function drawArmies(g, vis) {
  const at = new Map(); for (const a of M.st?.armies || []) { const k = a[0] + ',' + a[1]; if (!at.has(k)) at.set(k, []); at.get(k).push(a); }
  const s = Math.max(9, Math.min(34, 7.5 + M.z * 1.25)), font = Math.round(Math.max(12, Math.min(15, 10 + M.z * 0.3)));
  for (const l of [...at.values()].sort((a, b) => a[0][1] - b[0][1])) {
    const [px, py] = toS(l[0][0] + 0.5, l[0][1] + 0.5); if (!vis(px, py)) continue; l.sort((a, b) => a[2] - b[2]);
    l.forEach((a, k) => {
      const back = k % 2 === 1, side = l.length < 2 ? 0 : back ? 1 : -1, x = px + side * s * 2.25, y = py + (k >> 1) * s * 2.6, turn = back ? -1 : 1, crowd = M.z < 2.2 ? ranks(1) : ranks(a[3]);
      stand(g, 'banner', a[2], x - turn * s * 0.95, y - s * 0.15, s * 2.1, false); if (M.z > 9) stand(g, 'tent', a[2], x - turn * s * 2.2, y - s * 0.3, s * 1.1, back); for (const [n, ax, ay] of crowd) stand(g, n, a[2], x + ax * s * turn + turn * s * 0.15, y + ay * s, n === 'rider' ? s * 1.28 : s, back);
      if (M.z > 2.2) { const t = a[3].toLocaleString('en'); g.font = `700 ${font}px "Alegreya Sans",sans-serif`; const w = g.measureText(t).width + 12, ty = y + s * (crowd.length > 12 ? 1.05 : 0.75) + font * 0.7; g.fillStyle = '#fff'; g.strokeStyle = '#17142b'; g.lineWidth = 1.2; g.beginPath(); g.roundRect(x - w / 2, ty - font * 0.68, w, font * 1.36, font * 0.5); g.fill(); g.stroke(); g.fillStyle = '#17142b'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(t, x, ty + 0.5); }
    });
    if (l.length > 1) stand(g, 'swords', -1, px, py - s * 1.5, s * 0.95, false);
  }
}
function drawBeasts(g, vis) { for (const m of M.st?.menace || []) { const [x, y] = toS(m[0] + 0.5, m[1] + 0.5); if (!vis(x, y)) continue; const s = Math.max(m[2] === 1 ? 21 : 15, Math.min(m[2] === 1 ? 74 : 52, 13 + M.z * (m[2] === 1 ? 2.3 : 1.5))); stand(g, 'beast' + m[2], -1, x + (M.z >= CLOSE ? M.z * 0.9 : 0), y - (M.z < CLOSE ? 5 : 0), s, false); } }
