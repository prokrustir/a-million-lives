// Builds the website, in English and Polish, into site/dist. Needs nothing but Node 20.
//   node site/build.mjs release.json     the release to link to, as GitHub's API describes it: gh api repos/OWNER/REPO/releases/latest
// The links are written into the page, so they work without scripts, and a release without both files builds no page at all.
import fs from 'node:fs';
import path from 'node:path';
import { PEOPLE } from './people.mjs';
import { TEXTS, REPO } from './texts.mjs';

const root = path.join(import.meta.dirname, '..'), site = import.meta.dirname, dist = path.join(site, 'dist'), HOME = 'https://million-lives.eu/';
const read = f => fs.readFileSync(path.join(root, f), 'utf8');
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);

// the release and its two files
if (!process.argv[2]) throw new Error('Which release? See the top of this file.');
const release = JSON.parse(fs.readFileSync(process.argv[2], 'utf8')), version = release.tag_name.replace(/^v/, '');
if (!/^\d+\.\d+\.\d+$/.test(version) || release.draft || release.prerelease) throw new Error(`${release.tag_name} is not a finished release`);
const file = system => {
  const a = release.assets.find(a => a.name === `A-Million-Lives-${version}-${system}.zip`);
  if (!a || a.state !== 'uploaded' || !a.browser_download_url.startsWith(`${REPO}/releases/download/v${version}/`)) throw new Error(`${release.tag_name} has no file for ${system}`);
  return { url: a.browser_download_url, mb: Math.round(a.size / 1e6) };
};
const files = { mac: file('mac'), windows: file('windows') };

// the faces, drawn by the code of the browser version
const portrait = new Function('STYLES', read('web/web/portrait.js') + '\nreturn portrait;')(read('data/styles.txt'));
const face = p => portrait({ id: p.seed, seed: p.seed, looks: p.looks.reduce((l, v, i) => l | v << i * 3, 0), body: p.age, f: !!p.f, folk: p.folk ?? 'Human', occI: p.occ, clsI: p.cls, title: p.title ?? 0, cul: p.cul, style: 0, cond: 0, ill: false, alive: true });

// what the game says about them, in both languages
const lines = f => read(f).split('\n').filter(l => l.trim() && !l.startsWith('#')), english = lines('data/details.txt'), polish = lines('translate/details.pl');
if (english.length !== polish.length) throw new Error('data/details.txt and translate/details.pl differ in length');
const said = (p, words, lang) => {
  const i = english.findIndex(l => l.includes(words)); if (i < 0) throw new Error(`No line in data/details.txt says "${words}"`);
  const who = p.f ? { s: 'she', S: 'She', o: 'her', p: 'her', P: 'Her' } : { s: 'he', S: 'He', o: 'him', p: 'his', P: 'His' };
  const text = lang === 'pl' ? polish[i].replace(/\{\?([^|}]*)\|([^}]*)\}/g, (_, m, f) => p.f ? f : m) : english[i].slice(english[i].indexOf('|') + 1).replace(/\{([sSopP])\}/g, (_, k) => who[k]);
  const done = text.replaceAll('{N}', p.n.split(' ')[0]); if (/[{}]/.test(done)) throw new Error(`Unfilled: ${done}`); return done;
};

function page(lang) {
  const t = TEXTS[lang], up = lang === 'en' ? '' : '../', at = lang === 'en' ? 0 : 1;
  const people = PEOPLE.map(p => ({ n: lang === 'pl' ? p.n.replace(' of ', ' z ') : p.n, a: `${lang === 'pl' ? 'lat ' : ''}${p.age}, ${p.job[at]}`, l: p.say.map(w => said(p, w, lang)) })), one = people[0];
  const date = new Date(release.published_at).toLocaleDateString(t.locale, { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });
  const buttons = Object.entries(files).map(([s, f]) => `<a class="get" data-system="${s}" href="${esc(f.url)}"><b>${t.get[s]}</b><span>${t.size(f.mb)}</span></a>`).join('');
  return `<!DOCTYPE html>
<html lang="${lang}">
<head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>${t.title}</title><meta name="description" content="${esc(t.about)}">
<link rel="canonical" href="${HOME}${t.path}"><link rel="alternate" hreflang="en" href="${HOME}"><link rel="alternate" hreflang="pl" href="${HOME}pl/"><link rel="alternate" hreflang="x-default" href="${HOME}">
<meta property="og:type" content="website"><meta property="og:title" content="${t.title}"><meta property="og:description" content="${esc(t.about)}"><meta property="og:url" content="${HOME}${t.path}"><meta property="og:image" content="${HOME}pictures/card-${lang}.jpg"><meta name="twitter:card" content="summary_large_image">
<meta name="theme-color" content="#1c3a8c"><link rel="icon" type="image/svg+xml" href="${up}icon.svg">
<link rel="preload" href="${up}fonts/GrenzeGotisch.woff2" as="font" type="font/woff2" crossorigin><link rel="preload" href="${up}fonts/AlegreyaSans-Regular.woff2" as="font" type="font/woff2" crossorigin>
<link rel="stylesheet" href="${up}style.css">
<script>{ const u = navigator.userAgent, s = /iPhone|iPad|Android|Mobile/.test(u) || /Macintosh/.test(u) && navigator.maxTouchPoints > 1 ? 'phone' : /Mac/.test(u) ? 'mac' : /Windows/.test(u) ? 'windows' : ''; if (s) document.documentElement.dataset.on = s; }</script>
</head>
<body>
<header class="top">
  <div class="wall">
    <div class="faces" role="group" aria-label="${t.pick}">${PEOPLE.map((p, i) => `<button type="button" data-i="${i}" aria-pressed="${i === 0}" aria-label="${esc(`${people[i].n}, ${people[i].a}`)}">${face(p)}</button>`).join('')}</div>
    <div class="who" aria-live="polite"><p class="name"><b>${esc(one.n)}</b> <span>${esc(one.a)}</span></p><p class="says">${one.l.map(esc).join(' ')}</p></div>
  </div>
  <div class="intro">
    <a class="lang" href="${t.other}" lang="${lang === 'en' ? 'pl' : 'en'}" hreflang="${lang === 'en' ? 'pl' : 'en'}">${t.otherName}</a>
    <h1>${t.title}</h1>
    <p class="lead">${t.lead}</p>
    <div class="gets">${buttons}</div>
    <p class="small phone">${t.phone}</p>
    <p class="small">${t.version(version, date)}</p>
    <p class="small"><a href="#open">${t.first}</a></p>
  </div>
</header>
<main>
${t.parts.map(s => `<section class="part"><div><h2>${s.h}</h2><p>${s.p}</p></div><a href="${up}pictures/${s.picture}-${lang}.webp"><img src="${up}pictures/${s.picture}-${lang}.webp" width="1360" height="860" loading="lazy" alt="${esc(s.alt)}"></a></section>`).join('\n')}
<section class="open" id="open"><div class="in">
  <h2>${t.openTitle}</h2><p>${t.openLead}</p>
  <div class="ways">${Object.entries(t.steps).map(([s, [name, needs, steps]]) => `<div data-system="${s}"><h3>${name}</h3><p class="small">${needs}</p><ol>${steps.map(x => `<li>${x}</li>`).join('')}</ol><a class="get" data-system="${s}" href="${esc(files[s].url)}"><b>${t.get[s]}</b><span>${t.size(files[s].mb)}</span></a></div>`).join('')}</div>
  <p class="small">${t.memory}</p>
</div></section>
<section class="ai"><h2>${t.aiTitle}</h2><p>${t.ai}</p><p><a href="${REPO}#playing-together-with-ai">${t.aiLink}</a></p></section>
</main>
<footer><nav>${t.links.map(([n, u]) => `<a href="${u}">${n}</a>`).join('')}</nav><p>${t.music}</p></footer>
<script>
const PEOPLE = ${JSON.stringify(people).replaceAll('<', '\\u003c')}, faces = [...document.querySelectorAll('.faces button')], name = document.querySelector('.name'), says = document.querySelector('.says');
for (const b of faces) b.onclick = () => { const p = PEOPLE[b.dataset.i]; for (const x of faces) x.setAttribute('aria-pressed', x === b); name.firstChild.textContent = p.n; name.lastChild.textContent = p.a; says.textContent = p.l.join(' '); };
</script>
</body>
</html>
`;
}

fs.rmSync(dist, { recursive: true, force: true }); fs.mkdirSync(path.join(dist, 'pl'), { recursive: true });
fs.writeFileSync(path.join(dist, 'index.html'), page('en')); fs.writeFileSync(path.join(dist, 'pl/index.html'), page('pl'));
for (const f of ['style.css', 'fonts', 'pictures']) fs.cpSync(path.join(site, f), path.join(dist, f), { recursive: true });
fs.copyFileSync(path.join(root, 'icon.svg'), path.join(dist, 'icon.svg'));
// every file the pages name must be there
for (const p of ['index.html', 'pl/index.html']) for (const [, u] of fs.readFileSync(path.join(dist, p), 'utf8').matchAll(/(?:href|src)="([^"#:]+)"/g)) {
  const f = path.join(dist, path.dirname(p), u); if (!fs.existsSync(f)) throw new Error(`${p} names ${u}, which is not there`);
}
console.log(`site/dist links to ${release.tag_name}: ${Object.values(files).map(f => f.url).join(' ')}`);
