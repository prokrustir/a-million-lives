// Opens the packed page, takes the tutorial, changes the language and looks at every page. Usage: node test/tour.js outdir pl|en [people]
const { chromium } = require('playwright');
(async () => {
  const out = process.argv[2], lang = process.argv[3] || 'en', size = process.argv[4] || '150000'; require('fs').mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--no-sandbox'] }), c = await b.newContext({ viewport: { width: 1360, height: 860 }, locale: lang === 'pl' ? 'pl-PL' : 'en-GB' }), p = await c.newPage(), errs = []; p.setDefaultTimeout(8000);
  p.on('pageerror', e => errs.push(e.message)); p.on('console', m => m.type() === 'error' && !/ERR_|Failed to load/.test(m.text()) && errs.push(m.text()));
  const shot = n => p.screenshot({ path: `${out}/${n}.jpg`, type: 'jpeg', quality: 75 }), rest = (t = 350) => p.waitForTimeout(t), missed = new Set();
  // every text the page had no Polish for
  await p.addInitScript(() => { window.missedText = new Set(); }); const listen = () => p.evaluate(() => [...window.missedText]).then(l => l.forEach(x => missed.add(x))).catch(() => {});
  await p.goto('file://' + require('path').resolve(__dirname, '../dist/index.html')); await rest(1200); await shot('00-start'); await p.fill('#seed', '7'); await p.selectOption('#size', size); await p.selectOption('#years', '5'); await p.click('#learn');
  await p.waitForSelector('.lesson', { timeout: 90000 }); await rest(600);
  for (let n = 1; n <= 12; n++) {
    await shot(`0-lesson${String(n).padStart(2, 0)}`);
    if (n === 1) await p.click('#who'); if (n === 2) await p.click('[data-go="1"]'); if (n === 3) await p.click('[data-ans="0"]'); if (n === 4) await p.selectOption('[data-set=routine]', 'study'); if (n === 5) await p.click('[data-act=meet]');
    if (n === 6) await p.click('#view .p'); if (n === 7) { await p.click('[data-act=trade]'); await rest(); await shot('0-trades'); await p.click('#modal [data-x]'); }
    if (n === 9) { const b = await p.locator("canvas").first().boundingBox(); for (const dy of [0, 12, -30, 40]) { if (await p.$(".lesson .go")) break; await p.mouse.click(b.x + b.width / 2, b.y + b.height / 2 + dy); await rest(); }  }
    await rest(500); if (n === 1 || n === 9) await shot(`0-lesson${n}-done`); if (!await p.$('.lesson .go')) { errs.push(`lesson ${n} was not seen to be done`); await p.click('.lesson [data-teach="' + (n + 1) + '"]'); } else await p.click('.lesson .go'); await rest();
  }
  await listen(); if (await p.$('.lesson')) errs.push('the lessons did not end'); await shot('1-life');
  // the same life in the other language, and back
  const other = lang === 'pl' ? 'en' : 'pl', who = await p.textContent('#who b'); await p.click('#menu'); await rest(); await shot('1-menu'); await p.click(`#modal [data-tongue=${other}]`); await p.waitForFunction(() => document.querySelector('#modal').hidden, null, { timeout: 30000 }); await rest(500); await shot('1-other');
  if (await p.textContent('#who b') !== who) errs.push('another life after the change of language'); await p.click('#menu'); await rest(); await p.click(`#modal [data-tongue=${lang}]`); await p.waitForFunction(() => document.querySelector('#modal').hidden, null, { timeout: 30000 }); await rest();
  for (let k = 0; k < 12; k++) { if (await p.$('[data-ans]')) { if (k < 8) await shot(`2-event${k}`); await p.click('[data-ans]'); await rest(200); if (await p.$('#nm')) { await p.fill('#nm', 'Testa'); await p.click('#ok'); } } else if (await p.$('[data-heir]')) break; else if (await p.$('[data-go="12"]')) await p.click('[data-go="12"]'); await rest(900); await listen(); }
  for (const x of ['life', 'deeds', 'folk', 'tree', 'market', 'realm', 'world']) { await p.click(`[data-tab=${x}]`); await rest(); await shot('3-' + x); await listen(); }
  for (const x of ['realms', 'wars', 'charts', 'follow']) { await p.click(`[data-sub=${x}]`); await rest(); await shot('4-' + x); await listen(); }
  await p.click('[data-tab=find]'); await rest(); await p.click('#q .go'); await rest(500); await shot('5-find'); await p.click('#found .p'); await rest(); await shot('5-person'); await p.evaluate(() => { document.querySelector('#view').scrollTop = 900; }); await shot('5-person2'); await listen();
  await p.click('#view dl [data-s]'); await rest(); await shot('5-town'); await p.click('#view [data-v]'); await rest(); await shot('5-land'); await listen();
  await p.setViewportSize({ width: 390, height: 800 }); await p.click('[data-tab=life]'); await rest(); await shot('6-phone'); if (lang === 'pl') require('fs').writeFileSync(`${out}/missed.txt`, [...missed].join('\n'));
  console.log(errs.length, 'faults', errs.join('\n')); await b.close();
})().catch(e => { console.error('STOPPED', e.message.slice(0, 500)); process.exit(1); });
