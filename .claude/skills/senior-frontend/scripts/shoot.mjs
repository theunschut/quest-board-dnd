/**
 * Headless screenshots and basic health checks for a page or a local mockup file.
 *
 * Setup (once, in a scratch directory OUTSIDE the repository):
 *   mkdir -p <scratch>/pw && cd <scratch>/pw
 *   npm init -y >/dev/null && npm install playwright
 *   PLAYWRIGHT_BROWSERS_PATH="$PWD/browsers" npx playwright install chromium
 *
 * Usage:
 *   PW_DIR=<scratch>/pw node shoot.mjs <url-or-file> [options]
 *
 * Options:
 *   --widths 1440,390       viewport widths to shoot (default 1440,390)
 *   --height 900            viewport height (default 900)
 *   --out <dir>             output directory (default ./shots)
 *   --name <prefix>         file name prefix (default "shot")
 *   --wait <selector>       wait for this selector before shooting
 *   --crop <selector>       also save an element screenshot of the first match (repeatable)
 *   --scale 2               device scale factor for sharper crops (default 1)
 *
 * Full-page shots grow the viewport to the document height first, because
 * content-visibility: auto leaves off-screen parts unpainted in a plain
 * full-page capture. Crops are taken after that, at the grown height.
 *
 * Output: PNG files plus <prefix>-report.json with console errors (CSP
 * violations appear here), page errors, failed requests and whether the
 * page scrolls horizontally at each width.
 */
import { createRequire } from 'node:module';
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const pwDir = resolve(process.env.PW_DIR ?? process.cwd());
if (!process.env.PLAYWRIGHT_BROWSERS_PATH && existsSync(join(pwDir, 'browsers'))) {
  process.env.PLAYWRIGHT_BROWSERS_PATH = join(pwDir, 'browsers');
}
const require = createRequire(join(pwDir, 'package.json'));
const { chromium } = require('playwright');

const args = process.argv.slice(2);
const target = args.find((a, i) => !a.startsWith('--') && !(i > 0 && args[i - 1].startsWith('--')));
if (!target) {
  console.error('Usage: PW_DIR=<dir> node shoot.mjs <url-or-file> [--widths 1440,390] [--out dir] [--wait sel] [--crop sel]');
  process.exit(2);
}
const opt = (name, fallback) => {
  const i = args.indexOf(`--${name}`);
  return i >= 0 ? args[i + 1] : fallback;
};
const crops = args.flatMap((a, i) => (a === '--crop' ? [args[i + 1]] : []));
const widths = opt('widths', '1440,390').split(',').map(Number);
const height = Number(opt('height', 900));
const outDir = resolve(opt('out', 'shots'));
const name = opt('name', 'shot');
const waitFor = opt('wait', null);
const scale = Number(opt('scale', 1));
const url = /^[a-z]+:\/\//i.test(target) ? target : pathToFileURL(resolve(target)).href;

mkdirSync(outDir, { recursive: true });
const browser = await chromium.launch();
const report = { url, widths: {} };

for (const width of widths) {
  const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: scale });
  const consoleErrors = [];
  const pageErrors = [];
  const failedRequests = [];
  page.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning') consoleErrors.push(`${m.type()}: ${m.text()}`); });
  page.on('pageerror', (e) => pageErrors.push(String(e)));
  page.on('requestfailed', (r) => failedRequests.push(`${r.url()} ${r.failure()?.errorText ?? ''}`));

  await page.goto(url, { waitUntil: 'networkidle' });
  if (waitFor) await page.waitForSelector(waitFor, { timeout: 15000 });
  await page.waitForTimeout(300);

  const docHeight = await page.evaluate(() => Math.ceil(document.documentElement.scrollHeight));
  if (docHeight > height) {
    await page.setViewportSize({ width, height: docHeight });
    await page.waitForTimeout(300);
  }
  const file = join(outDir, `${name}-${width}.png`);
  await page.screenshot({ path: file, fullPage: true });

  const cropFiles = [];
  for (const [i, selector] of crops.entries()) {
    const el = await page.$(selector);
    if (el) {
      const cropFile = join(outDir, `${name}-${width}-crop${i + 1}.png`);
      await el.screenshot({ path: cropFile });
      cropFiles.push(cropFile);
    }
  }

  const horizontalScroll = await page.evaluate(
    () => document.documentElement.scrollWidth > document.documentElement.clientWidth,
  );
  report.widths[width] = { screenshot: file, crops: cropFiles, horizontalScroll, consoleErrors, pageErrors, failedRequests };
  await page.close();
}

await browser.close();
const reportFile = join(outDir, `${name}-report.json`);
writeFileSync(reportFile, JSON.stringify(report, null, 2));
console.log(JSON.stringify(report, null, 2));
