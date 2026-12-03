// Opens a gate package's index.html from file:// in bundled Chromium and fails on any failed request,
// any image that did not decode, any console error or page error. Usage: node gate-open.mjs <package-dir>
import { chromium } from 'playwright';
import path from 'node:path';
import fs from 'node:fs';
import { pathToFileURL } from 'node:url';

const dir = path.resolve(process.argv[2] || '.');
const index = path.join(dir, 'index.html');
if (!fs.existsSync(index)) { console.error('no index.html in ' + dir); process.exit(2); }

const browser = await chromium.launch();
const problems = [];
let requests = 0;
try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
  page.on('request', () => { requests++; });
  page.on('requestfailed', (r) => problems.push('failed request: ' + r.url().replace(pathToFileURL(dir).href, '.')));
  page.on('console', (m) => { if (m.type() === 'error') problems.push('console error: ' + m.text().slice(0, 200)); });
  page.on('pageerror', (e) => problems.push('page error: ' + String(e).slice(0, 200)));
  await page.goto(pathToFileURL(index).href, { waitUntil: 'load' });
  await page.waitForTimeout(500);
  const result = await page.evaluate(async () => {
    const imgs = [...document.images];
    await Promise.all(imgs.map((i) => (i.decode ? i.decode().catch(() => {}) : Promise.resolve())));
    return {
      images: imgs.length,
      broken: imgs.filter((i) => !i.complete || i.naturalWidth === 0).map((i) => i.getAttribute('src')),
      scrollWidth: document.documentElement.scrollWidth,
      clientWidth: document.documentElement.clientWidth,
      sections: [...document.querySelectorAll('section[id]')].map((s) => s.id),
    };
  });
  for (const b of result.broken) problems.push('image did not decode: ' + b);
  // the sheet is allowed to hold a wide table inside its own scroll container, never a sideways page scroll at 1280
  if (result.scrollWidth > result.clientWidth + 1) problems.push(`page scrolls sideways at 1280: ${result.scrollWidth} over ${result.clientWidth}`);
  console.log(JSON.stringify({ requests, images: result.images, sections: result.sections.length }));
} finally {
  await browser.close();
}
if (problems.length) { console.error(problems.join('\n')); process.exit(1); }
console.log('file-open ok');
